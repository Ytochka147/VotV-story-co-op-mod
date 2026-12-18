using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Net;
using System.Net.Sockets;
using System.Net.NetworkInformation;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Collections.Generic;

namespace StoryCoop {
    // Transport, world replication, save transfer and identity proofs belong to
    // Multivoid. This adapter only selects the same host/join actions as its menu.
    internal sealed class Invitation {
        public const int Port = 47621;
        public string Address, HostKey, Secret;
        public bool HostRest,Content;
        public static string NewSecret() {
            byte[] b=new byte[16];
            using (var rng=RandomNumberGenerator.Create()) rng.GetBytes(b);
            return BitConverter.ToString(b).Replace("-","").ToLowerInvariant();
        }
        public static bool ValidAddress(string s) {
            IPAddress a;
            if (!IPAddress.TryParse(s,out a) || a.AddressFamily!=AddressFamily.InterNetwork || a.ToString()!=s) return false;
            byte[] b=a.GetAddressBytes();
            return b[0]!=0 && b[0]<224 && b[3]!=255;
        }
        public static string[] LocalAddresses() {
            var choices=new List<string>();
            try{
                foreach(var nic in NetworkInterface.GetAllNetworkInterfaces()) {
                    if(nic.OperationalStatus!=OperationalStatus.Up || nic.NetworkInterfaceType==NetworkInterfaceType.Loopback)continue;
                    foreach(var u in nic.GetIPProperties().UnicastAddresses) {
                        string a=u.Address.ToString();
                        if(ValidAddress(a) && !a.StartsWith("169.254.")) choices.Add(a);
                    }
                }
            }catch(NetworkInformationException){}
            return choices.Distinct().ToArray();
        }
        public string Encode() {
            if(!ValidAddress(Address) || !Regex.IsMatch(HostKey??"",@"\Agen:[0-9a-f]{64}\z") || !Regex.IsMatch(Secret??"",@"\A[0-9a-f]{32}\z")) throw new Exception(L.T("Адрес или код хоста ещё не готов."));
            return "VOTVBG447"+(HostRest?"H":"")+(Content?"C":"")+"-"+Address+"-"+HostKey.Substring(4)+"-"+Secret;
        }
        public static Invitation Decode(string text) {
            var a=AtvSession.Clean(text).Split('-');
            if(a.Length!=4||!Regex.IsMatch(a[0],@"\AVOTVBG447H?C?\z") || !ValidAddress(a[1]) || !Regex.IsMatch(a[2],@"\A[0-9a-f]{64}\z") || !Regex.IsMatch(a[3],@"\A[0-9a-f]{32}\z"))throw new Exception(L.T("Вставь код VOTVBG447 целиком. Его копирует хост после загрузки мира."));
            return new Invitation{ HostRest=a[0].StartsWith("VOTVBG447H"),Content=a[0].EndsWith("C"), Address=a[1], HostKey="gen:"+a[2], Secret=a[3] };
        }
    }
    internal enum Route { Menu, New, Continue, Join }
    internal class Session {
        public readonly AtvSession Ride=new AtvSession();
        public string Root, Nick, Slot, Secret=Invitation.NewSecret(), HostKey;
        public Route Mode;
        public Invitation Invite;
        public bool Voice=false,Windowed=false;
        // bg447 accepts 2 or 4 here. Three players share a four-seat session.
        public int Seats=2;
        internal int EffectiveSeats {get{return Ride.ServerSeats>0?Ride.ServerSeats:Seats;}}
        internal int Peers {get{return Ride.InWorld;}}
        // The extra F5 position sample is anonymous. A group must always use
        // Multivoid's own GUID-keyed profiles, even after guests disconnect.
        internal bool CanAdjustDuoPose {get{return IsHost&&Seats==2&&EffectiveSeats==2&&!Ride.OtherSlotSeen;}}
        public bool HostRest=true;
        // Native log acknowledgements never supply an actor reference or a command.
        // A visible mesh alone is not proof of a server binding.
        internal string ItemHint="";
        internal DateTime ItemUntil;
        internal bool CheckingItems,IncompleteItems;
        internal void CheckItemEvent(string line){
            string help=null;int seconds=20;
            if(Mode==Route.Join&&line.StartsWith("join_membership_sweep: ",StringComparison.Ordinal)){
                if(line.StartsWith("join_membership_sweep: claim tracking ARMED",StringComparison.Ordinal)){
                    CheckingItems=true;IncompleteItems=false;seconds=45;
                    help=MediaFiles.T("Сверяю предметы с хостом. Дождись окончания перед подбором и ударами.",
                        "Checking items with the host. Wait before grabbing or hitting them.",
                        "Звіряю предмети з хостом. Зачекай перед підбором чи ударами.");
                }else if(line.Contains("claim sweep ABORTED")||line.Contains("no snapshot bracket")||
                         line.Contains("completeness floor KEPT")||line.Contains("sweep SKIPPED")){
                    IncompleteItems=true;CheckingItems=false;seconds=60;
                    help=MediaFiles.T("Сверка неполная. Если видишь лишние предметы, открой «Предметы» и перезайди по новому коду.",
                        "Item check incomplete. If you see extra items, open Items and rejoin with a new code.",
                        "Звірка неповна. Якщо бачиш зайві предмети, відкрий «Предмети» й увійди за новим кодом.");
                }else if(line.StartsWith("join_membership_sweep: claim sweep -- ",StringComparison.Ordinal)){
                    CheckingItems=false;
                    if(!IncompleteItems){
                        help=MediaFiles.T("Сверка с хостом завершена.","Host comparison finished.","Звірку з хостом завершено.");
                        seconds=5;
                    }
                }
            }else if(line.StartsWith("hit_target_prop: a swing at a prop not yet bound ",StringComparison.Ordinal)){
                help=MediaFiles.T("Удар не дошёл до хоста. Дождись сверки предметов и повтори.",
                    "Hit did not reach the host. Wait for the item check and try again.",
                    "Удар не дійшов до хоста. Дочекайся звірки предметів і повтори.");
            }else if(line.StartsWith("[GRAB-INTENT] CLIENT grab REFUSED eid=",StringComparison.Ordinal)||
                     line.StartsWith("[GRAB-INTENT] DENIED eid=",StringComparison.Ordinal)&&line.Contains("eid unresolvable")){
                help=MediaFiles.T("Хост отклонил подбор мусора. Сверьте кучу на обоих экранах и откройте «Предметы».",
                    "Trash pickup denied. Check the pile on both screens and open Items.",
                    "Хост відхилив підбір сміття. Звірте купу на обох екранах і відкрийте «Предмети».");
            }
            if(help!=null){ItemHint=help;ItemUntil=DateTime.UtcNow.AddSeconds(seconds);}
        }
        public int LargeGrabs;
        public double LongestGrab;
        public DateTime LastGrabWarning;
        public bool Parked {get{return Mode==Route.Join ? Invite!=null && Invite.HostRest : HostRest;}}
        public string Bin {get{return Path.Combine(Root,@"Game\VotV\Binaries\Win64");}}
        public string Log {get{return Path.Combine(Bin,"multivoid.log");}}
        public bool IsHost {get{return Mode==Route.New || Mode==Route.Continue;}}
        public ProcessStartInfo Prepare() {
            if(!Regex.IsMatch(Nick??"", @"\A[A-Za-z0-9_-]{1,22}\z"))throw new Exception(L.T("Введи ник из 1–22 латинских букв, цифр, знаков «-» и «_»."));
            var profile=Path.Combine(Root,"Profile");
            Directory.CreateDirectory(profile);
            var start=new ProcessStartInfo(Path.Combine(Bin,"VotV-Win64-Shipping.exe"),"-UserDir=\""+profile.Replace('\\','/')+"/\" -NoSplash -dx11");
            start.UseShellExecute=false;
            start.WorkingDirectory=Bin;
            if(Windowed)start.Arguments+=" -windowed -ResX=960 -ResY=540 -ForceRes";
            foreach(var k in start.EnvironmentVariables.Keys.Cast<string>().Where(k=>k.StartsWith("VOTVCOOP_",StringComparison.OrdinalIgnoreCase)).ToArray()) start.EnvironmentVariables.Remove(k);
            Action<string,string> set=(k,v)=>start.EnvironmentVariables["VOTVCOOP_"+k]=v;
            if(Seats!=2&&Seats!=4)throw new InvalidDataException(L.T("Выбери 2 или 4 места с учётом хоста."));
            set("NET_NICK",Nick);set("NET_MAX_PLAYERS",Seats==4?"4":"2");
            set("VOICE_ENABLED",Voice?"1":"0");set("VOICE_MODE","ptt");set("UI_LANGUAGE",L.Tag);
            set("NET_ALLOW_OTHER_BUILDS","0");set("NET_ALLOW_PLAYER_CHEATS","0");set("WORLD_SLEEP_SPEEDUP","everyone");
            start.EnvironmentVariables.Remove("SHIMLOADER_MOD_DIR");
            set("SOFA_SEAT_OFF","0");
            if(Mode==Route.Menu)return start;
            set("JOIN_AT_HOST","0");
            // Both sides use exactly the same rules, selected in the host's invitation.
            set("CLIENT_PARK_REST",Parked?"1":"0");
            set("COAST_FALLBACK_OFF","0");
            // Limit the launcher to its local master and direct LAN fallback.
            // A loopback-only, unavailable master selects the built-in unlisted
            // Direct fallback. There is no global network configuration change.
            set("NET_MASTERS","Local=127.0.0.1:44783");set("NET_TOPOLOGY","lan");
            set("NET_PORT",Invitation.Port.ToString());set("NET_LOBBY_LOCKED","1");
            if(IsHost) {
                if(!Worlds.SlotName(Slot)) throw new Exception(L.T("Для мира выбери имя из 1–24 латинских букв, цифр, «-» и «_». Суффикс _SUB_ с цифрами зарезервирован игрой."));
                var existing=File.Exists(Path.Combine(profile,@"Saved\SaveGames","s_"+Slot+".sav"));
                if(existing!=(Mode==Route.Continue)) throw new Exception(existing?L.T("Мир с таким именем уже существует. Выбери его в списке."):L.T("Не найден файл выбранной кампании."));
                if(existing && StoryInfo.Read(Path.Combine(profile,@"Saved\SaveGames","s_"+Slot+".sav"))==null)
                    throw new InvalidDataException(L.T("Сохранение не читается. Выбери другой мир или восстанови копию."));
                set("NET_LOBBY_PASSWORD",Secret);
                // The password must reach the native host, including on an existing save.
                if(Mode!=Route.Continue)throw new InvalidOperationException(L.T("Сначала создай сюжетный мир в меню VotV."));
                AtvSession.SetHost(set,Slot);
            } else {
                if(Invite==null)throw new Exception(L.T("Нужен код хоста."));
                Invite.Encode();
                set("NET_HOST_IDENTITY",Invite.HostKey);
                set("NET_JOIN_PASSWORD",Invite.Secret);
                set("NET_PEER",Invite.Address);
                set("TEST_CONNECT_DIRECT",Invite.Address+":"+Invitation.Port);
            }
            return start;
        }
        long offset,iconPosition; string remainder="",iconTail="";
        internal readonly PositionTracker Positions=new PositionTracker();
        internal string MediaRequest,PosterTarget;
        internal MediaSync Share;
        public bool CatalogReady, CatalogLoading,AssetsJoined;
        public readonly Decor Decoration=new Decor();
        public void ReadIcons(){
            string path=Path.Combine(Bin,"UE4SS.log");
            if(!File.Exists(path))return;
            using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)) {
                if(f.Length<iconPosition){iconPosition=0;iconTail="";Decoration.Reset();}
                f.Position=iconPosition;
                var b=new byte[Math.Min(524288L,f.Length-iconPosition)];
                int n=f.Read(b,0,b.Length);
                if(n==0)return;
                iconPosition=f.Position;
                var lines=(iconTail+Encoding.UTF8.GetString(b,0,n)).Split('\n');
                iconTail=lines.Last();
                for(int i=0;i<lines.Length-1;i++){
                    if(Share!=null&&lines[i].Contains("[StoryPoster]")){
                        var art=Regex.Match(lines[i],@"\A\s*(?:\[[^\]\r\n]{1,64}\]\s*){0,3}\[StoryPoster\] (?:aim ("+PosterBridge.Target+@")|reply ([0-9a-f]{32}) ([a-z]{2,9}))\r?\z");
                        if(art.Success){
                            if(art.Groups[2].Success)Share.Art.Report(art.Groups[2].Value,art.Groups[3].Value);
                            else if(Ready&&Connected){PosterTarget=art.Groups[1].Value;MediaRequest="poster";}
                        }
                    }
                    if(lines[i].Contains("[StoryMedia]")){
                        var request=Regex.Match(lines[i],@"\A\s*(?:\[[^\]\r\n]{1,64}\]\s*){0,3}\[StoryMedia\] (tv|radio|library)\r?\z");
                        if(request.Success)MediaRequest=request.Groups[1].Value;
                        else if(Share!=null&&lines[i].Contains("[StoryMedia] lists refreshed")){
                            Share.GameStatus=MediaFiles.T("Списки в игре обновлены.","Game lists refreshed.","Списки у грі оновлено.");
                        }else if(Share!=null&&lines[i].Contains("[StoryMedia] incomplete ")){
                            Decoration.Hint=MediaFiles.T("В игре не загрузился каталог. Проверь «Пользовательский контент» и нажми Ctrl+F9 → Сверить.",
                                "The game could not load a list. Check Custom Content and press Ctrl+F9 → Sync.",
                                "Гра не завантажила список. Перевір користувацький вміст і натисни Ctrl+F9 → Звірити.");
                            Share.GameStatus=Decoration.Hint;
                            Decoration.Until=DateTime.UtcNow.AddSeconds(25);
                        }
                    }
                    if((IsHost||Mode==Route.Join&&Invite!=null)&&lines[i].Contains("[StoryDecor]"))
                        Decoration.Take(lines[i],Root,IsHost,IsHost?Secret:Invite.Secret);
                    if(CanAdjustDuoPose && lines[i].Contains("[StoryPosition]")) Positions.ObserveLocal(lines[i]);
                    if(lines[i].Contains("[StoryIcons] waiting")){CatalogLoading=true;CatalogReady=false;}
                    if(lines[i].Contains("[StoryIcons] catalog ready")){CatalogReady=true;CatalogLoading=false;}
                }
            }
        }
        public bool Listening, Ready, Connected, Began, Disconnected, Failed, Saved;
        public int SaveCount;
        public string LastError="";
        public void ReadLog() {
            if(!File.Exists(Log))return;
            string block;
            using(var f=new FileStream(Log,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)) {
                if(f.Length<offset){offset=0;remainder="";Ride.ResetPeers();if(IsHost)Connected=false;}
                f.Position=offset;
                var b=new byte[Math.Min(2097152L,f.Length-offset)];
                int n=f.Read(b,0,b.Length);
                if(n==0)return;
                offset=f.Position;block=remainder+Encoding.UTF8.GetString(b,0,n);
            }
            var lines=block.Split('\n');remainder=lines.Last();
            for(int i=0;i<lines.Length-1;i++) {
                string line=lines[i];
                Ride.Observe(line);
                if(line.Length<=19 || line[0]!='[' || line[9]!=']' || line[11]!='[' || line[17]!=']')continue;
                string msg=line.Substring(19);
                CheckItemEvent(msg);
                if(Share!=null&&!IsHost){
                    if(msg.StartsWith("content_policy: pictures fetch=",StringComparison.Ordinal))
                        Share.Art.Approved=msg.StartsWith("content_policy: pictures fetch=yes show=yes (",StringComparison.Ordinal);
                    if(msg.StartsWith("custom_picture: CLIENT picked a picture",StringComparison.Ordinal)){
                        Share.GameStatus=Decoration.Hint=Share.Art.Approved?MediaFiles.T(
                            "Для плаката закрой меню, наведи прицел и нажми Ctrl+Y.",
                            "For a poster, close the menu, aim at the poster and press Ctrl+Y.",
                            "Для плаката закрий меню, наведи приціл і натисни Ctrl+Y."):PosterPicker.Permission;
                        Decoration.Until=DateTime.UtcNow.AddSeconds(20);
                    }
                }
                if(msg.StartsWith("[PROP-CORRECT] ",StringComparison.Ordinal)){
                    double cm;
                    if(CheckItems.GrabShift(msg,out cm) && cm>100){
                        LargeGrabs++;LongestGrab=Math.Max(LongestGrab,cm);
                        LastGrabWarning=DateTime.UtcNow;
                    }
                }
                // Chat or player-authored text must never change launcher state.
                if(!(msg.StartsWith("identity: ",StringComparison.Ordinal)||msg.StartsWith("net: ",StringComparison.Ordinal)||
                     msg.StartsWith("rig: READY ",StringComparison.Ordinal)||msg.StartsWith("harness: ",StringComparison.Ordinal)||
                     msg.StartsWith("player_inventory: ",StringComparison.Ordinal)||msg.StartsWith("pos diag:",StringComparison.Ordinal)||
                     msg.StartsWith("pose-diag[",StringComparison.Ordinal)||msg.StartsWith("level-visit:",StringComparison.Ordinal)||
                     msg.StartsWith("session_manager:",StringComparison.Ordinal)||msg.StartsWith("session_runtime:",StringComparison.Ordinal)||
                     msg.StartsWith("coop state torn down",StringComparison.Ordinal)||msg.StartsWith("peer_identity:",StringComparison.Ordinal)))continue;
                if(line.Contains("identity: ") && line.Contains("dial=gen:")) {
                    var m=Regex.Match(line,@"dial=(gen:[a-f0-9]{64})\b");
                    if(m.Success)HostKey=m.Groups[1].Value;
                }
                if(line.Contains("net: host listening on port "+Invitation.Port))Listening=true;
                if(line.Contains("net: session started role=")){Began=true;Disconnected=false;Failed=false;}
                if(line.Contains("rig: READY hosting"))Ready=true;
                if(line.Contains("rig: READY joined")){Ready=true;Connected=true;}
                if(IsHost)Connected=Peers>0;
                else if(msg.StartsWith("net: peer slot 0 closed ",StringComparison.Ordinal))Connected=false;
                bool recorded=line.Contains("player_inventory: the host's world was saved to 's_"+Slot+"'");
                if(CanAdjustDuoPose)Positions.Observe(line,recorded);
                if(recorded){
                    Ride.SeatedAtSave=Ride.PeerSeated || Ride.Passenger;
                    Saved=true;SaveCount++;
                }
                if(line.Contains("net: session ended") || line.Contains("coop state torn down")){
                    Disconnected=true;Ready=false;Listening=false;Connected=false;Ride.ResetPeers();
                }
                if(line.Contains(" -- START FAILED") || line.Contains("net: refusing to start") || line.Contains("host listen failed") || line.Contains("Listen socket creation failed") || line.Contains("host-with-save FAILED") || line.Contains("host identity MISMATCH")){
                    Failed=true;LastError=L.T("Подключение не удалось. Проверь код и совместимость версий.");
                }
            }
        }
    }
}
