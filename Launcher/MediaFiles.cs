// Files eligible for a private two-player VotV asset library. Never serve a path supplied by a peer.
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace StoryCoop {
    internal static class MediaFiles {
        internal static string T(string ru,string en,string uk){return new[]{ru,en,uk}[L.Index];}
        internal const int Limit=2048;
        internal const long Max=2048L*1024*1024;
        internal static readonly UTF8Encoding Utf=new UTF8Encoding(false,true);
        internal static readonly string[] Dirs={"posters","rugs","flags","stickers","paintings/h","paintings/s","paintings/v","paintings/t","radio","tv","meshes/printer"};
        // Do not propose a previous host's cache (or the persistent shared library) as a personal source.
        internal static string Personal(string root,string local){
            string profile=Path.Combine(root,"Profile","Assets");
            string original=Path.Combine(local,"VotV","Assets");
            return HasFiles(profile)||!Directory.Exists(original)&&Directory.Exists(profile)?profile:original;
        }
        // Show both personal libraries only when both contain eligible files. Never add
        // a cache from another host or the persistent shared library as a second source.
        internal static string OtherPersonal(string root,string local,string primary){
            var original=Path.Combine(local,"VotV","Assets");
            return String.Equals(primary,Path.Combine(root,"Profile","Assets"),StringComparison.OrdinalIgnoreCase)
                &&!String.Equals(primary,original,StringComparison.OrdinalIgnoreCase)&&HasFiles(primary)&&HasFiles(original)?original:null;
        }
        static bool HasFiles(string root){
            try{
                foreach(var d in Dirs){
                    string path=Plain(Path.Combine(root,d));
                    if(!Directory.Exists(path))continue;
                    if(d=="meshes/printer"){
                        foreach(string sub in Directory.EnumerateDirectories(path)){
                            if((File.GetAttributes(sub)&(FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System))!=0)continue;
                            if(Directory.EnumerateFiles(sub).Any(f=>Allowed(d+"/"+Path.GetFileName(sub)+"/"+Path.GetFileName(f))))return true;
                        }
                    }else if(Directory.EnumerateFiles(path).Any(f=>Allowed(d+"/"+Path.GetFileName(f))))return true;
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
            return false;
        }
        internal static void Require(bool ok){if(!ok)throw new InvalidDataException(T("Проверка контента не пройдена.","Content check failed.","Перевірку вмісту не пройдено."));}
        internal static string Hex(byte[] b){return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();}
        internal static string Id(string x){using(var h=SHA256.Create())return Hex(h.ComputeHash(Utf.GetBytes(x)));}
        internal static string Digest(string f){using(var s=File.OpenRead(f))using(var h=SHA256.Create())return Hex(h.ComputeHash(s));}
        internal static string Plain(string path){
            var file=Path.GetFullPath(path);
            if(file.Length>=248)throw new PathTooLongException(T("Выбери более короткий путь.","Choose a shorter path.","Вибери коротший шлях."));
            Require(Regex.IsMatch(file,@"^[A-Za-z]:\\"));
            for(string dir=file;dir!=null;dir=Path.GetDirectoryName(dir)){
                if(Directory.Exists(dir)||File.Exists(dir))Require((File.GetAttributes(dir)&FileAttributes.ReparsePoint)==0);
            }
            return file;
        }
        internal static string Folder(string p){
            p=Plain(p);Directory.CreateDirectory(p);return Plain(p);
        }
        internal static string Library(string p){
            Folder(p);
            foreach(string d in Dirs)Folder(Path.Combine(p,d));
            return p;
        }
        static bool Leaf(string s){
            return s.Length>0&&s.Length<=100&&s==s.Trim()&&!s.EndsWith(".")&&!s.StartsWith(".")&&
                !s.Contains("..")&&s.IndexOfAny(Path.GetInvalidFileNameChars())<0&&
                !Regex.IsMatch(s,@"[\p{Cf}\p{Cc}]|^(con|prn|aux|nul|com[0-9¹²³]|lpt[0-9¹²³]|conin\$|conout\$)(?:\s*\.|$)",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
        }
        internal static bool Allowed(string rel){
            if(String.IsNullOrEmpty(rel)||rel.Length>165||rel.Contains("\\"))return false;
            string[] a=rel.Split('/');
            if(!a.All(Leaf))return false;
            string ext=Path.GetExtension(rel).ToLowerInvariant();
            if(a.Length==4&&a[0]=="meshes"&&a[1]=="printer"){
                if(!Leaf(a[2])||a[2].Length>56||Utf.GetByteCount(a[2])>60)return false;
                return (ext==".obj"||ext==".mtl")?String.Equals(Path.GetFileNameWithoutExtension(a[3]),a[2],StringComparison.OrdinalIgnoreCase):ext==".png";
            }
            if(a.Length<2||a.Length>3)return false;
            string d=rel.Substring(0,rel.LastIndexOf('/'));
            return Dirs.Contains(d)&&d!="meshes/printer"&&ext==(d=="tv"?".mp4":d=="radio"?".mp3":".png");
        }
        internal static string At(string root,string rel){
            Require(Allowed(rel));return Plain(Path.Combine(root,rel.Replace('/','\\')));
        }
        internal static long Cap(string name){
            switch(Path.GetExtension(name).ToLowerInvariant()){
                case ".mp4":return 512L<<20;
                case ".mp3":return 128L<<20;
                case ".mtl":return 1L<<20;
                case ".obj":return 32L<<20;
                default:return 32L<<20;
            }
        }
        static int Big(byte[] b,int at){return (b[at]<<24)|(b[at+1]<<16)|(b[at+2]<<8)|b[at+3];}
        internal static void Validate(string path,string rel,HashSet<string> linked=null){
            Require(Allowed(rel));
            byte[] b=new byte[32];int n;
            using(var f=File.OpenRead(Plain(path))){
                Require(f.Length>0&&f.Length<=Cap(rel));n=f.Read(b,0,b.Length);
            }
            string ext=Path.GetExtension(rel).ToLowerInvariant();
            if(ext==".png"){
                int w=Big(b,16),h=Big(b,20);
                Require(n==32&&Hex(b.Take(16).ToArray())=="89504e470d0a1a0a0000000d49484452"&&w>0&&h>0&&w<=8192&&h<=8192&&(long)w*h<=33554432);
            }else if(ext==".mp4")Require(n==32&&Encoding.ASCII.GetString(b,4,4)=="ftyp");
            else if(ext==".mp3")Require(n==32&&(Encoding.ASCII.GetString(b,0,3)=="ID3"||b[0]==255&&(b[1]&224)==224));
            else {
                int verts=0,faces=0;
                foreach(string row in File.ReadLines(path,Utf)){
                    Require(row.Length<=16384&&!row.Contains("\0"));
                    var v=row.Trim();if(v.Length==0||v[0]=='#')continue;
                    var parts=v.Split(new[]{' ','\t'},2,StringSplitOptions.RemoveEmptyEntries);
                    string k=parts[0].ToLowerInvariant();
                    if(k=="mtllib"||k.StartsWith("map_")||k=="bump"||k=="norm"||k=="disp"||k=="refl"||k=="decal"){
                        Require(parts.Length==2&&Leaf(parts[1])&&parts[1].EndsWith(k=="mtllib"?".mtl":".png",StringComparison.OrdinalIgnoreCase));
                        if(linked!=null)linked.Add(parts[1]);
                    }else if(ext==".obj"){
                        Require(" v vt vn vp f l o g s usemtl ".Contains(" "+k+" "));
                        if(k=="v")verts++;
                        if(k=="f")faces++;
                    }else Require(" newmtl ka kd ks ke ns ni d tr tf illum pr pm ps pc pcr aniso anisor ".Contains(" "+k+" "));
                }
                if(ext==".obj")Require(verts>=3&&faces>=1&&faces<=500000);
            }
        }
        internal sealed class Row {
            internal string Name,Hash;
            internal long Size;
            internal string Model {get{return Name.StartsWith("meshes/",StringComparison.Ordinal)?Name.Split('/')[2]:null;}}
        }
        internal static List<Row> Scan(string root,Action<string> note){
            Plain(root);var list=new List<Row>();long total=0;
            foreach(string d in Dirs){
                string folder=Plain(Path.Combine(root,d));if(!Directory.Exists(folder))continue;
                foreach(string dir in d=="meshes/printer"?Directory.GetDirectories(folder):new[]{folder}){
                    if((File.GetAttributes(dir)&(FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System))!=0)continue;
                    var batch=new List<Row>();bool invalid=false;
                    string model=d=="meshes/printer"?Path.GetFileName(dir):null;
                    var linked=model==null?null:new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach(string path in Directory.EnumerateFiles(dir)){
                        string name=d+"/"+(model==null?"":model+"/")+Path.GetFileName(path);
                        if(!Allowed(name)||(File.GetAttributes(path)&(FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System))!=0)continue;
                        try{Validate(path,name,linked);}
                        catch(InvalidDataException){invalid=true;if(note!=null)note(T("Пропуск ","Skipping ","Пропуск ")+name);continue;}
                        catch(DecoderFallbackException){invalid=true;continue;}
                        long len=new FileInfo(path).Length;
                        total+=len;Require(total<=Max&&list.Count+batch.Count<Limit);
                        batch.Add(new Row{Name=name,Hash=Digest(path),Size=len});
                    }
                    if(linked!=null&&!linked.IsSubsetOf(batch.Select(r=>Path.GetFileName(r.Name)))){
                        invalid=true;
                        if(note!=null)note(T("Нет файла материала или текстуры у модели ","Missing material or texture for ","Немає матеріалу або текстури моделі ")+model);
                    }
                    if(model==null||!invalid&&batch.Any(r=>r.Name.EndsWith(".obj",StringComparison.OrdinalIgnoreCase)))list.AddRange(batch);
                }
            }
            return list.OrderBy(r=>r.Name,StringComparer.Ordinal).ToList();
        }
        // These are the seven mainGamemode picture lists in bg447 order. Stickers
        // and printer textures follow different game code and cannot be selected here.
        static readonly string[] PickLists={"posters","rugs","flags","paintings/h","paintings/s","paintings/v","paintings/t"};
        internal static string SharedName(Row r){
            string dir=r.Name.Substring(0,r.Name.LastIndexOf('/')),leaf=Path.GetFileName(r.Name);
            if(!PickLists.Contains(dir)||leaf.Length<=60&&leaf.All(c=>c>=32&&c<=126))return r.Name;
            // Keep the original in its source folder. The game's replicated FName is 60 ASCII characters.
            return dir+"/SC_"+r.Hash.Substring(0,24)+".png";
        }
        internal static string Picks(IEnumerable<Row> rows){
            var b=new StringBuilder("SCP1\n");
            foreach(var r in rows){
                string dir=r.Name.Substring(0,r.Name.LastIndexOf('/'));
                int k=Array.IndexOf(PickLists,dir);
                if(k<0||SharedName(r)!=r.Name||!Allowed(r.Name))continue;
                string leaf=Path.GetFileName(r.Name);
                string key=Id("sc-pick-v1\n"+r.Hash+"\n"+r.Name.ToLowerInvariant()).Substring(0,16);
                b.Append((char)('0'+k)).Append(' ').Append(key).Append(' ').Append(leaf).Append('\n');
            }
            return b.Append("END\n").ToString();
        }
        internal static string Manifest(IEnumerable<Row> rows){
            return Id(String.Join("\n",rows.Select(r=>r.Hash+" "+r.Name)));
        }
        internal static void CopyNew(string source,string target,string digest){
            Plain(source);Plain(target);Folder(Path.GetDirectoryName(target));
            if(File.Exists(target)){Require(Digest(target)==digest);return;}
            string temp=Plain(Path.Combine(Path.GetDirectoryName(target),Guid.NewGuid().ToString("N")+".part"));
            try{
                File.Copy(source,temp,false);Require(Digest(temp)==digest);File.Move(temp,target);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        internal static void ImportPersonal(string primary,string extra,string target,Action<string> note){
            if(primary==null)return;
            foreach(string src in new[]{primary,extra}){
                if(src==null||!Directory.Exists(Plain(src)))continue;
                if(String.Equals(Plain(src).TrimEnd(Path.DirectorySeparatorChar),Plain(target).TrimEnd(Path.DirectorySeparatorChar),StringComparison.OrdinalIgnoreCase))continue;
                Merge(src,target,Scan(src,note));
            }
        }
        // Import a complete model folder as a unit. Never overwrite another author's model or texture.
        internal static int Merge(string source,string target,List<Row> rows){
            Library(target);int added=0;
            foreach(var group in rows.GroupBy(r=>r.Model,StringComparer.OrdinalIgnoreCase)){
                if(group.Key==null){
                    foreach(var r in group){
                        string dest=At(target,SharedName(r));
                        if(File.Exists(dest)){
                            if(Digest(dest)==r.Hash)continue;
                            string ext=Path.GetExtension(r.Name).ToLowerInvariant();
                            dest=At(target,r.Name.Substring(0,r.Name.LastIndexOf('/')+1)+"SC_"+r.Hash.Substring(0,16)+ext);
                        }
                        if(!File.Exists(dest))added++;
                        CopyNew(At(source,r.Name),dest,r.Hash);
                    }
                }else {
                    Require(group.Any(r=>r.Name.EndsWith(".obj",StringComparison.OrdinalIgnoreCase)));
                    string name=group.Key,dir=Plain(Path.Combine(target,"meshes","printer",name));
                    if(Directory.Exists(dir)){
                        if(group.All(r=>File.Exists(At(target,r.Name))&&Digest(At(target,r.Name))==r.Hash)&&
                            Directory.GetFiles(dir).Count(f=>!Path.GetFileName(f).Equals("properties.cfg",StringComparison.OrdinalIgnoreCase))==group.Count())continue;
                        name="SC_"+Manifest(group).Substring(0,14);
                        dir=Plain(Path.Combine(target,"meshes","printer",name));
                    }
                    string stage=Folder(Path.Combine(target,".incoming-"+Guid.NewGuid().ToString("N")));
                    try{
                        var linked=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach(Row row in group){
                            string basename=Path.GetFileName(row.Name),ext=Path.GetExtension(basename);
                            string dest=Rename(basename,group.Key,name);
                            string sourceFile=At(source,row.Name),outFile=Plain(Path.Combine(stage,dest));
                            CopyNew(sourceFile,outFile,row.Hash);
                            if(name!=group.Key&&!ext.Equals(".png",StringComparison.OrdinalIgnoreCase)){
                                string[] lines=File.ReadAllLines(outFile,Utf);
                                for(int i=0;i<lines.Length;i++){
                                    var m=Regex.Match(lines[i],@"^(\s*(?:mtllib|map_\w+|norm|bump|disp|refl|decal)\s+)(.+?)\s*$",RegexOptions.IgnoreCase);
                                    if(m.Success)lines[i]=m.Groups[1].Value+Rename(m.Groups[2].Value,group.Key,name);
                                }
                                File.WriteAllLines(outFile,lines,Utf);
                            }
                            Validate(outFile,"meshes/printer/"+name+"/"+dest,linked);
                        }
                        Require(linked.IsSubsetOf(Directory.GetFiles(stage).Select(f=>Path.GetFileName(f))));
                        if(!Directory.Exists(dir)){Directory.Move(stage,dir);added+=group.Count();}
                        else foreach(var f in Directory.GetFiles(stage))Require(Digest(f)==Digest(Plain(Path.Combine(dir,Path.GetFileName(f)))));
                    }finally{ClearStage(stage);}
                }
            }
            return added;
        }
        static string Rename(string s,string from,string to){
            if(from==to)return s;
            string stem=Path.GetFileNameWithoutExtension(s);
            if(stem.Equals(from,StringComparison.OrdinalIgnoreCase)||stem.EndsWith("_"+from,StringComparison.OrdinalIgnoreCase))
                return stem.Substring(0,stem.Length-from.Length)+to+Path.GetExtension(s);
            return s;
        }
        internal static void ClearStage(string dir){
            if(!Directory.Exists(dir))return;
            Plain(dir);Require(Regex.IsMatch(Path.GetFileName(dir),@"^\.incoming-[a-f0-9]{32}$"));
            EraseStage(dir);
        }
        static void EraseStage(string dir){
            foreach(var f in Directory.GetFiles(dir))File.Delete(Plain(f));
            foreach(var d in Directory.GetDirectories(dir))EraseStage(Plain(d));
            Directory.Delete(dir,false);
        }
    }
}
