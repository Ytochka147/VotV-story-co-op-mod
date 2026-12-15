using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace StoryCoop {
    internal sealed partial class Worlds {
        internal readonly string Saves,Players,Backups;
        public static string Vanilla {get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"VotV\Saved\SaveGames");}}
        public Worlds(string root) {
            Saves=Path.Combine(root,@"Profile\Saved\SaveGames");
            Players=Path.Combine(root,@"Game\VotV\Binaries\Win64\Mods\Multivoid\coop_players");
            Backups=Path.Combine(root,"Backups");
        }
        public static bool SlotName(string slot) {
            return Regex.IsMatch(slot??"",@"\A[A-Za-z0-9_-]{1,24}\z") && !Regex.IsMatch(slot,@"_SUB_[0-9]+$",RegexOptions.IgnoreCase);
        }
        public string[] List() {
            if(!Directory.Exists(Saves))return new string[0];
            return new DirectoryInfo(Saves).GetFiles("s_*.sav").OrderByDescending(x=>x.LastWriteTimeUtc)
                .Select(x=>Path.GetFileNameWithoutExtension(x.Name).Substring(2)).Where(SlotName).ToArray();
        }
        static void CopyVerified(string src,string target) {
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            if((File.GetAttributes(src)&FileAttributes.ReparsePoint)!=0)throw new IOException(L.T("Сохранение находится по ссылке."));
            File.Copy(src,target,false);
            using(var h=SHA256.Create())
            using(var i=File.OpenRead(src))
            using(var o=File.OpenRead(target))
                if(!h.ComputeHash(i).SequenceEqual(h.ComputeHash(o)))throw new IOException(L.T("Не удалось проверить копию сохранения."));
        }
        static IEnumerable<string> PlayerFiles(string root){
            if(!Directory.Exists(root))yield break;
            foreach(var sub in Directory.GetDirectories(root,"s_*")){
                if((File.GetAttributes(sub)&FileAttributes.ReparsePoint)!=0)continue;
                foreach(string f in Directory.GetFiles(sub)) {
                    if(f.EndsWith(".json",StringComparison.OrdinalIgnoreCase)||f.EndsWith(".bak",StringComparison.OrdinalIgnoreCase))yield return f;
                }
            }
        }
        // A complete snapshot is published only after every copy verifies.
        public string Snapshot() {
            if(!Directory.Exists(Saves))return null;
            var files=Directory.GetFiles(Saves,"*.sav").Where(p=>!Path.GetFileName(p).StartsWith("zcoop_",StringComparison.OrdinalIgnoreCase)).ToArray();
            if(!files.Any(f=>Path.GetFileName(f).StartsWith("s_",StringComparison.OrdinalIgnoreCase)))return null;
            var list=new SortedDictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            foreach(var f in files)list[Path.Combine("SaveGames",Path.GetFileName(f))]=f;
            foreach(var f in PlayerFiles(Players))list[Path.Combine("coop_players",new DirectoryInfo(Path.GetDirectoryName(f)).Name,Path.GetFileName(f))]=f;
            string fingerprint=String.Join("\n",list.Select(entry=>{
                var f=new FileInfo(entry.Value);
                return entry.Key+"|"+f.Length+"|"+f.LastWriteTimeUtc.Ticks;
            }));
            Directory.CreateDirectory(Backups);
            var last=new DirectoryInfo(Backups).GetDirectories("20*").OrderByDescending(d=>d.Name).FirstOrDefault();
            if(last!=null && File.Exists(Path.Combine(last.FullName,"index.txt")) && File.ReadAllText(Path.Combine(last.FullName,"index.txt"))==fingerprint &&
               list.All(k=>File.Exists(Path.Combine(last.FullName,k.Key)) && new FileInfo(Path.Combine(last.FullName,k.Key)).Length==new FileInfo(k.Value).Length))return last.FullName;
            string stamp=DateTime.Now.ToString("yyyyMMdd-HHmmss-fffffff");
            string temp=Path.Combine(Backups,"pending-"+stamp);
            foreach(var f in list)CopyVerified(f.Value,Path.Combine(temp,f.Key));
            File.WriteAllText(Path.Combine(temp,"index.txt"),fingerprint);
            string dest=Path.Combine(Backups,stamp);
            Directory.Move(temp,dest);
            return dest;
        }
        public string Import(string chosen) {
            var original=Path.GetFileNameWithoutExtension(chosen);
            if(!original.StartsWith("s_",StringComparison.OrdinalIgnoreCase)||Regex.IsMatch(original,@"_SUB_[0-9]+$",RegexOptions.IgnoreCase)||
                !String.Equals(Path.GetExtension(chosen),".sav",StringComparison.OrdinalIgnoreCase))
                throw new IOException(L.T("Выбери основной сюжетный файл s_имя.sav."));
            if(StoryInfo.Read(chosen)==null)throw new IOException(L.T("Мир повреждён или формат файла не соответствует VotV 0.9.0n. Выбери другую копию."));
            var dir=Path.GetDirectoryName(Path.GetFullPath(chosen));
            CheckArchive(chosen);
            if(String.Equals(dir,Path.GetFullPath(Saves),StringComparison.OrdinalIgnoreCase) && SlotName(original.Substring(2)))return original.Substring(2);
            string label=Regex.Replace(original.Substring(2),@"[^a-zA-Z0-9_-]","").Trim('_','-');
            if(label.Length==0)label="Story";
            label=label.Substring(0,Math.Min(16,label.Length));
            if(!SlotName(label))label="Story";
            Directory.CreateDirectory(Saves);
            string name=label;
            for(int j=2;Directory.GetFiles(Saves,"s_"+name+".sav").Length>0 || Directory.GetFiles(Saves,"s_"+name+"_SUB_*.sav").Length>0 ||
                Directory.Exists(Path.Combine(Players,"s_"+name));j++)name=label+"_"+j;
            string temp=Path.Combine(Saves,"import-"+Guid.NewGuid().ToString("N"));
            string fresh="s_"+name;
            CopyVerified(chosen,Path.Combine(temp,fresh+".sav"));
            foreach(var sub in Directory.GetFiles(dir,"*.sav")){
                string leaf=Path.GetFileName(sub);
                if(leaf.StartsWith(original,StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(leaf.Substring(original.Length),@"^_SUB_[0-9]+\.sav$",RegexOptions.IgnoreCase))
                    CopyVerified(sub,Path.Combine(temp,fresh+leaf.Substring(original.Length)));
            }
            var parent=Directory.GetParent(dir);
            if(parent!=null && parent.FullName.StartsWith(Path.GetFullPath(Backups)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)) {
                foreach(var f in PlayerFiles(Path.Combine(parent.FullName,"coop_players"))){
                    if(new DirectoryInfo(Path.GetDirectoryName(f)).Name.Equals(original,StringComparison.OrdinalIgnoreCase))
                        CopyVerified(f,Path.Combine(temp,"coop_players",Path.GetFileName(f)));
                }
            }
            if(Directory.Exists(Path.Combine(temp,"coop_players"))){
                Directory.CreateDirectory(Players);
                Directory.Move(Path.Combine(temp,"coop_players"),Path.Combine(Players,fresh));
            }
            foreach(var f in Directory.GetFiles(temp,"*_SUB_*.sav")) File.Move(f,Path.Combine(Saves,Path.GetFileName(f)));
            File.Move(Path.Combine(temp,fresh+".sav"),Path.Combine(Saves,fresh+".sav"));
            Directory.Delete(temp,false);
            return name;
        }
    }
}
