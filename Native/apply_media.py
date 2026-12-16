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
    ('MD::ApplyState(actor, Decode(p))', 'storycoop::ApplyHostEdit(actor, Decode(p))'),
]:
    if after.count(old) != 1:
        raise SystemExit("Unexpected upstream source: " + old)
    after = after.replace(old, new)
if after.count("MD::ApplyState(") != 1 or "MD::ApplyState(actor, target, &opened)" not in after:
    raise SystemExit("Unexpected client path")
shutil.copyfile(pathlib.Path(__file__).with_name(header.name), header)
source.write_text(after, encoding="utf-8")
print("OK / host receive and host poll patched; client playback and in-game verdicts unchanged")
