using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StoryCoop.Update {
    internal enum Mode { Install, Undo, Repair, Current }
    internal sealed class Change {
        internal readonly string Name,Before,Number;
        internal readonly Asset After;
        internal Change(string path,string before,Asset after,int i){
            Name=path;Before=before;After=after;Number=i.ToString("D3");
        }
    }

    // Only the pinned ZIP and a short fixed list of launcher aliases / legacy signatures
    // can enter the file plan. No save, player identity, config directory or key is a target.
    internal sealed class Upgrade {
        internal const string Pending=@"SC-Updates\142-pending",Done=@"SC-Updates\142-installed";
        internal const string PlanFile=@"\changes.tsv";
        readonly Folder root;
        readonly Package pack;
        readonly GameSpec game;
        internal readonly string Label;
        internal readonly Mode Action;
        internal readonly Snapshot Preview;
        internal readonly bool NestedAtv;
        internal string Location {get{return root.Root;}}
        internal Upgrade(Package p,string folder,GameSpec spec){
            pack=p;game=spec;root=new Folder(folder);
            Check.That(!Directory.Exists(root.At(@"SC-Updates\130-pending")),Words.Interrupted+" (1.3.0)");
            Check.That(!Directory.Exists(root.At(@"SC-Updates\140-pending")),Words.Interrupted+" (1.4.0)");
            Check.That(!Directory.Exists(root.At(@"SC-Updates\141-pending")),Words.Interrupted+" (1.4.1)");
            bool pending=Directory.Exists(root.At(Pending)),done=Directory.Exists(root.At(Done));
            Check.That(!(pending&&done),Words.PlanError);
            if(pending||done){
                Load(pending?Pending:Done);
                Action=pending?Mode.Repair:Mode.Undo;
                Label=pending?Words.Interrupted:"StoryCoop 1.4.2";
            }else{
                string version=Detect();
                Label=version;
                Action=version=="StoryCoop 1.4.2"?Mode.Current:Mode.Install;
            }
            Preview=new Snapshot(root);
            NestedAtv=File.Exists(root.At(@"StoryCoop-ATV\StoryCoop.exe"));
        }
        static bool Earlier(FileVersionInfo ver){
            return ver.FileMajorPart==1&&(ver.FileMinorPart<4||
                ver.FileMinorPart==4&&ver.FileBuildPart<=1&&ver.FilePrivatePart==0);
        }
        string Detect(){
            var exe=root.At(Package.Main);
            Check.That(File.Exists(exe)&&File.Exists(root.At(Package.StampFile)),Words.BadFolder);
            if(Check.FileHash(exe)==pack.Content[Package.Main].Hash)return "StoryCoop 1.4.2";
            var ver=FileVersionInfo.GetVersionInfo(exe);
            Check.That(ver.FileMajorPart<1||Earlier(ver),Words.Newer);
            string engine=root.Hash(@"Payload\"+Package.Dll);
            Check.That(engine!="-"&&engine==root.Hash(Package.Bin+Package.Dll),Words.WrongMod);
            if(engine==game.Legacy)return "StoryCoop 1.1.x  /  b359";
            Check.That(engine==pack.Content[Package.Bin+Package.Dll].Hash&&
                File.ReadAllText(root.At(Package.StampFile))==Package.Stamp,Words.WrongMod);
            if(ver.FileMinorPart==4)return "StoryCoop 1.4."+ver.FileBuildPart+"  /  bg447";
            return ver.FileMinorPart==3?"StoryCoop 1.3.x  /  bg447":"StoryCoop ATV 1.2.x  /  bg447";
        }
        static void Closed(){
            foreach(var p in Process.GetProcessesByName("VotV-Win64-Shipping")){
                using(p)if(!p.HasExited)throw new IOException(Words.Close);
            }
        }
        FileStream Lock(){
            Closed();
            try{return new FileStream(root.At("launcher.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);}
            catch(IOException){throw new IOException(Words.Close);}
        }
        internal string Run(Action<int,string> progress){
            Check.That(Action!=Mode.Current,Words.Current);
            using(var guard=Lock()){
                Closed();progress(3,Words.Checking);
                var actual=new Upgrade(pack,Location,game);
                Check.That(actual.Action==Action&&actual.Label==Label,Words.Busy);
                if(Action==Mode.Repair){
                    Restore(Load(Pending),progress);
                    return "";
                }
                List<Change> plan;
                if(Action==Mode.Install){
                    game.Validate(root);
                    plan=Build();
                }else{
                    plan=Load(Done);ConfirmRestore(Done,plan);
                }
                var saves=actual.Preview;
                root.FreeSpace(saves.Size+(Action==Mode.Install?plan.Sum(c=>c.After.Data==null?0L:(long)c.After.Data.Length):0));
                progress(14,Words.BackingUp);
                saves.Save();
                if(Action==Mode.Undo){
                    Closed();root.MoveFolder(Done,Pending);
                    Restore(plan,progress);saves.Verify();return saves.PathName;
                }
                progress(28,Words.Preparing);
                Prepare(plan);
                try{
                    Closed();saves.Verify();
                    Apply(plan,progress);
                    progress(92,Words.Verifying);
                    foreach(var entry in plan)Check.That(root.Hash(entry.Name)==entry.After.Hash,Words.CopyError);
                    saves.Verify();
                    root.MoveFolder(Pending,Done);
                }catch(Exception first){
                    try{Restore(plan,progress);}
                    catch(Exception recovery){
                        throw new IOException(Words.Again+"\r\n"+first.Message+"\r\n"+recovery.Message);
                    }
                    throw new IOException(Words.Reverted+"\r\n"+first.Message);
                }
                return saves.PathName;
            }
        }
        internal List<Change> Build(){
            var plan=new List<Change>();
            foreach(string name in pack.Content.Keys.OrderBy(n=>n==Package.Main?2:Package.Aliases.Contains(n)?1:0).ThenBy(n=>n,StringComparer.Ordinal)){
                Asset asset=pack.Content[name];
                string old=root.Hash(name);
                if(Package.Aliases.Contains(name)){
                    if(old=="-")continue;
                    var ver=FileVersionInfo.GetVersionInfo(root.At(name));
                    Check.That(Earlier(ver),Words.Busy+"\r\n"+name);
                }
                if(asset.Data==null&&old!="-")Check.That(old==game.Signature,Words.WrongMod+"\r\n"+name);
                if(old!=asset.Hash)plan.Add(new Change(name,old,asset,plan.Count));
            }
            Check.That(plan.Count>0&&plan.Last().Name==Package.Main,Words.PlanError);
            return plan;
        }
        internal void Prepare(List<Change> plan){
            string staging=@"SC-Updates\staging-"+Folder.Unique();root.Fresh(staging);
            var log=new StringBuilder("StoryCoop/1.4.2/1\r\n");
            foreach(var c in plan){
                Check.That(root.Hash(c.Name)==c.Before,Words.Busy);
                if(c.After.Data!=null){
                    string output=staging+@"\new\"+c.Number;
                    root.Write(output,c.After.Data);
                    Check.That(root.Hash(output)==c.After.Hash,Words.CopyError);
                }
                log.AppendLine(c.Name+"\t"+c.Before+"\t"+c.After.Hash);
            }
            root.Write(staging+PlanFile,Check.Utf8.GetBytes(log.ToString()));
            root.MoveFolder(staging,Pending);
        }
        internal List<Change> Load(string path){
            var file=new FileInfo(root.At(path+PlanFile));
            Check.That(file.Exists&&file.Length<65536,Words.PlanError);
            var lines=File.ReadAllLines(file.FullName,Check.Utf8);
            Check.That(lines.Length>=2&&lines[0]=="StoryCoop/1.4.2/1",Words.PlanError);
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list=new List<Change>();
            foreach(string line in lines.Skip(1)){
                var row=line.Split('\t');
                Check.That(row.Length==3&&pack.Content.ContainsKey(row[0])&&names.Add(row[0])&&
                    Regex.IsMatch(row[1],@"\A(?:[a-f0-9]{64}|-)\z")&&row[2]==pack.Content[row[0]].Hash&&row[2]!=row[1],Words.PlanError);
                list.Add(new Change(row[0],row[1],pack.Content[row[0]],list.Count));
            }
            Check.That(list.Last().Name==Package.Main&&list.Last().Before!="-",Words.PlanError);
            return list;
        }
        internal void Apply(List<Change> plan,Action<int,string> progress){
            for(int i=0;i<plan.Count;i++){
                Change c=plan[i];progress(35+i*55/plan.Count,Words.Applying);
                Check.That(root.Hash(c.Name)==c.Before,Words.Busy+"\r\n"+c.Name);
                if(c.Before!="-"){
                    var old=Pending+@"\old\"+c.Number;
                    File.Move(root.At(c.Name),root.NewFile(old));
                    Check.That(root.Hash(old)==c.Before,Words.CopyError);
                }
                if(c.After.Data!=null){
                    File.Move(root.At(Pending+@"\new\"+c.Number),root.NewFile(c.Name));
                    Check.That(root.Hash(c.Name)==c.After.Hash,Words.CopyError);
                }
            }
        }
        void ConfirmRestore(string directory,List<Change> plan){
            foreach(var c in plan){
                string now=root.Hash(c.Name);
                if(now==c.Before)continue;
                Check.That(now=="-"||now==c.After.Hash,Words.Edited+"\r\n"+c.Name);
                if(c.Before!="-")Check.That(root.Hash(directory+@"\old\"+c.Number)==c.Before,Words.PlanError+"\r\n"+c.Name);
            }
        }
        internal void Restore(List<Change> plan,Action<int,string> progress){
            ConfirmRestore(Pending,plan);
            // The original launcher is restored last. Moves never replace an existing file.
            for(int i=0;i<plan.Count;i++){
                Change c=plan[i];progress(20+i*75/plan.Count,Words.Restoring);
                string now=root.Hash(c.Name);if(now==c.Before)continue;
                if(now!="-"){
                    Check.That(now==c.After.Hash,Words.Edited+"\r\n"+c.Name);
                    File.Move(root.At(c.Name),root.NewFile(Pending+@"\removed\"+c.Number));
                }
                if(c.Before!="-"){
                    string old=Pending+@"\old\"+c.Number;
                    Check.That(root.Hash(old)==c.Before,Words.PlanError);
                    File.Move(root.At(old),root.NewFile(c.Name));
                }
                Check.That(root.Hash(c.Name)==c.Before,Words.CopyError);
            }
            root.MoveFolder(Pending,@"SC-Updates\undone-"+Folder.Unique());
        }
    }
}
