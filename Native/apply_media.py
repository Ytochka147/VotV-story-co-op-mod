"""Adapt only the host calls in a clean, pinned Multivoid bg447-dev checkout."""
import pathlib
import shutil
import subprocess
import sys

UPSTREAM = "fc6fc47b370f1988a3d7e1c873cb037d824e0ca0"
root = pathlib.Path(sys.argv[1]).resolve(strict=True)
head = subprocess.check_output(["git", "rev-parse", "HEAD"], cwd=root, text=True).strip()
if head != UPSTREAM:
    raise SystemExit("Expected Multivoid bg447-dev at " + UPSTREAM)
source = root / "src/votv-coop/src/coop/world/media_device_sync.cpp"
header = source.with_name("storycoop_host_edit.h")
if header.exists():
    raise SystemExit("Use a fresh checkout")
before = source.read_text(encoding="utf-8")
after = before
for old, new in [
    ('#include "ue_wrap/world/media_device.h"', '#include "ue_wrap/world/media_device.h"\n#include "storycoop_host_edit.h"'),
    ('MD::ApplyState(actor, edit->second.state)', 'storycoop::ApplyHostEdit(actor, edit->second.state)'),
    ('    uint16_t polls = 0;', '    uint16_t polls = 0;\n    Clock::time_point applyAfter{};'),
    ('        if (edit != g_edit.end()) {',
     '        if (edit != g_edit.end()) {\n            if (now < edit->second.applyAfter) continue;'),
    ('''    const MD::Apply result = MD::ApplyState(actor, Decode(p));
    if (result == MD::Apply::Waiting) g_edit[key] = {Decode(p), 0};''',
     '''    const MD::State requested = Decode(p);
    const auto now = Clock::now();
    auto delay = storycoop::DeferSelection(actor, requested, now);
    const auto previous = g_edit.find(key);
    // Do not keep extending a hold on identical retransmissions.
    if (delay > now && previous != g_edit.end() && previous->second.state.track == requested.track &&
        previous->second.state.channel == requested.channel)
        delay = previous->second.applyAfter;
    const MD::Apply result = delay > now ? MD::Apply::Waiting : storycoop::ApplyHostEdit(actor, requested);
    if (result == MD::Apply::Waiting) {
        const auto polls = previous != g_edit.end() &&
            previous->second.state.track == requested.track &&
            previous->second.state.channel == requested.channel &&
            previous->second.state.playing == requested.playing
            ? previous->second.polls : uint16_t{0};
        g_edit[key] = {requested, polls, delay};
    }'''),
]:
    if after.count(old) != 1:
        raise SystemExit("Unexpected upstream source: " + old)
    after = after.replace(old, new)
if after.count("MD::ApplyState(") != 1 or "MD::ApplyState(actor, target, &opened)" not in after:
    raise SystemExit("Unexpected client path")
shutil.copyfile(pathlib.Path(__file__).with_name(header.name), header)
source.write_text(after, encoding="utf-8")
print("OK / host checks and TV/radio selection grace period applied. Client playback and game verdicts unchanged")
