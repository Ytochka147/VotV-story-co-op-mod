using System;
using System.IO;
using System.Net;
using System.Linq;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Collections.Generic;

namespace StoryCoop {
    internal sealed partial class Launcher {
        MediaPanel panel;
        PosterPicker poster;
        static string MediaText(string ru,string en,string uk){return MediaFiles.T(ru,en,uk);}
        async Task SetupContent(ProcessStartInfo start,IProgress<string> progress){
            start.EnvironmentVariables.Remove("STORYCOOP_ART_V1");
            start.EnvironmentVariables.Remove("STORYCOOP_PICKS_V1");
            start.EnvironmentVariables.Remove("STORYCOOP_ASSETS_V2");
            if(!session.IsHost&&(session.Invite==null||!session.Invite.Content)){
                if(session.Mode==Route.Join&&MessageBox.Show(this,MediaText(
                    "В коде отключён обмен Assets. Попроси хоста выбрать «Объединить Assets» и прислать новый код. Войти без общего контента?",
                    "This code has sharing disabled. Ask the host to choose Merge Assets and send a new code. Join without shared content?",
                    "У коді вимкнено обмін Assets. Попроси хоста вибрати «Об’єднати Assets» і надіслати новий код. Увійти без спільного вмісту?"),
                    "StoryCoop / Assets",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)
                    throw new OperationCanceledException();
                return;
            }
            var share=new MediaSync{NoticeFile=Path.Combine(session.Bin,"StoryCoop.media")};session.Share=share;
            try{
                share.PickFile=Path.Combine(session.Bin,"sc-picks-"+Guid.NewGuid().ToString("N")+".idx");
                var local=Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                var input=MediaFiles.Personal(setup.Root,local);
                var extra=MediaFiles.OtherPersonal(setup.Root,local,input);
                if(session.IsHost){
                    share.Active=MediaSync.HostAssets(setup.Root);
                    var address=network.Text.Trim();
                    bool localPort;
                    using(var choice=new ContentChoice(share.Active,input,false,extra,address)){
                        var selection=choice.ShowDialog(this);
                        if(selection==DialogResult.No){StopContent();return;}
                        if(selection!=DialogResult.OK)throw new OperationCanceledException();
                        input=choice.Source;extra=choice.Extra;share.AllowGuest=choice.Receive;
                        localPort=choice.Ports.Local;share.Art.GuestsAllowed=choice.PosterAccess;
                    }
                    await Task.Run(delegate{
                        share.Personal=input;share.Extra=extra;
                        progress.Report(MediaText("Сравниваю папки Assets…","Comparing Assets folders…","Порівнюю теки Assets…"));
                        share.OpenHost(setup.Root,progress.Report);
                        share.Start(address,session.Secret,MediaSync.Port);
                    });
                    if(localPort&&!share.LocalAvailable){
                        try{share.AddLocalListener(session.Secret);}
                        catch(System.Net.Sockets.SocketException){
                            if(MessageBox.Show(this,MediaText(
                                "Локальный TCP 47622 занят или недоступен. Продолжить только через адрес из приглашения?",
                                "Local TCP 47622 is busy or unavailable. Use the invitation address only?",
                                "Локальний TCP 47622 зайнятий або недоступний. Продовжити лише через адресу запрошення?"),
                                "Porthole",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)
                                throw new OperationCanceledException();
                        }
                    }
                }else {
                    var inv=session.Invite;
                    share.Cache=Path.Combine(setup.Root,"GuestCache",MediaFiles.Id(inv.HostKey).Substring(0,12));
                    using(var choice=new ContentChoice(share.Cache,input,true,extra,inv.Address)){
                        var selection=choice.ShowDialog(this);
                        if(selection==DialogResult.No){StopContent();return;}
                        if(selection!=DialogResult.OK)throw new OperationCanceledException();
                        input=choice.Source;extra=choice.Extra;
                        share.Route=new AssetRoute(inv.Address,choice.Ports.Forward);
                        if(choice.Receive){start.EnvironmentVariables["VOTVCOOP_CONTENT_CUSTOM"]="all";share.Art.Approved=true;}
                    }
                    progress.Report(MediaText("Получаю контент хоста…","Receiving host content…","Отримую вміст хоста…"));
                    share.Personal=input;share.Extra=extra;
                    while(true){
                        try{
                            await Task.Run(()=>share.JoinSelected(inv,progress.Report));
                            break;
                        }catch(AssetConnectError failure){
                            using(var dialog=new AssetRetry(failure,inv.Address,share.Route)){
                                var result=dialog.ShowDialog(this);
                                if(result==DialogResult.No){
                                    start.EnvironmentVariables.Remove("VOTVCOOP_CONTENT_CUSTOM");
                                    StopContent();return;
                                }
                                if(result!=DialogResult.Retry)throw new OperationCanceledException();
                                share.Route=new AssetRoute(inv.Address,dialog.Ports.Forward);
                            }
                        }
                    }
                }
                // Native bg447 installs this path on BeginPlay and after setSettings. It does not modify data.sav.
                if(share.Count==0&&MessageBox.Show(this,MediaText(
                    "В общей папке Assets нет подходящих файлов. Проверь выбранный путь и форматы PNG, MP4, MP3. Продолжить с пустым каталогом?",
                    "No supported files in the merged Assets folder. Check the source path and PNG, MP4 or MP3 formats. Continue with an empty library?",
                    "У спільній теці Assets немає підтримуваних файлів. Перевір шлях і формати PNG, MP4, MP3. Продовжити з порожньою текою?"),
                    "StoryCoop / Assets",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)
                    throw new OperationCanceledException();
                share.Bind(start);
                progress.Report(share.Status);
            }catch(OperationCanceledException){StopContent();throw;}
            catch(Exception e){
                StopContent();
                start.EnvironmentVariables.Remove("VOTVCOOP_CONTENT_CUSTOM");
                start.EnvironmentVariables.Remove("STORYCOOP_ASSETS_V2");
                start.EnvironmentVariables.Remove("VOTVCOOP_RIG_ASSET_FOLDER");
                start.EnvironmentVariables.Remove("STORYCOOP_ART_V1");
                start.EnvironmentVariables.Remove("STORYCOOP_PICKS_V1");
                string title=MediaText("Обмен недоступен. Продолжить без него?","Sharing unavailable. Continue without it?","Обмін недоступний. Продовжити без нього?");
                if(MessageBox.Show(this,e.Message+"\n\nTCP "+(share.Route==null?"47622":share.Route.Display)+"  •  "+title,"StoryCoop",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)throw;
            }
        }
        void StopContent(){
            if(poster!=null){poster.Dispose();poster=null;}
            if(panel!=null){panel.End();panel=null;}
            if(session!=null&&session.Share!=null){session.Share.Dispose();session.Share=null;}
        }
        [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
        sealed class GameWindow:IWin32Window {
            public IntPtr Handle {get;set;}
        }
        void ShowContent(){
            if(session.Share!=null)session.Share.Art.Ready=session.Connected&&session.Ready&&!session.Failed;
            if(session.Connected&&session.Invite!=null&&session.Share!=null){
                if(!session.AssetsJoined){
                    session.AssetsJoined=true;
                    // Re-import after the world settings arrive, even if a menu or
                    // a previous gamemode imported the catalog before the handshake.
                    lock(session.Share.Gate)session.Share.Signal();
                }
                session.Share.Follow(session.Invite);
            }
            var request=session.MediaRequest;
            session.MediaRequest=null;
            if(request==null||game==null||game.HasExited)return;
            game.Refresh();
            IntPtr target=game.MainWindowHandle;
            if(target==IntPtr.Zero||GetForegroundWindow()!=target)return;
            if(session.Share==null){
                session.Decoration.Hint=MediaText("При запуске включи общий каталог.","Enable the shared library at launch.","Увімкни спільну теку під час запуску.");
                session.Decoration.Until=DateTime.UtcNow.AddSeconds(12);return;
            }
            if(panel!=null&&!panel.IsDisposed){panel.Activate();return;}
            if(poster!=null&&!poster.IsDisposed){poster.Activate();return;}
            if(request=="poster"){
                poster=new PosterPicker(session,session.PosterTarget);
                poster.Show(new GameWindow{Handle=target});poster.Activate();return;
            }
            panel=new MediaPanel(session,request);
            panel.Show(new GameWindow{Handle=target});panel.Activate();
        }
    }

    // Never infer an extra destination from the invitation. A forwarded TCP
    // port is selected locally and can only point to loopback.
    internal sealed class AssetPortBox:Panel {
        readonly CheckBox local=new CheckBox();
        readonly NumericUpDown number=new NumericUpDown();
        readonly Label description=new Label();
        internal bool Local {get{return local.Checked;}}
        internal int Forward {get{return Local?(int)number.Value:0;}}
        static string T(string ru,string en,string uk){return MediaFiles.T(ru,en,uk);}
        internal AssetPortBox(bool guest,string address,int selected=0){
            bool loop=address=="127.0.0.1";
            Size=new Size(570,104);
            ForeColor=Color.WhiteSmoke;BackColor=Color.FromArgb(29,45,61);
            local.SetBounds(10,4,451,32);
            local.Text=guest?T("Porthole · локальный TCP-порт для Assets","Porthole · local TCP port for Assets","Porthole · локальний порт TCP для Assets"):
                loop?"Porthole   /   127.0.0.1   ·   TCP 47622":T("Porthole · также принимать Assets на 127.0.0.1",
                "Porthole · also accept Assets on 127.0.0.1","Porthole · також приймати Assets на 127.0.0.1");
            number.Minimum=1024;number.Maximum=65535;number.Value=selected==0?MediaSync.Port:selected;
            number.SetBounds(462,8,96,28);number.Visible=guest;
            number.AccessibleName="Porthole TCP";Controls.Add(number);
            description.SetBounds(10,40,550,60);description.ForeColor=Color.Aquamarine;
            Controls.Add(description);Controls.Add(local);
            local.Checked=loop||selected!=0;local.Enabled=!loop;
            Action show=delegate{
                number.Enabled=guest&&Local;
                if(Local){
                    description.Text=guest?T(
                        "Прими TCP 47622 в Porthole. Укажи здесь локальный порт, который видишь у себя. Для игры оставь UDP 47621.",
                        "Accept TCP 47622 in Porthole. Enter the local port shown on this PC. Keep UDP 47621 for the game.",
                        "Прийми TCP 47622 в Porthole. Вкажи тут локальний порт, який бачиш у себе. Для гри залиш UDP 47621."):
                        T("Предложи каждому гостю TCP 47622 для StoryCoop.exe. Если игра идёт через обмен портами, предложи и UDP 47621.",
                        "Offer TCP 47622 for StoryCoop.exe to each guest. If the game uses port sharing too, also offer UDP 47621.",
                        "Запропонуй кожному гостю TCP 47622 для StoryCoop.exe. Якщо гра теж використовує обмін портами, додай UDP 47621.");
                }else description.Text="TCP "+address+":47622   ·   "+T(
                    "Для LAN или Porthole Virtual LAN оставь как есть. Для отдельного порта включи Porthole выше.",
                    "Keep this for LAN or Porthole Virtual LAN. For a separate local port enable Porthole above.",
                    "Для LAN або Porthole Virtual LAN залиш як є. Для окремого локального порту увімкни Porthole вище.");
            };
            local.CheckedChanged+=delegate{show();};show();
        }
    }

    internal sealed class AssetRetry:Form {
        internal readonly AssetPortBox Ports;
        static string T(string ru,string en,string uk){return MediaFiles.T(ru,en,uk);}
        internal AssetRetry(AssetConnectError failure,string gameAddress,AssetRoute current){
            Font=new Font("Segoe UI",10);ClientSize=new Size(610,364);
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
            BackColor=Color.FromArgb(18,30,44);ForeColor=Color.WhiteSmoke;
            StartPosition=FormStartPosition.CenterParent;Text="StoryCoop   /   Assets";
            Controls.Add(new Label{Left=20,Top=12,Width=570,Height=28,ForeColor=Color.Aquamarine,
                Text="TCP   "+current.Display+"    /    "+(failure.WrongSession?"CODE":failure.Connected?"HELLO":failure.Reason.ToString())});
            Controls.Add(new Label{Left=20,Top=43,Width=570,Height=54,Text=failure.Message});
            Controls.Add(new Label{Left=20,Top=100,Width=570,Height=63,Text=T(
                "В виртуальной LAN проверь адрес хоста и доступ к TCP 47622 для StoryCoop.exe. При обмене портами хост предлагает TCP отдельно от игрового UDP.",
                "For Virtual LAN, check the host address and access to TCP 47622 for StoryCoop.exe. For port sharing, the host offers TCP separately from game UDP.",
                "У віртуальній LAN перевір адресу хоста і доступ до TCP 47622 для StoryCoop.exe. Для обміну портами хост пропонує TCP окремо від ігрового UDP.")});
            Ports=new AssetPortBox(true,gameAddress,current.Local?current.Port:0){Left=20,Top=170};
            Controls.Add(Ports);
            var cancel=Choice(20,144,T("Назад","Back","Назад"),DialogResult.Cancel,false);
            Choice(175,193,T("Войти без Assets","Join without Assets","Увійти без Assets"),DialogResult.No,false);
            var retry=Choice(379,211,T("Повторить","Retry","Повторити"),DialogResult.Retry,true);
            CancelButton=cancel;AcceptButton=retry;
        }
        Button Choice(int x,int w,string caption,DialogResult dialog,bool primary){
            var b=new Button{Left=x,Top=295,Width=w,Height=46,DialogResult=dialog,Text=caption,FlatStyle=FlatStyle.Flat,
                ForeColor=primary?Color.Black:Color.WhiteSmoke,BackColor=primary?Color.Aquamarine:Color.FromArgb(48,65,84)};
            b.FlatAppearance.BorderSize=0;Controls.Add(b);return b;
        }
    }

    internal sealed class ContentChoice:Form {
        string selected;
        readonly CheckBox allowPosters;
        internal bool PosterAccess {get{return allowPosters!=null&&allowPosters.Checked;}}
        readonly CheckBox copy=new CheckBox(),accept=new CheckBox(),both=new CheckBox();
        readonly string secondary;
        internal readonly AssetPortBox Ports;
        internal string Extra {get{return copy.Checked&&both.Enabled&&both.Checked?secondary:null;}}
        internal string Source {get{return copy.Checked?selected:null;}}
        internal bool Receive {get{return accept.Checked;}}
        static string T(string ru,string en,string uk){return MediaFiles.T(ru,en,uk);}
        internal ContentChoice(string path,string input,bool guest=false):this(path,input,guest,null){}
        internal ContentChoice(string path,string input,bool guest,string extra,string address="127.0.0.1"){
            selected=input;secondary=extra;
            int dy=extra==null?0:60;
            Text="StoryCoop   /   "+T("Общий каталог","Shared library","Спільна тека");
            Font=new Font("Segoe UI",10);ClientSize=new Size(604,432+dy);FormBorderStyle=FormBorderStyle.FixedDialog;
            StartPosition=FormStartPosition.CenterParent;MaximizeBox=MinimizeBox=false;
            BackColor=Color.FromArgb(18,30,44);ForeColor=Color.WhiteSmoke;
            Controls.Add(new Label{Left=20,Top=10,Width=569,Height=70,Text=guest?T(
                "Сверим Assets с хостом и докачаем недостающее. Отмеченные медиа и модели из всех подпапок получат хост и другие игроки, в том числе в будущих партиях. Делись только с теми, кому доверяешь.",
                "Compare Assets and fetch missing files. Selected media and models, including subfolders, go to the host and other players, including in later games. Share only with trusted players.",
                "Звіримо Assets і докачаємо відсутнє. Позначені медіа й моделі з підпапок отримають хост та інші гравці, зокрема в майбутніх іграх. Ділися лише з тими, кому довіряєш."):T(
                "При входе каждого гостя сверим выбранные Assets и подпапки. По коду доступны медиа и модели, включая прежние SharedAssets. Полученные файлы останутся для будущих партий. TCP 47622.",
                "At each join, compare selected Assets folders and subfolders. Code holders receive media and models, including old SharedAssets. Contributions remain for future games. TCP 47622.",
                "При вході гостя звіримо вибрані Assets та підтеки. За кодом доступні медіа та моделі, включно зі старими SharedAssets. Файли залишаться для наступних ігор. TCP 47622.")});
            Controls.Add(new Label{Left=20,Top=81,Width=562,Height=24,AutoEllipsis=true,Text=path,ForeColor=Color.Aquamarine});
            copy.SetBounds(18,113,565,28);copy.Checked=Directory.Exists(input);
            copy.Text=guest?T("Отправить все поддерживаемые файлы из этой папки при входе","Send all supported files from this folder on join","Надіслати всі підтримувані файли з цієї теки під час входу"):T("Добавить поддерживаемые файлы из моей папки Assets","Include supported files from my Assets folder","Додати підтримувані файли з моєї теки Assets");Controls.Add(copy);
            var info=new Label{Left=39,Top=151,Width=434,Height=25,AutoEllipsis=true,Text=selected};Controls.Add(info);
            var browse=new Button{Left=482,Top=145,Width=96,Height=35,Text="…",ForeColor=Color.Black,BackColor=Color.Gainsboro};
            browse.Click+=delegate{using(var box=new FolderBrowserDialog{SelectedPath=selected,Description="VotV / Assets"}){
                if(box.ShowDialog(this)==DialogResult.OK){
                    selected=info.Text=box.SelectedPath;
                    both.Checked=false;both.Enabled=false;copy.Checked=true;
                }
            }};Controls.Add(browse);
            if(extra!=null){
                both.SetBounds(18,183,565,28);
                both.Text=T("Также включить файлы из обычной игры","Also include the original game’s Assets folder","Також додати файли зі звичайної гри");
                both.Checked=true;both.Enabled=copy.Checked;Controls.Add(both);
                Controls.Add(new TextBox{Left=39,Top=214,Width=525,Height=25,ReadOnly=true,
                    Text=extra,BorderStyle=BorderStyle.None,ForeColor=Color.LightSteelBlue,BackColor=BackColor});
                copy.CheckedChanged+=delegate{both.Enabled=copy.Checked&&String.Equals(selected,input,StringComparison.OrdinalIgnoreCase);};
            }
            accept.SetBounds(18,191+dy,565,39);accept.Checked=!guest;
            accept.Text=guest?T("Доверять всему контенту Multivoid до выхода, включая плакаты","Trust all Multivoid content until exit, including posters","Довіряти всьому вмісту Multivoid до виходу, зокрема плакатам"):T("Принимать выбранные гостем файлы в общий каталог","Allow guest contributions to the shared library","Дозволити гостю додавати вибрані файли до спільної теки");Controls.Add(accept);
            if(!guest){
                allowPosters=new CheckBox{Left=18,Top=230+dy,Width=566,Height=30,Checked=true,Text=T(
                    "Разрешить гостям менять изображения на плакатах рядом",
                    "Allow guests to change images on nearby posters",
                    "Дозволити гостям змінювати зображення на плакатах поруч")};
                Controls.Add(allowPosters);dy+=30;ClientSize=new Size(604,432+dy);
            }
            Ports=new AssetPortBox(guest,address){Left=18,Top=238+dy};Controls.Add(Ports);
            Controls.Add(new Button{Left=20,Top=360+dy,Width=242,Height=44,Text=T("Без обмена","Without sharing","Без обміну"),DialogResult=DialogResult.No,
                ForeColor=Color.Black,BackColor=Color.Gainsboro});
            var go=new Button{Left=280,Top=360+dy,Width=298,Height=44,Text=T("Объединить Assets","Merge Assets","Об’єднати Assets"),
                DialogResult=DialogResult.OK,ForeColor=Color.Black,BackColor=Color.Aquamarine};Controls.Add(go);
            AcceptButton=go;
            if(guest){
                Action update=delegate{
                    go.Text=copy.Checked?T("Объединить Assets","Merge Assets","Об’єднати Assets"):
                        T("Только получить","Receive only","Лише отримати");
                };
                copy.CheckedChanged+=delegate{update();};update();
            }
        }
    }

    internal sealed class MediaPanel:Form {
        static string T(string ru,string en,string uk){return MediaFiles.T(ru,en,uk);}
        readonly Session current;readonly MediaSync share;
        readonly CancellationTokenSource stop=new CancellationTokenSource();
        readonly TextBox url=new TextBox{MaxLength=2048};
        readonly ComboBox type=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList};
        readonly Label info=new Label(),help=new Label();
        readonly Button fetch=new Button(),add=new Button(),sync=new Button();
        bool working;
        Button Command(Button b,int x,int width,string label,Action run,bool primary){
            b.SetBounds(x,185,width,39);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;
            b.BackColor=primary?Color.Aquamarine:Color.FromArgb(48,65,84);b.ForeColor=primary?Color.Black:Color.White;
            b.Text=label;b.Click+=delegate{run();};Controls.Add(b);return b;
        }
        internal MediaPanel(Session s,string kind){
            current=s;share=s.Share;Text="StoryCoop    /    "+T("Общий каталог","Shared library","Спільна тека");
            AutoScaleMode=AutoScaleMode.None;ClientSize=new Size(600,313);Font=new Font("Segoe UI",10);
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=ShowInTaskbar=false;
            StartPosition=FormStartPosition.CenterParent;KeyPreview=true;BackColor=Color.FromArgb(17,29,43);ForeColor=Color.WhiteSmoke;
            type.SetBounds(20,19,259,35);
            type.Items.AddRange(T("Плакаты|Ковры|Флаги|Наклейки|Картины • H|Картины • S|Картины • V|Картины • T|Радио|Телевизор|3D-принтер",
                "Posters|Rugs|Flags|Stickers|Pictures • H|Pictures • S|Pictures • V|Pictures • T|Radio|TV|3D printer",
                "Плакати|Килими|Прапори|Наліпки|Картини • H|Картини • S|Картини • V|Картини • T|Радіо|Телевізор|3D-принтер").Split('|'));
            Controls.Add(type);
            Controls.Add(new Label{Left=309,Top=21,Width=269,Height=26,TextAlign=ContentAlignment.TopRight,ForeColor=Color.Aquamarine,
                Text=(s.IsHost?T("Хост","Host","Хост"):T("Гость","Guest","Гість"))+"   /   Ctrl+F9   •   Ctrl+Y"});
            help.SetBounds(20,62,555,64);Controls.Add(help);
            url.SetBounds(20,133,557,32);Controls.Add(url);
            Command(fetch,20,161,"YouTube",YouTube,true);
            Command(add,190,154,T("Выбрать файл","Choose file","Вибрати файл"),SelectFile,false);
            Command(sync,353,135,T("Сверить","Sync","Звірити"),()=>Run(null),false);
            Command(new Button(),497,81,"Esc",Close,false);
            info.SetBounds(20,236,560,71);info.ForeColor=Color.Aquamarine;Controls.Add(info);
            type.SelectedIndexChanged+=delegate{RefreshActions();};
            type.SelectedIndex=kind=="tv"?9:kind=="radio"?8:0;
            string shown=share.Status+"\r\n"+share.GameStatus;
            info.Text=shown;
            var monitor=new System.Windows.Forms.Timer{Interval=1000};
            monitor.Tick+=delegate{
                if(working||!Visible)return;
                string latest=share.Status+"\r\n"+share.GameStatus;
                if(latest!=shown){shown=latest;info.Text=latest;}
            };
            Shown+=delegate{monitor.Start();};
            Disposed+=delegate{monitor.Dispose();};
            Shown+=delegate{if(url.Enabled)url.Focus();};
            KeyDown+=delegate(object sender,KeyEventArgs e){
                if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Close();}
                if(e.KeyCode==Keys.Enter&&url.Focused&&fetch.Enabled){e.SuppressKeyPress=true;YouTube();}
            };
            FormClosing+=delegate(object sender,FormClosingEventArgs e){
                stop.Cancel();if(working&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;Hide();}
            };
        }
        void RefreshActions(){
            bool write=current.IsHost||share.CanPush;
            int k=type.SelectedIndex;bool link=k==8||k==9;
            help.Text=!write?T("Хост отключил добавление файлов гостем.","Guest contributions are disabled.","Хост вимкнув додавання файлів гостем."):
                link?T("Вставь ссылку YouTube по Ctrl+V или выбери файл. В общий каталог попадёт копия. Импортируй только разрешённый к загрузке и передаче контент.",
                "Paste a YouTube link with Ctrl+V or choose a file. A copy goes to the shared library. Only import content you have permission to download and share.",
                "Встав посилання YouTube через Ctrl+V або вибери файл. Копія потрапить до спільної теки. Імпортуй лише дозволений для завантаження й поширення вміст."):
                k==10?T("Выбери Имя\\Имя.obj. Вместе с моделью будут переданы MTL и все PNG из её папки.",
                "Choose Name\\Name.obj. Its MTL and all PNGs in that folder will be shared.",
                "Вибери Назва\\Назва.obj. Разом із моделлю буде передано MTL і всі PNG з її теки."):
                T("Выбери PNG. Файл будет доступен всем игрокам.","Choose a PNG to share with all players.","Вибери PNG для спільної теки обох гравців.");
            if(k==0)help.Text=T("Чтобы сменить PNG, закрой меню, наведи прицел на свой плакат и нажми Ctrl+Y.",
                "To change a PNG, close the menu, aim at a custom poster and press Ctrl+Y.",
                "Щоб змінити PNG, закрий меню, наведи приціл на власний плакат і натисни Ctrl+Y.")+(write?"":" "+help.Text);
            url.Enabled=fetch.Enabled=link&&!working&&write;add.Enabled=!working&&write;sync.Enabled=type.Enabled=!working;
        }
        void SelectFile(){
            int k=type.SelectedIndex;
            string ext=k==10?"obj":k==9?"mp4":k==8?"mp3":"png";
            using(var dlg=new OpenFileDialog{Filter=ext+"|*."+ext,CheckFileExists=true,RestoreDirectory=true}){
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                string path=dlg.FileName;
                if(k==9){
                    var prepare=MessageBox.Show(this,T(
                        "Подготовить копию MP4 для телевизора? «Да» преобразует видео в H.264 до 720p и звук в AAC. При первом запуске загрузится FFmpeg с GitHub (114 МиБ). «Нет» отправит исходный MP4 без изменений.",
                        "Prepare a TV copy? Yes converts video to H.264 up to 720p and audio to AAC. First use downloads FFmpeg from GitHub (114 MiB). No shares your MP4 unchanged.",
                        "Підготувати копію MP4 для телевізора? «Так» перетворить відео на H.264 до 720p та звук на AAC. Першого разу завантажиться FFmpeg з GitHub (114 МіБ). «Ні» надішле оригінал MP4."),
                        "StoryCoop / TV",MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
                    if(prepare==DialogResult.Cancel)return;
                    if(prepare==DialogResult.Yes){
                        Run((stage,note)=>MediaFetch.LocalTv(current.Root,stage,path,note,stop.Token));
                        return;
                    }
                }
                Run(delegate(string stage,Action<string> note){
                    string name=MediaFiles.Dirs[k]+"/"+Path.GetFileName(path);
                    if(k==10){
                        string model=Path.GetFileNameWithoutExtension(path);
                        MediaFiles.Require(String.Equals(Path.GetFileName(Path.GetDirectoryName(path)),model,StringComparison.OrdinalIgnoreCase));
                        string group="meshes/printer/"+model+"/";
                        foreach(var p in Directory.GetFiles(Path.GetDirectoryName(path))){
                            string rel=group+Path.GetFileName(p);if(!MediaFiles.Allowed(rel))continue;
                            CopyAsset(stage,p,rel);
                        }
                    }else CopyAsset(stage,path,name);
                    return Path.GetFileName(path);
                });
            }
        }
        static void CopyAsset(string stage,string source,string rel){
            MediaFiles.Validate(source,rel);MediaFiles.CopyNew(source,MediaFiles.At(stage,rel),MediaFiles.Digest(source));
        }
        void YouTube(){
            var link=url.Text.Trim();bool tv=type.SelectedIndex==9;
            if(MediaFetch.Parse(link)==null){info.Text=T("Нужна HTTPS-ссылка YouTube на один ролик.","Paste one HTTPS YouTube video URL.","Встав HTTPS-посилання YouTube на одне відео.");return;}
            if(MessageBox.Show(this,T("Импортировать и поделиться файлом? Первый импорт скачает с GitHub yt-dlp, Deno и FFmpeg (около 180 МиБ). До 30 минут. Стримы и вход в аккаунт не поддерживаются.",
                "Import and share this file? First use downloads yt-dlp, Deno and FFmpeg from GitHub (about 180 MiB). Up to 30 minutes. No live streams or sign-in.",
                "Імпортувати й поділитися файлом? Перший імпорт завантажить з GitHub yt-dlp, Deno та FFmpeg (приблизно 180 МіБ). До 30 хвилин. Без трансляцій і входу в обліковий запис."),
                "YouTube / VotV",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;
            Run((stage,note)=>MediaFetch.Fetch(current.Root,stage,link,tv,note,stop.Token));
        }
        async void Run(Func<string,Action<string>,string> import){
            if(working)return;
            working=true;RefreshActions();info.Text=T("Подготовка…","Preparing…","Підготовка…");
            IProgress<string> progress=new Progress<string>(v=>{if(!IsDisposed&&working)info.Text=v;});
            try{
                string file=await Task.Run(delegate{
                    string stage=MediaFiles.Folder(Path.Combine(current.Root,".incoming-"+Guid.NewGuid().ToString("N")));
                    try{
                        string name="";
                        if(import!=null){
                            MediaFiles.Library(stage);
                            name=import(stage,progress.Report);
                            MediaFiles.Require(MediaFiles.Scan(stage,null).Count>0);
                        }
                        stop.Token.ThrowIfCancellationRequested();
                        if(current.IsHost){
                            lock(share.Gate){
                                if(import!=null)MediaFiles.Merge(stage,share.Active,MediaFiles.Scan(stage,null));
                                else share.RefreshSources(progress.Report);
                                share.Describe(MediaFiles.Scan(share.Active,null));
                                share.Changed();share.Status=share.Summary;
                            }
                        }else if(import==null)share.JoinSelected(current.Invite,progress.Report);
                        else share.SendSelected(current.Invite,stage,progress.Report);
                        return name;
                    }finally{MediaFiles.ClearStage(stage);}
                });
                url.Clear();
                info.Text=share.Status+"\r\n"+T("Закрой меню устройства и открой снова. Если файл не появился, нажми Ctrl+F9 → Сверить.","Reopen the device menu. If the file is missing, use Ctrl+F9 → Sync.","Закрий меню пристрою й відкрий знову. Якщо файл не з’явився, натисни Ctrl+F9 → Звірити.");
            }catch(Exception ex){if(!IsDisposed)info.Text=ex.Message;}
            finally{working=false;if(!IsDisposed){if(stop.IsCancellationRequested)Close();else RefreshActions();}}
        }
        internal void End(){stop.Cancel();Hide();if(!working)Close();}
    }
}
