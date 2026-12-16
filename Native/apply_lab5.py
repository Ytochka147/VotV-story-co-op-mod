"""Apply after apply_media.py, apply_picks.py and apply_views.py on the pinned checkout."""
from pathlib import Path
import shutil
import subprocess
import sys

repo = Path(sys.argv[1]).resolve(strict=True)
if subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=repo, text=True).strip() != "fc6fc47b370f1988a3d7e1c873cb037d824e0ca0":
    raise SystemExit("Unexpected upstream revision")
base = repo / "src/votv-coop"
header = base / "include/storycoop_channels.h"
if header.exists():
    raise SystemExit("Use a fresh checkout")
shutil.copyfile(Path(__file__).with_name(header.name), header)


def patch(relative, edits):
    path = base / relative
    source = path.read_text(encoding="utf-8")
    for anchor, next_text in edits:
        if source.count(anchor) != 1:
            raise SystemExit("Unexpected source " + relative + " at " + anchor)
        source = source.replace(anchor, next_text)
    path.write_text(source, encoding="utf-8")


patch("include/ue_wrap/world/media_device.h", [
    ("bool IsReady(void* actor);", """bool IsReady(void* actor);
// Channel ownership stays with the game. The initial choice belongs to the host.
int StoryChannel(void* actor);
bool StoryCanTune(void* actor);
bool StoryTune(void* actor, int channel);
bool StoryStream(void* actor, bool video, int32_t& width, int32_t& height, int32_t& audio);""")
])

patch("src/ue_wrap/world/media_device.cpp", [
    ("bool IsReady(void* actor) {", """int StoryChannel(void* actor) {
    return KindOf(actor) == Kind::Tv ? Value<int32_t>(actor, g_channel, -1) : -1;
}

bool StoryCanTune(void* actor) {
    return KindOf(actor) == Kind::Tv && IsReady(actor) && Powered(actor) &&
           StoryChannel(actor) == -1 && !Object(actor, g_player) && CustomContentAllowed(actor);
}

bool StoryTune(void* actor, int channel) {
    if (channel < 0 || channel >= 16 || !StoryCanTune(actor)) return false;
    ApplyChannel(actor, -1, channel);
    return StoryChannel(actor) == channel && Object(actor, g_player);
}

// Used only by the synthetic exercise. Measure the selected tracks, not
// the list of filenames and not the request to start a decoder.
bool StoryStream(void* actor, bool video, int32_t& width, int32_t& height, int32_t& audio) {
    if (!IsOpen(actor)) return false;
    void* player = Object(actor, g_player);
    if (!player) return false;
    auto read = [&](const wchar_t* name, void* value, int32_t size) {
        void* fn = R::FindDispatchFunctionCached(R::ClassOf(player), name);
        if (!fn) return false;
        ParamFrame f(fn);
        return f.valid() && f.Set<int32_t>(L"TrackIndex", -1) && f.Set<int32_t>(L"FormatIndex", -1) &&
               Call(player, f) && f.GetRaw(L"ReturnValue", value, size);
    };
    width = height = audio = 0;
    if (!read(L"GetAudioTrackChannels", &audio, sizeof(audio)) || audio <= 0) return false;
    if (!video) return true;
    int32_t dims[2]{};
    if (!Powered(actor) || StoryChannel(actor) < 0 ||
        !read(L"GetVideoTrackDimensions", dims, sizeof(dims))) return false;
    width = dims[0];
    height = dims[1];
    return width > 0 && height > 0;
}

bool IsReady(void* actor) {"""),
    ("        ApplyPicture(actor, state);", """        // A busy or asynchronous channel claim can leave the old player
        // attached for a tick. Never send the file to that player.
        if (StoryChannel(actor) != state.channel ||
            (state.channel >= 0 && !Object(actor, g_player))) return Apply::Waiting;
        ApplyPicture(actor, state);"""),
    ("    if (playing != state.playing) Command(player, state.playing ? L\"Play\" : L\"Pause\");",
     """    if (playing != state.playing) {
        Command(player, state.playing ? L"Play" : L"Pause");
        if (!Query(player, L"IsPlaying", playing) || playing != state.playing) return Apply::Waiting;
    }"""),
])

patch("src/coop/world/media_device_sync.cpp", [
    ('#include "storycoop_host_edit.h"', '#include "storycoop_host_edit.h"\n#include "storycoop_channels.h"'),
    ("std::unordered_map<std::wstring, Edit> g_edit;", """std::unordered_map<std::wstring, Edit> g_edit;
struct Tuning {
    void* owner = nullptr;
    storycoop::ChannelSearch slots;
    Clock::time_point retry{};
};
std::unordered_map<std::wstring, Tuning> g_tuning;"""),
    ("    bool seenAny = false;", """    bool seenAny = false;
    Clock::time_point finishPickUntil{};"""),
    ("""    for (void* actor : radios) {
        const std::wstring key = KeyOf(actor);
        if (key.empty()) continue;
        // A client's edit""",
     """    uint32_t used = 0;
    for (void* item : radios) used |= storycoop::ChannelBit(MD::StoryChannel(item));
    for (void* actor : radios) {
        const std::wstring key = KeyOf(actor);
        if (key.empty()) continue;
        if (MD::KindOf(actor) == MD::Kind::Tv) {
            if (!MD::IsReady(actor)) continue;
            Tuning& tune = g_tuning[key];
            if (tune.owner != actor) { tune = {}; tune.owner = actor; }
            const int channel = MD::StoryChannel(actor);
            if (channel >= 0) tune.slots.configured = true;
            if (!tune.slots.configured && now >= tune.retry && g_edit.find(key) == g_edit.end()) {
                tune.retry = now + std::chrono::seconds(1);
                const int slot = tune.slots.Next(channel, used, MD::StoryCanTune(actor), false);
                if (slot >= 0) {
                    const bool bound = MD::StoryTune(actor, slot);
                    used |= storycoop::ChannelBit(slot);
                    UE_LOGI("storycoop: TV initial channel=%d ready=%d", slot, bound ? 1 : 0);
                    if (!bound) continue;
                    tune.slots.configured = true;
                }
            }
        }
        // A client's edit"""),
    ("""        if (actor != open) {
            want.seenAny = false;""",
     """        // A click can open the selected decoder one poll after the panel
        // was closed. Relay only the actual Play of the very same local pick.
        const bool finishing = actor != open && want.seenAny && now < want.finishPickUntil &&
            want.state.track == want.seen.track && want.state.channel == want.seen.channel;
        if (actor != open && !finishing) {
            want.finishPickUntil = {};
            want.seenAny = false;"""),
    ("            } else if (want.seenAny && !SameChoice(want.seen, read)) {",
     """            } else if (want.seenAny && !SameChoice(want.seen, read) &&
                       (actor == open || storycoop::FinishingPick(want.seen, read))) {
                want.finishPickUntil = actor == open && read.track && read.track != want.seen.track &&
                    !read.playing && read.ticks == 0 ? now + std::chrono::milliseconds(750) : Clock::time_point{};"""),
    ("        want.state = Decode(p);", """        if (want.seenAny && (p.track != want.seen.track || p.channel != want.seen.channel))
            want.finishPickUntil = {};
        want.state = Decode(p);"""),
    ("    g_edit.clear();", "    g_edit.clear();\n    g_tuning.clear();")
])

patch("src/harness/autotest/autotest_media.cpp", [
    ('#include "media_drill.h"', '#include "media_drill.h"\n#include "storycoop_channels.h"'),
    ('void RunHost(Arm arm) {', '''// Only judge the generated local fixtures, both of which include audio.
// A matching track id and two stopped clocks do not show successful playback.
bool Running(Arm arm, const Device& d, const char* peer) {
    if (arm != Arm::Tv && arm != Arm::Radio) return true;
    const auto want = HostPickExpect(d);
    int64_t first = -1, last = -1;
    int32_t w = 0, h = 0, audio = 0;
    for (unsigned attempt = 0; attempt < 40; ++attempt) {
        bool ok = false;
        OnGameThread([&] {
            auto* p = MDR::Find(d.key);
            MDR::MD::State s;
            if (!p || !MDR::MD::Read(p, s) || !MDR::Matches(s, want) ||
                !MDR::MD::StoryStream(p, d.tv, w, h, audio)) return;
            ok = true;
            last = s.ticks;
        });
        if (ok) {
            if (first < 0 || last < first) first = last;
            if (storycoop::ClockAdvanced(first, last)) {
                UE_LOGI("storycoop: stream %hs video=%dx%d audio=%d advance_ms=%lld", peer, w, h, audio,
                        static_cast<long long>((last - first) / 10000));
                return true;
            }
        } else first = -1;
        ::Sleep(100);
    }
    RV::Say(TagOf(arm), RV::Outcome::Fail,
            "stream %s video=%dx%d audio=%d did not start or its clock stalled", peer, w, h, audio);
    return false;
}

void RunHost(Arm arm) {'''),
    ('    if (!HostPicks(arm, d, base)) return;', '''    if (!HostPicks(arm, d, base)) return;
    if (!Running(arm, d, "host")) { PS::Mark("host_done", "F"); return; }'''),
    ('''    if (d.tv) MDR::PowerOn(d.key);
    PS::Mark("copy");''', '''    if (d.tv) {
        MDR::PowerOn(d.key);
        // Wait for the host's automatic channel on the fresh unassigned set.
        // Never open the UI on an unassigned copy or invent a channel in this test.
        if (!WaitGT("the host's initial TV channel on the guest", 20, [&] {
                auto* tv = MDR::Find(d.key);
                return tv && MDR::MD::StoryChannel(tv) >= 0;
            })) return;
    }
    PS::Mark("copy");'''),
    ('''    MDR::MD::State s;
    const Expect want = HostPickExpect(d);''','''    if (!Running(arm, d, "guest")) { PS::Mark("client_done", "F"); return; }
    MDR::MD::State s;
    const Expect want = HostPickExpect(d);'''),
])

# A control is only evidence when the exact large crate existed before the
# first real swing. Sample the crosshair independently; never inject damage.
patch("src/harness/autotest/autotest_crowbar.cpp", [
    ('#include "ue_wrap/core/types.h"', '#include "ue_wrap/core/types.h"\n#include "ue_wrap/core/trace.h"\n#include <cmath>'),
    ('    int ran = 0;\n    gone = false;', '''    int ran = 0;
    gone = false;
    const bool observe = ::GetEnvironmentVariableA("STORYCOOP_TEST_CRATES", nullptr, 0) > 0;
    if (observe && !FindByKey(key)) {
        UE_LOGW("crowbar: control not indexed before first strike");
        return 0;
    }
    if (observe) UE_LOGI("crowbar: before first strike %hs", TargetState(key).c_str());'''),
    ('        if (StrikeAt(key)) ++ran;', '''        if (observe) {
            // Let the game consume the new camera direction before the attack
            // trace. The extra ray is diagnostic, not a replacement for attack.
            OnGameThread([&] {
                void* prop = coop::prop_key_index::Find(Widen(key));
                void* me = coop::players::Registry::Get().Local();
                void* ctrl = me ? E::GetController(me) : nullptr;
                ue_wrap::FVector at{};
                if (!prop || !ctrl || !E::TryGetActorLocation(prop, at)) return;
                const auto cam = E::GetCameraLocation();
                E::SetControlRotation(ctrl, coop::director::LookAt(cam, at));
                if (i > 2 && i % 5 != 0) return;
                const uint8_t types[] = {0, 1, 2, 3};
                ue_wrap::trace::Hit hit{};
                const bool traced = ue_wrap::trace::LineHitForObjects(me, cam, at, types, 4, nullptr, 0, &hit);
                const auto x = at.X-cam.X, y = at.Y-cam.Y, z = at.Z-cam.Z;
                const char* sight = !traced ? "unknown" : !hit.blocked ? "clear" : hit.actor == prop ? "target" : "blocked";
                UE_LOGI("crowbar: aim %d sight=%hs range_cm=%.0f", i+1, sight, std::sqrt(x*x+y*y+z*z));
            });
            ::Sleep(120);
        }
        if (StrikeAt(key)) ++ran;'''),
    ('    Check(goneA, "1: the host', '''    if (lane) {
        const auto finalState = TargetState(a);
        UE_LOGI("crowbar: host control end %hs", finalState.c_str());
        // Require an actual action and absence on consecutive checks.
        if (goneA) {
            ::Sleep(1000);
            goneA = ranA > 0 && !FindByKey(a);
        }
    }
    Check(goneA, "1: the host'''),
])
print("OK / Lab5 TV channels, active streams, radio and large crate observation")
