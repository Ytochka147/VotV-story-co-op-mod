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
LAB8 = "d65bd33b7898c14cbb03e271e4ca91375deeb19e62dd58ffe8eb60eb8971f27b"
LAB7 = "c98f559f08065e4532d1bc942f9d0e7fc995c1756d7b493aa8592d0cf0244b4b"
LAB6 = "5a78e3f7d51692767d31ade165486e143cbcf92292237428c7053fa055358df5"
LAB5 = "6994e659fb271ebbf2f91c8f00bef1b6c5ca645e377ffd391a88898818ac186a"
LAB5_DLL = "622540e9afe7aee4ce97386875bff6142fb6e7cfaa272277b773dee386a865c8"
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


def prepare(archive, stable):
    require(not OUT.exists(), "Use a clean checkout")
    old_module = member(stable, STABLE, DLL)
    require(hashlib.sha256(old_module).hexdigest() == ORIGINAL, "Unexpected stable module")
    old_app = member(stable, STABLE, "StoryCoop.exe")
    previous_module = member(Path("lab4.zip"), LAB4, DLL)
    previous_app = member(Path("lab4.zip"), LAB4, "StoryCoop.exe")
    require(hashlib.sha256(previous_module).hexdigest() == LAB4_DLL, "Unexpected Lab4 module")
    lab4_launcher = hashlib.sha256(previous_app).hexdigest()
    module = member(archive, LAB5, DLL)
    lab5_app = member(archive, LAB5, "StoryCoop.exe")
    lab5_launcher = hashlib.sha256(lab5_app).hexdigest()
    lab6_app = member(Path("lab6.zip"), LAB6, "StoryCoop.exe")
    require(member(Path("lab6.zip"), LAB6, DLL) == module, "Unexpected Lab6 module")
    lab6_launcher = hashlib.sha256(lab6_app).hexdigest()
    lab7_app = member(Path("lab7.zip"), LAB7, "StoryCoop.exe")
    require(member(Path("lab7.zip"), LAB7, DLL) == module, "Unexpected Lab7 module")
    lab7_launcher = hashlib.sha256(lab7_app).hexdigest()
    lab8_app = member(Path("lab8.zip"), LAB8, "StoryCoop.exe")
    require(member(Path("lab8.zip"), LAB8, DLL) == module, "Unexpected Lab8 module")
    lab8_launcher = hashlib.sha256(lab8_app).hexdigest()
    digest = hashlib.sha256(module).hexdigest()
    # Lab5 already has the four-seat option in net.max_players. Reuse its
    # audited module and gate instead of recompiling the entire project.
    require(digest == LAB5_DLL, "Unexpected Lab5 module")
    for marker in (b"VOTVCOOP_NET_MAX_PLAYERS", b"player_limit: this server seats", b"storycoop: shared picture accepted",
                   b"storycoop: stream ", b"storycoop: TV initial channel=", b"crowbar: host control end "):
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
    write(OUT / "Dist/Lab6Launcher.bin", lab6_app)
    write(OUT / "Dist/Lab7Launcher.bin", lab7_app)
    write(OUT / "Dist/Lab8Launcher.bin", lab8_app)
    write(OUT / "Dist/Lab5Launcher.bin", lab5_app)
    write(OUT / "Dist/Lab5DLL.bin", module)
    edit("Launcher/ATV.cs", "StoryCoop ATV  1.4.2   /", "StoryCoop  1.4.2 Lab9   /")
    edit("Tests/LiveCheck.cs", "readonly bool Lab5=false", "readonly bool Lab5=true")
    # Keep one extra documentation entry and a distinct EXE file version and title.
    edit("Installer.cs", "Lab3", "Lab9", 2)
    edit("Launcher/Launcher.cs", "STORYCOOP ATV   1.4.2    /    bg447", "STORYCOOP  1.4.2  LAB9  /  bg447")
    edit("Launcher/AssemblyInfo.cs", 'AssemblyFileVersion("1.4.2.0")', 'AssemblyFileVersion("1.4.2.9")')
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
            text = "\n".join(line if "/releases/download/v1.4.2/" in line else line.replace("1.4.2", "1.4.2 Lab9")
                             for line in text.splitlines()).replace(" 13 ", " 31 ")
            require(" 31 " in text and "F1 →" in text, "Missing test count or skin instructions in " + doc)
            require("StoryCoop-1.4.2-Win64.zip" not in text and "StoryCoop-Update-1.4.2.exe" not in text,
                    "Stale package link in " + doc)
            text = text.replace("StoryCoop130", "StoryCoopLab9")
            previous = text.strip() + "\n"
        path.write_text(guide + "\n---\n\n" + previous, encoding="utf-8")
    # The update has its own journal and snapshots. Pin the new module using the
    # already verified ZIP. Accept the known Lab4 through Lab8 pairs as well as bg447 and b359.
    edit("Build/Make-Update.ps1", "1.4.2-Win64.zip", "1.4.2-Lab9-Win64.zip")
    edit("Build/Make-Update.ps1", "Update-1.4.2.exe", "Update-1.4.2-Lab9.exe")
    edit("Update/Package.cs", "zip.Entries.Count==35", "zip.Entries.Count==36")
    edit("Update/Package.cs", ORIGINAL, digest)
    edit("Update/Upgrade.cs", "engine==pack.Content[Package.Bin+Package.Dll].Hash", 'engine=="' + ORIGINAL + '"')
    edit("Update/Upgrade.cs", "ver.FileBuildPart<=1&&ver.FilePrivatePart==0",
         "(ver.FileBuildPart<=2&&ver.FilePrivatePart==0||ver.FileBuildPart==2&&(ver.FilePrivatePart==4||ver.FilePrivatePart==5||ver.FilePrivatePart==6||ver.FilePrivatePart==7||ver.FilePrivatePart==8))")
    legacy = '            if(engine==game.Legacy)'
    edit("Update/Upgrade.cs", legacy,
         '            if(ver.FileMajorPart==1&&ver.FileMinorPart==4&&ver.FileBuildPart==2&&ver.FilePrivatePart==8){\n'
         '                Check.That(engine=="'+LAB5_DLL+'"&&Check.FileHash(exe)=="'+lab8_launcher+'"\n'
         '                    &&File.ReadAllText(root.At(Package.StampFile))==Package.Stamp,Words.WrongMod);\n'
         '                return "1.4.2 Lab8  /  bg447";\n'
         '            }\n'
         '            if(ver.FileMajorPart==1&&ver.FileMinorPart==4&&ver.FileBuildPart==2&&ver.FilePrivatePart==7){\n'
         '                Check.That(engine=="'+LAB5_DLL+'"&&Check.FileHash(exe)=="'+lab7_launcher+'"\n'
         '                    &&File.ReadAllText(root.At(Package.StampFile))==Package.Stamp,Words.WrongMod);\n'
         '                return "1.4.2 Lab7  /  bg447";\n'
         '            }\n'
         '            if(ver.FileMajorPart==1&&ver.FileMinorPart==4&&ver.FileBuildPart==2&&ver.FilePrivatePart==6){\n'
         '                Check.That(engine=="'+LAB5_DLL+'"&&Check.FileHash(exe)=="'+lab6_launcher+'"\n'
         '                    &&File.ReadAllText(root.At(Package.StampFile))==Package.Stamp,Words.WrongMod);\n'
         '                return "1.4.2 Lab6  /  bg447";\n'
         '            }\n'
         '            if(ver.FileMajorPart==1&&ver.FileMinorPart==4&&ver.FileBuildPart==2&&ver.FilePrivatePart==5){\n'
         '                Check.That(engine=="'+LAB5_DLL+'"&&Check.FileHash(exe)=="'+lab5_launcher+'"\n'
         '                    &&File.ReadAllText(root.At(Package.StampFile))==Package.Stamp,Words.WrongMod);\n'
         '                return "1.4.2 Lab5  /  bg447";\n'
         '            }\n'
         '            if(ver.FileMajorPart==1&&ver.FileMinorPart==4&&ver.FileBuildPart==2&&ver.FilePrivatePart==4){\n'
         '                Check.That(engine=="'+LAB4_DLL+'"&&Check.FileHash(exe)=="'+lab4_launcher+'"\n'
         '                    &&File.ReadAllText(root.At(Package.StampFile))==Package.Stamp,Words.WrongMod);\n'
         '                return "1.4.2 Lab4  /  bg447";\n'
         '            }\n'+legacy)
    edit("Update/Upgrade.cs", "StoryCoop 1.4.2", "StoryCoop 1.4.2 Lab9", 3)
    edit("Update/Upgrade.cs", "142-", "142lab9-", 2)
    anchor = '            bool pending=Directory.Exists(root.At(Pending))'
    edit("Update/Upgrade.cs", anchor,
         '            Check.That(!Directory.Exists(root.At(@"SC-Updates\\142-pending")),Words.Interrupted+" (1.4.2)");\n'
         '            Check.That(!Directory.Exists(root.At(@"SC-Updates\\142lab4-pending")),Words.Interrupted+" (1.4.2 Lab4)");\n'
         '            Check.That(!Directory.Exists(root.At(@"SC-Updates\\142lab5-pending")),Words.Interrupted+" (1.4.2 Lab5)");\n'
         '            Check.That(!Directory.Exists(root.At(@"SC-Updates\\142lab6-pending")),Words.Interrupted+" (1.4.2 Lab6)");\n'
         '            Check.That(!Directory.Exists(root.At(@"SC-Updates\\142lab7-pending")),Words.Interrupted+" (1.4.2 Lab7)");\n'
         '            Check.That(!Directory.Exists(root.At(@"SC-Updates\\142lab8-pending")),Words.Interrupted+" (1.4.2 Lab8)");\n' + anchor)
    edit("Update/Words.cs", "1.4.2", "1.4.2 Lab9", 0)
    edit("Update/Window.cs", "1.4.2.1", "1.4.2.9", 2)
    edit("Update/Window.cs", "return Package.Load().Content.Count==55?0:1;",
         'var files=Package.Load().Content;return files.Count==56&&files.ContainsKey("Lab9.md")?0:1;')
    edit("Update/Window.cs", '1.4.2"', '1.4.2 Lab9"', 2)
    edit("Update/Storage.cs", "SC142-", "SC142Lab9-", 2)
    # Seed with the original 1.4.2, Lab4 through Lab8 binaries as opaque inputs.
    fixtures = "Tests/Updater/UpgradeFixtures.cs"
    read = 'File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"{}"))'
    edit(fixtures, "atv?pkg.Content[Package.Bin+Package.Dll].Data:Legacy",
         'atv?(previous!=null&&Check.Bytes(previous)=="'+lab4_launcher+'"?'+read.format("Lab4DLL.bin")
         +':previous!=null&&(Check.Bytes(previous)=="'+lab5_launcher+'"||Check.Bytes(previous)=="'+lab6_launcher+'"||Check.Bytes(previous)=="'+lab7_launcher+'"||Check.Bytes(previous)=="'+lab8_launcher+'")?'+read.format("Lab5DLL.bin")
         +':'+read.format("OriginalDLL.bin")+'):Legacy')
    edit(fixtures, 'new[]{"140","141"}', 'new[]{"140","141","142","142lab4","142lab5","142lab6","142lab7","142lab8"}')
    edit(fixtures, '?"1.4.0":"1.4.1";', '?"1.4.0":version=="141"?"1.4.1":version=="142lab8"?"1.4.2 Lab8":version=="142lab7"?"1.4.2 Lab7":version=="142lab6"?"1.4.2 Lab6":version=="142lab5"?"1.4.2 Lab5":version=="142lab4"?"1.4.2 Lab4":"1.4.2";')
    edit(fixtures, 'var before=version=="140"?App:', 'var before=version=="142lab8"?'+read.format("Lab8Launcher.bin")+':version=="142lab7"?'+read.format("Lab7Launcher.bin")+':version=="142lab6"?'+read.format("Lab6Launcher.bin")+':version=="142lab5"?'+read.format("Lab5Launcher.bin")+':version=="142lab4"?'+read.format("Lab4Launcher.bin")+':version=="142"?'+read.format("OriginalLauncher.bin")+':version=="140"?App:')
    edit(fixtures, 'Assert(old.Hash(Package.Main)==Check.Bytes(before),',
         'string prior=(version=="142lab8"||version=="142lab7"||version=="142lab6"||version=="142lab5")?"'+LAB5_DLL+'":version=="142lab4"?"'+LAB4_DLL+'":"'+ORIGINAL+'";\n'
         '            Assert(old.Hash(Package.Bin+Package.Dll)==prior&&old.Hash(@"Payload\\"+Package.Dll)==prior,"restored original DLLs");\n'
         '            Assert(old.Hash(Package.Main)==Check.Bytes(before),')
    marker = '            var patch=Get(old);'
    edit(fixtures, marker,
         '            if(version=="142lab4"||version=="142lab5"||version=="142lab6"||version=="142lab7"||version=="142lab8"){\n'
         '                File.AppendAllText(old.At(Package.Main),"modified");\n'
         '                Expect(()=>Get(old),"modified playtest launcher");\n'
         '                File.WriteAllBytes(old.At(Package.Main),before);\n'
         '                File.WriteAllBytes(old.At(Package.Bin+Package.Dll),'+read.format("OriginalDLL.bin")+');\n'
         '                Expect(()=>Get(old),"mixed playtest DLLs");\n'
         '                File.WriteAllBytes(old.At(Package.Bin+Package.Dll),version=="142lab4"?'+read.format("Lab4DLL.bin")+':'+read.format("Lab5DLL.bin")+');\n'
         '            }\n'+marker)
    edit(fixtures, "SC142-", "SC142Lab9-")
    for name in (fixtures, "Update/Upgrade.cs"):
        edit(name, "StoryCoop/1.4.2/1", "StoryCoop/1.4.2-Lab9/1", 0)
    print("Playtest / input DLL SHA-256", digest, "/ Lab9")


if __name__ == "__main__":
    require(len(sys.argv) == 3, "lab5-archive stable-archive")
    prepare(Path(sys.argv[1]), Path(sys.argv[2]))
