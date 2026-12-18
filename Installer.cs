// Source build only. The distributed launcher installs offline from its own Payload.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Diagnostics;
using System.Reflection;
using System.Collections.Generic;

internal static class Pack {
    const string Name="StoryCoop-1.4.2-Win64";
    static readonly string Kit=AppDomain.CurrentDomain.BaseDirectory;
    static readonly string[] Shared={"ItemCheck.cs","Language.cs","Translations.cs","Decor.cs"};
    static readonly string[] MainFiles={"AssemblyInfo","ATV","Catalog","Checkpoints","GuestFix","Launcher","MediaFiles","MediaLink","MediaSync","MediaFetch","MediaPanel","PosterBridge","PosterPicker","PositionTracker","Run","Session","Setup","StoryInfo","Worlds"};
    static string P(string a,string b){return Path.Combine(a,b);}
    static void Check(bool ok,string detail){Dependencies.Require(ok,detail);}
    static void Run(string cwd,string path,string arguments){
        var info=new ProcessStartInfo(path,arguments){WorkingDirectory=cwd,UseShellExecute=false};
        using(var p=Process.Start(info)){
            p.WaitForExit();Check(p.ExitCode==0,Path.GetFileName(path)+" failed "+p.ExitCode);
        }
    }
    static void Compile(string stage,string target,string options,IEnumerable<string> names){
        string compiler=P(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"Microsoft.NET\Framework64\v4.0.30319\csc.exe");
        string flags="/nologo /codepage:65001 /optimize+ /platform:x64 /r:System.Windows.Forms.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.IO.Compression.dll ";
        var files=String.Join(" ",names.Select(f=>"\""+P(Kit,f)+"\""));
        Run(stage,compiler,flags+options+" /out:"+target+" "+files);
    }
    static void Verify(string stage) {
        var app=Assembly.Load(File.ReadAllBytes(P(stage,"StoryCoop.exe")));
        Check(app.GetName().Version.ToString()=="1.4.2.0","Wrong launcher");
        foreach(var f in new[]{"base.txt","mods.txt"}) {
            using(var src=app.GetManifestResourceStream(f))
            using(var copy=new MemoryStream()){
                Check(src!=null,f);src.CopyTo(copy);
                Check(copy.ToArray().SequenceEqual(File.ReadAllBytes(P(stage,@"Source\"+f))),f);
            }
        }
        foreach(string row in File.ReadAllLines(P(stage,@"Source\mods.txt"))){
            var parts=row.Split('|');
            byte[] data=File.ReadAllBytes(P(stage,@"Payload\"+parts[2]));
            Check(parts[0]==Dependencies.Hash(data)&&data.Length==int.Parse(parts[1]),parts[2]);
        }
        Check(Directory.GetFiles(P(stage,"Payload"),"*",SearchOption.AllDirectories).Length==14,"Unexpected payload files");
        Run(stage,P(stage,"CheckItems.exe"),"--selftest");
        Run(stage,P(stage,"TestCoop.exe"),"--selftest");
        Console.WriteLine("OK / packaged executables, both embedded manifests, all payload hashes");
    }
    static void Build(){
        string dist=P(Kit,"Dist"),folder=P(dist,Name),zip=folder+".zip";
        Check(!Directory.Exists(folder)&&!File.Exists(zip)&&!File.Exists(zip+".sha256"),"Keep existing profiles safe. Build from a fresh source folder.");
        Directory.CreateDirectory(dist);
        Check((File.GetAttributes(dist)&FileAttributes.ReparsePoint)==0,dist);
        string stage=P(Kit,"storycoop-build-"+Guid.NewGuid().ToString("N"));
        Check(!Directory.Exists(stage),stage);Directory.CreateDirectory(stage);
        Dependencies.WritePayload(Kit,stage);
        foreach(string f in new[]{"README.md","README_RU.md","README_UK.md","README_EN.md",
            "StoryCoop_ItemSync_RU.md","StoryCoop_ItemSync_UK.md","StoryCoop_ItemSync_EN.md","ItemSources.tsv",
            @"Locales\ru_RU.po",@"Locales\uk_UA.po",@"Locales\LICENSE-Multivoid.txt"}){
            Directory.CreateDirectory(Path.GetDirectoryName(P(stage,f)));File.Copy(P(Kit,f),P(stage,f));
        }
        var files=Shared.Concat(MainFiles.Select(f=>@"Launcher\"+f+".cs"));
        Compile(stage,"StoryCoop.exe",@"/target:winexe /define:STORYCOOP /main:StoryCoop.Program /resource:Source\base.txt,base.txt /resource:Source\mods.txt,mods.txt",files);
        Compile(stage,"CheckItems.exe","/target:exe",Shared);
        string testFlags="/target:exe /define:STORYCOOP,TRIALS /main:StoryCoop.LocalTrials";
        if(Directory.Exists(P(Kit,"FixtureMedia"))){
            foreach(var name in new[]{"sc1.mp4","sc2.mp4","sc1.mp3","sc2.mp3"}){
                string path=P(P(Kit,"FixtureMedia"),name);
                Check(File.Exists(path)&&new FileInfo(path).Length<10000000,"Missing fixture "+name);
                testFlags+=" /resource:\""+path+"\","+name;
            }
        }
        Compile(stage,"TestCoop.exe",testFlags,
            files.Concat(new[]{@"Tests\LocaleCheck.cs",@"Tests\Trial.cs",@"Tests\LocalTrials.cs",@"Tests\InstallCheck.cs",@"Tests\MediaCheck.cs",@"Tests\LiveCheck.cs"}));
        var entries=Directory.GetFiles(stage,"*",SearchOption.AllDirectories);
        Verify(stage);
        Check(entries.Length==Directory.GetFiles(stage,"*",SearchOption.AllDirectories).Length,"Tests left extra files");
        // Only a new staging folder can become an archive. Never package a played installation.
        ZipFile.CreateFromDirectory(stage,zip,CompressionLevel.Optimal,false);
        using(var archive=ZipFile.OpenRead(zip)){
            Check(archive.Entries.Count==entries.Length,"Archive file count");
            foreach(var entry in archive.Entries){
                string f=entry.FullName.Replace('/','\\');
                Check(!f.Contains("..")&&entries.Contains(P(stage,f)),f);
                using(var stream=entry.Open())
                using(var content=new MemoryStream()){
                    stream.CopyTo(content);
                    Check(content.ToArray().SequenceEqual(File.ReadAllBytes(P(stage,f))),f);
                }
            }
        }
        string sha=Dependencies.Hash(File.ReadAllBytes(zip));
        using(var w=new StreamWriter(new FileStream(zip+".sha256",FileMode.CreateNew,FileAccess.Write),Dependencies.Utf8))
            w.Write(sha+"  "+Name+".zip\n");
        Directory.Move(stage,folder);
        Console.WriteLine("OK / ZIP "+entries.Length+" files / "+new FileInfo(zip).Length+" bytes / SHA-256 "+sha);
    }
    static int Main(string[] args){
        try{
            Check(args.Length==1&&(args[0]=="--build"||args[0]=="--selftest"),"Pack --build | --selftest");
            Dependencies.BaseList(Kit);
            Check(Dependencies.LocalFiles(Kit,false).Count==11,"Incomplete offline sources");
            if(args[0]=="--build")Build();
            return 0;
        }catch(Exception e){Console.Error.WriteLine(e);return 1;}
    }
}
