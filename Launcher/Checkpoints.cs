using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StoryCoop {
    internal sealed partial class Worlds {
        internal string WorldFile(string slot){
            if(!SlotName(slot))throw new InvalidDataException(L.T("Некорректное имя мира."));
            return Path.Combine(Saves,"s_"+slot+".sav");
        }
        static string Signature(SortedDictionary<string,string> files){
            var sig=new StringBuilder();
            foreach(var pair in files){
                var f=new FileInfo(pair.Value);
                sig.AppendLine(pair.Key+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks);
            }
            return sig.ToString();
        }
        static SortedDictionary<string,string> PickFiles(string dir,string players,string name){
            var result=new SortedDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(string file in Directory.GetFiles(dir,"*.sav")){
                string leaf=Path.GetFileName(file);
                if(!leaf.StartsWith(name,StringComparison.OrdinalIgnoreCase))continue;
                if(Regex.IsMatch(leaf.Substring(name.Length),@"\A(?:_SUB_[0-9]+)?\.sav\z",RegexOptions.IgnoreCase))
                    result[Path.Combine("SaveGames",leaf)]=file;
            }
            foreach(string file in PlayerFiles(players))
                if(new DirectoryInfo(Path.GetDirectoryName(file)).Name.Equals(name,StringComparison.OrdinalIgnoreCase))
                    result[Path.Combine("coop_players",name,Path.GetFileName(file))]=file;
            return result;
        }
        static string Manifest(SortedDictionary<string,string> files){
            var lines=new StringBuilder();
            using(var sha=SHA256.Create()){
                foreach(var pair in files){
                    using(var f=File.OpenRead(pair.Value))
                        lines.AppendLine(BitConverter.ToString(sha.ComputeHash(f)).Replace("-","")+"|"+pair.Key);
                }
            }
            return lines.ToString();
        }
        string Days {get{return Path.Combine(Backups,"Days");}}
        internal void CheckArchive(string chosen){
            string dir=Path.GetDirectoryName(Path.GetFullPath(chosen));
            if(!dir.StartsWith(Path.GetFullPath(Days)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))return;
            string folder=Directory.GetParent(dir).FullName;
            var idx=Path.Combine(folder,"sha256.txt");
            if(!File.Exists(idx) || File.ReadAllText(idx)!=Manifest(PickFiles(dir,Path.Combine(folder,"coop_players"),Path.GetFileNameWithoutExtension(chosen))))
                throw new InvalidDataException(L.T("Состав или контрольная сумма копии изменились. Выбери другую дату."));
        }
        // One independent recovery point per world and game day. Never replace
        // an existing checkpoint. Publish only after all stored bytes verify.
        internal StoryInfo Checkpoint(string slot,GuestFix fix=null){
            string source=WorldFile(slot), name="s_"+slot;
            var files=PickFiles(Saves,Players,name);
            string before=Signature(files);
            StoryInfo progress=StoryInfo.Read(source);
            if(progress==null)throw new IOException(L.T("Сохранение ещё записывается или повреждено."));
            if(progress.Day<0)return progress;
            string parent=Path.Combine(Days,name);
            string destination=Path.Combine(parent,"Day-"+progress.Day.ToString("D4"));
            if(Directory.Exists(destination))return progress;
            string staging=Path.Combine(parent,"pending-"+Guid.NewGuid().ToString("N"));
            if(new DriveInfo(Path.GetPathRoot(source)).AvailableFreeSpace<files.Values.Sum(p=>new FileInfo(p).Length)+256L*1024*1024)
                throw new IOException(L.T("Мало места для копии мира. Освободи место в папке Backups."));
            var written=new List<string>();
            try{
                foreach(var entry in files){
                    string dest=Path.Combine(staging,entry.Key);
                    written.Add(dest);
                    CopyVerified(entry.Value,dest);
                }
                var copy=PickFiles(Path.Combine(staging,"SaveGames"),Path.Combine(staging,"coop_players"),name);
                string sha=Manifest(copy);
                if(sha!=Manifest(files) || Signature(PickFiles(Saves,Players,name))!=before)
                    throw new IOException(L.T("Мир изменился во время копирования."));
                if(fix!=null){
                    fix.Apply(Path.Combine(staging,"SaveGames"),Path.Combine(staging,"coop_players"),null);
                    sha=Manifest(copy);
                }
                written.Add(Path.Combine(staging,"sha256.txt"));
                File.WriteAllText(written.Last(),sha);
                Directory.Move(staging,destination);
                return progress;
            }catch{
                // Only discard files created by this failed attempt, without
                // traversing arbitrary directories or touching previous copies.
                foreach(string file in written)try{if(File.Exists(file))File.Delete(file);}catch(IOException){}catch(UnauthorizedAccessException){}
                throw;
            }
        }
        internal sealed class RestorePoint {
            public string FilePath,Slot,Kind;
            public StoryInfo Info;
            public DateTime When;
        }
        internal IEnumerable<RestorePoint> Archive(){
            if(!Directory.Exists(Backups))yield break;
            var folders=Directory.GetDirectories(Backups,"20*").ToList();
            if(Directory.Exists(Days)){
                foreach(string slot in Directory.GetDirectories(Days,"s_*"))
                    if((File.GetAttributes(slot)&FileAttributes.ReparsePoint)==0)
                        folders.AddRange(Directory.GetDirectories(slot,"Day-*"));
            }
            foreach(string folder in folders.OrderByDescending(Directory.GetCreationTimeUtc)){
                string data=Path.Combine(folder,"SaveGames");
                if(!Directory.Exists(data) || (File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)continue;
                foreach(string file in Directory.GetFiles(data,"s_*.sav")){
                    string name=Path.GetFileNameWithoutExtension(file).Substring(2);
                    if(!SlotName(name))continue;
                    var info=StoryInfo.Read(file);
                    if(info!=null)yield return new RestorePoint{FilePath=file,Info=info,Slot=name,When=Directory.GetCreationTime(folder),
                        Kind=Path.GetFileName(folder).StartsWith("Day-")?L.T("За день"):L.T("Сеанс")};
                }
            }
        }
    }
}
