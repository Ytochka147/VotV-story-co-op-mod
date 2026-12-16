"""Point both test cameras at the actual device or piece. No changes to the judges."""
from pathlib import Path
import shutil
import subprocess
import sys

repo = Path(sys.argv[1]).resolve(strict=True)
if subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=repo, text=True).strip() != "fc6fc47b370f1988a3d7e1c873cb037d824e0ca0":
    raise SystemExit("Unexpected upstream revision")
base = repo / "src/votv-coop"
header = base / "include/storycoop_test_view.h"
if header.exists():
    raise SystemExit("Use a fresh checkout")
shutil.copyfile(Path(__file__).with_name(header.name), header)


def patch(relative, edits):
    path = base / "src" / relative
    source = path.read_text(encoding="utf-8")
    index = source.index("#include ")
    source = source[:index] + '#include "storycoop_test_view.h"\n' + source[index:]
    for anchor, extra in edits:
        if source.count(anchor) != 1:
            raise SystemExit("Unexpected drill source " + relative + " at " + anchor)
        source = source.replace(anchor, extra + "\n" + anchor)
    path.write_text(source, encoding="utf-8")


# The two media drills run on worker threads. Let the host's pick settle on
# the client before aiming its camera. Never delay the measured playback time.
patch("harness/autotest/autotest_media.cpp", [
    ('    if (!HostPicks(arm, d, base)) return;',
     '    if (arm == Arm::Tv || arm == Arm::Radio) OnGameThread([&] { storycoop::FaceTestTarget(MDR::Find(d.key)); });'),
    ('    if (!WaitGT("the host\'s state naming its pick, taken and settled here",',
     '    if (arm == Arm::Tv || arm == Arm::Radio) OnGameThread([&] { storycoop::FaceTestTarget(MDR::Find(d.key)); });'),
])
# The picture, building and rug drills already run on the game thread.
patch("coop/dev/picture_drill_host.cpp", [
    ('        // The paint\'s POST has run inside the family\'s run:',
     '        storycoop::FaceTestTarget(g_pieces[0].ref.Get());'),
])
patch("coop/dev/picture_drill_client.cpp", [
    ('    Pass(pass);', '    if (picture) storycoop::FaceTestTarget(Copy());'),
])
patch("coop/dev/building_state_drill_host.cpp", [
    ('        if (SayMark(g_posterEid, MarkOf(kStepPoster, g_poster.Get())))',
     '        if (IsPosterArm()) storycoop::FaceTestTarget(g_poster.Get());'),
])
patch("coop/dev/building_state_drill_client.cpp", [
    ('        if (JudgeStands(op, "h3") && (IsPosterArm() || JudgeOwnDamage()))',
     '        if (IsPosterArm()) storycoop::FaceTestTarget(CopyOf(op.eid));'),
])
patch("coop/dev/building_laid_drill_acts_host.cpp", [
    ('        DM::Send(s, DM::Tag::kLaid, kAllSent);',
     '        storycoop::FaceTestTarget(g_piece.Get());'),
])
patch("coop/dev/building_laid_drill_client.cpp", [
    ('    if (ArmOfWord(word) == Arm::Lights) {',
     '    if (CurrentArm() == Arm::Put) storycoop::FaceTestTarget(copy);'),
])
# The observers are already positioned by these two upstream drills.
# On a fresh screenshot run, choose a position that can see the subject.
# Keep the stock locations on save-copy runs and when capture is off.
def observer(relative, old, new):
    patch(relative, [])
    path = base / "src" / relative
    source = path.read_text(encoding="utf-8")
    if source.count(old) != 1:
        raise SystemExit("Unexpected observer source " + relative)
    path.write_text(source.replace(old, new), encoding="utf-8")


observer("coop/dev/sit_probe.cpp",
    '''            E::SetActorLocation(me, s_standAt);
            UE_LOGI("[SIT] host: stands on side %d at (%.0f,%.0f,%.0f)", s_side, s_standAt.X, s_standAt.Y, s_standAt.Z);
            g_placed = true;
            static bool s_lit = false;
            if (!s_lit) { s_lit = true; LightUp(me); }''',
    '''            const float yaw = std::atan2(dirs[s_side].Y, dirs[s_side].X);
            if (!storycoop::ShowTestTarget() ||
                storycoop::ObserverSpot(me, body, FVector{at.X, at.Y, at.Z + 60.f}, yaw, 200.f, s_standAt)) {
                E::SetActorLocation(me, s_standAt);
                UE_LOGI("[SIT] host: stands on side %d at (%.0f,%.0f,%.0f)", s_side, s_standAt.X, s_standAt.Y, s_standAt.Z);
                g_placed = true;
                static bool s_lit = false;
                if (!s_lit) { s_lit = true; LightUp(me); }
            } else {
                UE_LOGI("[SIT] host: observer stayed put, no clear angle");
            }''')
observer("harness/autotest/autotest_atv_passenger_01.cpp",
    "        PlaceMe({at.X + std::cos(yaw) * 400.f, at.Y + std::sin(yaw) * 400.f, at.Z + 120.f}, 0.f);",
    '''        if (storycoop::ShowTestTarget()) {
            ue_wrap::FVector spot{}, seat{};
            ue_wrap::FRotator unused{};
            if (PS::BodyTransform(g_atv, seat, unused) &&
                storycoop::ObserverSpot(Me(), g_atv, {seat.X, seat.Y, seat.Z + 45.f}, yaw, 250.f, spot)) {
                PlaceMe(spot, 0.f);
            } else {
                UE_LOGI("atv-passenger: observer stayed put, no clear angle");
            }
        } else {
            PlaceMe({at.X + std::cos(yaw) * 400.f, at.Y + std::sin(yaw) * 400.f, at.Z + 120.f}, 0.f);
        }''')

# Fresh Lab4 starts against a road barrier. Put the control and guest
# target on opposite sides of the two players, not beyond that barrier.
# Keep the real player action, normal hit test, break limits and verdicts.
path = base / "src/harness/autotest/autotest_crowbar.cpp"
source = path.read_text(encoding="utf-8")
for anchor, replacement in [
    ('    const std::string a = SpawnTarget({me.X, me.Y + 150.f, me.Z});',
     '''    const bool lane = ::GetEnvironmentVariableA("STORYCOOP_TEST_CRATES", nullptr, 0) > 0;
    const std::string a = lane ? SpawnTarget({me.X - 120.f, me.Y - 30.f, me.Z})
                               : SpawnTarget({me.X, me.Y + 150.f, me.Z});'''),
    ('    const std::string b = SpawnTarget({c.X + 150.f, c.Y, c.Z});',
     '''    const std::string b = lane ? SpawnTarget({c.X + 120.f, c.Y - 30.f, c.Z})
                               : SpawnTarget({c.X + 150.f, c.Y, c.Z});'''),
]:
    if source.count(anchor) != 1:
        raise SystemExit("Unexpected crate drill source")
    source = source.replace(anchor, replacement)
path.write_text(source, encoding="utf-8")
print("OK / opt-in TestCoop cameras and independent crate positions")
