using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StoryCoop.Update {
    // All reads and writes stay under the installation the player selected.
    internal sealed class Folder {
        internal readonly string Root;
        internal Folder(string path){
            var root=new DirectoryInfo(Path.GetFullPath(path));
            Check.That(root.Exists&&root.Parent!=null,Words.BadFolder);
            for(var p=root;p!=null;p=p.Parent)Plain(p.FullName);
            Root=root.FullName.TrimEnd('\\');
        }
        static void Plain(string path){
            FileAttributes attr;
            try{attr=File.GetAttributes(path);}
            catch(FileNotFoundException){return;}
            catch(DirectoryNotFoundException){return;}
            Check.That((attr&FileAttributes.ReparsePoint)==0,Words.Link+"\r\n"+path);
        }
        internal string At(string rel){
            Check.That(!String.IsNullOrEmpty(rel)&&!Path.IsPathRooted(rel)&&!rel.Contains(":")&&!rel.Contains('/')&&
                rel.Split('\\').All(x=>x.Length>0&&!x.EndsWith(".")&&!x.EndsWith(" ")),Words.BadFolder);
            string f=Path.GetFullPath(Path.Combine(Root,rel));
            Check.That(f.StartsWith(Root+"\\",StringComparison.OrdinalIgnoreCase),Words.BadFolder);
            Check.That(f.Length<259,Words.LongName+"\r\n"+rel);
            for(string p=f;p.Length>=Root.Length;p=Path.GetDirectoryName(p))Plain(p);
            return f;
        }
        internal string NewFile(string rel){
            string f=At(rel);Check.That(!File.Exists(f)&&!Directory.Exists(f),Words.Busy+"\r\n"+rel);
            Directory.CreateDirectory(Path.GetDirectoryName(f));return At(rel);
        }
        internal void Write(string rel,byte[] content){
            using(var s=new FileStream(NewFile(rel),FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                s.Write(content,0,content.Length);s.Flush(true);
            }
        }
        internal string Hash(string rel){
            string file=At(rel);Check.That(!Directory.Exists(file),Words.Busy+"\r\n"+rel);
            return File.Exists(file)?Check.FileHash(file):"-";
        }
        internal void FreeSpace(long bytes){
            string disk=Path.GetPathRoot(Root);
            if(!disk.StartsWith(@"\\"))Check.That(new DriveInfo(disk).AvailableFreeSpace>=bytes+32L*1024*1024,Words.Disk);
        }
        internal void Fresh(string rel){
            string p=At(rel);Check.That(!Directory.Exists(p)&&!File.Exists(p),Words.Busy);
            Directory.CreateDirectory(p);
        }
        internal void MoveFolder(string from,string to){
            var src=At(from);var dst=At(to);
            Check.That(!Directory.Exists(dst)&&!File.Exists(dst),Words.Busy);
            Directory.Move(src,dst);
        }
        internal static string Unique(){return Guid.NewGuid().ToString("N").Substring(0,12);}
    }

    internal sealed class Snapshot {
        readonly Folder root;
        readonly SortedDictionary<string,string> sources=new SortedDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        readonly SortedDictionary<string,string> hashes=new SortedDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        internal long Size;
        internal string PathName;
        internal int Worlds,Profiles;
        internal string Latest="";
        internal DateTime Last=DateTime.MinValue;
        internal Snapshot(Folder f){
            root=f;
            Collect(Package.Saves,"SaveGames",false);
            Collect(Package.Players,"coop_players",false);
            Collect(@"Profile\Saved\Config\WindowsNoEditor","Config",true);
            foreach(string s in new[]{"language.txt","preferences.txt"})if(File.Exists(root.At(s)))Add(s,s);
        }
        void Add(string name,string rel){
            var info=new FileInfo(root.At(rel));Size=checked(Size+info.Length);
            sources.Add(name,rel);
            if(Regex.IsMatch(name,@"^SaveGames\\s_[^\\]+\.sav$",RegexOptions.IgnoreCase)
                &&!Regex.IsMatch(name,@"_SUB_\d+\.sav$",RegexOptions.IgnoreCase)){
                Worlds++;
                if(info.LastWriteTimeUtc>Last){Last=info.LastWriteTimeUtc;Latest=Path.GetFileNameWithoutExtension(name).Substring(2);}
            }
            if(name.StartsWith("coop_players\\")&&name.EndsWith(".json",StringComparison.OrdinalIgnoreCase))Profiles++;
        }
        void Collect(string src,string name,bool config){
            var path=root.At(src);if(!Directory.Exists(path))return;
            foreach(string item in Directory.EnumerateFileSystemEntries(path)){
                string leaf=Path.GetFileName(item);
                string rel=src+"\\"+leaf,entry=name+"\\"+leaf;
                FileAttributes attributes=File.GetAttributes(root.At(rel));
                if((attributes&FileAttributes.Directory)!=0){Collect(rel,entry,config);continue;}
                if(leaf.EndsWith(".key",StringComparison.OrdinalIgnoreCase))continue;
                if(config&&!leaf.EndsWith(".ini",StringComparison.OrdinalIgnoreCase))continue;
                Add(entry,rel);
            }
        }
        internal void Save(){
            string id=Folder.Unique();
            string temp=@"Backups\pending-SC142-"+id;
            string final=@"Backups\"+DateTime.Now.ToString("yyyyMMdd-HHmmss",CultureInfo.InvariantCulture)+"-SC142-"+id;
            root.Fresh(temp);
            var report=new StringBuilder();
            foreach(var pair in sources){
                var src=root.At(pair.Value);var dest=root.NewFile(temp+"\\"+pair.Key);
                using(var input=new FileStream(src,FileMode.Open,FileAccess.Read,FileShare.Read)){
                    string sha=Check.Hash(input);input.Position=0;
                    using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        input.CopyTo(output);output.Flush(true);
                    }
                    Check.That(sha==Check.FileHash(dest),Words.CopyError);
                    hashes.Add(pair.Key,sha);report.AppendLine(sha+"|"+pair.Key);
                    File.SetLastWriteTimeUtc(dest,File.GetLastWriteTimeUtc(src));
                }
            }
            root.Write(temp+@"\sha256.txt",Check.Utf8.GetBytes(report.ToString()));
            root.MoveFolder(temp,final);PathName=final;
            Verify();
        }
        internal void Verify(){
            var now=new Snapshot(root);
            Check.That(now.sources.Keys.SequenceEqual(sources.Keys),Words.SaveChanged);
            foreach(var pair in sources)
                Check.That(root.Hash(pair.Value)==hashes[pair.Key]&&
                    root.Hash(PathName+"\\"+pair.Key)==hashes[pair.Key],Words.SaveChanged);
        }
    }
}
