using System;
using System.Text.RegularExpressions;
namespace StoryCoop {
    internal sealed class Trial {
        public readonly string Id,Env,Value,Tag;
        public readonly string[] Title;
        public readonly int Mask,Seconds;
        Trial(string id,string[] title,string env,string value,string tag,int mask,int seconds){
            Id=id;Title=title;Env=env;Value=value;Tag=tag;Mask=mask;Seconds=seconds;
        }
        internal static readonly Trial FreshPrinter=new Trial("printer",new[]{"3D-принтер • копия гостя","Printer • guest copy","3D-принтер • копія гостя"},"PRINTER_DRILL","host-print","printer-drill",1,430);
        internal static readonly Trial GuestPrint=new Trial("guest-print",new[]{"3D-принтер • запуск гостем","Printer • guest starts job","3D-принтер • друк гостем"},"PRINTER_DRILL","client-print","printer-drill",1,500);
        internal static readonly Trial Picture=new Trial("pictures",new[]{"Плакаты, ковры, флаги и рамки","Posters, rugs, flags and frames","Плакати, килими, прапори та рамки"},"PICTURE_DRILL","cross","picture-cross",2,550);
        internal static readonly Trial Tv=new Trial("tv",new[]{"Телевизор • каналы и время","TV • channels and playback time","Телевізор • канали й час"},"MEDIA_DEVICE_DRILL","tv","media-tv",1,600);
        internal static readonly Trial Radio=new Trial("radio",new[]{"Радио • дорожки и пауза","Radio • tracks and pause","Радіо • записи й пауза"},"MEDIA_DEVICE_DRILL","radio","media-radio",1,600);
        // These scenarios use the fork's own director and a fresh pair of worlds.
        internal static readonly Trial Swing=new Trial("swing",new[]{"Удар гостя по банке • обе копии должны исчезнуть","Guest hits a can • both copies must disappear","Удар гостя по банці • обидві копії мають зникнути"},"JOIN_PROP_LOSS_DRILL","swing","JPL",3,480);
        internal static readonly Trial[] Live={FreshPrinter,GuestPrint,Picture,Tv,Radio,
            Swing,
            new Trial("printer-material",new[]{"3D-принтер • материал с именем модели","3D printer • material named after the model","3D-принтер • матеріал із назвою моделі"},"PRINTER_DRILL","host-print","printer-drill",1,430),
            new Trial("wood_large",new[]{"Большой деревянный ящик • хост и гость с монтировкой","Large wooden crate • host and guest crowbars","Великий дерев’яний ящик • хост і гість з ломом"},"RUN_CROWBAR","1","crowbar",3,660),
            new Trial("wood_small",new[]{"Малый деревянный ящик • монтировка гостя","Small wooden crate • guest crowbar","Малий дерев’яний ящик • лом гостя"},"RUN_CROWBAR","1","crowbar",3,660),
            new Trial("heldbreak",new[]{"Разрушение предмета в руках гостя","Breaking an item in the guest’s hands","Руйнування предмета в руках гостя"},"JOIN_PROP_LOSS_DRILL","heldbreak","JPL",3,480),
            new Trial("stack",new[]{"Три близких предмета • пропала средняя копия","Three close items • missing centre copy","Три сусідні предмети • зникла середня копія"},"JOIN_PROP_LOSS_DRILL","stack","JPL",3,480),
            new Trial("twin",new[]{"Дубликат предмета на месте оригинала при входе","Replacement item at the same spot on join","Копія предмета на місці оригіналу під час входу"},"JOIN_PROP_LOSS_DRILL","twin","JPL",3,480),
            new Trial("late",new[]{"Новый предмет сразу после входа","Item created just after joining","Новий предмет одразу після входу"},"JOIN_PROP_LOSS_DRILL","late","JPL",3,480),
            new Trial("orphan",new[]{"Лишняя куча и ком мусора при входе","Extra trash pile and clump on join","Зайва купа та грудка сміття під час входу"},"PILE_ORPHAN_DRILL","1","pile-orphan",2,480),
            new Trial("scoop",new[]{"Гость убирает кучу мусора • сверка результата","Guest clears a pile • compare counts","Гість прибирає купу сміття • звірка результату"},"CHIPSCRAP_DRILL","scoop","chipscrap",1,540),
            new Trial("crate",new[]{"Гость отпускает ящик • проверить место остановки","Guest releases a crate • compare its final pose","Гість відпускає ящик • звірити місце зупинки"},"COAST_DRILL","unelected","coast-unelected",1,480),
        };
        // A separate run. Do not mix it into the two-window matrix.
        internal static readonly Trial Group=new Trial("four",new[]{"4 игрока","4 players","4 гравці"},null,null,"four",0,720);
        internal bool IsLive {get{return this==Group||Array.IndexOf(Live,this)>=0;}}
        internal bool IsPrint {get{return Env=="PRINTER_DRILL";}}
        public static readonly Trial[] List={
            new Trial("put",new[]{"Ковёр • гость раскладывает из руки","Rug • guest places from hand","Килим • гість розкладає з руки"},"BUILDING_LAID_DRILL","put","building-laid",2,360),
            new Trial("take",new[]{"Ковёр • гость сворачивает ковёр хоста","Rug • guest picks up host rug","Килим • гість згортає килим хоста"},"BUILDING_LAID_DRILL","take","building-laid",2,360),
            new Trial("coastG",new[]{"Ящик • гость отпускает, сравнение позиций","Crate • guest release and position","Ящик • гість відпускає, звірка позицій"},"COAST_DRILL","unelected","coast-unelected",1,420),
            new Trial("atv",new[]{"Квадроцикл • поездка и смена водителя","ATV • ride and swap drivers","Квадроцикл • поїздка та зміна водія"},"RUN_ATV_PASSENGER","1","atv-passenger",3,480),
            new Trial("coastH",new[]{"Ящик • хост отпускает, сравнение позиций","Crate • host release and position","Ящик • хост відпускає, звірка позицій"},"COAST_DRILL","letgo","coast-letgo",1,420),
            new Trial("fall",new[]{"Падение диска с высоты четырёх метров","Drive falling from four metres","Падіння диска з висоти чотирьох метрів"},"FALL_DRILL","run","fall",2,360),
            new Trial("body",new[]{"Сдвиг предмета телом • шесть попыток","Push an item by walking into it six times","Зсув предмета тілом • шість спроб"},"BODY_PUSH_DRILL","1","body-push",1,600),
            new Trial("acts",new[]{"Подбор и применение разных типов предметов","Pick up and use different item types","Підбір і застосування різних типів предметів"},"PROP_ACT_DRILL","honest","act-honest",1,1200),
            new Trial("takeCI",new[]{"Контейнер • забрать одну запись","Container • take one entry","Контейнер • забрати один запис"},"CONTAINER_INTENT_DRILL","take","CI",3,420),
            new Trial("race",new[]{"Контейнер • одновременное изъятие","Container • simultaneous withdrawal","Контейнер • одночасне вилучення"},"CONTAINER_INTENT_DRILL","race","CI",3,480),
            new Trial("room",new[]{"Контейнер • нет места в инвентаре","Container • no inventory space","Контейнер • немає місця в інвентарі"},"CONTAINER_INTENT_DRILL","room","CI",3,420),
            new Trial("pack",new[]{"Бросок рюкзака с двумя дисками","Throw a backpack containing two drives","Кидок рюкзака з двома дисками"},"THROW_DRILL","run","throw",1,420),
            new Trial("fish",new[]{"Бросок ящика для рыбы • сверка содержимого","Throw a fish crate and compare contents","Кидок ящика для риби та звірка вмісту"},"THROW_DRILL","fish","throw",1,420),
            new Trial("hostRug",new[]{"Ковёр • предмет хоста появляется у гостя","Rug • host object appears for guest","Килим • предмет хоста з’являється в гостя"},"BUILDING_LAID_DRILL","rug","building-laid",2,360),
            new Trial("gone",new[]{"Ковёр • удаление копии у гостя","Rug • remove guest copy","Килим • видалення копії у гостя"},"BUILDING_LAID_DRILL","gone","building-laid",2,360),
            new Trial("join",new[]{"Вход к уже разложенным предметам","Join a world with objects already placed","Вхід до вже розкладених предметів"},"BUILDING_LAID_DRILL","join","building-laid",2,360),
            new Trial("candle",new[]{"Гость ставит свечу","Guest places a candle","Гість ставить свічку"},"BUILDING_LAID_DRILL","put_candle","building-laid",2,360),
            new Trial("lights",new[]{"Гость прокладывает гирлянду","Guest lays string lights","Гість прокладає гірлянду"},"BUILDING_LAID_DRILL","put_lights","building-laid",2,360),
            new Trial("sticker",new[]{"Наклейка хоста видна у гостя","Host sticker visible to guest","Наліпку хоста видно гостю"},"BUILDING_LAID_DRILL","sticker","building-laid",2,360),
            new Trial("refused",new[]{"Проверка отказа • ковёр остаётся в руке","Refusal • rug stays in hand","Відмова • килим залишається в руці"},"BUILDING_LAID_DRILL","refused","building-laid",2,360),
            new Trial("wallPoster",new[]{"Плакат на стене • положение и поворот","Wall poster • placement and rotation","Плакат на стіні • положення та поворот"},"BUILDING_STATE_DRILL","poster","building-state",1,540),
            new Trial("pic_poster",new[]{"Плакат • смена изображения гостем","Poster • guest changes image","Плакат • гість змінює зображення"},"PICTURE_DRILL","poster","picture-poster",2,600),
            new Trial("pic_rug",new[]{"Ковёр • смена изображения гостем","Rug • guest changes image","Килим • гість змінює зображення"},"PICTURE_DRILL","rug","picture-rug",2,600),
            new Trial("pic_frame",new[]{"Картина • смена изображения гостем","Frame • guest changes image","Картина • гість змінює зображення"},"PICTURE_DRILL","frame","picture-frame",2,600),
            new Trial("pic_flag",new[]{"Флаг • смена изображения гостем","Flag • guest changes image","Прапор • гість змінює зображення"},"PICTURE_DRILL","flag","picture-flag",2,600),
            new Trial("pic_cross",new[]{"Изображения на разных предметах, включая размещённые","Pictures on multiple items, including placed decor","Зображення на різних предметах, зокрема розміщених"},"PICTURE_DRILL","cross","picture-cross",2,600),
            new Trial("laid_lights",new[]{"Гирлянда хоста у гостя","Host lights visible to guest","Гірлянда хоста в гостя"},"BUILDING_LAID_DRILL","lights","building-laid",2,420),
            new Trial("laid_faucet",new[]{"Кран хоста у гостя","Host faucet visible to guest","Кран хоста в гостя"},"BUILDING_LAID_DRILL","faucet","building-laid",2,420),
            new Trial("laid_take_candle",new[]{"Гость подбирает установленную свечу","Guest picks up a placed candle","Гість підбирає встановлену свічку"},"BUILDING_LAID_DRILL","take_candle","building-laid",2,420),
            new Trial("couch",new[]{"Диван • посадка гостя глазами хоста","Couch • guest sitting as seen by host","Диван • як хост бачить посадку гостя"},"SIT_PROBE","1","seat-couch",3,330),
            new Trial("chair",new[]{"Стул • посадка гостя глазами хоста","Chair • guest sitting as seen by host","Стілець • як хост бачить посадку гостя"},"SIT_PROBE","1","seat-chair",3,330),
        };
        // Fresh profiles use distinct Trial objects. Opening a test on a saved
        // copy must keep the original route and source folder.
        static Trial(){
            var extra=new System.Collections.Generic.List<Trial>(Live);
            foreach(string id in new[]{"pic_poster","pic_rug","pic_frame","pic_flag","wallPoster","put","take","fall","body","takeCI","race","room","atv","couch","chair"}){
                Trial t=Array.Find(List,item=>item.Id==id);
                var title=(string[])t.Title.Clone();
                if(id.StartsWith("pic_"))for(int i=0;i<3;i++)title[i]="PNG · "+title[i];
                extra.Add(new Trial("lab_"+id,title,t.Env,t.Value,t.Tag,t.Mask,t.Seconds));
            }
            Live=extra.ToArray();
        }
        public string CrateClass {get{return Tag!="crowbar"?null:Id=="wood_large"?"prop_container_oldCrate_C":"prop_container_crate_C";}}
        public bool FocusTarget {get{return IsLive&&(this==Tv||this==Radio||SharedPick||Id=="lab_put"||Id=="lab_wallPoster"||Seating||Id=="lab_atv");}}
        public bool SharedPick {get{return Id.StartsWith("lab_pic_",StringComparison.Ordinal);}}
        public bool Seating {get{return Env=="SIT_PROBE";}}
        public string SeatKind {get{return !Seating?null:Id.StartsWith("lab_")?Id.Substring(4):Id;}}
        public bool WaitBothDone {get{return Tag=="JPL"&&Value=="late";}}
    }

    // Only the engine's designated judge(s) may pass a trial. Silence is inconclusive.
    internal sealed class Verdict {
        public bool HostReady,Listening,GuestReady,WorldReady;
        public string Key;
        public int Passed,ModelBits,Done;
        public bool SeatInView {get{return t.Seating&&GuestReady&&WorldReady&&clientSat&&!clientUp&&attached&&attachId==chairId&&poses>=2;}}
        // Keep only the current step on each side. A delayed log must not
        // turn a dismount into a photograph of the passenger.
        int hostRide,guestRide;
        public int RideInView {get{return GuestReady&&WorldReady&&Stop==null&&hostRide==guestRide?hostRide:0;}}
        void TrackRide(int side,string body){
            if(!body.StartsWith("atv-passenger: STATE ",StringComparison.Ordinal))return;
            string who=side==1?"host":"client";
            int ride=0;
            if(body.StartsWith("atv-passenger: STATE 2-client-boards "+who+" occupant=0 passenger=1 mineSitting=1 ",StringComparison.Ordinal))ride=1;
            if(body.StartsWith("atv-passenger: STATE 7-host-boards "+who+" occupant=1 passenger=0 mineSitting=1 ",StringComparison.Ordinal))ride=2;
            if(side==1)hostRide=ride;else guestRide=ride;
        }
        public string ModelHash;
        public bool SharedTaken;
        public int MediaStep;
        public string MediaState;
        // Never count a stream reported by another side, or a request to play.
        public bool RequireStreams;
        string hostStream,guestStream,channel,streamProblem;
        public string MediaNotes {get{return (t==Trial.Tv?"  autoChannel="+(channel??"unseen"):"")+(streamProblem??"");}}
        void MediaReport(int side,string body){
            if(body.StartsWith("storycoop: stream ",StringComparison.Ordinal)){StreamReport(side,body);return;}
            if(t==Trial.Tv&&side==1&&body.StartsWith("storycoop: TV initial channel=",StringComparison.Ordinal)){
                var match=Regex.Match(body,@"^storycoop: TV initial channel=([0-9]|1[0-5]) ready=([01])$");
                if(match.Success)channel=match.Groups[1].Value+(match.Groups[2].Value=="1"?"/bound":"/pending");
            }
            if(!body.StartsWith("rig: VERDICT "+t.Tag+" FAIL -- stream ",StringComparison.Ordinal))return;
            var failure=Regex.Match(body,@" -- stream (host|guest) video=(\d{1,5}x\d{1,5}) audio=(-?\d{1,3}) did not start or its clock stalled$");
            if(failure.Success&&failure.Groups[1].Value==(side==1?"host":"guest"))
                streamProblem="  streamFailure="+failure.Groups[1].Value+"/"+failure.Groups[2].Value+"/"+failure.Groups[3].Value+"ch";
        }
        public string Streams {get{return "  hostStream="+(hostStream??"unknown")+"  guestStream="+(guestStream??"unknown");}}
        bool StreamsReady {get{return !RequireStreams||(t!=Trial.Tv&&t!=Trial.Radio)||hostStream!=null&&guestStream!=null;}}
        void StreamReport(int side,string body){
            var record=Regex.Match(body,@"^storycoop: stream (host|guest) video=(\d{1,5}x\d{1,5}) audio=([1-9]\d?) advance_ms=(\d{1,7})$");
            if(!record.Success||record.Groups[1].Value!=(side==1?"host":"guest"))return;
            string video=record.Groups[2].Value;
            if(video!=(t==Trial.Tv?"320x180":"0x0")||int.Parse(record.Groups[4].Value)<250)return;
            string summary=video+"/"+record.Groups[3].Value+"ch/"+record.Groups[4].Value+"ms";
            if(side==1)hostStream=summary;else guestStream=summary;
        }
        public string Stop;
        readonly Trial t;
        // Four independent log files. Only the host can report admission or inventory.
        // Client READY lines count once per process, independently of assigned player slot.
        internal readonly AtvSession Roster;
        readonly string[] profiles;
        int guests;
        internal int Clients {get{return (guests&1)+((guests>>1)&1)+((guests>>2)&1);}}
        internal int UniqueProfiles {
            get {
                var ids=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for(int slot=1;slot<profiles.Length;slot++)
                    if(Roster.IsReady(slot)&&profiles[slot]!=null)ids.Add(profiles[slot]);
                return ids.Count;
            }
        }
        internal bool GroupReady {get{return t==Trial.Group&&Stop==null&&HostReady&&Key!=null&&Listening&&
            Roster.ServerSeats==4&&Roster.InWorld==3&&Clients==3&&UniqueProfiles==3;}}
        static readonly Regex InventorySent=new Regex(@"^player_inventory: sent slot ([1-9]|1[0-5]) guid=([a-fA-F0-9]{32}) its per-player inventory \([1-9]\d*-byte blob\)");
        static readonly Regex LostSlot=new Regex(@"^net: peer slot ([0-9]|1[0-5]) closed \(");
        void GroupLine(int side,string line,string body){
            if(side<1||side>4)return;
            bool lost=body.StartsWith("net: session ended")||body.StartsWith("coop state torn down");
            var close=LostSlot.Match(body);
            if(side==1){
                Roster.Observe(line);
                var sent=InventorySent.Match(body);
                if(sent.Success&&sent.Groups[2].Value!=new string('0',32))
                    profiles[int.Parse(sent.Groups[1].Value)]=sent.Groups[2].Value;
                if(close.Success){
                    int slot=int.Parse(close.Groups[1].Value);
                    if(profiles[slot]!=null)Stop="DISCONNECTED";
                    profiles[slot]=null;
                }
                if(lost&&HostReady){Stop="HOST_ENDED";Roster.ResetPeers();}
            }else{
                int flag=1<<(side-2);
                if(body.StartsWith("rig: READY joined"))guests|=flag;
                if(lost||close.Success&&close.Groups[1].Value=="0"){
                    if((guests&flag)!=0)Stop="DISCONNECTED";
                    guests&=~flag;
                }
            }
        }
        public Verdict(Trial test){
            t=test;
            if(t==Trial.Group){Roster=new AtvSession();profiles=new string[16];}
        }
        public bool Complete {get{return Stop==null&&GuestReady&&WorldReady&&StreamsReady&&(Passed&t.Mask)==t.Mask&&(!t.WaitBothDone||Done==3)&&(!t.IsPrint||ModelBits==3)&&(!t.SharedPick||SharedTaken);}}
        static readonly Regex Head=new Regex(@"^\[\d\d:\d\d:\d\d\] \[(?:INFO |WARN |ERROR)\] (.+)$");
        // SIT_PROBE has no native verdict. Require the actual guest sit, the host's matching
        // attachment, multiple seated and standing observations and a collision/drift check.
        bool clientSat,clientUp,hostSat,attached,standing,detached,measured,released;
        int poses,stands,lastTime=-1;
        string chairId,attachId;
        void SeatResult(){
            if(clientSat&&clientUp)Passed|=2;
            if(hostSat&&attached&&attachId==chairId&&poses>=2&&standing&&detached&&stands>=2&&measured&&released)Passed|=1;
        }
        public void Guard(string line){
            if(!t.Seating)return;
            var hit=Regex.Match(line,@"^\s*(?:\[[^\]\r\n]{1,64}\]\s*){0,3}\[StorySeat\] (.+)$");
            if(!hit.Success)return;
            string detail=hit.Groups[1].Value;
            if(detail=="released"&&measured)released=true;
            var check=Regex.Match(detail,@"^check (prop_[a-z0-9_]+_c) samples=(\d{1,8}) pose=([01]) collision=([012]) drift_mm=(\d{1,9})$");
            if(check.Success&&check.Groups[1].Value.Contains(t.SeatKind)&&int.Parse(check.Groups[2].Value)>=8){
                if(check.Groups[3].Value!="1"||check.Groups[4].Value=="1"||int.Parse(check.Groups[5].Value)>50)Stop="FAIL";
                if(check.Groups[4].Value=="0")measured=true;
            }
            SeatResult();
        }
        void Seat(int side,string body){
            if(side==2){
                if(body.StartsWith("[SIT] client: SEATED on prop_",StringComparison.Ordinal)&&body.ToLowerInvariant().Contains(t.SeatKind))clientSat=true;
                if(clientSat&&body=="[SIT] client: unsit ran=1")clientUp=true;
                if(clientSat&&body=="[SIT] client: unsit ran=0")Stop="FAIL";
            }else{
                var claim=Regex.Match(body,@"^chair_seat: HOST slot 1 sits on chair eid=(\d+) seat \d+$");
                if(claim.Success){hostSat=true;chairId=claim.Groups[1].Value;}
                var seat=Regex.Match(body,@"^puppet_seat: slot 1 seated on chair:(\d+) \(attached\)$");
                if(seat.Success){attached=true;attachId=seat.Groups[1].Value;}
                if(hostSat&&body=="chair_seat: HOST slot 1 got up from chair eid="+chairId)standing=true;
                if(attached&&body=="puppet_seat: slot 1 released (detached)")detached=true;
                var pose=Regex.Match(body,@"^\[SIT\] host t=(\d{1,4}): client body \([^)]+\) seatPose ([01])$");
                if(pose.Success){
                    int second=int.Parse(pose.Groups[1].Value);if(second<=lastTime)return;
                    lastTime=second;
                    bool on=pose.Groups[2].Value=="1";
                    if(second>=44&&second<=60&&attached&&hostSat){
                        if(on)poses++;else Stop="FAIL";
                    }
                    if(second>=72&&standing&&detached){
                        if(!on)stands++;else Stop="FAIL";
                    }
                }
            }
            SeatResult();
        }
        // bg447 can silently substitute a beer can when the requested class is absent.
        // Confirm the control and the SAME guest action on both sides, then both DONE lines.
        public bool CrateLoaded;
        public int ControlHits,HostReport,GuestHits,WorldReports;
        int crateDone,holds;
        // A failed control and a failed client strike still have a peer stage.
        // Keep the failure latched while reading the rest of the bounded drill.
        bool observeAfterFailure,abortCrate;
        public bool WaitForCratePeers {get{return Stop=="FAIL"&&observeAfterFailure&&!abortCrate&&crateDone!=3;}}
        public bool GuestStriking {get;private set;}
        public bool HostStriking {get{return before!=null&&aimSamples>0&&ControlAttempts<0;}}
        string before,after,firstRange;
        bool controlFailed;
        int aimSamples,aimTarget,aimBlocked,aimClear;
        // This records only the host's first target. The remaining stages can
        // fail independently. Neither a sight ray nor a swing proves a hit.
        public string HostControl {
            get {
                if(!CrateLoaded||(holds&1)==0||ControlAttempts<=0||before==null||after==null)return "UNKNOWN";
                if(controlFailed&&after!="gone")return "STILL_PRESENT";
                return !controlFailed&&ControlHits==ControlAttempts&&after=="gone"?"BROKEN":"UNKNOWN";
            }
        }
        static readonly Regex StateLine=new Regex(@"^crowbar: (before first strike|host control end) (gone|no physicsImpact|health=(-?\d{1,8}\.\d) unbreakable=[01] resistance=-?\d{1,8}\.\d{2})$");
        static readonly Regex AimLine=new Regex(@"^crowbar: aim ([1-9]|[1-3][0-9]|40) sight=(target|blocked|clear|unknown) range_cm=(\d{1,6})$");
        void HostObservation(string body){
            var state=StateLine.Match(body);
            if(state.Success){
                string value=state.Groups[3].Success?state.Groups[3].Value:state.Groups[2].Value=="gone"?"gone":"noComponent";
                if(state.Groups[1].Value=="before first strike"){
                    if(value!="gone"&&before==null)before=value;
                }else if(before!=null)after=value;
                return;
            }
            if(before==null||after!=null)return;
            var aim=AimLine.Match(body);if(!aim.Success)return;
            if(firstRange==null)firstRange=aim.Groups[3].Value;
            aimSamples++;
            switch(aim.Groups[2].Value){
                case "target":aimTarget++;break;
                case "blocked":aimBlocked++;break;
                case "clear":aimClear++;break;
            }
        }
        public int ControlAttempts=-1,GuestAttempts=-1;
        public string CrateDetail {
            get {
                return "  controlAttempts="+Count(ControlAttempts)+"  guestAttempts="+Count(GuestAttempts)
                    +"  hostControl="+HostControl+"  hpBefore="+(before??"unknown")+"  hpAfter="+(after??"unknown")
                    +"  firstRangeCm="+(firstRange??"unknown")+"  aimTarget="+aimTarget+"  aimBlocked="+aimBlocked
                    +"  aimClear="+aimClear+"  aimUnknown="+(aimSamples-aimTarget-aimBlocked-aimClear)
                    +"  guestBreakAttempts="+Count(GuestHits>0?GuestHits:-1)+"  hostReport="+Count(HostReport>0?HostReport:-1)
                    +"  worldMask="+WorldReports+"  crateDone="+crateDone;
            }
        }
        static string Count(int n){return n<0?"unknown":n.ToString();}
        static readonly Regex ControlRun=new Regex(@"^crowbar: (?:PASS|FAIL) 1: the host's own crowbar broke its target \((0|[1-9]|[1-3][0-9]|40) strikes ran\)$");
        static readonly Regex GuestRun=new Regex(@"^crowbar: (?:PASS|FAIL) 2: the client's crowbar broke its copy of the target \((0|[1-9]|[1-3][0-9]|40) strikes ran\)$");
        const string Hits=@"([1-9]|[1-3][0-9]|40)";
        static int HitsIn(string s,string pattern){
            var m=Regex.Match(s,pattern);
            return m.Success?int.Parse(m.Groups[1].Value):0;
        }
        void Crate(int side,string body){
            if(!body.StartsWith("crowbar: ",StringComparison.Ordinal))return;
            if(side==1&&ControlAttempts<0&&CrateLoaded&&(holds&1)!=0)HostObservation(body);
            if(side==2&&GuestAttempts<0&&(holds&2)!=0&&body.StartsWith("crowbar: strike ",StringComparison.Ordinal))
                GuestStriking=true;
            bool failed=body.StartsWith("crowbar: FAIL ",StringComparison.Ordinal);
            if(failed||body.StartsWith("crowbar: PASS ",StringComparison.Ordinal)){
                var ran=(side==1?ControlRun:GuestRun).Match(body);
                if(ran.Success){
                    int count=int.Parse(ran.Groups[1].Value);
                    if(side==1){ControlAttempts=count;controlFailed=failed;}
                    else GuestAttempts=count;
                }
                if(failed){
                    Stop="FAIL";
                    if(ran.Success||side==1&&body.StartsWith("crowbar: FAIL 2: the client's crowbar broke the target on the host (",StringComparison.Ordinal)
                        ||body.StartsWith("crowbar: FAIL 3: ",StringComparison.Ordinal))
                        observeAfterFailure=true;
                    else abortCrate=true; // Missing class, spawn or inventory. No valid next stage.
                    return;
                }
            }
            if(body=="crowbar: DONE fails=0")crateDone|=side;
            else if(Regex.IsMatch(body,@"^crowbar: DONE fails=[1-9]\d*$")){
                Stop="FAIL";crateDone|=side;observeAfterFailure=true;
            }
            if(body.StartsWith("crowbar: PASS ",StringComparison.Ordinal)){
                string msg=body.Substring("crowbar: PASS ".Length);
                if(side==1){
                    const string cls="1: the target class is loaded: ";
                    if(msg.StartsWith(cls,StringComparison.Ordinal)){
                        CrateLoaded=msg.Substring(cls.Length).Equals(t.CrateClass,StringComparison.OrdinalIgnoreCase);
                        if(!CrateLoaded){abortCrate=true;if(Stop==null)Stop="INCOMPLETE";}
                    }
                    if(msg=="1: the host holds a crowbar")holds|=1;
                    if(msg.StartsWith("1: the host's own crowbar broke its target (",StringComparison.Ordinal))
                        ControlHits=HitsIn(msg,@"^1: the host's own crowbar broke its target \("+Hits+@" strikes ran\)$");
                    if(msg.StartsWith("2: the client's crowbar broke the target on the host (",StringComparison.Ordinal))
                        HostReport=HitsIn(msg,@"^2: the client's crowbar broke the target on the host \(client says: gone after "+Hits+@" strikes\)$");
                    if(Regex.IsMatch(msg,@"^3: the client's crowbar broke a save-loaded prop on the host \(client says: [^|\r\n]+\|gone after "+Hits+@" strikes, eid \d+\)$"))WorldReports|=1;
                }else{
                    if(msg=="2: the client holds a crowbar")holds|=2;
                    if(msg.StartsWith("2: the client's crowbar broke its copy of the target (",StringComparison.Ordinal))
                        GuestHits=HitsIn(msg,@"^2: the client's crowbar broke its copy of the target \("+Hits+@" strikes ran\)$");
                    if(Regex.IsMatch(msg,@"^3: the client's crowbar broke its copy of a save-loaded prop \(eid \d+, "+Hits+@" strikes ran\)$"))WorldReports|=2;
                }
            }
            if(crateDone==3&&Stop==null){
                if(CrateLoaded&&holds==3&&ControlHits>0&&GuestHits>0&&GuestHits==HostReport&&(WorldReports==0||WorldReports==3))
                    Passed=3;
                else Stop="INCOMPLETE";
            }
        }
        public string JoinReason;
        static string JoinDiagnostic(string body){
            if(body.EndsWith("the bracket began before the twin showed"))return "clone-not-ready";
            if(body.EndsWith("the bracket began before the destroy"))return "original-not-removed";
            if(body.EndsWith("the twin did not show with a key before the bracket"))return "no-clone-key";
            if(body.EndsWith("the bracket was never seen waiting"))return "no-wait-observed";
            if(body.EndsWith("the client ended inconclusive"))return "inconclusive-client";
            if(body.Contains("not the host's first can"))return "different-keys";
            if(body.Contains("no ground under the placement spot"))return "ground-not-found";
            if(body.Contains("the key index did not answer"))return "index-not-ready";
            if(body.Contains("the placed can did not show with a key"))return "missing-host-key";
            if(body.Contains("the gamemode's spawnPropThroughGamemode did not run"))return "spawn-unavailable";
            return "other";
        }
        public void Take(int side,string line){
            var m=Head.Match(line);if(!m.Success)return;
            string body=m.Groups[1].Value;
            if(t.IsPrint){
                var match=Regex.Match(body,@"\Aprinter_models: 'mvtest' is \d+ file\(s\), hash ([a-f0-9]{16})\z");
                if(match.Success){
                    if(match.Groups[1].Value==ModelHash)ModelBits|=side;
                    else Stop="FAIL";
                }
            }
            if(side==1){
                var id=Regex.Match(body,@"^(?:peer_)?identity: .*?\bdial=(gen:[a-f0-9]{64})\b");
                if(id.Success)Key=id.Groups[1].Value;
                if(body.StartsWith("net: host listening on port "+Invitation.Port))Listening=true;
                if(body.StartsWith("rig: READY hosting"))HostReady=true;
                if(body.StartsWith("rig: READY peer-world-ready slot=1"))WorldReady=true;
            }else if(body.StartsWith("rig: READY joined"))GuestReady=true;
            if(t==Trial.Group){GroupLine(side,line,body);return;}
            if(t.Tag=="crowbar"){Crate(side,body);return;}
            if(t.Seating){Seat(side,body);return;}
            if(t.Id=="lab_atv")TrackRide(side,body);
            if(side==1&&t.SharedPick&&body=="storycoop: shared picture accepted")SharedTaken=true;
            if(t==Trial.Tv||t==Trial.Radio)MediaReport(side,body);
            if((t==Trial.Tv||t==Trial.Radio)&&body.StartsWith("rig: VERDICT "+t.Tag+" FAIL -- step ",StringComparison.Ordinal)){
                var step=Regex.Match(body,@" FAIL -- step ([1-9][0-9]?) \(");
                if(step.Success)MediaStep=int.Parse(step.Groups[1].Value);
                if(side==1&&body.Contains("the host took the edit and its device reads ")){
                    var state=Regex.Match(body,@"\bplaying=([01]) .{0,180}\bseconds=(\d{1,8})$");
                    if(state.Success)MediaState="playing="+state.Groups[1].Value+"  seconds="+state.Groups[2].Value;
                }
            }
            string who=side==1?"host":"client";
            string prefix="rig: VERDICT "+t.Tag+" ";
            if(t.Tag=="atv-passenger")prefix="atv-passenger: VERDICT "+who+" ";
            if(t.Tag=="JPL"){
                if(t.WaitBothDone&&body=="[JPL-DRILL] "+who+" DONE"&&(Passed&side)!=0)Done|=side;
                prefix="[JPL-DRILL] "+who+" "+t.Value+" ";
                if(side==2&&t==Trial.Swing){
                    // The client logs the actual result, while only the host prints a swing verdict.
                    if(Regex.IsMatch(body,@"^\[JPL-DRILL\] client swing: copy gone after [1-9][0-9]* swings$"))Passed|=2;
                    if(body.StartsWith("[JPL-DRILL] client swing: copy stands after ",StringComparison.Ordinal))Stop="FAIL";
                    if(body==prefix+"PASS")return;
                }
            }
            if(t.Tag=="CI")prefix="[CI-DRILL] "+who+" "+t.Value+" ";
            if(t.Tag=="throw"||t.Tag=="fall"){
                prefix=t.Tag=="throw"?"[THROW-DRILL] ":"[FALL-DRILL] ";
                if(!body.StartsWith(prefix,StringComparison.Ordinal))return;
                if(body.Contains("ABANDONED"))Stop="INCOMPLETE";
                if(body.Contains("FAIL"))Stop="FAIL";
                if(body.StartsWith(prefix+who+" DONE in session ")&&
                    (t.Tag=="throw"?body.EndsWith("digest equal"):body.EndsWith("-- PASS")))Passed|=side;
                return;
            }
            if(t.Tag=="atv-passenger"&&body.StartsWith("atv-passenger: VERDICT ABORT"))Stop="INCOMPLETE";
            if(!body.StartsWith(prefix,StringComparison.Ordinal))return;
            string status=body.Substring(prefix.Length).Split(' ')[0].TrimEnd(':');
            if(status=="PASS")Passed|=side;
            else if(status=="FAIL")Stop="FAIL";
            else if(status=="INVALID"||status=="ABORT"||status=="INCONCLUSIVE"){
                if(Stop==null)Stop="INCOMPLETE";
                if(t.Tag=="JPL"&&(JoinReason==null||side==2))JoinReason=who+"-"+JoinDiagnostic(body);
            }
        }
    }
}
