using System;
using System.IO;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace StoryCoop {
    internal static class TrialStage {
        public static string Original;
        public static Stream Manifest(string id){
            if(id!="base.txt"&&id!="mods.txt")throw new InvalidDataException(id);
            return File.OpenRead(Path.Combine(Original,"Source",id));
        }
    }

    internal static class LocalTrials {
        static volatile bool cancel;
        static string lab,run,world;
        static bool parked,capture;
        static string T(string ru,string en,string uk){return new[]{ru,en,uk}[L.Index];}
        static void Check(bool valid,string context){if(!valid)throw new InvalidDataException(context);}
        static string Pick(string dir,string title,string mask){
            using(var dlg=new OpenFileDialog{InitialDirectory=dir,Title=title,Filter=mask,RestoreDirectory=true}){
                if(dlg.ShowDialog()!=DialogResult.OK)throw new OperationCanceledException();
                return Path.GetFullPath(dlg.FileName);
            }
        }
        static void Plain(string path){
            for(var p=new DirectoryInfo(path);p!=null;p=p.Parent)
                if(p.Exists&&(p.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException(p.FullName);
        }
        static void CheckRiders(Trial test,string head){
            var v=new Verdict(test){GuestReady=true,WorldReady=true};
            string state=head+"atv-passenger: STATE ";
            string a=state+"2-client-boards host occupant=0 passenger=1 mineSitting=1 mineAttached=1";
            string b=a.Replace("boards host","boards client");
            v.Take(1,a);v.Take(2,a);
            Check(v.RideInView==0,"ATV requires distinct observers");
            v.Take(2,b);
            Check(v.RideInView==(test.IsLive?1:0)&&!v.Complete,"ATV guest photo only");
            v.Take(1,state+"4-host-off host occupant=255 passenger=1 mineSitting=0 mineAttached=0");
            Check(v.RideInView==0,"ATV clear guest shot on dismount");
            string c=state+"7-host-boards client occupant=1 passenger=0 mineSitting=1 mineAttached=1";
            v.Take(2,c);v.Take(1,c.Replace("boards client","boards host").Replace("mineSitting=1","mineSitting=0"));
            Check(v.RideInView==0,"ATV table alone cannot trigger a shot");
            v.Take(1,c.Replace("boards client","boards host"));
            Check(v.RideInView==(test.IsLive?2:0)&&!v.Complete,"ATV host photo only");
            v.Stop="FAIL";Check(v.RideInView==0,"ATV stop ends photos");
        }
        static void CheckSeating(Trial test,Verdict v,string head){
            string cls="prop_sit"+test.SeatKind+"_C";
            string check="[Lua] [StorySeat] check "+cls.ToLowerInvariant()+" samples=8 pose=1 collision=0 drift_mm=3";
            v.Take(1,head+"rig: VERDICT "+test.Tag+" PASS");v.Take(2,head+"rig: VERDICT "+test.Tag+" PASS");
            Check(!v.Complete&&v.Passed==0,test.Id);
            v.Take(2,head+"[SIT] client: SEATED on "+cls);
            v.Take(1,head+"chair_seat: HOST slot 1 sits on chair eid=123 seat 2");
            v.Take(1,head+"puppet_seat: slot 1 seated on chair:123 (attached)");
            foreach(int sec in new[]{46,48})v.Take(1,head+"[SIT] host t="+sec+": client body (0,1,2) seatPose 1");
            Check(v.SeatInView,"capture while seated");
            v.Take(2,head+"[SIT] client: unsit ran=1");
            Check(!v.SeatInView,"exclude standing frame");
            v.Take(1,head+"chair_seat: HOST slot 1 got up from chair eid=123");
            v.Take(1,head+"puppet_seat: slot 1 released (detached)");
            foreach(int sec in new[]{76,78})v.Take(1,head+"[SIT] host t="+sec+": client body (0,1,2) seatPose 0");
            Check(!v.Complete,test.Id+" missing collision checks");
            v.Guard(check);v.Guard("[Lua] [StorySeat] released");Check(v.Complete,test.Id+" exit");
            foreach(string bad in new[]{check.Replace("pose=1","pose=0"),check.Replace("collision=0","collision=1"),check.Replace("mm=3","mm=51")}){
                var fail=new Verdict(test);fail.Guard(bad);Check(fail.Stop=="FAIL",test.Id);
            }
            var bug=new Verdict(test);
            bug.Take(1,head+"chair_seat: HOST slot 1 sits on chair eid=123 seat 2");
            bug.Take(1,head+"puppet_seat: slot 1 seated on chair:123 (attached)");
            bug.Take(2,head+"[SIT] client: SEATED on "+cls);
            bug.Take(1,head+"[SIT] host t=48: client body (0,1,2) seatPose 0");
            Check(bug.Stop=="FAIL",test.Id+" host standing while guest sits");
        }
        static void CheckCrate(Trial test,string head){
            const string pass="crowbar: PASS ";
            string control="1: the host's own crowbar broke its target (4 strikes ran)";
            string host="2: the client's crowbar broke the target on the host (client says: gone after 3 strikes)";
            string guest="2: the client's crowbar broke its copy of the target (3 strikes ran)";
            const string health="health=50.0 unbreakable=0 resistance=1.00";
            foreach(string k in new[]{"ok","still","missing","zero","wrong","guest","chat","noTool","noBefore","unstable"}){
                var obs=new Verdict(test);
                obs.Take(1,head+pass+"1: the target class is loaded: "+(k=="wrong"?"prop_snack_beer_C":test.CrateClass));
                if(k!="noTool")obs.Take(1,head+pass+"1: the host holds a crowbar");
                if(k!="noBefore")obs.Take(1,head+"crowbar: before first strike "+health);
                obs.Take(1,head+"crowbar: aim 1 sight=target range_cm=137");
                obs.Take(1,head+"crowbar: aim 2 sight=blocked range_cm=136");
                Check(obs.HostStriking==(k!="wrong"&&k!="noTool"&&k!="noBefore"),"host photo prerequisites");
                if(k!="missing")obs.Take(k=="guest"?2:1,head+(k=="chat"?"chat: ":"")+"crowbar: host control end "+(k=="still"?health:"gone"));
                obs.Take(1,head+(k=="still"||k=="unstable"?"crowbar: FAIL ":pass)+(k=="zero"?control.Replace("(4 ","(0 "):control));
                string expected=k=="ok"?"BROKEN":k=="still"?"STILL_PRESENT":"UNKNOWN";
                Check(!obs.HostStriking&&obs.HostControl==expected&&!obs.Complete,"host result "+k);
                if(k=="ok"){
                    obs.Take(2,head+"crowbar: FAIL 2: missed");
                    Check(obs.HostControl=="BROKEN"&&obs.Stop=="FAIL"&&obs.CrateDetail.Contains("firstRangeCm=137  aimTarget=1  aimBlocked=1"),"host result survives guest failure");
                }
            }
            // Real Lab4 control failure. Both stages still report their own counts.
            var stalled=new Verdict(test){GuestReady=true,WorldReady=true};
            stalled.Take(1,head+pass+"1: the target class is loaded: "+test.CrateClass);
            stalled.Take(1,head+pass+"1: the host holds a crowbar");
            stalled.Take(1,"[12:00:00] [WARN ] crowbar: FAIL "+control.Replace("(4 ","(40 "));
            Check(stalled.Stop=="FAIL"&&stalled.WaitForCratePeers&&!stalled.Complete&&
                stalled.HostControl=="UNKNOWN"&&stalled.ControlAttempts==40&&stalled.ControlHits==0&&stalled.GuestAttempts==-1,"keep failed control");
            stalled.Take(2,head+pass+"2: the client holds a crowbar");
            stalled.Take(2,head+"chat: crowbar: strike 1: gone");
            Check(!stalled.GuestStriking,"chat is not a strike");
            stalled.Take(2,head+"crowbar: strike 1: health=50.0 unbreakable=0 resistance=1.00");
            Check(stalled.GuestStriking,"capture guest during the drill");
            stalled.Take(2,head+pass+guest);
            stalled.Take(1,head+pass+host);
            stalled.Take(1,head+"crowbar: DONE fails=1");
            Check(stalled.WaitForCratePeers&&stalled.GuestAttempts==3&&stalled.HostReport==3&&stalled.GuestHits==3,"wait for guest DONE");
            stalled.Take(2,head+"crowbar: DONE fails=0");
            Check(stalled.Stop=="FAIL"&&!stalled.Complete&&!stalled.WaitForCratePeers&&
                stalled.CrateDetail.Contains("controlAttempts=40  guestAttempts=3"),"guest success cannot clear control failure");
            var standing=new Verdict(test);
            standing.Take(2,head+"crowbar: FAIL "+guest.Replace("(3 ","(40 "));
            Check(standing.WaitForCratePeers&&standing.GuestAttempts==40&&standing.GuestHits==0,"attempts are not breaks");
            standing.Take(2,head+"crowbar: DONE fails=1");
            standing.Take(1,head+"crowbar: DONE fails=1");
            Check(!standing.WaitForCratePeers&&!standing.Complete&&standing.Stop=="FAIL","both failures end the run");
            var noSpawn=new Verdict(test);
            noSpawn.Take(1,head+"crowbar: FAIL 2: the host spawned the client's target ()");
            Check(!noSpawn.WaitForCratePeers&&noSpawn.Stop=="FAIL","no target, no peer stage");
            foreach(string k in new[]{"ok","fallback","noGuest","chat","zero","mismatch","over","error","missingControl","wrongTool","unfinished","world","partialWorld"}){
                var v=new Verdict(test){GuestReady=true,WorldReady=true};
                v.Take(1,head+pass+"1: the target class is loaded: "+(k=="fallback"?"prop_snack_beer_C":test.CrateClass.ToLowerInvariant()));
                v.Take(1,head+pass+"1: the host holds a crowbar");
                if(k!="missingControl")v.Take(1,head+pass+control);
                if(k!="wrongTool")v.Take(2,head+pass+"2: the client holds a crowbar");
                if(k!="noGuest")v.Take(2,head+(k=="chat"?"chat: ":"")+pass+guest.Replace("(3 ",k=="zero"?"(0 ":k=="over"?"(41 ":"(3 "));
                v.Take(1,head+pass+host.Replace("after 3 ",k=="mismatch"?"after 7 ":k=="over"?"after 41 ":"after 3 "));
                if(k=="world"||k=="partialWorld")v.Take(2,head+pass+"3: the client's crowbar broke its copy of a save-loaded prop (eid 245, 2 strikes ran)");
                if(k=="world")v.Take(1,head+pass+"3: the client's crowbar broke a save-loaded prop on the host (client says: test|gone after 2 strikes, eid 245)");
                if(k=="error")v.Take(2,head+"crowbar: FAIL 2: missed");
                v.Take(2,head+"crowbar: DONE fails=0");
                Check(!v.Complete,test.Id+" host unfinished");
                if(k!="unfinished")v.Take(1,head+"crowbar: DONE fails=0");
                Check(v.Complete==(k=="ok"||k=="world"),test.Id+" "+k);
                if(k=="error")Check(v.Stop=="FAIL",test.Id+" failed strike");
                if(k=="ok"){
                    v.Take(2,head+"crowbar: DONE fails=1");
                    Check(v.Stop=="FAIL"&&!v.Complete,test.Id+" late failure");
                }
            }
        }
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
        static void GroupCheck(string temp){
            string root=Path.Combine(temp,"four");Check(!Directory.Exists(root),"group fixture");
            var worlds=new Worlds(root);
            Directory.CreateDirectory(worlds.Saves);
            try{
                File.WriteAllBytes(worlds.WorldFile("Pine"),WorldFile());
                var host=new Session{Root=root,Nick="Pilot",Slot="Pine",Mode=Route.Continue,Seats=4};
                Directory.CreateDirectory(host.Bin);
                var env=host.Prepare().EnvironmentVariables;
                Check(env["VOTVCOOP_NET_MAX_PLAYERS"]=="4"&&env["VOTVCOOP_NET_LOBBY_PASSWORD"]==host.Secret&&
                    env["VOTVCOOP_NET_LOBBY_LOCKED"]=="1"&&env["VOTVCOOP_NET_TOPOLOGY"]=="lan","group host");
                string code=new Invitation{Address="127.0.0.1",HostKey="gen:"+new string('a',64),Secret=host.Secret,HostRest=true,Content=true}.Encode();
                string path=Path.Combine(worlds.Players,"s_Pine");Directory.CreateDirectory(path);
                for(int i=1;i<=3;i++){
                    var inv=Invitation.Decode(code);
                    var guest=new Session{Root=Path.Combine(root,"Player"+i),Mode=Route.Join,Invite=inv,Nick="Guest"+i};
                    var join=guest.Prepare().EnvironmentVariables;
                    Check(inv.Content&&inv.HostRest&&join["VOTVCOOP_NET_JOIN_PASSWORD"]==host.Secret&&
                          join["VOTVCOOP_NET_PEER"]=="127.0.0.1"&&join["VOTVCOOP_JOIN_AT_HOST"]=="0","one invitation");
                    File.WriteAllText(Path.Combine(path,i.ToString("x32")+".json"),"synthetic profile "+i);
                }
                Action<string> note=delegate(string body){
                    File.AppendAllText(host.Log,"[09:12:34] [INFO ] "+body+"\n",new UTF8Encoding(false));host.ReadLog();
                };
                note("net: session started role=host topology=lan");
                note("player_limit: this server seats 4 player(s) (net.max_players)");
                note("rig: READY hosting");
                foreach(int i in new[]{3,1,2,2}){
                    note("net: peer slot "+i+" CONNECTED (host, h=0x00)");
                    note("player_inventory: sent slot "+i+" guid="+i.ToString("x32")+" its per-player inventory (200-byte blob)");
                    note("rig: READY peer-world-ready slot="+i);
                }
                Check(host.Peers==3&&host.Connected&&host.EffectiveSeats==4&&!host.CanAdjustDuoPose,"three independent peers");
                note("puppet_seat: slot 1 seated on ATV (attached)");
                note("puppet_seat: slot 2 seated on chair:8 (attached)");
                note("net: peer slot 2 closed (oldState=1 end=2)");
                note("net: peer slot 2 closed (oldState=1 end=2)");
                note("chat: rig: READY peer-world-ready slot=2");
                note("rig: READY peer-world-ready slot=0");note("rig: READY peer-world-ready slot=21");
                Check(host.Peers==2&&host.Connected&&host.Ride.Admitted&&host.Ride.PeerSeated&&!host.Ride.Expired,"independent disconnect");
                note("puppet_seat: slot 1 released (detached)");
                Check(!host.Ride.PeerSeated,"independent release");
                note("net: peer slot 2 CONNECTED (host, h=0x02)");
                note("rig: READY peer-world-ready slot=2");
                note("player_inventory: the host's world was saved to 's_Pine' -- 3 changed profile(s) cut to disk");
                Check(host.Peers==3&&host.SaveCount==1&&host.Positions.SavedPoint==null,"rejoin and safe save");
                worlds.Checkpoint("Pine");
                string restored=worlds.Import(worlds.Archive().Single().FilePath);
                Check(restored=="Pine_2","restore separate world");
                for(int i=1;i<=3;i++)Check(File.ReadAllText(Path.Combine(worlds.Players,"s_"+restored,i.ToString("x32")+".json"))=="synthetic profile "+i,"restore group profiles");
                note("player_limit: this server seats 2 player(s) (net.max_players)");
                Check(host.EffectiveSeats==2&&!host.CanAdjustDuoPose&&host.Peers==3,"lower limit must not remove peers");
                note("net: session ended");
                Check(!host.Connected&&!host.Ride.Admitted&&host.Peers==0,"disconnect cleanup");
                var duo=new Session{Root=root,Mode=Route.Continue,Nick="Duo",Slot="Pine"};
                Check(duo.Prepare().EnvironmentVariables["VOTVCOOP_NET_MAX_PLAYERS"]=="2"&&duo.CanAdjustDuoPose,"duo retained");
                duo.Seats=3;bool refused=false;
                try{duo.Prepare();}catch(InvalidDataException){refused=true;}
                Check(refused,"unsupported token would silently fall back to two");
                Console.WriteLine("OK / four seats, one private code, three guest profiles, rejoin, save and restore, duo retained");
            }finally{
                if(Path.GetDirectoryName(Path.GetFullPath(root))==Path.GetFullPath(temp))Directory.Delete(root,true);
            }
        }
        static void GroupEvidence(){
            var v=new Verdict(Trial.Group);
            const string prefix="[12:00:00] [INFO ] ";
            Action<string> host=body=>v.Take(1,prefix+body);
            Action<int,int> profile=(slot,id)=>host("player_inventory: sent slot "+slot+" guid="+id.ToString("x32")+" its per-player inventory (200-byte blob)");
            host("identity: ready dial=gen:"+new string('a',64));
            host("net: host listening on port "+Invitation.Port);
            host("player_limit: this server seats 4 player(s) (net.max_players)");
            host("rig: READY hosting");
            for(int i=1;i<=3;i++){
                host("rig: READY peer-world-ready slot="+i);
                v.Take(2,prefix+"rig: READY joined");profile(i,1);
            }
            Check(!v.GroupReady&&v.Clients==1&&v.UniqueProfiles==1,"one process is not three");
            v.Take(3,prefix+"rig: READY joined");v.Take(4,prefix+"chat: rig: READY joined");
            profile(2,2);
            Check(v.Clients==2&&!v.GroupReady,"ignore chat");
            v.Take(4,prefix+"rig: READY joined");
            Check(!v.GroupReady,"duplicate identity");
            profile(3,3);
            Check(v.GroupReady,"four concurrent players");
            host("player_limit: this server seats 2 player(s) (net.max_players)");
            Check(!v.GroupReady,"wrong server capacity");
            host("player_limit: this server seats 4 player(s) (net.max_players)");
            host("net: peer slot 2 closed (oldState=1 end=2)");
            Check(!v.GroupReady&&v.UniqueProfiles==2&&v.Stop=="DISCONNECTED","drop before confirmation");
            Console.WriteLine("OK / four-window evidence requires three independent clients, simultaneous READY and unique profiles");
        }
        static void Offline(){
            var root=Path.Combine(Path.GetTempPath(),"sc-test-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try{
                MediaCheck.Run(root);LocaleCheck.Validate();GuestFix.TestPose();InstallCheck.Run(root);
                Launcher.LanguageSmokeTest(root);GroupCheck(root);GroupEvidence();
                for(L.Index=0;L.Index<3;L.Index++)AtvCheck.SelfTest(root);
                L.Index=1;
                const string head="[12:00:00] [INFO ] ";
                const string hash="af23456789abcdef", stamp="printer_models: 'mvtest' is 3 file(s), hash ";
                foreach(var test in Trial.List.Concat(Trial.Live)){
                    var v=new Verdict(test);
                    v.Take(1,head+"chat: rig: VERDICT "+test.Tag+" PASS");
                    v.Take(1,head+"rig: READY peer-world-ready slot=1");
                    v.Take(2,head+"rig: READY joined");
                    Check(!v.Complete&&v.Passed==0,test.Id);
                    if(test.Tag=="atv-passenger")CheckRiders(test,head);
                    if(test.Seating){CheckSeating(test,v,head);continue;}
                    if(test.CrateClass!=null){CheckCrate(test,head);continue;}
                    for(int side=1;side<=2;side++){
                        if((side&test.Mask)==0)continue;
                        string who=side==1?"host":"client";
                        string msg="rig: VERDICT "+test.Tag+" PASS";
                        if(test.Tag=="atv-passenger")msg="atv-passenger: VERDICT "+who+" PASS -- 0 of 24 checks failed";
                        if(test.Tag=="JPL")msg=test==Trial.Swing&&side==2?"[JPL-DRILL] client swing: copy gone after 3 swings":
                            "[JPL-DRILL] "+who+" "+test.Value+" PASS";
                        if(test.Tag=="CI")msg="[CI-DRILL] "+who+" "+test.Value+" PASS";
                        if(test.Tag=="throw")msg="[THROW-DRILL] host DONE in session 1: the copy holds the thrower's 2 records, digest equal";
                        if(test.Tag=="fall")msg="[FALL-DRILL] client DONE in session 1: 0.1 cm from the host's final pose -- PASS";
                        v.Take(side,head+msg);
                        if(test.Mask==3&&side==1)Check(!v.Complete,test.Id);
                        v.Take(3-side,head+"chat: "+msg);
                    }
                    if(test==Trial.Tv||test==Trial.Radio){
                        var failed=new Verdict(test);
                        failed.Take(2,head+"rig: VERDICT "+test.Tag+" FAIL -- stream guest video=0x0 audio=0 did not start or its clock stalled");
                        Check(failed.Stop=="FAIL"&&failed.MediaNotes.Contains("guest/0x0/0ch"),"missing guest stream diagnosed");
                        v.Take(1,head+"storycoop: TV initial channel=0 ready=1");
                        v.Take(2,head+"storycoop: TV initial channel=6 ready=1");
                        Check(v.MediaNotes==(test==Trial.Tv?"  autoChannel=0/bound":""),"channel zero on host only");
                        Check(v.Complete,"older DLL reports state only");
                        v.RequireStreams=true;Check(!v.Complete,"state alone cannot pass Lab5");
                        string dims=test==Trial.Tv?"320x180":"0x0";
                        string observation=" video="+dims+" audio=1 advance_ms=250";
                        string h=head+"storycoop: stream host",g=head+"storycoop: stream guest";
                        v.Take(1,h+observation);
                        v.Take(1,g+observation);v.Take(2,h+observation);
                        v.Take(2,head+"chat: storycoop: stream guest"+observation);
                        v.Take(2,g+observation.Replace("250","249"));
                        v.Take(2,g+observation.Replace("audio=1","audio=0"));
                        v.Take(2,g+observation.Replace(dims,test==Trial.Tv?"0x0":"320x180"));
                        Check(!v.Complete&&v.Streams.Contains("guestStream=unknown"),"needs second player and live tracks");
                        v.Take(2,g+observation);
                        Check(v.Streams.Contains("guestStream="+dims+"/1ch/250ms"),"decoder evidence in report");
                    }
                    if(test.WaitBothDone){
                        v.Take(2,head+"chat: [JPL-DRILL] client DONE");
                        v.Take(1,head+"[JPL-DRILL] host DONE");
                        Check(!v.Complete&&v.Done==1,"client has not read the host verdict yet");
                        v.Take(2,head+"[JPL-DRILL] client DONE");
                        var invalid=new Verdict(test){GuestReady=true,WorldReady=true,Passed=3,Done=3};
                        invalid.Take(1,head+"[JPL-DRILL] host late INCONCLUSIVE: the client judged A, not the host's first can B");
                        Check(invalid.JoinReason=="host-different-keys"&&!invalid.Complete,"live mismatch remains inconclusive");
                    }
                    if(test.SharedPick){
                        v.Take(2,head+"storycoop: shared picture accepted");
                        v.Take(1,head+"chat: storycoop: shared picture accepted");
                        Check(!v.Complete,"native pick alone cannot pass a shared-file test");
                        v.Take(1,head+"storycoop: shared picture accepted");
                    }
                    if(test.IsPrint){
                        v.ModelHash=hash;
                        v.Take(1,head+stamp+hash);v.Take(2,head+"chat: "+stamp+hash);
                        Check(!v.Complete,test.Id+" needs both hashes");
                        v.Take(2,head+stamp+hash);
                    }
                    Check(v.Complete,test.Id);
                    v.GuestReady=false;Check(!v.Complete,test.Id);
                }
                var standing=new Verdict(Trial.Swing){GuestReady=true,WorldReady=true};
                standing.Take(1,head+"[JPL-DRILL] host swing PASS");
                standing.Take(2,head+"chat: [JPL-DRILL] client swing: copy gone after 4 swings");
                standing.Take(2,head+"[JPL-DRILL] client swing PASS");
                Check(!standing.Complete,"a host result cannot prove both copies disappeared");
                standing.Take(2,head+"[JPL-DRILL] client swing: copy stands after 20 swings");
                Check(standing.Stop=="FAIL","guest still sees copy");
                var stalled=new Verdict(Trial.Swing);
                stalled.Take(1,head+"[JPL-DRILL] host swing INCONCLUSIVE: no index");
                Check(stalled.Stop=="INCOMPLETE","missing index");
                var twin=new Verdict(Trial.Live.First(t=>t.Id=="twin")){GuestReady=true,WorldReady=true};
                twin.Take(1,head+"[JPL-DRILL] host twin INCONCLUSIVE: the client ended inconclusive");
                twin.Take(2,head+"[JPL-DRILL] client twin INCONCLUSIVE: the bracket began before the twin showed");
                twin.Take(1,head+"[JPL-DRILL] host twin PASS");
                twin.Take(2,head+"[JPL-DRILL] client twin PASS");
                Check(twin.JoinReason=="client-clone-not-ready"&&twin.Stop=="INCOMPLETE"&&!twin.Complete,"a later pass must not mask incomplete setup");
                var different=new Verdict(Trial.GuestPrint){ModelHash=hash};
                different.Take(1,head+stamp+new string('1',16));Check(different.Stop=="FAIL","unexpected print");
                var wrong=new Verdict(Trial.Tv){GuestReady=true,WorldReady=true};
                wrong.Take(2,head+"rig: VERDICT media-tv PASS");Check(!wrong.Complete,"wrong judge");
                wrong.Take(1,head+"rig: VERDICT media-tv FAIL -- step 2 (the client picks a): the host took the edit and its device reads channel=1 track=42 playing=0 mode=0 seconds=0");
                Check(wrong.Stop=="FAIL"&&wrong.MediaStep==2&&wrong.MediaState=="playing=0  seconds=0","TV step preserved");
                Check(Trial.Live.Length==31&&Trial.List.Length==31,"scenario totals");
                Check(Trial.Live.Count(t=>t.SharedPick)==4&&!Trial.List.Any(t=>t.IsLive),"fresh trials isolated");
                var focus=Trial.Live.Where(LiveCheck.PlaytestSet).Select(t=>t.Id).ToArray();
                Check(!Trial.List.Any(t=>t.FocusTarget)&&Trial.Live.Count(t=>t.FocusTarget)==11,"only fresh media, PNG, decor, seating and ATV views");
                Check(focus.SequenceEqual(new[]{"tv","radio","wood_large"})
                      &&!Trial.List.Any(LiveCheck.PlaytestSet),"three fresh Lab5 checks only");
                var fail=new Verdict(Trial.List[0]);fail.Take(1,head+"rig: VERDICT building-laid FAIL -- missing");
                Check(fail.Stop=="FAIL","FAIL");
                Console.WriteLine("OK / 3 languages / "+(Trial.List.Length+Trial.Live.Length)+" verdict parsers / no game started");
            }finally{
                string empty=Path.Combine(root,"Profile");
                if(Directory.Exists(empty))Directory.Delete(empty,false);
                Directory.Delete(root,false);
            }
        }
        static string originalGame,hostDir,guestDir;
        static readonly string[] FourNames={"Host","Guest","Guest2","Guest3"};
        static void PrepareLab(bool four=false){
            lab=Path.Combine(TrialStage.Original,"LabData");Plain(lab);
            string marker=Path.Combine(lab,"StoryCoop.lab");
            if(Directory.Exists(lab))Check(File.Exists(marker)&&File.ReadAllText(marker)=="SC-LAB-1",lab);
            else{Directory.CreateDirectory(lab);File.WriteAllText(marker,"SC-LAB-1");}
            foreach(var who in four?FourNames:new[]{"Host","Guest"}){
                string copy=Path.Combine(lab,who);Plain(copy);
                var kit=new Setup(copy);
                kit.Prepare(originalGame??Path.Combine(TrialStage.Original,"Game"),Console.WriteLine);
                Check(kit.Installed,who);
                var locale=Path.Combine(kit.Bin,"multivoid_locale");Plain(locale);
                Directory.CreateDirectory(locale);
                foreach(var f in new[]{"ru_RU.po","uk_UA.po","LICENSE-Multivoid.txt"}){
                    var dst=Path.Combine(locale,f);
                    if(!File.Exists(dst))File.Copy(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Locales",f),dst);
                }
            }
            run=Path.Combine(lab,"Runs",DateTime.Now.ToString("yyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N").Substring(0,6));
            Plain(run);Directory.CreateDirectory(run);
            Console.WriteLine(run);
        }
        static string CopyWorld(string folder){
            string slot="Lab"+Guid.NewGuid().ToString("N").Substring(0,8);
            string dest=new Worlds(folder).Saves;Directory.CreateDirectory(dest);
            string stem=Path.GetFileNameWithoutExtension(world);
            var pattern=new Regex("^"+Regex.Escape(stem)+@"(_SUB_[0-9]+)?\.sav$",RegexOptions.IgnoreCase);
            foreach(string f in Directory.GetFiles(Path.GetDirectoryName(world),"*.sav")){
                var m=pattern.Match(Path.GetFileName(f));if(!m.Success)continue;
                Check((File.GetAttributes(f)&FileAttributes.ReparsePoint)==0,"save");
                File.Copy(f,Path.Combine(dest,"s_"+slot+m.Groups[1].Value+".sav"),false);
            }
            return slot;
        }
        sealed class Peer {
            public string Log;
            public Process Game;
            long offset,guardPos;string partial="",guardPath,guardPartial="";
            public void Start(Session session,Trial t,string markers,bool host,int index=0){
                var psi=session.Prepare();
                string kind=t==Trial.Group?FourNames[index]:host?"Host":"Guest";
                var kit=new Setup(Path.Combine(lab,kind));
                psi.FileName=Path.Combine(kit.Game,Setup.Shipping);psi.WorkingDirectory=kit.Bin;
                if(t==Trial.Group){
                    var screen=Screen.PrimaryScreen.WorkingArea;
                    int width=Math.Max(480,Math.Min(800,screen.Width/2-20));
                    int height=Math.Max(270,Math.Min(450,screen.Height/2-48));
                    psi.Arguments=psi.Arguments.Replace("-ResX=960 -ResY=540","-ResX="+width+" -ResY="+height);
                    psi.Arguments+=" -WinX="+(screen.Left+index%2*screen.Width/2)+" -WinY="+(screen.Top+index/2*screen.Height/2);
                }else psi.Arguments+=" -WinY=40 -WinX="+(host?"0":"930");
                string leaf="lab_"+Guid.NewGuid().ToString("N").Substring(0,12)+".log";
                Log=Path.Combine(kit.Bin,leaf);Check(!File.Exists(Log),leaf);
                var env=psi.EnvironmentVariables;
                env.Remove("STORYCOOP_TEST_PICK");env.Remove("STORYCOOP_PICKS_V1");env.Remove("STORYCOOP_ASSETS_V2");
                env.Remove("STORYCOOP_TEST_VIEWS");env.Remove("STORYCOOP_TEST_CRATES");
                if(t.IsLive&&capture&&t.FocusTarget)env["STORYCOOP_TEST_VIEWS"]="1";
                if(t.SharedPick){
                    env["STORYCOOP_TEST_PICK"]="1";
                    env["STORYCOOP_PICKS_V1"]=Path.Combine(markers,"picks.idx");
                }
                env["VOTVCOOP_LOG"]=leaf;
                if(t!=Trial.Group){
                    env["VOTVCOOP_CAN_DIR"]=markers;
                    env["VOTVCOOP_"+t.Env]=t.Value;
                }
                if(t.CrateClass!=null){
                    env["VOTVCOOP_CROWBAR_TARGET"]=t.CrateClass;
                    env["VOTVCOOP_CROWBAR_REAL"]="1";
                    if(t.IsLive)env["STORYCOOP_TEST_CRATES"]="1";
                }
                if(t.Tag=="JPL")env["VOTVCOOP_IMPACT_DAMAGE_PROBE"]="1";
                if(t.Seating){
                    env["VOTVCOOP_SIT_PROBE_SEAT"]=t.SeatKind;
                    if(host){
                        guardPath=Path.Combine(kit.Bin,"UE4SS.log");
                        if(File.Exists(guardPath)){
                            if((File.GetAttributes(guardPath)&FileAttributes.ReparsePoint)!=0)throw new IOException(guardPath);
                            File.Move(guardPath,Path.Combine(Path.GetDirectoryName(markers),"UE4SS-before.log"));
                        }
                    }
                }
                if(t.IsLive){
                    if(t==Trial.Group){
                        string assets=Path.Combine(session.Root,"TestAssets");
                        Directory.CreateDirectory(assets);
                        env["VOTVCOOP_RIG_ASSET_FOLDER"]=assets;
                    }else if(t==Trial.Tv||t==Trial.Radio){
                        using(var share=new MediaSync{Active=host?hostDir:guestDir,NoticeFile=Path.Combine(kit.Bin,"StoryCoop.media")}){
                            share.Describe(MediaFiles.Scan(share.Active,null));share.Bind(psi);share.Signal();
                            Console.WriteLine(kind+" / "+share.Summary);
                        }
                    }else env["VOTVCOOP_RIG_ASSET_FOLDER"]=host?hostDir:guestDir;
                    env["VOTVCOOP_CONTENT_CUSTOM"]="all";
                    env["VOTVCOOP_NEW_GAME_RULES"]="customContent=1";
                    if(host){
                        env["VOTVCOOP_SCENARIO"]="play";env["VOTVCOOP_NET_ROLE"]="host";
                        env["VOTVCOOP_FRESH"]="1";env["VOTVCOOP_SAVE"]="s_StoryCoopLab";
                        env["VOTVCOOP_NET_MASTERS"]="Local=127.0.0.1:44783";env["VOTVCOOP_NET_TOPOLOGY"]="lan";
                        env["VOTVCOOP_NET_PORT"]=Invitation.Port.ToString();env["VOTVCOOP_NET_LOBBY_LOCKED"]="1";
                        env["VOTVCOOP_NET_LOBBY_PASSWORD"]=session.Secret;env["VOTVCOOP_CLIENT_PARK_REST"]="1";
                    }
                }
                if(t.Env=="PICTURE_DRILL"){
                    string pictures=Path.Combine(markers,"Pictures");Plain(pictures);
                    Directory.CreateDirectory(pictures);
                    env["VOTVCOOP_RIG_ASSET_FOLDER"]=pictures;
                    env["VOTVCOOP_CONTENT_CUSTOM"]="all";
                }
                env["VOTVCOOP_JOIN_AT_HOST"]=t==Trial.Group?"0":"1";
                if(!host&&t!=Trial.Group){
                    env.Remove("VOTVCOOP_TEST_CONNECT_DIRECT");
                    env["VOTVCOOP_SCENARIO"]="play";env["VOTVCOOP_NET_ROLE"]="client";
                    env["VOTVCOOP_NET_PEER"]="127.0.0.1";
                }
                Console.WriteLine(kind+" / "+leaf);
                Game=Process.Start(psi);Check(Game!=null,kind);
            }
            public void Tail(Verdict v,int side){
                if(side==1&&guardPath!=null&&File.Exists(guardPath)){
                    using(var f=new FileStream(guardPath,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                        Check(f.Length>=guardPos,"UE4SS log reset");
                        f.Position=guardPos;
                        using(var sr=new StreamReader(f,Encoding.UTF8)){
                            string[] rows=(guardPartial+sr.ReadToEnd()).Split('\n');guardPos=f.Position;
                            guardPartial=rows[rows.Length-1];
                            for(int i=0;i+1<rows.Length;i++)v.Guard(rows[i].TrimEnd('\r'));
                        }
                    }
                }
                if(Log==null||!File.Exists(Log))return;
                using(var fs=new FileStream(Log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
                    Check(fs.Length>=offset,"log reset");
                    fs.Position=offset;
                    using(var sr=new StreamReader(fs,Encoding.UTF8)){
                        string[] lines=(partial+sr.ReadToEnd()).Split('\n');offset=fs.Position;
                        partial=lines[lines.Length-1];
                        for(int i=0;i+1<lines.Length;i++)v.Take(side,lines[i].TrimEnd('\r'));
                    }
                }
            }
            public bool NotifyClose(){
                try{return Game!=null&&(Game.HasExited||Game.CloseMainWindow());}
                catch(InvalidOperationException){return false;}
            }
            public bool Close(bool notified=false){
                if(Game==null)return true;
                using(Game){
                    try{if(Game.HasExited)return true;if(!notified)Game.CloseMainWindow();return Game.WaitForExit(20000);}
                    catch(InvalidOperationException){return true;}
                }
            }
        }
        static bool IndexFixtures(string markers){
            // Only the two generated pictures of this fresh, private test.
            string file=Path.Combine(markers,"picks.idx");
            if(File.Exists(file))return true;
            try{
                var rows=MediaFiles.Scan(Path.Combine(markers,"Pictures"),null)
                    .Where(r=>Regex.IsMatch(r.Name,@"/mvdrill_[0-9]+_[01]\.png$")).ToList();
                if(rows.Count<2||!rows.Any(r=>r.Name.EndsWith("_1.png")))return false;
                string pending=file+".part";
                File.WriteAllText(pending,MediaFiles.Picks(rows),Encoding.ASCII);
                File.Move(pending,file);
                return true;
            }catch(IOException){return false;}
        }
        static bool GroupRound(){
            string dir=Path.Combine(run,Trial.Group.Id);
            Directory.CreateDirectory(dir);
            var peers=FourNames.Select(n=>new Peer()).ToArray();
            var state=new Verdict(Trial.Group);
            var host=new Session{Root=Path.Combine(dir,FourNames[0]),Mode=Route.Menu,Nick="LabHost",Windowed=true,Seats=4};
            int started=0,photos=0;bool closed=true,stable=false;
            string invitation=null;
            try{
                peers[0].Start(host,Trial.Group,dir,true);started=1;
                var clock=Stopwatch.StartNew();
                double readyAt=-1;
                while(!cancel&&clock.Elapsed.TotalSeconds<Trial.Group.Seconds){
                    Thread.Sleep(350);
                    for(int i=0;i<started;i++)peers[i].Tail(state,i+1);
                    if(peers.Take(started).Any(p=>p.Game.HasExited)){state.Stop="PROCESS_EXIT";break;}
                    if(state.Stop!=null)break;
                    if(started<4&&state.HostReady&&state.Listening&&state.Key!=null&&
                       state.Roster.InWorld==started-1&&state.Clients==started-1){
                        if(invitation==null)invitation=new Invitation{Address="127.0.0.1",HostKey=state.Key,Secret=host.Secret,HostRest=true}.Encode();
                        var join=new Session{Root=Path.Combine(dir,FourNames[started]),Mode=Route.Join,Nick="LabGuest"+started,
                            Windowed=true,Invite=Invitation.Decode(invitation)};
                        peers[started].Start(join,Trial.Group,dir,false,started);
                        started++;
                    }
                    if(!state.GroupReady){readyAt=-1;continue;}
                    if(readyAt<0)readyAt=clock.Elapsed.TotalSeconds;
                    if(clock.Elapsed.TotalSeconds-readyAt<5)continue;
                    if(capture)for(int i=1;i<4&&!cancel;i++){
                        string folder=Path.Combine(dir,FourNames[i]); // already created by Session.Prepare
                        if(LiveCheck.Save(peers[0].Game,peers[i].Game,folder))photos++;
                    }
                    for(int i=0;i<4;i++)peers[i].Tail(state,i+1);
                    stable=!cancel&&state.GroupReady&&peers.All(p=>!p.Game.HasExited);
                    break;
                }
            }finally{
                bool[] notified=peers.Select(p=>p.NotifyClose()).ToArray();
                for(int i=peers.Length-1;i>=0;i--)closed=peers[i].Close(notified[i])&&closed;
                string outcome=state.Stop??(stable&&closed&&!cancel?"PASS":"INCOMPLETE");
                string line=String.Format("four / {0} / host={1} seats={2} clients={3} inWorld={4} distinctProfiles={5} stable5s={6} closed={7} frames={8}",
                    outcome,state.HostReady,state.Roster.ServerSeats,state.Clients,state.Roster.InWorld,state.UniqueProfiles,stable,closed,
                    !capture?"off":photos==3?"3/3":"unavailable ("+photos+"/3)");
                Console.WriteLine(line);File.AppendAllText(Path.Combine(run,"Results.txt"),line+Environment.NewLine);
            }
            return stable&&closed&&!cancel;
        }
        static bool Round(Trial t){
            Console.WriteLine(t.Id+" / "+t.Title[L.Index]);
            string dir=Path.Combine(run,t.Id),markers=Path.Combine(dir,"Marks");
            Directory.CreateDirectory(markers);
            var h=new Session{Root=Path.Combine(dir,"Host"),Mode=Route.Continue,Nick="LabHost",Windowed=true,HostRest=parked};
            if(t.IsLive){
                h.Mode=Route.Menu;
                bool devices=t==Trial.Tv||t==Trial.Radio;
                hostDir=devices?MediaSync.HostAssets(dir):Path.Combine(dir,"H");
                string cache=devices?Path.Combine(dir,"GuestCache","ab1234567890"):Path.Combine(dir,"Cache");
                MediaCheck.LiveFixture(hostDir,Path.Combine(dir,"In"),cache,out guestDir,t.Id=="printer-material");
                Console.WriteLine("OK / guest model transferred and verified in two asset folders");
            }else h.Slot=CopyWorld(h.Root);
            var a=new Peer();var b=new Peer();var result=new Verdict(t){RequireStreams=LiveCheck.Lab5};bool closed=true,pair=false,seated=false,triedSeat=false;
            bool triedStrike=false,strike=false,triedHostStrike=false,hostStrike=false,tvLater=false;
            int rideTried=0,rideSaved=0;
            double finishBy=t.Seconds;
            if(t.IsPrint)result.ModelHash=LiveCheck.ModelHash(hostDir);
            try{
                a.Start(h,t,markers,true);
                var clock=Stopwatch.StartNew();bool indexed=!t.SharedPick;
                while(!cancel&&clock.Elapsed.TotalSeconds<finishBy){
                    Thread.Sleep(350);a.Tail(result,1);b.Tail(result,2);
                    if(!indexed)indexed=IndexFixtures(markers);
                    if(t.IsLive&&capture&&!cancel&&!triedSeat&&result.SeatInView){
                        triedSeat=true;
                        seated=LiveCheck.Save(a.Game,b.Game,dir,LiveCheck.Frame.Seated);
                    }
                    int ride=result.RideInView;
                    if(capture&&!cancel&&ride!=0&&(rideTried&ride)==0){
                        rideTried|=ride;
                        var shot=ride==1?LiveCheck.Frame.GuestRides:LiveCheck.Frame.HostRides;
                        if(LiveCheck.Save(a.Game,b.Game,dir,shot))rideSaved|=ride;
                    }
                    // Keep the first failure. The built-in crowbar scenario continues with
                    // a separate target for the guest and optionally a third world prop.
                    if(result.WaitForCratePeers)finishBy=Math.Min(finishBy,clock.Elapsed.TotalSeconds+150);
                    if(t.IsLive&&capture&&!cancel&&!triedHostStrike&&result.HostStriking&&result.GuestReady&&result.WorldReady){
                        triedHostStrike=true;
                        hostStrike=LiveCheck.Save(a.Game,b.Game,dir,LiveCheck.Frame.HostStrike);
                    }
                    if(t.IsLive&&capture&&!cancel&&!triedStrike&&result.GuestStriking&&result.GuestReady&&result.WorldReady){
                        triedStrike=true;
                        strike=LiveCheck.Save(a.Game,b.Game,dir,LiveCheck.Frame.GuestStrike);
                    }
                    if((result.Stop!=null&&!result.WaitForCratePeers)||result.Complete||a.Game.HasExited||b.Game!=null&&b.Game.HasExited)break;
                    if(b.Game==null&&result.Key!=null&&result.HostReady&&result.Listening){
                        var g=new Session{Root=Path.Combine(dir,"Guest"),Mode=Route.Join,Nick="LabGuest",Windowed=true,
                            Invite=new Invitation{Address="127.0.0.1",HostKey=result.Key,Secret=h.Secret,HostRest=parked}};
                        b.Start(g,t,markers,false);
                    }else if(b.Game==null&&clock.Elapsed.TotalSeconds>180)break;
                }
                if(t.IsLive&&capture&&!cancel&&result.WorldReady&&result.GuestReady){
                    // Wait for rendered frames only after the native judge has finished.
                    if(t.FocusTarget&&result.Complete)Thread.Sleep(550);
                    pair=LiveCheck.Save(a.Game,b.Game,dir);
                    // The first TV frame can show a paused picture even with an open player.
                    // Preserve a second view, separately from the native timing verdict.
                    if(t==Trial.Tv&&result.Complete&&!cancel){
                        Thread.Sleep(1250);
                        if(!cancel)tvLater=LiveCheck.Save(a.Game,b.Game,dir,LiveCheck.Frame.TvLater);
                    }
                    // The standing frame can be dark while the observer settles. Keep the
                    // same visibility check and never overwrite an existing capture.
                    if(!pair&&t.Seating&&!cancel&&!a.Game.HasExited&&!b.Game.HasExited){
                        Thread.Sleep(650);
                        pair=LiveCheck.Save(a.Game,b.Game,dir);
                    }
                }
            }finally{
                // The live host resets JPL on a peer disconnect. For "late" it then
                // consumes old chat, spawns another can and compares the wrong key.
                // Ask the host to exit first, before waiting for either process.
                // Keep parsing the full logs, including late failures.
                bool notified=t.WaitBothDone&&a.NotifyClose();
                try{closed=b.Close();}finally{closed=a.Close(notified)&&closed;}
            }
            a.Tail(result,1);b.Tail(result,2);
            string outcome=result.Stop??(!cancel&&result.Complete?"PASS":"INCOMPLETE");
            string row=String.Format("{0}  {1}  host={2}  joined={3}  world={4}  judges={5}/{6}  parked={7}  closed={8}",
                t.Id,outcome,result.HostReady,result.GuestReady,result.WorldReady,result.Passed,t.Mask,parked,closed);
            if(t.IsPrint)row+="  modelHost="+((result.ModelBits&1)!=0)+"  modelGuest="+((result.ModelBits&2)!=0);
            if(t.SharedPick)row+="  sharedHost="+result.SharedTaken;
            if(t.CrateClass!=null)row+="  crate="+result.CrateLoaded+result.CrateDetail
                +"  hostFrame="+(!capture?"disabled":hostStrike?"HostStrike.png":triedHostStrike?"unavailable":"unseen")
                +"  strikeFrame="+(!capture?"disabled":strike?"GuestStrike.png":triedStrike?"unavailable":"unseen");
            if(result.JoinReason!=null)row+="  joinReason="+result.JoinReason;
            if(t.WaitBothDone)row+="  doneMask="+result.Done;
            if(t.Seating&&t.IsLive)row+="  seatedFrame="+(!capture?"disabled":seated?"Seated.png":"unavailable");
            if(cancel)row+="  cancelled=True";
            if(t==Trial.Tv||t==Trial.Radio)row+=result.Streams+result.MediaNotes;
            if(t==Trial.Tv&&capture&&outcome=="PASS")row+="  nextFrame="+(tvLater?"TvLater.png":"unavailable");
            if(result.MediaStep>0)row+="  step="+result.MediaStep;
            if(result.MediaState!=null)row+="  "+result.MediaState;
            if(t.Id=="lab_atv")row+="  guestRide="+(!capture?"disabled":(rideSaved&1)!=0?"GuestRides.png":(rideTried&1)!=0?"unavailable":"unseen")
                +"  hostRide="+(!capture?"disabled":(rideSaved&2)!=0?"HostRides.png":(rideTried&2)!=0?"unavailable":"unseen");
            if(t.IsLive)row+="  frames="+(!capture?"disabled":pair?"Views.png":"unavailable");
            Console.WriteLine(row);File.AppendAllText(Path.Combine(run,"Results.txt"),row+Environment.NewLine,Encoding.UTF8);
            if(a.Log!=null)CheckItems.Summary(dir,a.Log,"host");
            if(b.Log!=null)CheckItems.Summary(dir,b.Log,"guest");
            Check(closed,T("Закрой тестовые окна игры.","Close the test game windows.","Закрий тестові вікна гри."));
            return outcome=="PASS";
        }
        [STAThread] public static int Main(string[] args){
            try{
                Console.OutputEncoding=Encoding.UTF8;
                if(args.Length==1&&args[0]=="--selftest"){Offline();return 0;}
                Application.EnableVisualStyles();if(!L.Choose())return 0;
                string home=AppDomain.CurrentDomain.BaseDirectory;
                Trial[] live=LiveCheck.Choose(out capture);
                if(live==null)return 0;
                if(live.Length>0){
                    TrialStage.Original=home;
                    Check(Process.GetProcessesByName("VotV-Win64-Shipping").Length==0,"Close VotV");
                    originalGame=Path.GetDirectoryName(Pick(home,"VotV 0.9.0n / VotV.exe","VotV|VotV.exe"));
                    parked=true;
                    using(var guard=new FileStream(Path.Combine(home,"launcher.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
                        PrepareLab(live[0]==Trial.Group);
                        Console.CancelKeyPress+=delegate(object sender,ConsoleCancelEventArgs e){cancel=true;e.Cancel=true;};
                        bool passed=true;
                        foreach(var test in live){
                            if(cancel)break;
                            if(!(test==Trial.Group?GroupRound():Round(test)))passed=false;
                        }
                        string log=Path.Combine(run,"Results.txt");
                        string detail=File.Exists(log)?File.ReadAllText(log):"";
                        string title=passed&&!cancel?"PASS":"INCOMPLETE / FAIL";
                        if(capture&&(detail.Contains("frames=unavailable")||detail.Contains("nextFrame=unavailable")||detail.Contains("hostFrame=unavailable")||detail.Contains("strikeFrame=unavailable")||detail.Contains("seatedFrame=unavailable")||detail.Contains("Ride=unavailable")||detail.Contains("Ride=unseen")))
                            title+="  /  "+T("Сравнение кадров неполное","Frame comparison incomplete","Порівняння кадрів неповне");
                        MessageBox.Show(title+"\n\n"+detail+"\n"+run,"StoryCoop / TestCoop");
                        return passed&&!cancel?0:2;
                    }
                }
                string exe=Pick(home,T("Выбери лаунчер ATV","Select the ATV launcher","Вибери лаунчер ATV"),"StoryCoop ATV|StoryCoop.exe;StoryCoop_1.4.2.exe");
                string folder=TrialStage.Original=Path.GetDirectoryName(exe);Plain(folder);
                Check(File.ReadAllText(Path.Combine(folder,@"Game\StoryCoop.install"))=="StoryCoop/0.9.0n/bg447/ATV1","StoryCoop ATV bg447");
                Check(folder.All(c=>c<128)&&folder.Length<105,T("Нужен короткий путь латиницей.","Use a short ASCII path.","Потрібен короткий шлях латинкою."));
                using(var guard=new FileStream(Path.Combine(folder,"launcher.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
                    Check(Process.GetProcessesByName("VotV-Win64-Shipping").Length==0,T("Закрой VotV.","Close VotV.","Закрий VotV."));
                    var saves=new Worlds(folder).Saves;
                    world=Pick(saves,T("Выбери мир для копирования","Select a world to copy","Вибери світ для копіювання"),"Story|s_*.sav");
                    Check(String.Equals(Path.GetDirectoryName(world),saves,StringComparison.OrdinalIgnoreCase)&&
                        Regex.IsMatch(Path.GetFileName(world),@"^s_.+\.sav$")&&!Regex.IsMatch(world,@"_SUB_\d+\.sav$",RegexOptions.IgnoreCase)&&StoryInfo.Read(world)!=null,saves);
                    for(int i=0;i<Trial.List.Length;i++)Console.WriteLine("{0,2}  {1}",i+1,Trial.List[i].Title[L.Index]);
                    Console.WriteLine(T("Номера через запятую, 0 — все. Enter — выход.","Enter numbers separated by commas, 0 for all. Enter to exit.","Номери через кому, 0 — усі. Enter — вихід."));
                    string input=(Console.ReadLine()??"").Trim();if(input.Length==0)return 0;
                    var tests=input=="0"?Trial.List:input.Split(',').Select(s=>Trial.List[int.Parse(s.Trim())-1]).Distinct().ToArray();
                    Console.WriteLine(T("Предметы по хосту? Enter — да, 0 — нет.","Use host item positions? Enter for yes, 0 for no.","Позиції предметів хоста? Enter — так, 0 — ні."));
                    parked=Console.ReadLine()!="0";
                    Console.WriteLine(T("Два окна, копии в LabData, около 18 ГБ плюс сохранения. Введи START для запуска.",
                        "Two game windows. Copies in LabData need about 18 GB plus saves. Type START to run.",
                        "Два вікна гри. Копії в LabData потребують близько 18 ГБ плюс збереження. Введи START для запуску."));
                    if(Console.ReadLine()!="START")return 0;
                    Console.CancelKeyPress+=delegate(object sender,ConsoleCancelEventArgs e){cancel=true;e.Cancel=true;};
                    PrepareLab();bool all=true;
                    foreach(var test in tests){if(cancel)break;if(!Round(test))all=false;}
                    Console.WriteLine(run);return all&&!cancel?0:2;
                }
            }catch(OperationCanceledException){return 0;}
            catch(Exception e){if(args.Length==0)MessageBox.Show(e.Message,"StoryCoop / TestCoop");Console.Error.WriteLine(e);return 1;}

        }
    }
}
