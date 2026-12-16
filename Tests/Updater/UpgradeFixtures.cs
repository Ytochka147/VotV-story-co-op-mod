using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using System.Collections;
using System.Collections.Generic;

namespace StoryCoop.Update {
    internal static class Fixtures {
        static void Assert(bool condition,string name){if(!condition)throw new Exception(name);}
        static void Expect(Action work,string reason){
            try{work();}catch(IOException){return;}catch(InvalidDataException){return;}
            throw new Exception("Expected refusal / "+reason);
        }
        static readonly Action<int,string> Quiet=delegate(int i,string message){};
        static readonly byte[] Legacy=Encoding.UTF8.GetBytes("fixture old engine"),
            Sig=Encoding.UTF8.GetBytes("fixture old signature"),App=File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"TestLegacyLauncher.exe"));
        // Synthetic VCPI v1 envelope. One inventory record, no equipment, a v3 pose trailer.
        static byte[] Player(float x,float y,float z){
            using(var buf=new MemoryStream())using(var w=new BinaryWriter(buf)){
                w.Write((byte)3);w.Write(1);
                const string item="fixture_battery_C",key="test-item";
                w.Write(item.Length);w.Write(Encoding.Unicode.GetBytes(item));
                foreach(float n in new float[]{0,0,0,1,1,2,3,1,1,1})w.Write(n);
                w.Write(key.Length);w.Write(Encoding.Unicode.GetBytes(key));
                for(int i=0;i<11;i++)w.Write(0); // ten record groups and the signal array
                w.Write(0);w.Write(0);w.Write((byte)0);w.Write((byte)1);
                w.Write(x);w.Write(y);w.Write(z);w.Write(115f);
                var b=buf.ToArray();ulong fnv=1469598103934665603UL;
                foreach(byte n in b)fnv=unchecked((fnv^n)*1099511628211UL);
                return Encoding.UTF8.GetBytes("{\"magic\":\"VCPI\",\"ver\":1,\"fnv\":\""+fnv.ToString("x16")+
                    "\",\"nick\":\"fixture\",\"lastSeen\":0,\"blob\":\""+BitConverter.ToString(b).Replace("-","").ToLowerInvariant()+"\"}\n");
            }
        }
        static readonly byte[] Profile=Player(260f,-180f,24f);
        const string World=@"Profile\Saved\SaveGames\s_Pine.sav";
        const string Sub=@"Profile\Saved\SaveGames\s_Pine_SUB_2.sav";
        const string Guest=Package.Players+@"\s_Pine\0123456789abcdef0123456789abcdef.json";
        const string Key=Package.Bin+@"Mods\Multivoid\multivoid_identity.key";
        static Package pkg;
        static GameSpec spec;
        static void StringField(BinaryWriter w,string s){w.Write(s.Length+1);w.Write(Encoding.ASCII.GetBytes(s+"\0"));}
        static byte[] WorldFile(){
            using(var f=new MemoryStream())using(var w=new BinaryWriter(f)){
                w.Write(0x53415647);w.Write(new byte[18]);StringField(w,"UE4");w.Write(0);w.Write(0);
                StringField(w,"/Game/main/saveSlot.saveSlot_C");
                StringField(w,"savedtime");StringField(w,"StructProperty");
                w.Write(12);w.Write(0);StringField(w,"IntVector");w.Write(new byte[16]);w.Write((byte)0);
                w.Write(17);w.Write(3);w.Write(19);StringField(w,"None");w.Write(0);return f.ToArray();
            }
        }
        static void Game(Folder f,string file,byte[] content){
            spec.Files[file]=Check.Bytes(content)+"|"+content.Length;
            f.Write(@"Game\"+file,content);
        }
        static Folder Seed(string path,bool atv,bool host,byte[] previous=null){
            Directory.CreateDirectory(path);var f=new Folder(path);
            byte[] tiny=new byte[220];for(int i=0;i<20;i++)tiny[40+i]=Convert.ToByte(spec.Footer.Substring(i*2,2),16);
            Game(f,GameSpec.Pak,tiny);Game(f,GameSpec.Shipping,new byte[]{9,8});Game(f,"VotV.exe",new byte[]{7,6});
            f.Write(Package.Main,previous??App);
            if(atv)f.Write("StoryCoop_1.2.1.exe",App);
            f.Write(Package.StampFile,Check.Utf8.GetBytes(atv?Package.Stamp:"StoryCoop/0.9.0n/b359"));
            foreach(string prefix in new[]{"Payload\\",Package.Bin}){
                f.Write(prefix+Package.Dll,atv?pkg.Content[Package.Bin+Package.Dll].Data:Legacy);
                if(!atv)f.Write(prefix+Package.Dll+".sig",Sig);
                f.Write(prefix+@"Mods\mods.txt",new byte[]{1,2});
            }
            f.Write(Key,new byte[]{9,3,7,5});
            f.Write(Package.Bin+@"Mods\Multivoid\custom.ini",new byte[]{9,8,7});
            f.Write(@"Profile\Saved\Config\WindowsNoEditor\GameUserSettings.ini",new byte[]{2,3});
            f.Write(@"Profile\Saved\SaveGames\data.sav",new byte[]{4,5});
            f.Write(@"Backups\20250101-original\SaveGames\s_Pine.sav",WorldFile());
            f.Write("language.txt",Check.Utf8.GetBytes("uk_UA"));
            f.Write("preferences.txt",Check.Utf8.GetBytes("Pilot"));
            if(host){
                f.Write(World,WorldFile());f.Write(Sub,new byte[]{2,4,8});f.Write(Guest,Profile);
                f.Write(Guest+".bak",new byte[]{3,4,5});f.Write(@"Profile\Saved\SaveGames\s_Hill.sav",WorldFile());
            }
            return f;
        }
        static Upgrade Get(Folder f){return new Upgrade(pkg,f.Root,spec);}
        static void VerifyLauncher(Folder f,string backup){
            // Exercise the real compiled launcher's discovery and restore path with generated GVAS fixtures.
            var assembly=Assembly.Load(File.ReadAllBytes(f.At(Package.Main)));
            var point=Activator.CreateInstance(assembly.GetType("StoryCoop.PositionTracker+Point",true),new object[]{250f,-178f,28f});
            var revise=assembly.GetType("StoryCoop.GuestFix",true).GetMethod("Revise",BindingFlags.NonPublic|BindingFlags.Static);
            var revised=(byte[])revise.Invoke(null,new object[]{File.ReadAllBytes(f.At(Guest)),point});
            Assert(revised!=null&&revised.SequenceEqual(Player(250f,-178f,28f))&&File.ReadAllBytes(f.At(Guest)).SequenceEqual(Profile),"VCPI profile");
            Console.WriteLine("OK / published launcher accepts guest pose and checksum, inventory and yaw unchanged");
            var t=assembly.GetType("StoryCoop.Worlds",true);
            var view=Activator.CreateInstance(t,new object[]{f.Root});
            var slots=(string[])t.GetMethod("List").Invoke(view,null);
            Assert(slots.Length==2&&slots.Contains("Pine")&&slots.Contains("Hill"),"world visibility");
            var entries=(IEnumerable)t.GetMethod("Archive",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).Invoke(view,null);
            Assert(entries.Cast<object>().Any(o=>(string)o.GetType().GetField("FilePath").GetValue(o)==f.At(backup+@"\SaveGames\s_Pine.sav")),"restore point visibility");
            string chosen=(string)t.GetMethod("Import").Invoke(view,new object[]{f.At(backup+@"\SaveGames\s_Pine.sav")});
            Assert(chosen=="Pine_2"&&f.Hash(Sub.Replace("Pine","Pine_2"))==f.Hash(Sub)&&
                f.Hash(Guest.Replace("Pine","Pine_2"))==f.Hash(Guest),"restore did not copy world, sublevel and profile");
        }
        static void Test(string folder){
            var a=Seed(Path.Combine(folder,"мод 1.1"),false,true);
            var child=Seed(Path.Combine(a.Root,"StoryCoop-ATV"),true,false);
            var job=Get(a);Assert(job.NestedAtv&&job.Preview.Worlds==2&&job.Preview.Profiles==1,"selected parent");
            var keep=new[]{World,Sub,Guest,Guest+".bak",Key,@"Profile\Saved\SaveGames\data.sav",
                @"Profile\Saved\Config\WindowsNoEditor\GameUserSettings.ini","preferences.txt","language.txt",
                Package.Bin+@"Mods\Multivoid\custom.ini",@"Backups\20250101-original\SaveGames\s_Pine.sav"};
            var hashes=keep.ToDictionary(path=>path,path=>a.Hash(path));
            using(var l=new FileStream(a.At("launcher.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
                Expect(()=>job.Run(Quiet),"open launcher");
            Assert(!Directory.Exists(a.At(Upgrade.Pending)),"lock changed install");
            string backup=job.Run(Quiet);
            Assert(hashes.All(kv=>a.Hash(kv.Key)==kv.Value),"original data changed");
            Assert(a.Hash(backup+@"\SaveGames\s_Pine.sav")==hashes[World]&&a.Hash(backup+@"\SaveGames\s_Pine_SUB_2.sav")==hashes[Sub],"save copy");
            Assert(a.Hash(backup+@"\coop_players\s_Pine\"+Path.GetFileName(Guest))==hashes[Guest],"guest copy");
            Assert(!Directory.GetFiles(a.At(backup),"*.key",SearchOption.AllDirectories).Any(),"identity copied");
            Assert(a.Hash(Package.Bin+Package.Dll+".sig")=="-"&&a.Hash(@"Payload\"+Package.Dll+".sig")=="-","old signature");
            Assert(pkg.Content.Where(e=>!Package.Aliases.Contains(e.Key)).All(e=>a.Hash(e.Key)==e.Value.Hash),"release mismatch");
            Assert(child.Hash(Package.Main)==Check.Bytes(App)&&Get(a).Action==Mode.Undo,"wrong installation");
            Expect(()=>job.Run(Quiet),"repeated install");
            VerifyLauncher(a,backup);
            Console.WriteLine("OK / b359 host, original files intact, two worlds, child install isolated, real 1.4.2 list and restore");
            File.AppendAllText(a.At(Sub),"later");var changed=a.Hash(Sub);
            string undo=Get(a).Run(Quiet);
            Assert(undo!=backup&&a.Hash(undo+@"\SaveGames\s_Pine_SUB_2.sav")==changed&&a.Hash(Sub)==changed,"lost progress on rollback");
            Assert(a.Hash(Package.Main)==Check.Bytes(App)&&a.Hash(Package.Bin+Package.Dll+".sig")==Check.Bytes(Sig)&&
                a.Hash(Package.Bin+Package.Dll)==Check.Bytes(Legacy)&&a.Hash(Key)==hashes[Key],"rollback");
            Assert(Get(a).Action==Mode.Install,"not reusable");
            Console.WriteLine("OK / rollback retains later saves, earlier snapshot and matching legacy signature");
            var guest=Get(child);Assert(guest.Preview.Worlds==0&&guest.Action==Mode.Install,"guest");
            guest.Run(Quiet);Assert(child.Hash(Key)==hashes[Key]&&Get(child).Action==Mode.Undo,"guest key");
            Assert(child.Hash("StoryCoop_1.2.1.exe")==pkg.Content[Package.Main].Hash,"alias launcher");
            File.AppendAllText(child.At(@"Payload\Mods\mods.txt"),"custom");
            Expect(()=>Get(child).Run(Quiet),"modified file");
            Assert(child.Hash(Package.Main)==pkg.Content[Package.Main].Hash,"partial undo");
            Console.WriteLine("OK / ATV guest-only profile, local identity, rollback protects later mod edits");
            foreach(string version in new[]{"140","141"}){
            string label=version=="140"?"1.4.0":"1.4.1";
            var before=version=="140"?App:File.ReadAllBytes(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"TestLegacy141.exe"));
            var old=Seed(Path.Combine(folder,"shared"+version),true,true,before);
            string picture=@"SharedAssets\posters\a.png",stale=@"GuestCache\example\tv\old.mp4";
            old.Write(picture,new byte[]{77});old.Write(stale,new byte[]{33});
            string journal=@"SC-Updates\"+version+@"-installed\changes.tsv";
            old.Write(journal,new byte[]{9,9});
            string guest2=Package.Players+@"\s_Pine\22222222222222222222222222222222.json";
            string guest3=Package.Players+@"\s_Pine\33333333333333333333333333333333.json";
            old.Write(guest2,Player(-182f,80f,20f));old.Write(guest3,Player(91f,12f,78f));
            var original=new[]{World,Sub,Guest,guest2,guest3,Key,picture,stale,journal,@"Profile\Saved\SaveGames\data.sav"}.ToDictionary(path=>path,path=>old.Hash(path));
            var patch=Get(old);
            Assert(patch.Label.Contains(label)&&patch.Action==Mode.Install,label+" upgrade offered");
            patch.Run(Quiet);
            Assert(Get(old).Action==Mode.Undo&&original.All(kv=>old.Hash(kv.Key)==kv.Value),"shared content preserved");
            Get(old).Run(Quiet);
            Assert(Get(old).Action==Mode.Install&&original.All(kv=>old.Hash(kv.Key)==kv.Value),"shared content after undo");
            Assert(old.Hash(Package.Main)==Check.Bytes(before),"exact previous executable");
            old.Fresh(@"SC-Updates\"+version+"-pending");
            Expect(()=>Get(old),"unfinished earlier update");
            Console.WriteLine("OK / three profiles, shared library and cache preserved on "+label+" update and undo, unfinished update refused");
            }
            Failures(folder);
        }
        static void Failures(string folder){
            var a=Seed(Path.Combine(folder,"recovery"),false,true);
            var job=Get(a);string original=a.Hash(World);bool injected=false;
            try{
                job.Run(delegate(int n,string s){
                    if(!injected&&n>48&&s==Words.Applying){injected=true;throw new IOException("test interruption");}
                });
            }catch(IOException){}
            Assert(injected&&Get(a).Action==Mode.Install&&a.Hash(World)==original&&a.Hash(Package.Main)==Check.Bytes(App),"automatic rollback");
            var plan=job.Build();job.Prepare(plan);
            var item=plan.First(c=>c.Before!="-");
            File.Move(a.At(item.Name),a.NewFile(Upgrade.Pending+@"\old\"+item.Number));
            Assert(Get(a).Action==Mode.Repair,"pending update");Get(a).Run(Quiet);
            Assert(a.Hash(item.Name)==item.Before&&a.Hash(World)==original,"interrupted move");
            spec.Files[GameSpec.Shipping]=new string('f',64)+"|2";
            Expect(()=>Get(a).Run(Quiet),"different game version");
            Assert(a.Hash(Package.Main)==Check.Bytes(App),"wrong-game modification");
            var changed=Seed(Path.Combine(folder,"save-race"),false,true);
            // Progress percentages can repeat during rollback. Inject exactly one write per phase.
            bool afterSnapshot=false,onRollback=false;
            byte[] before=File.ReadAllBytes(changed.At(Sub));
            byte[] newer=before.Concat(new byte[]{1,2,3}).ToArray();
            byte[] newest=newer.Concat(new byte[]{4,5,6}).ToArray();
            try{
                Get(changed).Run(delegate(int n,string s){
                    if(!afterSnapshot&&s==Words.Preparing){
                        afterSnapshot=true;File.WriteAllBytes(changed.At(Sub),newer);
                    }else if(!onRollback&&s==Words.Restoring){
                        Assert(File.ReadAllBytes(changed.At(Sub)).SequenceEqual(newer),"first change lost");
                        onRollback=true;File.WriteAllBytes(changed.At(Sub),newest);
                    }
                });
                throw new Exception("save change not detected");
            }catch(IOException e){Assert(e.Message.Contains(Words.SaveChanged),"unexpected failure "+e.Message);}
            Assert(afterSnapshot&&onRollback,"race injection did not run");
            Assert(Get(changed).Action==Mode.Install&&changed.Hash(Package.Main)==Check.Bytes(App),"launcher not restored");
            Assert(File.ReadAllBytes(changed.At(Sub)).SequenceEqual(newest),"last write lost");
            string copy=Directory.GetDirectories(changed.At("Backups"),"*-SC142-*").Single();
            Assert(File.ReadAllBytes(Path.Combine(copy,@"SaveGames\s_Pine_SUB_2.sav")).SequenceEqual(before),"snapshot changed");
            Console.WriteLine("OK / two concurrent progress changes retained byte for byte, update stopped, original snapshot retained");
            var dirty=Seed(Path.Combine(folder,"refuse"),false,true);
            dirty.Fresh(Upgrade.Pending);
            dirty.Write(Upgrade.Pending+Upgrade.PlanFile,Check.Utf8.GetBytes("StoryCoop/1.4.2/1\r\n"+World+"\t-\t"+original+"\r\n"));
            Expect(()=>Get(dirty),"illegal target");
            Assert(dirty.Hash(World)==original,"invalid journal");
            Expect(()=>new Package(new MemoryStream(new byte[5])),"truncated ZIP");
            Console.WriteLine("OK / lock refusal, partial update, crash recovery, wrong game, edited plan and truncated archive");
        }
        [STAThread] public static int Main(){
            string folder=Path.Combine(Path.GetTempPath(),"sc142-"+Folder.Unique());
            if(Directory.Exists(folder))return 1;
            Directory.CreateDirectory(folder);
            try{
                pkg=Package.Load();spec=new GameSpec(pkg){Legacy=Check.Bytes(Legacy),Signature=Check.Bytes(Sig)};
                spec.Files.Clear();
                for(int i=0;i<3;i++){
                    Words.Language=i;
                    foreach(var p in typeof(Words).GetProperties(BindingFlags.Static|BindingFlags.NonPublic))
                        Assert(!String.IsNullOrWhiteSpace((string)p.GetValue(null,null)),p.Name);
                }
                using(var window=new Window())Assert(window.Controls.Count>=10,"updater UI");
                Console.WriteLine("OK / updater window and RU EN UK text");
                Test(folder);return 0;
            }catch(Exception e){Console.Error.WriteLine(e);return 1;}
            finally{
                if(Directory.Exists(folder)&&Path.GetDirectoryName(Path.GetFullPath(folder))==Path.GetTempPath().TrimEnd('\\')&&
                    Path.GetFileName(folder).StartsWith("sc142-"))Directory.Delete(folder,true);
            }
        }
    }
}
