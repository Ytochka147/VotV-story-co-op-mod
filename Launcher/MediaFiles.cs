// Shared VotV Assets. Only approved roots and validated media enter a session. Never serve a path supplied by a peer.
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
        internal const int Limit=8192;
        internal const long Max=16L*1024*1024*1024;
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
            try{return Directory.Exists(Plain(root))&&Sources(root).Any();}
            catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
            return false;
        }
        // Only a selected Assets tree may have arbitrary media subfolders. For a manually
        // selected parent or the old SharedAssets root, limit reads to VotV categories.
        static bool Ignored(string path){
            return (File.GetAttributes(path)&(FileAttributes.ReparsePoint|FileAttributes.Hidden|FileAttributes.System))!=0;
        }
        static readonly string[] Reserved={"Saved","SaveGames","Config","Mods","Binaries","Game","Profile","Backups",
            "GuestCache","SharedAssets","SC-Updates","Reports","LabData","Payload","UE4SS","Logs","Locales"};
        static IEnumerable<string> Walk(string root,string sub,int depth){
            string folder=Plain(Path.Combine(root,sub));
            if(!Directory.Exists(folder)||Ignored(folder))yield break;
            foreach(string path in Directory.EnumerateFiles(folder)){
                if(Ignored(path))continue;
                string rel=(sub.Length==0?"":sub+"/")+Path.GetFileName(path);
                if(Allowed(rel))yield return rel;
            }
            if(depth>=6)yield break;
            foreach(string path in Directory.EnumerateDirectories(folder)){
                string leaf=Path.GetFileName(path);
                if(!Leaf(leaf)||Reserved.Contains(leaf,StringComparer.OrdinalIgnoreCase)||Ignored(path))continue;
                string rel=sub.Length==0?leaf:sub+"/"+leaf;
                if(rel.Length>=155)continue;
                // Use canonical game directory spelling on disk and on the wire.
                var named=Dirs.Concat(new[]{"meshes","paintings"}).FirstOrDefault(d=>d.Equals(rel,StringComparison.OrdinalIgnoreCase));
                foreach(var file in Walk(root,named??rel,depth+1))yield return file;
            }
        }
        static IEnumerable<string> Sources(string root){
            string leaf=Path.GetFileName(Plain(root).TrimEnd('\\'));
            if(leaf.Equals("Assets",StringComparison.OrdinalIgnoreCase)||leaf.StartsWith(".incoming-",StringComparison.Ordinal))
                return Walk(root,"",0);
            return Dirs.SelectMany(d=>Walk(root,d,d.Split('/').Length));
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
            if(a.Length>7||a.Take(a.Length-1).Any(d=>Reserved.Contains(d,StringComparer.OrdinalIgnoreCase)))return false;
            if(a.Length==4&&a[0]=="meshes"&&a[1]=="printer"){
                if(!Leaf(a[2])||a[2].Length>56||Utf.GetByteCount(a[2])>60)return false;
                return (ext==".obj"||ext==".mtl")?String.Equals(Path.GetFileNameWithoutExtension(a[3]),a[2],StringComparison.OrdinalIgnoreCase):ext==".png";
            }
            if(rel.StartsWith("meshes/printer/",StringComparison.OrdinalIgnoreCase))return false;
            return Pictures.Contains(ext)||Audio.Contains(ext)||Video.Contains(ext);
        }
        static readonly string[] Pictures={".png",".jpg",".jpeg",".webp",".bmp",".gif"};
        static readonly string[] Audio={".mp3",".wav",".ogg",".flac",".m4a"};
        static readonly string[] Video={".mp4",".m4v",".mov",".webm",".mkv"};
        internal static string Kind(string rel){
            string d=Dirs.FirstOrDefault(x=>rel.StartsWith(x+"/",StringComparison.Ordinal));
            if(d==null||d=="meshes/printer")return null;
            return Path.GetExtension(rel).Equals(d=="tv"?".mp4":d=="radio"?".mp3":".png",StringComparison.OrdinalIgnoreCase)?d:null;
        }
        internal static bool Listed(Row row,string dir){
            return Kind(row.Name)==dir&&row.Name.LastIndexOf('/')==dir.Length;
        }
        internal static string At(string root,string rel){
            Require(Allowed(rel));return Plain(Path.Combine(root,rel.Replace('/','\\')));
        }
        internal static long Cap(string name){
            switch(Path.GetExtension(name).ToLowerInvariant()){
                case ".mp4":case ".m4v":case ".mov":case ".webm":case ".mkv":return 4L<<30;
                case ".mp3":case ".ogg":case ".wav":case ".flac":case ".m4a":return 512L<<20;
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
            }else if(ext==".mp4"||ext==".mov"||ext==".m4v"||ext==".m4a")Require(n==32&&Encoding.ASCII.GetString(b,4,4)=="ftyp");
            else if(ext==".webm"||ext==".mkv")Require(n==32&&Big(b,0)==0x1a45dfa3);
            else if(ext==".jpg"||ext==".jpeg")Require(n==32&&b[0]==255&&b[1]==216&&b[2]==255);
            else if(ext==".webp"||ext==".wav")Require(n==32&&Encoding.ASCII.GetString(b,0,4)=="RIFF"&&Encoding.ASCII.GetString(b,8,4)==(ext==".wav"?"WAVE":"WEBP"));
            else if(ext==".ogg"||ext==".flac")Require(n==32&&Encoding.ASCII.GetString(b,0,4)==(ext==".ogg"?"OggS":"fLaC"));
            else if(ext==".bmp")Require(n==32&&b[0]==66&&b[1]==77);
            else if(ext==".gif")Require(n==32&&Encoding.ASCII.GetString(b,0,4)=="GIF8");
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
            // Only filled by the local two-folder offer builder. The wire carries
            // Name, Hash and Size only, and the receiving side never uses this path.
            internal string LocalFile;
            internal string Source(string root){return LocalFile==null?At(root,Name):Plain(LocalFile);}
            internal long Size;
            internal string Model {get{return Name.StartsWith("meshes/printer/",StringComparison.Ordinal)?Name.Split('/')[2]:null;}}
        }
        internal static List<Row> Scan(string root,Action<string> note){
            Plain(root);var list=new List<Row>();long total=0;
            if(!Directory.Exists(root))return list;
            foreach(var group in Sources(root).GroupBy(name=>new Row{Name=name}.Model,StringComparer.OrdinalIgnoreCase)){
                var batch=new List<Row>();bool invalid=false;
                var linked=group.Key==null?null:new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach(var name in group){
                    string path=At(root,name);
                    try{Validate(path,name,linked);}
                    catch(InvalidDataException){invalid=true;if(note!=null)note(T("Пропуск ","Skipping ","Пропуск ")+name);continue;}
                    catch(DecoderFallbackException){invalid=true;continue;}
                    long len=new FileInfo(path).Length;
                    total+=len;Require(total<=Max&&list.Count+batch.Count<Limit);
                    batch.Add(new Row{Name=name,Hash=Digest(path),Size=len});
                }
                if(linked!=null&&!linked.IsSubsetOf(batch.Select(r=>Path.GetFileName(r.Name)))){
                    invalid=true;
                    if(note!=null)note(T("Нет файла материала или текстуры у модели ","Missing material or texture for ","Немає матеріалу або текстури моделі ")+group.Key);
                }
                if(group.Key==null||!invalid&&batch.Any(r=>r.Name.EndsWith(".obj",StringComparison.OrdinalIgnoreCase)))list.AddRange(batch);
            }
            return list.OrderBy(r=>r.Name,StringComparer.Ordinal).ToList();
        }
        // These are the seven mainGamemode picture lists in bg447 order. Stickers
        // and printer textures follow different game code and cannot be selected here.
        static readonly string[] PickLists={"posters","rugs","flags","paintings/h","paintings/s","paintings/v","paintings/t"};
        internal static string SharedName(Row r){
            string dir=Kind(r.Name),leaf=Path.GetFileName(r.Name);
            if(dir==null||!Listed(r,dir))return r.Name;
            if(!PickLists.Contains(dir)||leaf.Length<=60&&leaf.All(c=>c>=32&&c<=126))return r.Name;
            // Keep the original in its source folder. The game's replicated FName is 60 ASCII characters.
            return dir+"/SC_"+r.Hash.Substring(0,24)+".png";
        }
        internal static string PickKey(Row r){
            return Id("sc-pick-v1\n"+r.Hash+"\n"+r.Name.ToLowerInvariant()).Substring(0,16);
        }
        internal static string Picks(IEnumerable<Row> rows){
            var b=new StringBuilder("SCP1\n");
            foreach(var r in rows){
                string dir=Kind(r.Name);if(dir==null||!Listed(r,dir))continue;
                int k=Array.IndexOf(PickLists,dir);
                if(k<0||SharedName(r)!=r.Name||!Allowed(r.Name))continue;
                string leaf=Path.GetFileName(r.Name);
                string key=PickKey(r);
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
        static string Collision(string name,string digest){
            return name.Substring(0,name.LastIndexOf('/')+1)+"SC_"+digest.Substring(0,16)+Path.GetExtension(name).ToLowerInvariant();
        }
        // Never stage gigabytes of unchanged films merely because the user has
        // both personal roots. Only colliding printer groups need a physical
        // representation to rewrite and validate OBJ material references.
        internal static List<Row> Offer(string primary,string extra,string models,Action<string> note){
            var files=new Dictionary<string,Row>(StringComparer.OrdinalIgnoreCase);
            foreach(string src in new[]{primary,extra}){
                if(src==null||!Directory.Exists(Plain(src)))continue;
                var all=Scan(src,note);
                var parts=all.Where(r=>r.Model!=null).ToList();
                if(parts.Count>0)Merge(src,models,parts);
                foreach(var r in all.Where(row=>row.Model==null)){
                    string name=SharedName(r);
                    Row prev;
                    if(files.TryGetValue(name,out prev)){
                        if(prev.Hash==r.Hash)continue;
                        name=Collision(name,r.Hash);
                        if(files.TryGetValue(name,out prev)){Require(prev.Hash==r.Hash);continue;}
                    }
                    Require(Allowed(name));
                    files.Add(name,new Row{Name=name,Hash=r.Hash,Size=r.Size,LocalFile=At(src,r.Name)});
                }
            }
            var offer=files.Values.Concat(Scan(models,null)).OrderBy(r=>r.Name,StringComparer.Ordinal).ToList();
            Require(offer.Count<=Limit&&offer.Sum(r=>r.Size)<=Max);
            return offer;
        }
        static bool AlreadyHere(string target,Row r,string name){
            string dest=At(target,name);
            if(!File.Exists(dest))return false;
            if(Digest(dest)==r.Hash)return true;
            name=Collision(name,r.Hash);
            return File.Exists(At(target,name))&&Digest(At(target,name))==r.Hash;
        }
        static bool HaveMedia(string target,Row r){
            if(!AlreadyHere(target,r,SharedName(r)))return false;
            string d=Kind(r.Name);
            return d==null||Listed(r,d)||AlreadyHere(target,r,SharedName(new Row{Name=d+"/"+Path.GetFileName(r.Name),Hash=r.Hash}));
        }
        static string ModelReceipt(string target,string id){
            string dir=target;
            if(Path.GetFileName(target)=="Assets"&&Path.GetFileName(Path.GetDirectoryName(target))=="SharedAssets")
                dir=Path.GetDirectoryName(target);
            return Plain(Path.Combine(dir,".sc-"+id+".receipt"));
        }
        // A conflicting model has its OBJ and MTL references rewritten. Remember the
        // fingerprint of that verified result and check the actual files on replay.
        internal static HashSet<Row> Present(string target,List<Row> offer,List<Row> have){
            var reuse=new HashSet<Row>();
            foreach(var group in offer.GroupBy(r=>r.Model,StringComparer.OrdinalIgnoreCase)){
                if(group.Key==null){foreach(var r in group)if(HaveMedia(target,r))reuse.Add(r);continue;}
                string id=Manifest(group);
                var existing=have.Where(r=>String.Equals(r.Model,group.Key,StringComparison.OrdinalIgnoreCase)).ToList();
                bool same=existing.Count==group.Count()&&Manifest(existing)==id;
                if(!same){
                    string proof=ModelReceipt(target,id);
                    if(File.Exists(proof)&&new FileInfo(proof).Length==64){
                        string alias="SC_"+id.Substring(0,14);
                        var copy=have.Where(r=>r.Model==alias).ToList();
                        same=copy.Count==group.Count()&&File.ReadAllText(proof)==Manifest(copy);
                    }
                }
                if(same)foreach(var r in group)reuse.Add(r);
            }
            return reuse;
        }
        // Keep the hierarchy. VotV's stock importers also need a direct child in each game category.
        static int CopyMedia(string source,string target,Row r,string name){
            string dest=At(target,name);
            if(File.Exists(dest)){
                if(Digest(dest)==r.Hash)return 0;
                name=Collision(name,r.Hash);
                dest=At(target,name);
            }
            bool exists=File.Exists(dest);
            CopyNew(At(source,r.Name),dest,r.Hash);
            return exists?0:1;
        }
        // Import a complete model folder as a unit. Never overwrite another author's model or texture.
        internal static int Merge(string source,string target,List<Row> rows){
            Library(target);int added=0;
            foreach(var group in rows.GroupBy(r=>r.Model,StringComparer.OrdinalIgnoreCase)){
                if(group.Key==null){
                    foreach(var r in group){
                        added+=CopyMedia(source,target,r,SharedName(r));
                        string d=Kind(r.Name);
                        if(d!=null&&!Listed(r,d)){
                            var flat=new Row{Name=d+"/"+Path.GetFileName(r.Name),Hash=r.Hash,Size=r.Size};
                            added+=CopyMedia(source,target,r,SharedName(flat));
                        }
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
                        if(name!=group.Key){
                            string proof=ModelReceipt(target,Manifest(group));
                            var copy=group.Select(r=>{
                                string rel="meshes/printer/"+name+"/"+Rename(Path.GetFileName(r.Name),group.Key,name);
                                return new Row{Name=rel,Hash=Digest(At(target,rel))};
                            }).OrderBy(r=>r.Name,StringComparer.Ordinal);
                            if(!File.Exists(proof))using(var f=new FileStream(proof,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                                var data=Encoding.ASCII.GetBytes(Manifest(copy));f.Write(data,0,data.Length);
                            }
                        }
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
