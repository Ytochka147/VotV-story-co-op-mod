"""Assemble the opt-in Playtest from an exact, already compiled native artifact.
Uses a fresh build tree. Neither the installed game nor the release tree is a target.
Run on the Windows builder before Build.cmd, in the root of a clean checkout.
"""
import hashlib
from pathlib import Path
import subprocess
import sys
import zipfile

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "playtest"
STABLE = "d00b5c3dc2c0e5322f727293e632b25d5a893afb3cd61dabcb535d450f36b37f"
ORIGINAL = "ca3fcd1f4ac7a8f62e9dd68015d47c3e68f00a3df606811c38122507b38dcc71"
LAB4 = "3b8941afce65dd19f51f7221e0d7eee0f6e6cb02aeb87996220b661dde3e8cb0"
LAB4_DLL = "50fc70c6182bb4897770b70efc23427039fafe135df0349b42108678e7c1b923"
DLL = "Payload/Mods/Multivoid/dlls/main.dll"


def require(ok, message):
    if not ok:
        raise SystemExit(message)


def member(path, expected, name):
    require(hashlib.sha256(path.read_bytes()).hexdigest() == expected, "Unexpected ZIP " + str(path))
    with zipfile.ZipFile(path) as z:
        matches = [e for e in z.infolist() if e.filename.replace("\\", "/") == name]
        require(len(matches) == 1 and 0 < matches[0].file_size <= 160_000_000, "Missing " + name)
        return z.read(matches[0])


def write(path, data):
    with open(path, "xb") as f:
        f.write(data)


def edit(name, a, b, count=1):
    path = OUT / name
    text = path.read_text(encoding="utf-8")
    n = text.count(a)
    require(n and (not count or n == count), "Changed template " + name + " " + a)
    path.write_text(text.replace(a, b), encoding="utf-8")


def prepare(archive, expected, stable, dry):
    require(not OUT.exists(), "Use a clean checkout")
    old_module = member(stable, STABLE, DLL)
    require(hashlib.sha256(old_module).hexdigest() == ORIGINAL, "Unexpected stable module")
    old_app = member(stable, STABLE, "StoryCoop.exe")
    previous_module = member(Path("lab4.zip"), LAB4, DLL)
    previous_app = member(Path("lab4.zip"), LAB4, "StoryCoop.exe")
    require(hashlib.sha256(previous_module).hexdigest() == LAB4_DLL, "Unexpected Lab4 module")
    lab4_launcher = hashlib.sha256(previous_app).hexdigest()
    module = member(archive, expected, DLL)
    digest = hashlib.sha256(module).hexdigest()
    require(digest != ORIGINAL and b"VOTVCOOP_CROWBAR_REAL" in module, "Missing native build")
    if dry:
        require(expected == LAB4 and digest == LAB4_DLL, "Rehearsals use only Lab4")
    else:
        require(digest != LAB4_DLL, "Old Lab4 module")
        for marker in (b"storycoop: shared picture accepted", b"storycoop: stream ", b"storycoop: TV initial channel=",
                       b"crowbar: before first strike ", b"crowbar: host control end ", b"crowbar: aim "):
            require(marker in module, "Missing native operation " + str(marker))
    native = ROOT / "preview-module.dll"
    write(native, module)
    subprocess.run([sys.executable, str(ROOT / "Native/preview.py"), str(OUT), str(native)], cwd=ROOT, check=True)
    require((OUT / "Native/compiled.dll").read_bytes() == module, "Staging changed the module")
    (OUT / "Dist").mkdir()
    write(OUT / "Dist/OriginalDLL.bin", old_module)
    write(OUT / "Dist/OriginalLauncher.bin", old_app)
    write(OUT / "Dist/Lab4DLL.bin", previous_module)
    write(OUT / "Dist/Lab4Launcher.bin", previous_app)
    edit("Tests/LiveCheck.cs", "readonly bool Lab5=false", "readonly bool Lab5=true")
    # Keep one extra documentation entry and a distinct EXE file version and title.
    edit("Installer.cs", "Lab3", "Lab5", 2)
    edit("Launcher/Launcher.cs", "STORYCOOP ATV   1.4.2    /    bg447", "STORYCOOP  1.4.2  LAB5  /  bg447")
    edit("Launcher/AssemblyInfo.cs", 'AssemblyFileVersion("1.4.2.0")', 'AssemblyFileVersion("1.4.2.5")')
    guide = (OUT / "Build/Playtest.md").read_text(encoding="utf-8")
    for doc in ("Native/README.md", "README.md", "README_RU.md", "README_EN.md", "README_UK.md"):
        path = OUT / doc
        previous = path.read_text(encoding="utf-8")
        if doc.startswith("README"):
            # Keep clean setup and gameplay instructions, without any links sending
            # playtest users to the stable ZIP, updater or its checksum.
            text = previous.split("\n---\n\n", 1)[-1]
            if doc == "README.md":
                text = text[text.index("| Guide |"):].split("## For developers")[0]
            else:
                text = "## " + text.split("\n## ", 2)[2]
            text = "\n".join(line for line in text.splitlines()
                             if not line.startswith("[**") or "/releases/download/v1.4.2/" not in line)
            text = "\n".join(line if "/releases/download/v1.4.2/" in line else line.replace("1.4.2", "1.4.2 Lab5")
                             for line in text.splitlines()).replace(" 13 ", " 31 ")
            require(" 31 " in text and "F1 →" in text, "Missing test count or skin instructions in " + doc)
            require("StoryCoop-1.4.2-Win64.zip" not in text and "StoryCoop-Update-1.4.2.exe" not in text,
                    "Stale package link in " + doc)
            text = text.replace("StoryCoop130", "StoryCoopLab5")
            previous = text.strip() + "\n"
        path.write_text(guide + "\n---\n\n" + previous, encoding="utf-8")
    # The update has its own journal and snapshots. Pin the new module using the
    # already verified ZIP. Accept the known Lab4 pair as well as bg447 and b359.
    edit("Build/Make-Update.ps1", "1.4.2-Win64.zip", "1.4.2-Lab5-Win64.zip")
    edit("Build/Make-Update.ps1", "Update-1.4.2.exe", "Update-1.4.2-Lab5.exe")
    edit("Update/Package.cs", "zip.Entries.Count==35", "zip.Entries.Count==36")
    edit("Update/Package.cs", ORIGINAL, digest)
    edit("Update/Upgrade.cs", "engine==pack.Content[Package.Bin+Package.Dll].Hash", 'engine=="' + ORIGINAL + '"')
    edit("Update/Upgrade.cs", "ver.FileBuildPart<=1&&ver.FilePrivatePart==0",
         "(ver.FileBuildPart<=2&&ver.FilePrivatePart==0||ver.FileBuildPart==2&&ver.FilePrivatePart==4)")
    legacy = '            if(engine==game.Legacy)'
    edit("Update/Upgrade.cs", legacy,
         '            if(ver.FileMajorPart==1&&ver.FileMinorPart==4&&ver.FileBuildPart==2&&ver.FilePrivatePart==4){\n'
         '                Check.That(engine=="'+LAB4_DLL+'"&&Check.FileHash(exe)=="'+lab4_launcher+'"\n'
         '                    &&File.ReadAllText(root.At(Package.StampFile))==Package.Stamp,Words.WrongMod);\n'
         '                return "1.4.2 Lab4  /  bg447";\n'
         '            }\n'+legacy)
    edit("Update/Upgrade.cs", "StoryCoop 1.4.2", "StoryCoop 1.4.2 Lab5", 3)
    edit("Update/Upgrade.cs", "142-", "142lab5-", 2)
    anchor = '            bool pending=Directory.Exists(root.At(Pending))'
    edit("Update/Upgrade.cs", anchor,
         '            Check.That(!Directory.Exists(root.At(@"SC-Updates\\142-pending")),Words.Interrupted+" (1.4.2)");\n'
         '            Check.That(!Directory.Exists(root.At(@"SC-Updates\\142lab4-pending")),Words.Interrupted+" (1.4.2 Lab4)");\n' + anchor)
    edit("Update/Words.cs", "1.4.2", "1.4.2 Lab5", 0)
    edit("Update/Window.cs", "1.4.2.1", "1.4.2.5", 2)
    edit("Update/Window.cs", "return Package.Load().Content.Count==55?0:1;",
         'var files=Package.Load().Content;return files.Count==56&&files.ContainsKey("Lab5.md")?0:1;')
    edit("Update/Window.cs", '1.4.2"', '1.4.2 Lab5"', 2)
    edit("Update/Storage.cs", "SC142-", "SC142Lab5-", 2)
    # Seed with the original 1.4.2 and Lab4 binaries as opaque inputs.
    fixtures = "Tests/Updater/UpgradeFixtures.cs"
    read = 'File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"{}"))'
    edit(fixtures, "atv?pkg.Content[Package.Bin+Package.Dll].Data:Legacy",
         'atv?(previous!=null&&Check.Bytes(previous)=="'+lab4_launcher+'"?'+read.format("Lab4DLL.bin")
         +':'+read.format("OriginalDLL.bin")+'):Legacy')
    edit(fixtures, 'new[]{"140","141"}', 'new[]{"140","141","142","142lab4"}')
    edit(fixtures, '?"1.4.0":"1.4.1";', '?"1.4.0":version=="141"?"1.4.1":version=="142lab4"?"1.4.2 Lab4":"1.4.2";')
    edit(fixtures, 'var before=version=="140"?App:', 'var before=version=="142lab4"?'+read.format("Lab4Launcher.bin")+':version=="142"?'+read.format("OriginalLauncher.bin")+':version=="140"?App:')
    edit(fixtures, 'Assert(old.Hash(Package.Main)==Check.Bytes(before),',
         'string prior=version=="142lab4"?"'+LAB4_DLL+'":"'+ORIGINAL+'";\n'
         '            Assert(old.Hash(Package.Bin+Package.Dll)==prior&&old.Hash(@"Payload\\"+Package.Dll)==prior,"restored original DLLs");\n'
         '            Assert(old.Hash(Package.Main)==Check.Bytes(before),')
    marker = '            var patch=Get(old);'
    edit(fixtures, marker,
         '            if(version=="142lab4"){\n'
         '                File.AppendAllText(old.At(Package.Main),"modified");\n'
         '                Expect(()=>Get(old),"modified Lab4 launcher");\n'
         '                File.WriteAllBytes(old.At(Package.Main),before);\n'
         '                File.WriteAllBytes(old.At(Package.Bin+Package.Dll),'+read.format("OriginalDLL.bin")+');\n'
         '                Expect(()=>Get(old),"mixed Lab4 DLLs");\n'
         '                File.WriteAllBytes(old.At(Package.Bin+Package.Dll),'+read.format("Lab4DLL.bin")+');\n'
         '            }\n'+marker)
    edit(fixtures, "SC142-", "SC142Lab5-")
    for name in (fixtures, "Update/Upgrade.cs"):
        edit(name, "StoryCoop/1.4.2/1", "StoryCoop/1.4.2-Lab5/1", 0)
    print("Playtest / input DLL SHA-256", digest, "/ packaging check only" if dry else "/ Lab5")


if __name__ == "__main__":
    require(len(sys.argv) in (4, 5) and (len(sys.argv) == 4 or sys.argv[4] == "--dry-run"), "archive digest stable-archive [--dry-run]")
    prepare(Path(sys.argv[1]), sys.argv[2], Path(sys.argv[3]), len(sys.argv) == 5)
