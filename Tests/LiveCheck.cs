using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StoryCoop {
    internal static class LiveCheck {
        static string T(string ru,string en,string uk){return new[]{ru,en,uk}[L.Index];}
        static readonly string[] Samples={"sc1.mp4","sc2.mp4","sc1.mp3","sc2.mp3"};
        internal static bool HasMedia {get{return Assembly.GetExecutingAssembly().GetManifestResourceNames().Contains(Samples[0]);}}
        static string Relative(string name){return (name.EndsWith(".mp4")?"tv/":"radio/")+name;}
        internal static void AddMedia(string host,string guest){
            if(!HasMedia)return;
            foreach(string name in Samples){
                string relative=Relative(name),path=Path.Combine(name[2]=='1'?host:guest,relative);
                using(var input=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                using(var output=new FileStream(path,FileMode.CreateNew,FileAccess.Write))input.CopyTo(output);
                MediaFiles.Validate(path,relative);
            }
        }
        internal static void VerifyMedia(string host,string guest){
            if(!HasMedia)return;
            var digests=Samples.Select(name=>MediaFiles.Digest(Path.Combine(host,Relative(name)))).ToArray();
            if(digests.Distinct().Count()!=4||!digests.SequenceEqual(Samples.Select(name=>MediaFiles.Digest(Path.Combine(guest,Relative(name))))))
                throw new InvalidDataException("TV / radio sample mismatch");
            Console.WriteLine("OK / 2 MP4 + 2 MP3 / guest and host SHA-256");
        }
        // A 12 cm test cube, with a UV square and an outward normal on each side.
        internal static string Cube(){
            var obj=new StringBuilder("mtllib mvtest.mtl\nv -6 -6 0\nv 6 -6 0\nv 6 6 0\nv -6 6 0\nv -6 -6 12\nv 6 -6 12\nv 6 6 12\nv -6 6 12\n");
            obj.Append("vt 0 0\nvt 1 0\nvt 1 1\nvt 0 1\nvn 0 0 -1\nvn 0 0 1\nvn 0 -1 0\nvn 1 0 0\nvn 0 1 0\nvn -1 0 0\nusemtl paint\n");
            int face=0;
            foreach(string corners in new[]{"4321","5678","1265","2376","3487","4158"}){
                face++;
                foreach(string triangle in new[]{"123","134"}){
                    obj.Append("f");
                    foreach(char index in triangle)
                        obj.Append(" ").Append(corners[index-'1']).Append("/").Append(index).Append("/").Append(face);
                    obj.Append("\n");
                }
            }
            return obj.ToString();
        }
        // Multivoid bg447 printer_models.cpp identity, restricted to our flat mvtest folder.
        internal static string ModelHash(string dir){
            var files=Directory.GetFiles(Path.Combine(dir,"meshes","printer","mvtest"))
                .Where(f=>Path.GetFileName(f).ToLowerInvariant()!="properties.cfg").OrderBy(f=>Path.GetFileName(f).ToLowerInvariant(),StringComparer.Ordinal).ToArray();
            if(files.Length!=3)throw new InvalidDataException("mvtest");
            ulong h=0xcbf29ce484222325UL;
            foreach(string f in files){
                foreach(var block in new[]{Encoding.UTF8.GetBytes(Path.GetFileName(f).ToLowerInvariant()),BitConverter.GetBytes(new FileInfo(f).Length),File.ReadAllBytes(f)})
                    foreach(byte b in block)h=unchecked((h^b)*0x100000001b3UL);
            }
            return (h==0?1UL:h).ToString("x16");
        }
        internal static readonly bool Lab5=false;
        internal static bool PlaytestSet(Trial trial){
            return trial==Trial.Tv||trial==Trial.Radio||trial.Id=="wood_large";
        }
        internal static Trial[] Choose(out bool photos){
            photos=false;
            using(var f=new Form{Text="StoryCoop  /  TestCoop",StartPosition=FormStartPosition.CenterScreen,
                   FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,
                   BackColor=Color.FromArgb(21,27,34),ForeColor=Color.White,Font=new Font("Segoe UI",10F),
                   ClientSize=new Size(610,476),AutoScaleMode=AutoScaleMode.Dpi}){
                f.Controls.Add(new Label{Left=22,Top=17,AutoSize=true,Font=new Font("Segoe UI",15F,FontStyle.Bold),
                    Text=T("Проверки VotV в двух окнах","Two-window VotV tests","Перевірки VotV у двох вікнах")});
                f.Controls.Add(new Label{Left=25,Top=60,Width=560,Height=54,ForeColor=Color.LightSteelBlue,
                    Text=T("Нужны VotV 0.9.0n и 18 ГБ. Каждая проверка создаёт два тестовых профиля. Подключение только на этом ПК.",
                           "Requires VotV 0.9.0n and 18 GB. Each test uses two fresh profiles and a local connection on this PC.",
                           "Потрібні VotV 0.9.0n і 18 ГБ. Кожна перевірка створює два тестові профілі. З’єднання лише на цьому ПК.")});
                var select=new Panel{Left=22,Top=108,Width=566,Height=184,AutoScroll=true,BackColor=Color.FromArgb(29,38,47)};
                f.Controls.Add(select);
                bool crateOnly=String.Equals(System.IO.Path.GetFileName(Application.ExecutablePath),"TestCrates.exe",StringComparison.OrdinalIgnoreCase);
                bool playtest=!crateOnly&&HasMedia&&Lab5;
                var available=crateOnly?Trial.Live.Where(t=>t.CrateClass!=null).ToArray():Trial.Live;
                var checks=available.Select((t,i)=>new CheckBox{Left=8,Top=4+i*34,Width=529,Height=31,
                    Checked=crateOnly?t.Id=="wood_large":playtest?PlaytestSet(t):i==0,Enabled=HasMedia||t!=Trial.Tv&&t!=Trial.Radio,Text=t.Title[L.Index]}).ToArray();
                select.Controls.AddRange(checks);
                var shot=new CheckBox{Left=26,Top=299,Width=560,Height=34,Checked=true,ForeColor=Color.Aquamarine,
                    Text=T("Сохранить кадры обоих окон в Views.png","Save both game views to Views.png","Зберегти кадри обох вікон у Views.png")};
                f.Controls.Add(shot);
                f.Controls.Add(new Label{Left=26,Top=338,Width=554,Height=60,ForeColor=Color.LightSteelBlue,
                    Text=T("Только окна теста. Файлы останутся в LabData, без отправки в сеть. Не сворачивай игру. На некоторых видеокартах захват недоступен.",
                           "Only test windows. Files stay in LabData and are never uploaded. Keep both windows open. Some graphics drivers do not support capture.",
                           "Лише вікна тесту. Файли залишаться в LabData без надсилання в мережу. Не згортай гру. Деякі відеокарти не підтримують захоплення.")});
                var group=new Button{Visible=!crateOnly,Left=437,Top=11,Width=147,Height=39,
                    Text=Trial.Group.Title[L.Index],DialogResult=DialogResult.Yes};
                var focus=new Button{Visible=playtest,Left=164,Top=413,Width=158,Height=40,
                    Text=T("ТВ, радио, ящик","TV, radio, crate","ТБ, радіо, ящик")};
                focus.Click+=delegate{
                    for(int i=0;i<checks.Length;i++)checks[i].Checked=checks[i].Enabled&&PlaytestSet(available[i]);
                    select.ScrollControlIntoView(checks.First(c=>c.Checked));
                };
                var other=new Button{Visible=!crateOnly,Left=20,Top=413,Width=playtest?137:196,Height=40,Text=T("Другие тесты","Other tests","Інші тести"),DialogResult=DialogResult.Retry};
                var cancel=new Button{Left=329,Top=413,Width=104,Height=40,Text=T("Отмена","Cancel","Скасувати"),DialogResult=DialogResult.Cancel};
                var run=new Button{Left=441,Top=413,Width=140,Height=40,BackColor=Color.Aquamarine,ForeColor=Color.Black,
                    Text=T("Запустить","Run tests","Запустити"),DialogResult=DialogResult.OK};
                foreach(var b in new[]{group,other,focus,cancel,run}){b.FlatStyle=FlatStyle.Flat;f.Controls.Add(b);}
                foreach(var c in checks)c.CheckedChanged+=delegate{run.Enabled=checks.Any(x=>x.Enabled&&x.Checked);};
                f.CancelButton=cancel;
                var action=f.ShowDialog();
                if(action==DialogResult.Yes&&!crateOnly){
                    string prompt=T("Запустить отдельную проверку на 4 игрока? Откроются четыре окна VotV. Для копий нужно около 36 ГБ на диске и достаточно памяти для четырёх игр. Используются тестовые профили и локальное подключение.",
                        "Run the separate four-player check? Four VotV windows need about 36 GB of disk space for copies and enough memory for four games. Uses test profiles and a local connection.",
                        "Запустити окрему перевірку на 4 гравців? Відкриються чотири вікна VotV. Потрібно близько 36 ГБ на диску та достатньо пам’яті для чотирьох ігор. Використовуються тестові профілі та локальне з’єднання.");
                    if(MessageBox.Show(prompt,"StoryCoop / TestCoop",MessageBoxButtons.YesNo,MessageBoxIcon.Question,
                        MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return null;
                    photos=shot.Checked;return new[]{Trial.Group};
                }
                if(action==DialogResult.Retry)return crateOnly?null:new Trial[0];
                if(action!=DialogResult.OK)return null;
                photos=shot.Checked;
                return available.Where((t,i)=>checks[i].Enabled&&checks[i].Checked).ToArray();
            }
        }
        [StructLayout(LayoutKind.Sequential)] struct Rect {public int Left,Top,Right,Bottom;}
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr window,out Rect bounds);
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
        [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr window,IntPtr dc,uint flags);
        internal static bool VisibleImage(Bitmap b){
            var colors=new System.Collections.Generic.HashSet<int>();
            for(int y=4;y<b.Height;y+=9)for(int x=4;x<b.Width;x+=9){
                Color c=b.GetPixel(x,y);
                if(c.R+c.G+c.B>42)colors.Add(c.ToArgb());
                if(colors.Count>=48)return true;
            }
            return false;
        }
        static IntPtr GameWindow(Process p){
            if(p==null||p.HasExited||p.ProcessName!="VotV-Win64-Shipping")return IntPtr.Zero;
            p.Refresh();IntPtr w=p.MainWindowHandle;uint id;
            if(w==IntPtr.Zero||GetWindowThreadProcessId(w,out id)==0||id!=p.Id||IsIconic(w))return IntPtr.Zero;
            return w;
        }
        // Never capture a desktop rectangle: an overlapping application must not be in the result.
        static bool Capture(IntPtr window,Bitmap frame){
            Rect r;
            if(!GetClientRect(window,out r)||r.Right!=frame.Width||r.Bottom!=frame.Height)return false;
            using(var g=Graphics.FromImage(frame)){
                var dc=g.GetHdc();
                try{if(!PrintWindow(window,dc,3))return false;}finally{g.ReleaseHdc(dc);}
            }
            return VisibleImage(frame);
        }
        internal static Bitmap Pair(Bitmap a,Bitmap b){
            var sheet=new Bitmap(a.Width+b.Width+6,Math.Max(a.Height,b.Height)+42,PixelFormat.Format24bppRgb);
            using(var g=Graphics.FromImage(sheet))
            using(var font=new Font("Segoe UI",13F,FontStyle.Bold)){
                g.Clear(Color.FromArgb(19,25,32));
                g.DrawString(T("ХОСТ","HOST","ХОСТ"),font,Brushes.Aquamarine,12,8);
                g.DrawString(T("ГОСТЬ","GUEST","ГІСТЬ"),font,Brushes.Orange,a.Width+18,8);
                g.DrawImageUnscaled(a,0,42);
                g.DrawImageUnscaled(b,a.Width+6,42);
            }
            return sheet;
        }
        internal enum Frame { Views, TvLater, Seated, HostStrike, GuestStrike, GuestRides, HostRides }
        internal static bool Save(Process host,Process guest,string dir,Frame frame=Frame.Views){
            try{
                IntPtr a=GameWindow(host),b=GameWindow(guest);Rect x,y;
                if(a==IntPtr.Zero||b==IntPtr.Zero||a==b||!GetClientRect(a,out x)||!GetClientRect(b,out y))return false;
                foreach(Rect r in new[]{x,y})if(r.Right<320||r.Bottom<180||r.Right>3840||r.Bottom>2160)return false;
                // PrintWindow can block. Worker owns the bitmaps until both calls return.
                var task=Task.Run(delegate{
                    using(var h=new Bitmap(x.Right,x.Bottom,PixelFormat.Format24bppRgb))
                    using(var g=new Bitmap(y.Right,y.Bottom,PixelFormat.Format24bppRgb)){
                        var frames=Task.WhenAll(Task.Run(()=>GameWindow(host)==a&&Capture(a,h)),Task.Run(()=>GameWindow(guest)==b&&Capture(b,g))).Result;
                        if(!frames.All(ok=>ok))return null;
                        using(var image=Pair(h,g))
                        using(var buffer=new MemoryStream()){image.Save(buffer,ImageFormat.Png);return buffer.ToArray();}
                    }
                });
                if(!task.Wait(5000)||task.Result==null)return false;
                using(var f=new FileStream(Path.Combine(dir,frame+".png"),FileMode.CreateNew,FileAccess.Write))f.Write(task.Result,0,task.Result.Length);
                return true;
            }catch(Exception){return false;}
        }
    }
}
