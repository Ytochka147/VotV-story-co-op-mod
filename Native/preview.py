"""Prepare a fresh build directory. Never patch an installed game or a published release."""
from hashlib import sha256
from pathlib import Path
import shutil
import subprocess
import sys

repo = Path(__file__).resolve().parents[1]
stage = Path(sys.argv[1]).resolve()
dll = Path(sys.argv[2]).resolve(strict=True)
stage.mkdir(exist_ok=False)
for f in subprocess.check_output(["git", "ls-files", "-z"], cwd=repo).decode().split("\0"):
    if not f:
        continue
    (stage / f).parent.mkdir(exist_ok=True, parents=True)
    shutil.copyfile(repo / f, stage / f)

def replace_one(rel, old, new):
    path = stage / rel
    src = path.read_text(encoding="utf-8")
    if src.count(old) != 1:
        raise SystemExit("Unexpected build inputs: " + rel)
    path.write_text(src.replace(old, new), encoding="utf-8")

data = dll.read_bytes()
digest = sha256(data).hexdigest()
if data[:2] != b"MZ" or not 1_000_000 < len(data) < 160_000_000:
    raise SystemExit("Unexpected native build")
(stage / "Native/compiled.dll").write_bytes(data)
replace_one("Build/Dependencies.cs", 'files.Add(ModDll,Member(z,"mod/dlls/main.dll",160000000));',
            'var rebuilt=File.ReadAllBytes(P(kit,"Native/compiled.dll"));\n'
            '            Require(Hash(rebuilt)=="' + digest + '","Rebuilt media module hash");\n'
            '            files.Add(ModDll,rebuilt);')
replace_one("Installer.cs", 'Name="StoryCoop-1.4.2-Win64"', 'Name="StoryCoop-1.4.2-Lab3-Win64"')
replace_one("Installer.cs", 'Dependencies.WritePayload(Kit,stage);',
            'Dependencies.WritePayload(Kit,stage);\n'
            '        File.Copy(P(Kit,"Native/README.md"),P(stage,"Lab3.md"));')
for rel in ("README.md","README_RU.md","README_UK.md","README_EN.md"):
    path = stage / rel
    path.write_text((stage/"Native/README.md").read_text(encoding="utf-8")+"\n---\n\n"+path.read_text(encoding="utf-8"),encoding="utf-8")
print("Lab3 / SHA-256 " + digest)
