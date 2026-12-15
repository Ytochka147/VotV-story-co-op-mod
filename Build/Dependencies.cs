// Build-time inputs only. StoryCoop.exe does not contact a package manager.
using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Text;
using System.IO.Compression;
using System.Collections.Generic;
using System.Security.Cryptography;

internal static class Dependencies {
    internal const string ModZip="Multivoid-0.9.0n-bg447-dev.zip";
    internal const string LoaderZip="Thunderstore-unreal_shimloader-1.1.7.zip";
    const string ModUrl="https://github.com/Ghezra/Multivoid/releases/download/bg447-dev/"+ModZip;
    const string LoaderUrl="https://thunderstore.io/package/download/Thunderstore/unreal_shimloader/1.1.7/";
    const string LoaderCdn="https://gcdn.thunderstore.io/live/repository/packages/"+LoaderZip;
    const string ModHash="58e8ce7183891f4b85cd818d187bec3ec981332cd12f89df1aa3bea949a809ec";
    internal const string ModDll=@"Mods\Multivoid\dlls\main.dll";
    internal static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    static string P(string a,string b){return Path.Combine(a,b);}
    internal static void Require(bool ok,string detail){if(!ok)throw new InvalidDataException(detail);}
    internal static string Hash(byte[] bytes){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();
    }
    static void Write(string file,byte[] content){
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        using(var fs=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None))fs.Write(content,0,content.Length);
    }
    static byte[] Read(Stream input,int limit){
        using(var output=new MemoryStream()){
            var b=new byte[65536];int n;
            while((n=input.Read(b,0,b.Length))>0){
                Require(output.Length+n<=limit,"Package size limit");output.Write(b,0,n);
            }
            return output.ToArray();
        }
    }
    static byte[] Fetch(string root,string name,int limit,params string[] urls){
        string local=P(root,name);
        if(File.Exists(local)){
            Console.WriteLine("Local / "+name);
            using(var f=File.OpenRead(local))return Read(f,limit);
        }
        ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
        Exception last=null;
        foreach(string url in urls){
            for(int i=0;i<2;i++){
                try{
                    Console.WriteLine("GET "+url);
                    var req=(HttpWebRequest)WebRequest.Create(url);
                    req.Timeout=90000;req.ReadWriteTimeout=90000;req.UserAgent="StoryCoop-Windows/1.3.0";
                    using(var res=(HttpWebResponse)req.GetResponse()){
                        Require(res.StatusCode==HttpStatusCode.OK&&res.ResponseUri.Scheme=="https","HTTPS required");
                        using(var data=res.GetResponseStream())return Read(data,limit);
                    }
                }catch(WebException e){last=e;Console.WriteLine(e.Status);System.Threading.Thread.Sleep(900);}
            }
        }
        throw new IOException("Download failed. Place "+name+" next to Build.cmd.",last);
    }
    static byte[] Member(ZipArchive z,string path,int limit){
        var matches=z.Entries.Where(x=>String.Equals(x.FullName.Replace('\\','/'),path,StringComparison.OrdinalIgnoreCase)).ToArray();
        Require(matches.Length==1&&matches[0].Length>0&&matches[0].Length<=limit,"Invalid archive entry "+path);
        using(var s=matches[0].Open()){
            byte[] raw=Read(s,limit);Require(raw.Length==matches[0].Length,"Truncated "+path);return raw;
        }
    }
    internal static string[] BaseList(string kit){
        string[] lines=File.ReadAllLines(P(kit,@"Runtime\vanilla-0.9.0n.txt"),Utf8);
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);long total=0;
        foreach(string row in lines){
            string[] a=row.Split('|');long length;
            Require(a.Length==3&&a[0].Length==64&&a[0].All(Uri.IsHexDigit),"Bad file list");
            Require(long.TryParse(a[1],out length)&&length>0,"Invalid source size");
            string f=a[2];
            Require(names.Add(f)&&!f.Contains("..")&&!f.Contains(":")&&!f.Contains("/")&&
                (f.StartsWith("Engine\\")||f.StartsWith("VotV\\")||f=="VotV.exe"||f=="Manifest_NonUFSFiles_Win64.txt"),f);
            total+=length;
        }
        Require(names.Count==110&&total==8517921776L&&names.Contains("VotV.exe")&&
            names.Contains(@"VotV\Binaries\Win64\VotV-Win64-Shipping.exe")&&names.Contains(@"VotV\Content\Paks\VotV-WindowsNoEditor.pak"),
            "Game file list differs from 0.9.0n");
        Console.WriteLine("OK / "+names.Count+" vanilla files / "+total+" bytes");return lines;
    }
    internal static Dictionary<string,byte[]> LocalFiles(string kit,bool online){
        string runtime=P(kit,"Runtime");
        var names=new HashSet<string>(new[]{"dwmapi.dll","UE4SS.dll","LICENSE","UE4SS-settings.ini",
            @"Mods\mods.json",@"Mods\mods.txt",@"Mods\StoryIcons\Scripts\main.lua",@"Mods\StoryPosition\Scripts\main.lua",@"Mods\StoryFurniture\Scripts\main.lua"},StringComparer.Ordinal);
        var parts=new Dictionary<string,byte[]>(StringComparer.OrdinalIgnoreCase);
        byte[] loader=null;
        if(online){
            loader=Fetch(kit,LoaderZip,64000000,LoaderUrl,LoaderCdn);
            Console.WriteLine(LoaderZip+" / "+loader.Length+" / SHA-256 "+Hash(loader));
        }
        using(var z=loader==null?null:new ZipArchive(new MemoryStream(loader,false),ZipArchiveMode.Read,false)){
            foreach(string record in File.ReadAllLines(P(runtime,"components.txt"),Utf8)){
                var a=record.Split('|');Require(a.Length==3&&names.Remove(a[2]),"Bad runtime manifest");
                string path=a[2];byte[] data;
                if(path.EndsWith(".dll")){
                    if(!online)continue;
                    // Never extract the mod manager's top-level proxy.
                    data=Member(z,"UE4SS/"+path,32000000);
                }else{
                    string s=File.ReadAllText(P(runtime,path),Utf8).Replace("\r\n","\n").TrimEnd('\n')+"\n";
                    data=Utf8.GetBytes(path.EndsWith(".lua")?s:s.Replace("\n","\r\n"));
                }
                Console.WriteLine("Check "+path+" / "+data.Length+" / SHA-256 "+Hash(data));
                Require(Hash(data)==a[0]&&data.Length==int.Parse(a[1]),"SHA-256 mismatch / "+path);
                parts.Add(path,data);
            }
            Require(names.Count==0,"Incomplete runtime manifest");
        }
        parts.Add(@"Mods\Multivoid\enabled.txt",Utf8.GetBytes("true"));
        foreach(var f in new[]{"ru_RU.po","uk_UA.po","LICENSE-Multivoid.txt"})
            parts.Add(@"multivoid_locale\"+f,File.ReadAllBytes(P(kit,@"Locales\"+f)));
        return parts;
    }
    internal static void WritePayload(string kit,string target){
        var files=LocalFiles(kit,true);
        byte[] multivoid=Fetch(kit,ModZip,20155725,ModUrl);
        Require(multivoid.Length==20155725&&Hash(multivoid)==ModHash,"SHA-256 mismatch / "+ModZip);
        using(var z=new ZipArchive(new MemoryStream(multivoid,false),ZipArchiveMode.Read,false)){
            files.Add(ModDll,Member(z,"mod/dlls/main.dll",160000000));
            foreach(string f in new[]{"LICENSE","THIRD-PARTY-NOTICES.md","README.md"})
                Write(P(target,@"Licenses\Multivoid\"+f),Member(z,f,4000000));
        }
        Console.WriteLine("Multivoid bg447 / SHA-256 "+Hash(files[ModDll]));
        // Fail closed on a release missing the actual furniture or placement runtime.
        string native=Encoding.ASCII.GetString(files[ModDll]);
        foreach(string label in new[]{"chair_seat: HOST slot","puppet_seat: slot","VOTVCOOP_SOFA_SEAT_OFF",
            "VOTVCOOP_SIT_PROBE_SEAT","[SIT] host t=","building_ask: HOST did slot",
            "VOTVCOOP_BUILDING_STATE_DRILL","VOTVCOOP_BUILDING_LAID_DRILL",
            "VOTVCOOP_PICTURE_DRILL","picture-cross","VOTVCOOP_RIG_ASSET_FOLDER"}){
            bool present=native.IndexOf(label,StringComparison.Ordinal)>=0;
            Console.WriteLine("Component / "+label+" / "+present);
            Require(present,"Native module missing "+label);
        }
        Console.WriteLine("OK / packaged Multivoid seat, furniture and picture hooks present");
        Write(P(target,@"Licenses\UE4SS-LICENSE.txt"),files["LICENSE"]);
        Write(P(target,@"Licenses\SOURCES.txt"),Utf8.GetBytes(LoaderUrl+"\r\n"+ModUrl+"\r\n"+
            "https://github.com/Ghezra/Multivoid/tree/fc6fc47b370f1988a3d7e1c873cb037d824e0ca0\r\n"+
            "https://github.com/UE4SS-RE/RE-UE4SS\r\n"));
        var rows=new List<string>();
        foreach(var file in files.OrderBy(f=>f.Key,StringComparer.Ordinal)){
            Write(P(target,@"Payload\"+file.Key),file.Value);
            rows.Add(Hash(file.Value)+"|"+file.Value.Length+"|"+file.Key);
        }
        Require(rows.Count==14,"Incomplete runtime");
        Write(P(target,@"Source\mods.txt"),Utf8.GetBytes(String.Join("\r\n",rows)+"\r\n"));
        Write(P(target,@"Source\base.txt"),Utf8.GetBytes(String.Join("\r\n",BaseList(kit))+"\r\n"));
        Console.WriteLine("OK / "+rows.Count+" verified payload files / no previous installation");
    }
}
