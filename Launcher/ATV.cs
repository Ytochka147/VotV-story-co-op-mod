// StoryCoop ATV 1.4.2 for VotV 0.9.0n + Ghezra/Multivoid bg447-dev.
// The native host judges the seat. The launcher observes results only.
using System;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Drawing;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace StoryCoop {
    internal sealed class AtvSession {
        public bool Passenger, Expired, SeatedAtSave;
        readonly HashSet<int> admitted=new HashSet<int>(),seated=new HashSet<int>(),ready=new HashSet<int>();
        public bool Admitted {get{return admitted.Count!=0;}}
        public bool PeerSeated {get{return seated.Count!=0;}}
        internal int InWorld {get{return ready.Count;}}
        internal bool IsReady(int slot){return ready.Contains(slot);}
        internal bool OtherSlotSeen {get;private set;}
        internal int ServerSeats {get;private set;}
        static readonly Regex LimitLine=new Regex(@"^player_limit: this server seats (2|4|8|16) player\(s\) \(net\.max_players\)\s*$");
        static readonly Regex PeerLine=new Regex(@"^net: peer slot ([0-9]|1[0-5]) (CONNECTED|closed) \(");
        static readonly Regex SeatedLine=new Regex(@"^puppet_seat: slot ([1-9]|1[0-5]) (seated on |released\b)");
        static readonly Regex ReadyLine=new Regex(@"^rig: READY peer-world-ready slot=([1-9]|1[0-5])(?:\s|$)");
        internal void ResetPeers(){
            admitted.Clear();seated.Clear();ready.Clear();Passenger=false;Hint="";
        }
        // Slot numbers may be reused. A duplicate ready message cannot reserve a
        // second seat, and one disconnect must not remove the other guests.
        void ObservePeers(string body){
            Match m;
            if(body.StartsWith("player_limit: ",StringComparison.Ordinal)){
                m=LimitLine.Match(body);
                if(m.Success)ServerSeats=int.Parse(m.Groups[1].Value);
                return;
            }
            if(body.StartsWith("rig: READY peer-world-ready ",StringComparison.Ordinal)){
                m=ReadyLine.Match(body);
                if(m.Success){
                    int slot=int.Parse(m.Groups[1].Value);
                    admitted.Add(slot);ready.Add(slot);OtherSlotSeen|=slot>1;Error="";
                }
                return;
            }
            if(body.StartsWith("puppet_seat: ",StringComparison.Ordinal)){
                m=SeatedLine.Match(body);
                if(m.Success){
                    int slot=int.Parse(m.Groups[1].Value);
                    if(m.Groups[2].Value=="released")seated.Remove(slot);
                    else seated.Add(slot);
                }
                return;
            }
            if(!body.StartsWith("net: peer slot ",StringComparison.Ordinal))return;
            m=PeerLine.Match(body);if(!m.Success)return;
            int id=int.Parse(m.Groups[1].Value);
            if(m.Groups[2].Value=="CONNECTED"){
                admitted.Add(id);OtherSlotSeen|=id>1;Error="";
            }else{
                admitted.Remove(id);seated.Remove(id);ready.Remove(id);
                var reason=Regex.Match(body,@"\[(MV-[A-Z]\d{2,3})\]");
                Error=reason.Success?reason.Groups[1].Value:"";
            }
        }
        bool Started;
        public string Hint="";
        public string Error="";
        public void Observe(string line) {
            if(line.Length<20 || line[0]!='[' || line[9]!=']' || line[11]!='[' || line[17]!=']')return;
            if(line.IndexOf("net: session started role=",19,StringComparison.Ordinal)==19){Started=true;ResetPeers();}
            if(line[19]=='p'||line[19]=='r'||line[19]=='n')ObservePeers(line.Substring(19));
            if(line.IndexOf("net: all peers gone",19,StringComparison.Ordinal)==19)ResetPeers();
            if(line.IndexOf("coop state torn down",19,StringComparison.Ordinal)==19 && Admitted){
                Expired=true;ResetPeers();
            }
            if(line[19]!='a' && line[19]!='n' && line[19]!='h' && line[19]!='c')return;
            if(line.IndexOf("atv_passenger: ",19,StringComparison.Ordinal)==19) {
                if(line.Contains("seated as the passenger on ATV")){
                    Passenger=true;
                    Hint=L.T("Ты на заднем месте. Осматривайся мышью. Для выхода используй клавишу вставания с сиденья.");
                } else if(line.Contains("off ATV ")){
                    Passenger=false;Hint=L.T("Ты покинул заднее место. Можно снова сесть за водителем.");
                } else if(line.Contains("did not take")){
                    Passenger=false;Hint=L.T("Посадка не удалась. Остановите квадроцикл на ровном месте и освободи путь к сиденью.");
                } else if(line.Contains("refused") || line.Contains("no answer")){
                    Passenger=false;Hint=L.T("Место не подтверждено. Проверь, что друг уже за рулём. Подойди ближе и повтори.");
                }
                return;
            }
            if(line.IndexOf("net: session stopped",19,StringComparison.Ordinal)==19 ||
               line.IndexOf("net: session ended",19,StringComparison.Ordinal)==19 ||
               Started && (line.IndexOf("host_session_settings: HOST accepted",19,StringComparison.Ordinal)==19 ||
               line.IndexOf("config: SET net.lobby_password=",19,StringComparison.Ordinal)==19 ||
               line.IndexOf("config: SET net.lobby_locked=",19,StringComparison.Ordinal)==19)){
                Expired=true;ResetPeers();
            }
        }
        public static string Clean(string text){
            if(String.IsNullOrEmpty(text)||text.Length>2048)throw new FormatException(L.T("Скопируй одно приглашение целиком."));
            string s=Regex.Replace(text,@"[\s\p{Cf}]","").Trim((char)96,'"','«','»','“','”');
            if(s.Length>=4 && s.StartsWith("||") && s.EndsWith("||"))s=s.Substring(2,s.Length-4);
            s=Regex.Replace(s,@"[\u2010-\u2015\u2212\uFE63\uFF0D]","-");
            if(s.StartsWith("VOTV359-",StringComparison.OrdinalIgnoreCase))
                throw new FormatException(L.T("Это приглашение от b359. Оба игрока должны открыть StoryCoop ATV и использовать новый код VOTVBG447."));
            foreach(string prefix in new[]{"VOTVBG447HC-","VOTVBG447C-"})
                if(s.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return prefix+s.Substring(prefix.Length).ToLowerInvariant();
            if(s.StartsWith("VOTVBG447H-",StringComparison.OrdinalIgnoreCase))
                return "VOTVBG447H-"+s.Substring("VOTVBG447H-".Length).ToLowerInvariant();
            if(!s.StartsWith("VOTVBG447-",StringComparison.OrdinalIgnoreCase))
                throw new FormatException(L.T("Нужен один код VOTVBG447 из StoryCoop ATV."));
            return "VOTVBG447-"+s.Substring("VOTVBG447-".Length).ToLowerInvariant();
        }
        public static string Link(string address) {
            if(address=="127.0.0.1")return "Porthole  /  "+L.T("Этот компьютер");
            if(address.StartsWith("127."))return L.T("Этот компьютер");
            try {
                foreach(var n in NetworkInterface.GetAllNetworkInterfaces()){
                    if(n.OperationalStatus!=OperationalStatus.Up || !n.GetIPProperties().UnicastAddresses.Any(a=>a.Address.ToString()==address))continue;
                    if(Regex.IsMatch(n.Description,@"\bhost[ -]?only\b",RegexOptions.IgnoreCase))return "Host-Only / "+n.Name;
                    return n.Description.IndexOf("Radmin VPN",StringComparison.OrdinalIgnoreCase)>=0?"Radmin VPN":n.Name;
                }
            }catch(NetworkInformationException){}
            return L.T("Адрес введён вручную");
        }
        public static bool HostOnly(string address){return Link(address).StartsWith("Host-Only / ");}
        public static void SetHost(Action<string,string> set,string slot){
            if(!Worlds.SlotName(slot))throw new InvalidDataException(L.T("Проверь название мира."));
            // The browser test shortcut passes locked=false. Use the actual config-driven host instead.
            set("SCENARIO","play");set("NET_ROLE","host");set("SAVE","s_"+slot);set("FRESH","0");
        }
    }

    internal sealed partial class Launcher {
        Label atvInfo;
        readonly CheckBox hostRest=new CheckBox();
        bool creatingStory;
        string reportHint="";
        readonly Button itemReport=new Button();
        static string RideTip { get {return L.T("Сначала водитель садится и останавливается. Второй игрок смотрит на квадроцикл и нажимает свою клавишу взаимодействия.");} }
        void AddAtvPanel(){
            Text="StoryCoop ATV  1.4.2   /   VotV 0.9.0n   /   bg447";
            ClientSize=new Size(734,674);
            var card=Put(this,new Panel{BackColor=Card},26,596,682,65);
            TextAt(card,"ATV   ×2",14,2,85,59,12,Green,true);
            atvInfo=TextAt(card,RideTip,101,2,442,60,9.5f,Chalk);
            ActionAt(card,itemReport,L.T("Предметы"),551,13,117,39,ShowSummary);
            network.DrawMode=DrawMode.OwnerDrawFixed;
            network.ItemHeight=22;
            network.DropDownWidth=475;
            network.DrawItem+=delegate(object sender,DrawItemEventArgs e){
                if(e.Index<0)return;
                string addr=(string)network.Items[e.Index];
                e.DrawBackground();
                TextRenderer.DrawText(e.Graphics,addr+"    "+AtvSession.Link(addr),e.Font,e.Bounds,e.ForeColor,
                    TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
                e.DrawFocusRectangle();
            };
            network.TextChanged+=delegate{copied=DateTime.MinValue;UpdateAtvPanel();};
            joinCode.MaxLength=2048;
            joinCode.KeyDown+=delegate(object sender,KeyEventArgs e){
                if(!e.Control || e.KeyCode!=Keys.V || busy)return;
                e.SuppressKeyPress=true;joinCode.Clear();
                try{
                    var invite=Invitation.Decode(Clipboard.GetText());
                    joinCode.Text=invite.Encode();joinCode.SelectAll();
                    string addr=invite.Address;
                    var locals=Invitation.LocalAddresses();
                    if(addr=="127.0.0.1"){
                        Notify("Porthole   /   127.0.0.1",MediaFiles.T("Прими порты в Porthole до подключения. Игра — UDP 47621, Assets — TCP 47622.","Accept the ports in Porthole before joining. Game uses UDP 47621, Assets use TCP 47622.","Прийми порти в Porthole до входу. Гра — UDP 47621, Assets — TCP 47622."),false);
                        return;
                    }
                    bool self=locals.Contains(addr)||addr.StartsWith("127.");
                    bool vpn=addr.StartsWith("26.")&&!locals.Any(a=>a.StartsWith("26."));
                    Notify(L.T("Код принят  ·  ")+addr+"  ·  bg447",self?L.T("Для двух ПК нужен адрес хоста в общей сети. Проверь выбранный адрес."):vpn?
                        L.T("Адрес начинается на 26. Проверь подключение к общей сети Radmin VPN."):L.T("Формат кода верный. Нажми «Подключиться»."),self||vpn);
                }catch(FormatException ex){Notify(L.T("Проверь код"),ex.Message,true);}
                catch(Exception){Notify(L.T("Проверь код"),L.T("Скопируй целый код VOTVBG447 и повтори."),true);}
            };
            UpdateAtvPanel();
        }
        async void ShowSummary(){
            if(!itemReport.Enabled)return;
            itemReport.Enabled=false;
            try{
                var s=session;
                if(s!=null && game!=null){
                    reportHint=await Task.Run(()=>CheckItems.Summary(setup.Root,s.Log,s.IsHost?"host":s.Mode==Route.Join?"guest":"menu"));
                }
                string reports=Path.Combine(setup.Root,"Reports");
                if(!Directory.Exists(reports))MessageBox.Show(this,L.T("Загрузи мир и нажми «Предметы» ещё раз. После выхода сводка сохранится автоматически."),L.T("Синхронизация"));
                else System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(reports){UseShellExecute=true});
            }catch(Exception e){MessageBox.Show(this,e.Message,L.T("Журнал предметов"));}
            finally{itemReport.Enabled=true;UpdateAtvPanel();}
        }
        void ClearRide(){creatingStory=false;UpdateAtvPanel();}
        void UpdateAtvPanel(){
            if(atvInfo==null)return;
            string message=RideTip;bool warn=false;
            if(session==null && reportHint.Length>0)message=reportHint;
            else if(creatingStory)message=L.T("Создай сюжетный мир в меню VotV. Сохранись по F5, закрой игру и выбери «Продолжить сюжет» в этой копии.");
            else if(session!=null && session.Decoration.Until>DateTime.UtcNow)message=session.Decoration.Hint;
            else if(session!=null && session.ItemUntil>DateTime.UtcNow){message=session.ItemHint;warn=session.IncompleteItems;}
            else if(session!=null && (DateTime.UtcNow-session.LastGrabWarning).TotalSeconds<15){
                message=String.Format(L.T("Скачков при захвате больше 1 м за партию — {0}. Максимум {1:0.00} м. См. «Предметы»."),session.LargeGrabs,session.LongestGrab/100);
                warn=true;
            }
            else if(session!=null && session.Ride.Hint.Length!=0)message=session.Ride.Hint;
            else if(session!=null && session.Ride.Error.Length!=0 && !session.Connected){
                message=L.T("Код сети ")+session.Ride.Error+L.T(". Сверьте версии bg447, адрес сети и текущее приглашение.");warn=true;
            } else if(session!=null && session.Ride.Expired && session.IsHost){
                message=L.T("Приглашение закрыто. Для нового кода снова открой мир из StoryCoop ATV.");warn=true;
            } else if(tab==0 && AtvSession.HostOnly(network.Text.Trim())){
                message=L.T("Выбран Host-Only. Для игры с другого ПК используй свой адрес общей сети LAN или Radmin VPN.");warn=true;
            }
            if(session!=null&&message==RideTip&&session.Share!=null)
                message="Ctrl+F9   •   "+MediaFiles.T("Контент","Content","Вміст")+"     Ctrl+Y   •   TV / "+MediaFiles.T("Радио","Radio","Радіо")+"\n"+session.Share.Status;
            atvInfo.ForeColor=warn?Gold:Chalk;
            if(atvInfo.Text!=message)atvInfo.Text=message;
        }
        bool CanCopyAtv(){
            session.ReadLog();
            if(session.Ride.Expired || !session.Ready || !session.Listening || session.Failed)
                throw new InvalidOperationException(L.T("Сеанс уже закончился. Запусти сохранение через StoryCoop ATV."));
            string a=network.Text.Trim();
            if(a=="127.0.0.1"){
                string ports=session.Share==null?"UDP 47621":"UDP 47621 + TCP 47622";
                return MessageBox.Show(this,MediaFiles.T(
                    "Для обмена портами в Porthole предложи каждому гостю "+ports+". В виртуальной LAN выбери адрес адаптера до запуска мира. Скопировать код для 127.0.0.1?",
                    "When sharing ports in Porthole, offer each guest "+ports+". For Virtual LAN select the adapter before starting the world. Copy the 127.0.0.1 code?",
                    "Для обміну портами в Porthole запропонуй кожному гостю "+ports+". Для віртуальної LAN вибери адресу адаптера до запуску світу. Скопіювати код для 127.0.0.1?"),
                    "Porthole",MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes;
            }
            if(AtvSession.HostOnly(a) || a.StartsWith("127."))
                return MessageBox.Show(this,L.T("Этот адрес обычно доступен только на этом ПК. Для друга выбери свой адрес в общей сети. Всё равно скопировать?"),
                   L.T("Проверь адрес"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes;
            return true;
        }
        bool CreateThroughGame(){
            if(MessageBox.Show(this,L.T("Создай новый мир в сюжетном режиме VotV. Дай ему короткое имя латиницей. После F5 закрой игру и открой этот мир через «Продолжить сюжет». Открыть меню?"),
               L.T("Создание мира"),MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return false;
            creatingStory=true;session.Mode=Route.Menu;UpdateAtvPanel();return true;
        }
    }

    // Runs only in the installer, before the folder is made available.
    public static class AtvCheck {
        static void Require(bool good,string step){if(!good)throw new InvalidDataException(L.T("Самопроверка ATV: ")+step);}
        public static void SelfTest(string root){
            L.Check();CheckItems.SelfTest();
            string fakeKey="gen:"+new string('a',64);
            var inv=new Invitation{Address="127.0.0.1",HostKey=fakeKey,Secret=Invitation.NewSecret()};
            var code=inv.Encode();
            Require(code.StartsWith("VOTVBG447-") && Invitation.Decode(code).Secret==inv.Secret,L.T("код версии"));
            bool refused=false;
            try{Invitation.Decode(code.Replace("VOTVBG447","VOTV359"));}catch(FormatException){refused=true;}
            Require(refused,L.T("совместимость старого кода"));
            Require(Invitation.Decode("||"+code.Replace("-","—")+"||").Encode()==code,L.T("код после пересылки"));
            var log=new AtvSession();
            log.Observe("[12:00:00] [INFO ] net: session started role=host topology=lan");
            log.Observe("[12:00:00] [INFO ] net: peer slot 1 CONNECTED (host, h=0x00)");
            log.Observe("[12:00:00] [INFO ] puppet_seat: slot 1 seated on ATV (attached)");
            Require(log.PeerSeated && log.Admitted,L.T("посадка гостя"));
            log.Observe("[12:00:00] [WARN ] net: peer slot 1 closed (oldState=1 end=2)");
            Require(!log.Expired && !log.PeerSeated && !log.Admitted,L.T("отключение гостя"));
            log.Observe("[12:00:00] [INFO ] atv_passenger: seated as the passenger on ATV 0");
            Require(log.Passenger,L.T("посадка"));
            log.Observe("[12:00:01] [INFO ] atv_passenger: off ATV 0 -- the player got off");
            Require(!log.Passenger,L.T("выход"));
            log.Observe("[12:00:02] [INFO ] net: session stopped (sent=0 recv=0)");
            Require(log.Expired,L.T("срок приглашения"));
            var keys=new Dictionary<string,string>();
            AtvSession.SetHost((k,v)=>keys[k]=v,"Alpine");
            Require(keys["NET_ROLE"]=="host" && keys["SAVE"]=="s_Alpine" && keys["SCENARIO"]=="play",L.T("мир хоста"));
            var join=new Session{Root=root,Mode=Route.Join,Nick="Passenger",Invite=inv};
            join.CheckItemEvent("chat: join_membership_sweep: claim sweep ABORTED");
            Require(join.ItemHint=="","ignore chat");
            join.CheckItemEvent("join_membership_sweep: claim tracking ARMED (snapshot bracket open)");
            Require(join.CheckingItems&&!join.IncompleteItems,"join pending");
            join.CheckItemEvent("join_membership_sweep: completeness floor KEPT 1 of 5 doomed actor(s)");
            join.CheckItemEvent("join_membership_sweep: claim sweep -- 100 in-universe actors live");
            Require(join.IncompleteItems&&!join.CheckingItems,"partial comparison");
            join.CheckItemEvent("join_membership_sweep: claim tracking ARMED");
            join.CheckItemEvent("join_membership_sweep: claim sweep -- 12 in-universe actors live");
            Require(!join.IncompleteItems&&!join.CheckingItems,"clean rejoin");
            var vars=join.Prepare().EnvironmentVariables;
            Require(vars["VOTVCOOP_SOFA_SEAT_OFF"]=="0","SOFA_SEAT_OFF");
            Require(vars["VOTVCOOP_TEST_CONNECT_DIRECT"]=="127.0.0.1:47621" && vars["VOTVCOOP_NET_JOIN_PASSWORD"]==inv.Secret &&
                vars["VOTVCOOP_NET_HOST_IDENTITY"]==fakeKey && vars["VOTVCOOP_NET_ALLOW_OTHER_BUILDS"]=="0",L.T("параметры гостя"));
            Require(vars["VOTVCOOP_CLIENT_PARK_REST"]=="0",L.T("обычное приглашение"));
            inv.HostRest=true;
            var alternate=Invitation.Decode(inv.Encode());
            Require(alternate.HostRest && alternate.Secret==inv.Secret,L.T("режим хоста в коде"));
            join.Invite=alternate;
            Require(join.Prepare().EnvironmentVariables["VOTVCOOP_CLIENT_PARK_REST"]=="1",L.T("физика гостя"));
            Require(join.Prepare().EnvironmentVariables["VOTVCOOP_UI_LANGUAGE"]==L.Tag,"UI_LANGUAGE");
        }
        public static void Prepare(string root,string vanilla,Action<string> progress){
            SelfTest(root);
            var kit=new Setup(root);
            kit.Prepare(vanilla,progress);
            Require(kit.Installed,L.T("отдельная игра"));
            var own=new Worlds(root);
            var slot=own.List().FirstOrDefault(n=>Worlds.SlotName(n) && StoryInfo.Read(own.WorldFile(n))!=null);
            if(slot!=null){
                var host=new Session{Root=root,Mode=Route.Continue,Nick="Driver",Slot=slot};
                var env=host.Prepare().EnvironmentVariables;
                Require(env["VOTVCOOP_SAVE"]=="s_"+slot && env["VOTVCOOP_NET_LOBBY_PASSWORD"]==host.Secret &&
                    env["VOTVCOOP_CLIENT_PARK_REST"]=="1" && env["VOTVCOOP_NET_LOBBY_LOCKED"]=="1" && env["VOTVCOOP_NET_ROLE"]=="host" &&
                    env["VOTVCOOP_TEST_HOST_SAVE"]==null && env["VOTVCOOP_NET_MASTERS"]=="Local=127.0.0.1:44783",L.T("запуск закрытого мира"));
            }
        }
    }
}
