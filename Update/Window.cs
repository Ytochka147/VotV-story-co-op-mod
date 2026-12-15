using System;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Reflection;
using System.Globalization;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Linq;

[assembly: AssemblyTitle("StoryCoop Update")]
[assembly: AssemblyProduct("StoryCoop")]
[assembly: AssemblyVersion("1.3.0.1")]
[assembly: AssemblyFileVersion("1.3.0.1")]

namespace StoryCoop.Update {
    internal sealed class Window : Form {
        static readonly Color Ink=Color.FromArgb(15,22,29),Card=Color.FromArgb(27,39,50),
            Accent=Color.FromArgb(132,232,193),Dim=Color.FromArgb(181,199,210),Gold=Color.FromArgb(255,209,127);
        readonly Label header,intro,path,version,counts,latest,note,status;
        readonly Button pick,browse,go;
        readonly ComboBox lang;
        readonly ProgressBar bar;
        Package package;
        Upgrade selected;
        bool busy,finished;
        T Put<T>(T c,int x,int y,int w,int h) where T:Control {
            c.SetBounds(x,y,w,h);Controls.Add(c);return c;
        }
        Label Caption(int x,int y,int w,int h,float size,Color color,bool bold=false){
            return Put(new Label{Font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular),ForeColor=color,
                TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false},x,y,w,h);
        }
        Button ButtonAt(int x,int y,int w,EventHandler click){
            var b=Put(new Button{FlatStyle=FlatStyle.Flat,BackColor=Card,ForeColor=Color.White,
                Font=new Font("Segoe UI",10,FontStyle.Bold),Cursor=Cursors.Hand},x,y,w,42);
            b.FlatAppearance.BorderSize=0;b.Click+=click;return b;
        }
        internal Window(){
            Text="StoryCoop  /  Update 1.3.0";Font=new Font("Segoe UI",10);AutoScaleMode=AutoScaleMode.Dpi;
            StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false;ShowIcon=false;ClientSize=new Size(694,531);BackColor=Ink;ForeColor=Color.White;
            Caption(26,12,395,31,10,Accent,true).Text="STORYCOOP    /    1.3.0";
            lang=Put(new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList},520,15,148,30);
            lang.Items.AddRange(new[]{"Русский","English","Українська"});
            var culture=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            lang.SelectedIndex=culture=="uk"?2:culture=="en"?1:0;Words.Language=lang.SelectedIndex;
            header=Caption(24,49,644,44,18,Color.White,true);
            intro=Caption(26,96,639,54,10,Dim);
            pick=ButtonAt(26,161,281,Pick);browse=ButtonAt(317,161,207,Browse);
            version=Caption(26,217,640,34,13,Accent,true);
            path=Caption(26,252,640,27,9.5f,Dim);
            counts=Caption(26,285,640,27,10,Color.White);
            latest=Caption(26,314,640,29,10,Color.White);
            note=Caption(26,348,640,63,10,Dim);
            bar=Put(new ProgressBar{Minimum=0,Maximum=100,Style=ProgressBarStyle.Continuous},26,422,642,7);
            status=Caption(26,444,356,64,9,Dim);
            go=ButtonAt(395,455,273,Run);go.BackColor=Accent;go.ForeColor=Ink;
            lang.SelectedIndexChanged+=delegate{Words.Language=lang.SelectedIndex;Render();};
            FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy&&e.CloseReason==CloseReason.UserClosing)e.Cancel=true;};
            Render();
        }
        protected override async void OnShown(EventArgs e){
            base.OnShown(e);Busy(true);
            try{
                package=await Task.Run(()=>Package.Load());
                string home=AppDomain.CurrentDomain.BaseDirectory;
                if(File.Exists(Path.Combine(home,Package.Main))||Directory.Exists(Path.Combine(home,Upgrade.Pending)))
                    selected=await Task.Run(()=>new Upgrade(package,home,new GameSpec(package)));
            }catch(Exception ex){Error(ex);}
            finally{Busy(false);Render();}
        }
        void Error(Exception e){MessageBox.Show(this,e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        void Busy(bool value){
            busy=value;UseWaitCursor=value;
            lang.Enabled=pick.Enabled=browse.Enabled=!busy;
            go.Enabled=!busy&&selected!=null&&selected.Action!=Mode.Current;
            if(value)status.Text=Words.Checking;
        }
        void Render(){
            header.Text=Words.Header;intro.Text=Words.Intro;pick.Text=Words.Pick;browse.Text=Words.Folder;
            version.Text=Words.Select;counts.Text=latest.Text=path.Text="";note.Text=Words.Safety;
            status.Text=Words.Hint;go.Text=Words.Install;go.Enabled=false;note.ForeColor=Dim;
            if(selected==null)return;
            var s=selected.Preview;var action=selected.Action;
            go.Enabled=!busy&&(finished||action!=Mode.Current);
            version.Text=selected.Label;path.Text=selected.Location;
            counts.Text=String.Format(Words.Preview,s.Worlds,s.Profiles,s.Size/1048576d);
            latest.Text=s.Worlds==0?Words.Guest:Words.Last+s.Latest+"    "+s.Last.ToLocalTime().ToString("g");
            if(finished){
                version.Text=action==Mode.Install?Words.Success:Words.Restored;go.Text=Words.Open;
                status.Text=String.IsNullOrEmpty(backup)?"":Words.Backup+backup;
                note.Text=action==Mode.Install?Words.Finish:Words.Restored;return;
            }
            if(action==Mode.Current)note.Text=Words.Current;
            if(action==Mode.Undo){go.Text=Words.Undo;note.Text=Words.UndoInfo;}
            if(action==Mode.Repair){go.Text=Words.Repair;note.Text=Words.RepairInfo;}
            if(selected.NestedAtv&&action==Mode.Install){note.Text=Words.Child;note.ForeColor=Gold;}
        }
        string backup="";
        async void Choose(string dir){
            if(busy)return;
            finished=false;selected=null;bar.Value=0;Busy(true);
            try{
                if(package==null)package=await Task.Run(()=>Package.Load());
                selected=await Task.Run(()=>new Upgrade(package,dir,new GameSpec(package)));
            }catch(Exception ex){Error(ex);}
            finally{Busy(false);Render();}
        }
        void Pick(object sender,EventArgs e){
            using(var dlg=new OpenFileDialog{Title=Words.Pick,Filter="StoryCoop|StoryCoop.exe;"+String.Join(";",Package.Aliases),
                RestoreDirectory=true,CheckFileExists=true,Multiselect=false}){
                if(dlg.ShowDialog(this)==DialogResult.OK)Choose(Path.GetDirectoryName(dlg.FileName));
            }
        }
        void Browse(object o,EventArgs e){
            using(var dlg=new FolderBrowserDialog{Description=Words.Folder,ShowNewFolderButton=false}){
                if(dlg.ShowDialog(this)==DialogResult.OK)Choose(dlg.SelectedPath);
            }
        }
        async void Run(object o,EventArgs e){
            if(busy||selected==null)return;
            if(finished){
                try{Process.Start(new ProcessStartInfo(selected.Location){UseShellExecute=true});}
                catch(Exception ex){Error(ex);}return;
            }
            bool install=selected.Action==Mode.Install;
            string prompt=(install?Words.Confirm:Words.ConfirmUndo)+"\r\n\r\n"+selected.Location+"\r\n\r\n"+latest.Text;
            if(install&&selected.NestedAtv)prompt+="\r\n\r\n"+Words.Child;
            if(MessageBox.Show(this,prompt,Text,MessageBoxButtons.OKCancel,MessageBoxIcon.Question,
                MessageBoxDefaultButton.Button2)!=DialogResult.OK)return;
            Busy(true);
            try{
                var ui=new Progress<Tuple<int,string>>(v=>{if(busy){status.Text=v.Item2;bar.Value=v.Item1;}});
                backup=await Task.Run(()=>selected.Run((n,s)=>((IProgress<Tuple<int,string>>)ui).Report(Tuple.Create(n,s))));
                finished=true;bar.Value=100;
            }catch(Exception ex){selected=null;Error(ex);}
            finally{Busy(false);Render();if(selected==null)status.Text=Words.Retry;}
        }
    }

    internal static class Entry {
        [STAThread] static int Main(string[] args){
            if(args.Length==1&&args[0]=="--verify"){
                try{return Package.Load().Content.Count==55?0:1;}catch{return 1;}
            }
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            using(var form=new Window())Application.Run(form);return 0;
        }
    }
}
