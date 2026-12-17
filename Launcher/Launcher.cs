using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;

namespace StoryCoop {
    internal sealed partial class Launcher : Form {
        static readonly Color Ink=Color.FromArgb(17,21,26), Card=Color.FromArgb(27,34,41),
            Field=Color.FromArgb(41,52,61), Chalk=Color.FromArgb(237,241,245), Muted=Color.FromArgb(171,188,198),
            Green=Color.FromArgb(138,232,194), Gold=Color.FromArgb(255,208,122);
        readonly Setup setup;
        readonly Worlds worlds;
        readonly Timer timer=new Timer();
        readonly TextBox nick=new TextBox(),joinCode=new TextBox(),slot=new TextBox();
        readonly ComboBox language=new ComboBox(),capacity=new ComboBox();
        int HostSeats {get{return capacity.SelectedIndex==0?2:4;}}
        internal Action<Launcher> RestoreInputs;
        readonly ComboBox select=new ComboBox(),network=new ComboBox();
        readonly CheckBox voice=new CheckBox(),windowed=new CheckBox();
        readonly Panel host=new Panel(),guest=new Panel(),menu=new Panel();
        readonly Button[] tabs=new Button[3];
        readonly Button go=new Button(),copy=new Button(),import=new Button(),restore=new Button(),browse=new Button();
        Label state,note,slotTitle,pathInfo,caption,savedAt;
        string srcPath="";
        int tab;
        bool busy;
        Session session;
        Process game;
        DateTime launched;
        string Preferences {get{return Path.Combine(setup.Root,"preferences.txt");}}
        static Font Face(float pts,bool bold){return new Font("Segoe UI",pts,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Point);}
        static T Put<T>(Control parent,T c,int x,int y,int w,int h) where T:Control {
            c.SetBounds(x,y,w,h);parent.Controls.Add(c);return c;
        }
        static Label TextAt(Control parent,string text,int x,int y,int w,int h,float size,Color color,bool bold=false) {
            var l=new Label{Text=text,Font=Face(size,bold),ForeColor=color,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,AutoEllipsis=true};
            return Put(parent,l,x,y,w,h);
        }
        static void Style(Button b,Color bg,Color fg) {
            b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.UseVisualStyleBackColor=false;
            b.BackColor=bg;b.ForeColor=fg;b.Cursor=Cursors.Hand;
        }
        static Button ActionAt(Control p,Button b,string label,int x,int y,int w,int h,Action click) {
            b.Text=label;b.Font=Face(10,true);Style(b,Field,Chalk);b.Click+=delegate{click();};
            return Put(p,b,x,y,w,h);
        }
        static void Input(Control p,TextBox box,int x,int y,int w,string name,int max) {
            box.AccessibleName=name;box.MaxLength=max;box.BorderStyle=BorderStyle.FixedSingle;
            box.BackColor=Field;box.ForeColor=Chalk;box.Font=Face(11,false);
            Put(p,box,x,y,w,30);
        }
        static void Pick(Control p,ComboBox list,int x,int y,int w,string name,bool edit=false) {
            list.AccessibleName=name;list.FlatStyle=FlatStyle.Flat;list.BackColor=Field;list.ForeColor=Chalk;
            list.DropDownStyle=edit?ComboBoxStyle.DropDown:ComboBoxStyle.DropDownList;
            Put(p,list,x,y,w,30);
        }
        public Launcher(string basedir) {
            setup=new Setup(basedir);worlds=new Worlds(basedir);
            Text="StoryCoop   /   Voices of the Void";ShowIcon=false;
            StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;AutoScaleMode=AutoScaleMode.None;BackColor=Ink;ForeColor=Chalk;
            ClientSize=new Size(734,602);Font=Face(10,false);
            TextAt(this,"VOICES OF THE VOID    /    0.9.0n",26,13,390,21,9,Green,true);
            TextAt(this,L.T("Сюжетный кооператив"),24,32,494,45,21,Chalk,true);
            TextAt(this,"STORYCOOP ATV   1.4.2    /    bg447",386,12,322,25,9,Muted,true).TextAlign=ContentAlignment.MiddleRight;
            Pick(this,language,531,44,177,"Язык / Language / Мова");
            language.Items.AddRange(L.Names);
            language.SelectedIndex=L.Index;
            language.SelectedIndexChanged+=delegate{
                if(busy||language.SelectedIndex<0||language.SelectedIndex==L.Index)return;
                try{L.Save(setup.Root,language.SelectedIndex);}
                catch(Exception error){language.SelectedIndex=L.Index;Notify("StoryCoop",error.Message,true);return;}
                var name=nick.Text;var code=joinCode.Text;var address=network.Text;
                var world=select.SelectedIndex==0?null:(string)select.SelectedItem;
                bool mic=voice.Checked,small=windowed.Checked,rest=hostRest.Checked;
                int page=tab,limit=capacity.SelectedIndex;string source=srcPath;
                RestoreInputs=delegate(Launcher view){
                    view.capacity.SelectedIndex=limit;view.nick.Text=name;view.joinCode.Text=code;view.network.Text=address;
                    view.voice.Checked=mic;view.windowed.Checked=small;view.hostRest.Checked=rest;view.srcPath=source;
                    if(world==null)view.select.SelectedIndex=0;
                    else if(view.select.Items.Contains(world))view.select.SelectedItem=world;
                    view.Switch(page);
                };
                Close();
            };
            var player=Put(this,new Panel{BackColor=Card},26,89,682,61);
            TextAt(player,L.T("Ник"),15,0,45,61,10,Chalk,true);
            Input(player,nick,63,17,202,L.T("Ник игрока"),22);
            voice.Text=L.T("Голос по клавише G");voice.ForeColor=Chalk;
            Put(player,voice,290,13,182,35);
            windowed.Text=L.T("В окне 960 × 540");windowed.ForeColor=Chalk;
            Put(player,windowed,496,13,177,35);
            string[] labels={L.T("Создать или продолжить"),L.T("Войти по коду"),L.T("Меню игры")};
            for(int i=0;i<3;i++){
                int j=i;
                tabs[i]=ActionAt(this,new Button(),labels[i],26+i*229,164,224,40,delegate{Switch(j);});
            }
            foreach(Panel p in new[]{host,guest,menu}){p.BackColor=Card;Put(this,p,26,211,682,186);}
            TextAt(host,L.T("Сюжетный мир"),16,9,310,24,10,Muted,true);
            Pick(host,select,18,37,310,L.T("Сюжетный мир"));
            slotTitle=TextAt(host,L.T("Название нового мира"),347,9,308,24,10,Muted,true);
            Input(host,slot,349,37,314,L.T("Название мира"),24);slot.Text="Alpine";
            savedAt=TextAt(host,"",347,34,315,32,12,Green,true);
            select.SelectedIndexChanged+=delegate{SlotState();};
            TextAt(host,L.T("Адрес хоста в LAN или VPN"),16,75,310,23,10,Muted,true);
            Pick(host,network,18,103,310,L.T("IPv4 для приглашения"),true);
            network.Items.AddRange(Invitation.LocalAddresses().OrderBy(a=>AtvSession.HostOnly(a)?1:0).ToArray());
            if(network.Items.Count>0)network.SelectedIndex=0;
            else network.Text="127.0.0.1";
            if(!network.Items.Contains("127.0.0.1"))network.Items.Add("127.0.0.1");
            ActionAt(host,import,L.T("Импорт мира"),349,97,150,37,ImportWorld);
            ActionAt(host,restore,L.T("Из копии"),509,97,154,37,RestoreWorld);
            hostRest.Text=L.T("Предметы по хосту  ·  тест");
            hostRest.Checked=true;hostRest.ForeColor=Green;hostRest.Font=Face(9.5f,true);
            Put(host,hostRest,18,142,303,32);
            TextAt(host,L.T("Мест с хостом"),349,142,156,32,10,Chalk,true);
            Pick(host,capacity,509,146,154,L.T("Мест с хостом"));
            capacity.Items.AddRange(new[]{L.T("2 игрока"),L.T("4 игрока")});
            capacity.SelectedIndex=1;
            TextAt(guest,L.T("Код приглашения"),16,13,630,25,11,Chalk,true);
            Input(guest,joinCode,18,49,645,L.T("Код VOTVBG447H или VOTVBG447"),150);
            joinCode.UseSystemPasswordChar=true;
            TextAt(guest,L.T("Вставь код целиком через Ctrl + V. Все игроки должны быть в одной сети LAN или VPN. Хост и до трёх гостей используют один код на партию."),16,84,648,82,10,Muted);
            TextAt(menu,L.T("Обычный запуск с установленными модами"),16,12,651,36,13,Chalk,true);
            TextAt(menu,L.T("Для ручной настройки открой Multiplayer в главном меню VotV. Здесь действуют параметры самого Multivoid, включая видимость лобби.\r\n\r\nДля закрытой партии по коду выбери одну из первых двух вкладок."),16,53,648,113,10,Muted);
            ActionAt(this,go,L.T("Создать мир"),26,412,396,47,StartGame);Style(go,Green,Ink);
            go.Font=Face(12,true);
            ActionAt(this,copy,L.T("Скопировать код"),432,412,276,47,CopyCode);
            copy.Enabled=false;
            state=TextAt(this,"",25,470,684,26,11,Green,true);
            note=TextAt(this,"",25,496,684,39,9.5f,Muted);
            Put(this,new Panel{BackColor=Field},26,545,682,1);
            caption=TextAt(this,"",25,553,242,35,9.5f,Chalk,true);
            pathInfo=TextAt(this,"",266,553,301,35,9,Muted);
            ActionAt(this,browse,"VotV.exe…",575,554,133,33,ChooseSource);
            ReadPrefs();
            LoadWorlds(null);
            Switch(0);
            timer.Interval=900;timer.Tick+=delegate{Poll();};
            FormClosing+=delegate(object sender,FormClosingEventArgs e){
                if(busy && e.CloseReason==CloseReason.UserClosing){e.Cancel=true;WindowState=FormWindowState.Minimized;}
            };
            AddAtvPanel();
            using(var g=CreateGraphics()) {
                if(g.DpiX>100){
                    var room=Screen.FromControl(this).WorkingArea;
                    float ratio=Math.Max(1f,Math.Min(g.DpiX/96f,Math.Min((room.Width-24f)/Width,(room.Height-24f)/Height)));
                    Scale(new SizeF(ratio,ratio));
                }
            }
        }
        void LoadWorlds(string use){
            select.Items.Clear();select.Items.Add(L.T("＋  Новый мир"));
            select.Items.AddRange(worlds.List());
            int j=use==null?-1:select.Items.IndexOf(use);
            select.SelectedIndex=j>=0?j:select.Items.Count>1?1:0;
        }
        void SlotState(){
            bool fresh=select.SelectedIndex<=0;
            slot.Visible=false;savedAt.Visible=true;
            if(fresh){savedAt.Text=L.T("Имя задаётся в игре");}
            slotTitle.Text=fresh?L.T("Создание через меню VotV"):L.T("Последнее сохранение");
            if(!fresh){
                var info=StoryInfo.Read(worlds.WorldFile((string)select.SelectedItem));
                savedAt.Text=info==null?L.T("Файл не читается"):info.TimeLabel;
            }
            if(!busy)go.Text=tab==0?(fresh?L.T("Создать мир в VotV"):L.T("Продолжить сюжет")):tab==1?L.T("Подключиться"):L.T("Открыть главное меню");
        }
        void Switch(int i){
            if(busy)return;
            tab=i;
            for(int j=0;j<3;j++)Style(tabs[j],i==j?Green:Field,i==j?Ink:Chalk);
            host.Visible=i==0;guest.Visible=i==1;menu.Visible=i==2;
            SlotState();Footer();UpdateAtvPanel();
            Notify(L.T("Готово к запуску"),i==0?L.T("Выбери размер группы и общий адрес LAN или VPN. Один код подходит всем гостям до закрытия мира."):i==1?L.T("Подключайся только к знакомому хосту. Мир загрузится с его компьютера."):L.T("Сохранения кооператива хранятся отдельно от одиночной игры."),false);
        }
        void Notify(string msg,string hint,bool alert) {
            state.ForeColor=alert?Gold:Green;state.Text=msg;note.Text=hint;
        }
        void Footer(){
            caption.Text=setup.Installed?L.T("Отдельная копия игры"):L.T("Первый запуск  •  нужно 9 ГБ");
            pathInfo.Text=setup.Installed?@"Game  /  Profile  /  Backups":(srcPath.Length==0?L.T("Выбери исходную VotV 0.9.0n"):srcPath);
            browse.Text=setup.Installed?L.T("Мои миры"):"VotV.exe…";
        }
        void ReadPrefs(){
            nick.Text="Kel_"+Invitation.NewSecret().Substring(0,4);
            // The installer remembers this computer's own source in preferences.
            if(!File.Exists(Preferences))return;
            string[] v=File.ReadAllLines(Preferences);
            if(v.Length>=1)nick.Text=v[0];
            if(v.Length>=2){
                if(v[1]=="127.0.0.1" && !network.Items.Contains(v[1]))network.Items.Add(v[1]);
                if(network.Items.Contains(v[1]) && !AtvSession.HostOnly(v[1]))network.SelectedItem=v[1];
            }
            if(v.Length>=3)voice.Checked=v[2]=="on";
            if(v.Length>=4 && File.Exists(Path.Combine(v[3],"VotV.exe")))srcPath=v[3];
            if(v.Length>=5)windowed.Checked=v[4]=="windowed";
            if(v.Length>=6&&v[5]=="2")capacity.SelectedIndex=0;
        }
        void ChooseSource(){
            if(setup.Installed){
                try{Directory.CreateDirectory(worlds.Saves);Process.Start(new ProcessStartInfo(worlds.Saves){UseShellExecute=true});}
                catch(Exception e){Notify(L.T("Не удалось открыть папку"),e.Message,true);}
                return;
            }
            using(var dlg=new OpenFileDialog{Title=L.T("Выбери VotV.exe из оригинальной игры 0.9.0n"),Filter="Voices of the Void|VotV.exe",InitialDirectory=srcPath}) {
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                srcPath=Path.GetDirectoryName(dlg.FileName);Footer();
            }
        }
        void ImportWorld(){
            using(var dlg=new OpenFileDialog{Title=L.T("Скопировать сюжетный мир в кооператив"),Filter=L.T("Сюжетные миры VotV|s_*.sav"),InitialDirectory=Worlds.Vanilla}) {
                if(dlg.ShowDialog(this)!=DialogResult.OK)return;
                try{
                    string result=worlds.Import(dlg.FileName);
                    LoadWorlds(result);Notify(L.T("Выбран мир «")+result+"»",L.T("Исходный файл сохранён. Продолжение будет записываться в профиль кооператива."),false);
                }catch(Exception e){Notify(L.T("Не удалось скопировать мир"),e.Message,true);}
            }
        }
        void RestoreWorld(){
            if(!Enabled || busy)return;
            try{
                var versions=worlds.Archive().ToList();
                if(versions.Count==0){Notify(L.T("Копий пока нет"),L.T("Сохрани сюжет по F5. Здесь появится первая копия за игровой день."),false);return;}
                using(var dialog=new Form{Text=L.T("Восстановление сюжета"),StartPosition=FormStartPosition.CenterParent,
                    BackColor=Ink,ForeColor=Chalk,Font=Face(10,false),FormBorderStyle=FormBorderStyle.FixedDialog,
                    MaximizeBox=false,MinimizeBox=false,ClientSize=new Size(678,427),ShowInTaskbar=false}){
                    TextAt(dialog,L.T("Выбери момент для продолжения"),18,10,640,35,15,Chalk,true);
                    TextAt(dialog,L.T("Мир и инвентари гостей восстановятся в отдельном слоте."),19,46,646,27,10,Muted);
                    var list=Put(dialog,new ListView{View=View.Details,FullRowSelect=true,MultiSelect=false,BackColor=Card,
                        ForeColor=Chalk,BorderStyle=BorderStyle.None,HideSelection=false,HeaderStyle=ColumnHeaderStyle.Nonclickable},20,87,638,263);
                    list.Columns.Add(L.T("Мир"),176);list.Columns.Add(L.T("Игровое время"),165);
                    list.Columns.Add(L.T("Дата копии"),177);list.Columns.Add(L.T("Тип"),96);
                    foreach(var v in versions)list.Items.Add(new ListViewItem(new[]{v.Slot,v.Info.TimeLabel,v.When.ToString("dd.MM.yyyy   HH:mm"),v.Kind}){Tag=v});
                    int best=versions.FindIndex(v=>v.Slot==(string)select.SelectedItem);
                    var initial=list.Items[Math.Max(0,best)];
                    initial.Selected=true;initial.Focused=true;initial.EnsureVisible();
                    var cancel=ActionAt(dialog,new Button(),L.T("Отмена"),20,369,153,39,delegate{dialog.DialogResult=DialogResult.Cancel;});
                    var ok=ActionAt(dialog,new Button(),L.T("Создать отдельный мир"),345,369,313,39,delegate{if(list.SelectedItems.Count==1)dialog.DialogResult=DialogResult.OK;});
                    Style(ok,Green,Ink);dialog.CancelButton=cancel;dialog.AcceptButton=ok;
                    if(dialog.ShowDialog(this)!=DialogResult.OK || list.SelectedItems.Count!=1)return;
                    var point=(Worlds.RestorePoint)list.SelectedItems[0].Tag;
                    string result=worlds.Import(point.FilePath);
                    LoadWorlds(result);Notify(L.T("Восстановлен мир «")+result+"»",point.Info.TimeLabel+L.T("   ·   Текущий мир сохранён отдельно."),false);
                }
            }catch(Exception e){Notify(L.T("Копию восстановить не удалось"),e.Message,true);}
        }
    }
}
