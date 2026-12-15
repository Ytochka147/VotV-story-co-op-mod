// The only executable payload comes from the fixed, public StoryCoop release.
// No requests to the network. The package is checked before any directory is changed.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Security.Cryptography;
using System.Collections.Generic;

namespace StoryCoop.Update {
    internal static class Check {
        internal static string Hash(Stream stream){
            using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
        }
        internal static string Bytes(byte[] data){using(var s=new MemoryStream(data,false))return Hash(s);}
        internal static string FileHash(string file){using(var s=File.OpenRead(file))return Hash(s);}
        internal static void That(bool value,string error){if(!value)throw new InvalidDataException(error);}
        internal static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
    }
    internal sealed class Asset {
        internal readonly byte[] Data;
        internal readonly string Hash;
        internal Asset(byte[] b){Data=b;Hash=b==null?"-":Check.Bytes(b);}
    }
    internal sealed class Package {
        internal const string ZipDigest="840145fe49d49d5eda0de0769c4fd8f4ce2a11bd97f1da5b6d118d5f0a74e583";
        internal const string Bin=@"Game\VotV\Binaries\Win64\";
        internal const string Dll=@"Mods\Multivoid\dlls\main.dll";
        internal const string Players=Bin+@"Mods\Multivoid\coop_players";
        internal const string Saves=@"Profile\Saved\SaveGames";
        internal const string StampFile=@"Game\StoryCoop.install";
        internal const string Stamp="StoryCoop/0.9.0n/bg447/ATV1";
        internal const string Main="StoryCoop.exe";
        internal const string OldSig="ef01c0807044347eeba1d56d85152451b32cd43f4762045edc10562992c91253";
        internal static readonly string[] Aliases={"StoryCoop_1.1.1.exe","StoryCoop_1.2.exe","StoryCoop_1.2.1.exe"};
        internal readonly Dictionary<string,Asset> Content=new Dictionary<string,Asset>(StringComparer.Ordinal);
        internal readonly Dictionary<string,string> Vanilla=new Dictionary<string,string>(StringComparer.Ordinal);
        internal static Package Load(){
            using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream("v130.zip"))return new Package(s);
        }
        internal Package(Stream s){
            string error=Words.PackageError;
            Check.That(s!=null&&s.Length==24638346&&Check.Hash(s)==ZipDigest,error);
            s.Position=0;
            using(var zip=new ZipArchive(s,ZipArchiveMode.Read,true)){
                Check.That(zip.Entries.Count==35,error);
                foreach(var e in zip.Entries){
                    string rel=e.FullName.Replace('/','\\');
                    Check.That(!Path.IsPathRooted(rel)&&!rel.Contains("..")&&!rel.Contains(":")&&
                        !rel.EndsWith("\\")&&!rel.StartsWith("Profile\\")&&!rel.StartsWith("Game\\")&&
                        !rel.StartsWith("Backups\\")&&e.Length>=0&&e.Length<160000000,error);
                    using(var input=e.Open())
                    using(var output=new MemoryStream()){
                        input.CopyTo(output);Check.That(output.Length==e.Length,error);
                        Content.Add(rel,new Asset(output.ToArray()));
                    }
                }
            }
            foreach(string line in Lines(@"Source\base.txt")){
                var a=line.Split('|');Check.That(a.Length==3&&a[0].Length==64,error);
                Vanilla.Add(a[2],a[0]+"|"+a[1]);
            }
            Check.That(Vanilla.Count==110,error);
            int count=0;
            foreach(string line in Lines(@"Source\mods.txt")){
                var a=line.Split('|');Check.That(a.Length==3,error);
                Asset asset=Content[@"Payload\"+a[2]];
                Check.That(asset.Hash==a[0]&&asset.Data.Length==int.Parse(a[1]),error);
                Content.Add(Bin+a[2],asset);count++;
            }
            Check.That(count==14&&Content[Bin+Dll].Hash=="ca3fcd1f4ac7a8f62e9dd68015d47c3e68f00a3df606811c38122507b38dcc71",error);
            Content.Add(StampFile,new Asset(Check.Utf8.GetBytes(Stamp)));
            // b359 signatures must stay with b359, and return on rollback.
            Content.Add(Bin+Dll+".sig",new Asset(null));
            Content.Add(@"Payload\"+Dll+".sig",new Asset(null));
            foreach(string alias in Aliases)Content.Add(alias,Content[Main]);
        }
        string[] Lines(string name){
            return Check.Utf8.GetString(Content[name].Data).Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
        }
    }

    internal sealed class GameSpec {
        internal string Legacy="d710b8542e81f6463f4d1a15fe7b11e1e06a9f2cd57c38f6263dc769774ef5bb";
        internal string Signature=Package.OldSig;
        internal const string Shipping=@"VotV\Binaries\Win64\VotV-Win64-Shipping.exe";
        internal const string Pak=@"VotV\Content\Paks\VotV-WindowsNoEditor.pak";
        internal string Footer="56065b874f3bfc685e67b17e96cfcbbad9c55248";
        internal readonly Dictionary<string,string> Files;
        internal GameSpec(Package pack){Files=new Dictionary<string,string>(pack.Vanilla);}
        internal void Validate(Folder folder){
            string error=Words.BadGame;
            foreach(var pair in Files){
                var item=new FileInfo(folder.At(@"Game\"+pair.Key));
                string[] a=pair.Value.Split('|');
                Check.That(item.Exists&&item.Length==long.Parse(a[1]),error+"\r\n"+pair.Key);
                if(pair.Key==Shipping||pair.Key=="VotV.exe")Check.That(Check.FileHash(item.FullName)==a[0],error);
                if(pair.Key==Pak){
                    using(var stream=item.OpenRead()){
                        var b=new byte[20];stream.Seek(-180,SeekOrigin.End);
                        Check.That(stream.Read(b,0,20)==20&&BitConverter.ToString(b).Replace("-","").ToLowerInvariant()==Footer,error);
                    }
                }
            }
        }
    }
}
