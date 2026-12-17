"""Isolate the unmodified Porthole core for CI. Do not fetch the desktop app."""
from pathlib import Path
import shutil
import subprocess
import tomllib

here = Path(__file__).resolve().parent
repo = here.parents[1]
src = repo / "upstream-porthole"
target = repo / "porthole-test"
target.mkdir()
core = Path("crates/porthole-core")
shutil.copytree(src / core, target / core)
examples = target / core / "examples"
examples.mkdir(exist_ok=True)
shutil.copyfile(here / "story_check.rs", examples / "story_check.rs")
shutil.copyfile(src / "Cargo.lock", target / "Cargo.lock")
# Only the desktop application's release profile needs nightly and UI patches.
upstream = (src / "Cargo.toml").read_text(encoding="utf-8")
workspace = upstream[upstream.index("[workspace.package]"):upstream.index("[profile.dev")]
(target / "Cargo.toml").write_text('[workspace]\nresolver="2"\nmembers=["crates/porthole-core"]\n\n' + workspace, encoding="utf-8")
def deps(root):
    packages = tomllib.loads((root / "Cargo.lock").read_text(encoding="utf-8"))["package"]
    return {(p["name"], p["version"], p.get("source"), p.get("checksum")) for p in packages}

def cargo(*args):
    subprocess.run(["cargo", "+stable", *args], cwd=target, check=True)

# Cargo prunes the unused GUI packages. Reject any dependency absent from the pinned lock.
subprocess.run(["cargo", "+stable", "metadata", "--format-version", "1", "--filter-platform", "x86_64-pc-windows-msvc"],
               cwd=target, stdout=subprocess.DEVNULL, check=True)
if deps(target) - deps(src):
    raise SystemExit("Unexpected Porthole dependency")
cargo("build", "--locked", "--example", "story_check")
