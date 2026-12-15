using System;
using System.IO;
using System.Text;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;

namespace StoryCoop {
    internal sealed class Setup {
        public readonly string Root, Game, Bin;
        const string Stamp="StoryCoop/0.9.0n/bg447/ATV1";
        const string Index="56065b874f3bfc685e67b17e96cfcbbad9c55248";
        internal const string Shipping=@"VotV\Binaries\Win64\VotV-Win64-Shipping.exe";
        internal const string Pak=@"VotV\Content\Paks\VotV-WindowsNoEditor.pak";
        public Setup(string root) {
            Root=Path.GetFullPath(root);
            Game=Path.Combine(Root,"Game");
            Bin=Path.Combine(Game,@"VotV\Binaries\Win64");
        }
        public bool Installed {get{return File.Exists(Path.Combine(Game,"StoryCoop.install")) && File.Exists(Path.Combine(Game,Shipping)) && File.Exists(Path.Combine(Game,Pak));}}
        sealed class Entry {
            public string Name,Hash;
            public long Size;
        }
        static List<Entry> ReadManifest(string id) {
            var files=new List<Entry>();
#if TRIALS
            using(var sr=new StreamReader(TrialStage.Manifest(id),Encoding.UTF8)){
#else
            using(var sr=new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(id),Encoding.UTF8)){
#endif
                string s;
                while((s=sr.ReadLine())!=null) {
                    if(s.Length==0)continue;
                    string[] a=s.Split('|');
                    if(a.Length!=3||Path.IsPathRooted(a[2])||a[2].Contains("..")||a[2].Contains(":"))throw new InvalidDataException(id);
                    files.Add(new Entry{Hash=a[0],Size=long.Parse(a[1]),Name=a[2]});
                }
            }
            return files;
        }
        static string Hex(byte[] data){return BitConverter.ToString(data).Replace("-","").ToLowerInvariant();}
        static bool Valid(string f, Entry item,bool full) {
            var info=new FileInfo(f);
            if(!info.Exists||info.Length!=item.Size || (info.Attributes & FileAttributes.ReparsePoint)!=0)return false;
            using(var r=File.OpenRead(f)) {
                if(!full && item.Name==Pak) {
                    r.Seek(-180,SeekOrigin.End);
                    var b=new byte[20];return r.Read(b,0,20)==20 && Hex(b)==Index;
                }
                using(var sha=SHA256.Create())return Hex(sha.ComputeHash(r))==item.Hash;
            }
        }
        static void EnsureFolder(string path) {
            var d=new DirectoryInfo(path);
            for(var p=d;p!=null;p=p.Parent)if(p.Exists&&(p.Attributes & FileAttributes.ReparsePoint)!=0)
                throw new IOException(L.T("Выбери обычную папку без ссылок или перенаправлений.\n")+p.FullName);
            d.Create();
        }
        static void InstallFile(string origin,string dest,Entry item,Action<long> step,bool replace) {
            if(!File.Exists(origin)||new FileInfo(origin).Length!=item.Size)
                throw new InvalidDataException(L.T("Проверь комплект файлов версии 0.9.0n.\n")+item.Name);
            EnsureFolder(Path.GetDirectoryName(dest));
            string temp=dest+"."+Guid.NewGuid().ToString("N")+".part";
            try{
                using(var src=File.OpenRead(origin))
                using(var writer=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                using(var sha=SHA256.Create()) {
                    var b=new byte[1024*1024];int n;
                    while((n=src.Read(b,0,b.Length))>0){
                        sha.TransformBlock(b,0,n,null,0);
                        writer.Write(b,0,n);step(n);
                    }
                    sha.TransformFinalBlock(b,0,0);
                    if(Hex(sha.Hash)!=item.Hash)throw new InvalidDataException(L.T("Контрольная сумма отличается. Нужна оригинальная VotV 0.9.0n и полный комплект мода.\n")+item.Name);
                }
                if(replace && File.Exists(dest)){
                    string bak=dest+".before-"+DateTime.Now.Ticks;
                    File.Move(dest,bak);
                    try{File.Move(temp,dest);}
                    catch{if(!File.Exists(dest))File.Move(bak,dest);throw;}
                }else File.Move(temp,dest);
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        public void Prepare(string source, Action<string> report) {
            var plain=ReadManifest("base.txt");
            var releases=ReadManifest("mods.txt");
            string marker=Path.Combine(Game,"StoryCoop.install");
            if(!File.Exists(marker)){
                if(Directory.Exists(Game) && Directory.EnumerateFileSystemEntries(Game).Any())
                    throw new IOException(L.T("Папка Game уже занята. Распакуй комплект в отдельную пустую папку."));
                if(string.IsNullOrWhiteSpace(source)|| !Valid(Path.Combine(source,Shipping),plain.Single(x=>x.Name==Shipping),true)
                   || !Valid(Path.Combine(source,Pak),plain.Single(x=>x.Name==Pak),false))
                    throw new IOException(L.T("Выбери VotV.exe из оригинальной папки Voices of the Void 0.9.0n."));
                EnsureFolder(Game);
                File.WriteAllText(marker,Stamp);
            }
            if(File.ReadAllText(marker)!=Stamp)throw new InvalidDataException(L.T("Это папка другой установки. Распакуй комплект отдельно."));
            EnsureFolder(Game);
            report(L.T("Проверяю файлы игры…"));
            var needed=plain.Where(i=>!Valid(Path.Combine(Game,i.Name),i,false)).ToList();
            if(needed.Count>0) {
                if(string.IsNullOrWhiteSpace(source))throw new IOException(L.T("Укажи папку с VotV.exe, чтобы восстановить недостающие файлы."));
                long total=needed.Sum(i=>i.Size),done=0,percent=-1;
                var drive=new DriveInfo(Path.GetPathRoot(Game));
                if(drive.AvailableFreeSpace<total+300000000)throw new IOException(L.T("Освободи около 9 ГБ для отдельной копии игры."));
                foreach(var i in needed){
                    string dest=Path.Combine(Game,i.Name);
                    if(File.Exists(dest))throw new IOException(L.T("В папке Game изменён оригинальный файл. Перемести его в безопасное место и повтори запуск.\n")+i.Name);
                    InstallFile(Path.Combine(source,i.Name),dest,i,delegate(long n){
                        done+=n;
                        if(done*100/total!=percent){percent=done*100/total;report(L.T("Копирую и проверяю файлы игры   ")+percent+" %");}
                    },false);
                }
            }
            report(L.T("Проверяю Multivoid, UE4SS и StoryIcons…"));
            foreach(var i in releases){
#if TRIALS
                string sourceMod=Path.Combine(TrialStage.Original,"Payload",i.Name),target=Path.Combine(Bin,i.Name);
#else
                string sourceMod=Path.Combine(Root,"Payload",i.Name),target=Path.Combine(Bin,i.Name);
#endif
                if(!Valid(target,i,true)) InstallFile(sourceMod,target,i,delegate(long n){},true);
            }
        }
    }
}
