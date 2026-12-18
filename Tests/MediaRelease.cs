// Release-level smoke test. Load the published assembly without launching VotV.
// No private data: CI supplies a short color pattern, a sine wave, and an isolated empty folder.
using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;

internal static class MediaRelease {
    const BindingFlags Flags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Instance;
    static Assembly app;
    static Type Kind(string s){return app.GetType("StoryCoop."+s,true);}
    static object Make(string name,params object[] args){return Activator.CreateInstance(Kind(name),Flags,null,args,null);}
    static void Set(object obj,string field,object value){obj.GetType().GetField(field,Flags).SetValue(obj,value);}
    static object Get(object obj,string field){return obj.GetType().GetField(field,Flags).GetValue(obj);}
    static object Call(object obj,string method,params object[] args){return obj.GetType().GetMethod(method,Flags).Invoke(obj,args);}
    static void Check(bool yes,string label){if(!yes)throw new InvalidDataException(label);}
    static string Hash(string tool,string args) {
        var info=new ProcessStartInfo(tool,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
        using(var p=Process.Start(info)){
            var line=p.StandardOutput.ReadToEnd().Trim();p.WaitForExit();
            Check(p.ExitCode==0&&line.StartsWith("SHA256=")&&line.Length==71,"Decoded digest");
            return line.Substring(7);
        }
    }
    static void Panel(object session){
        foreach(var k in new[]{"tv","radio","library"}){
            using(var form=(Form)Make("MediaPanel",session,k)){
                var type=form.Controls.OfType<ComboBox>().Single();
                Check(type.SelectedIndex==(k=="tv"?9:k=="radio"?8:0),"Device selection");
                Check(form.Controls.OfType<TextBox>().Single().Enabled==(k!="library"),"Paste field");
                Check(form.Controls.OfType<Button>().All(b=>b.Text.Length>0),"Action labels");
            }
        }
    }
    static void CheckMix(string basePath,string legacy,bool oldHost){
        string path=Path.Combine(basePath,oldHost?"old-host":"old-guest");
        string root=Directory.CreateDirectory(Path.Combine(path,"host")).FullName;
        string send=Directory.CreateDirectory(Path.Combine(path,"send")).FullName;
        string code=(string)Kind("Invitation").GetMethod("NewSecret",Flags).Invoke(null,null);
        var other=Assembly.Load(File.ReadAllBytes(legacy));
        Check(other.GetName().Version.ToString()=="1.4.0.0","Legacy version");
        object old=Activator.CreateInstance(other.GetType("StoryCoop.MediaSync",true),true);
        object host=oldHost?old:Make("MediaSync"),guest=oldHost?Make("MediaSync"):old;
        using((IDisposable)host)using((IDisposable)guest){
            Set(host,"Active",root);Set(host,"AllowGuest",true);
            Set(guest,"Cache",Path.Combine(path,"guest"));
            Directory.CreateDirectory(Path.Combine(root,"tv"));Directory.CreateDirectory(Path.Combine(send,"radio"));
            File.Copy("tv.mp4",Path.Combine(root,"tv","Clip.mp4"));File.Copy("radio.mp3",Path.Combine(send,"radio","Audio.mp3"));
            Call(host,"Start","127.0.0.1",code,0);
            object port=host.GetType().GetProperty("BoundPort",Flags).GetValue(host,null);
            Call(guest,"Join","127.0.0.1",code,port,send,null);
            string cache=(string)Get(guest,"Active");
            Check((int)Get(guest,"Count")==2,"Mixed count");
            if(oldHost)Check(!(bool)Get(guest,"Follows"),"no timer for 1.4.0");
            foreach(string item in new[]{@"tv\Clip.mp4",@"radio\Audio.mp3"})
                Check(File.ReadAllBytes(Path.Combine(root,item)).SequenceEqual(File.ReadAllBytes(Path.Combine(cache,item))),"Mixed contents");
            Console.WriteLine("OK / mixed library transfer, 1.4.0 "+(oldHost?"host":"guest")+" and "+app.GetName().Version);
        }
    }
    static void ArtAck(object art,string who,string target){
        string path=(string)Get(art,"Mailbox");
        var sw=Stopwatch.StartNew();
        while(!File.Exists(path)&&sw.ElapsedMilliseconds<5500)System.Threading.Thread.Sleep(15);
        Check(File.Exists(path),"missing "+who+" game message");
        string[] pieces=File.ReadAllText(path).Split(' ');
        Check(pieces.Length==6&&pieces[0]=="SCA1"&&pieces[2]==who&&pieces[4]==target&&pieces[5]=="Pattern.png","wrong poster");
        Call(art,"Report",pieces[1],"ok");
    }
    static void ArtRoundtrip(object host,object guest,object invite,string folder,bool forwarded){
        // A guest contributes an actual 36x24 PNG. Both pickers render it
        // through the packaged EXE. The UE side of the handshake is simulated.
        string offer=Directory.CreateDirectory(Path.Combine(folder,"paint","posters")).FullName;
        using(var source=new System.Drawing.Bitmap(36,24)){
            using(var ctx=System.Drawing.Graphics.FromImage(source)){
                ctx.Clear(System.Drawing.Color.Coral);
                ctx.FillRectangle(System.Drawing.Brushes.MidnightBlue,18,0,18,24);
            }
            source.Save(Path.Combine(offer,"Pattern.png"),System.Drawing.Imaging.ImageFormat.Png);
        }
        Call(guest,"SendSelected",invite,Path.GetDirectoryName(offer),null);
        string wall="w"+new string('a',32),held="p"+new string('b',32);
        string id=null;
        foreach(object side in new[]{host,guest}){
            object art=Get(side,"Art");
            Call(art,"Bind",new ProcessStartInfo(),Path.Combine(folder,"local.idx"));
            Set(art,"Approved",true);Set(art,"Ready",true);
            object entry=((Array)Call(art,"List")).GetValue(0);
            string key=(string)entry.GetType().GetProperty("Key").GetValue(entry,null);
            Check(id==null||id==key,"matching PNG IDs");id=key;
            object session=Make("Session");Set(session,"Share",side);
            Set(session,"Mode",Enum.Parse(Kind("Route"),side==host?"New":"Join"));
            if(side==guest)Set(session,"Invite",invite);
            using(var form=(Form)Make("PosterPicker",session,wall)){
                var picture=(System.Drawing.Bitmap)form.Controls.OfType<PictureBox>().Single().Image;
                Check(picture!=null&&picture.GetPixel(picture.Width/4,50).R>220&&picture.GetPixel(3*picture.Width/4,50).R<60,"poster preview colors");
                Check(form.Controls.OfType<ListBox>().Single().Items.Count==1,"only one poster");
            }
        }
        var a=Get(host,"Art");var b=Get(guest,"Art");Set(a,"GuestsAllowed",true);
        var local=System.Threading.Tasks.Task.Run(()=>Call(host,"Pick",null,held+"/"+id));
        ArtAck(a,"H",held);Check((string)local.Result=="ok","host changed poster");
        var follow=System.Threading.Tasks.Task.Run(()=>Call(guest,"PollSelected",invite));
        ArtAck(b,"G",held);follow.Wait();
        var send=System.Threading.Tasks.Task.Run(()=>Call(guest,"Pick",invite,wall+"/"+id));
        ArtAck(a,"R",wall);ArtAck(b,"G",wall);
        Check((string)send.Result=="ok","guest changed poster");
        Set(b,"Ready",false);
        Console.WriteLine("OK / packaged poster, guest PNG, matching previews, held host to guest, wall guest to host, simulated UE replies / "+(forwarded?"Porthole":"TCP"));
    }
    [STAThread] static int Main(string[] args){
        string home=Directory.GetCurrentDirectory(),folder=Path.Combine(home,"pair");
        Directory.CreateDirectory(folder);
        app=Assembly.LoadFrom(Path.GetFullPath(args[0]));
        bool current=app.GetName().Version.ToString()=="1.4.2.0";
        Check(current||app.GetName().Version.ToString()=="1.4.1.0","Version");
        if(current){
            string tools=Directory.CreateDirectory(Path.Combine(folder,"MediaTools","20261212")).FullName;
            foreach(string exe in new[]{"ffmpeg.exe","ffprobe.exe"})File.Copy(exe,Path.Combine(tools,exe));
            string source=Path.Combine(home,"source-legacy.mp4");
            string output=Path.Combine(folder,"converted");
            byte[] original=File.ReadAllBytes(source);
            var name=(string)Kind("MediaFetch").GetMethod("LocalTv",Flags).Invoke(null,
                new object[]{folder,output,source,new Action<string>(Console.WriteLine),System.Threading.CancellationToken.None});
            Check(name.StartsWith("SC_TV_")&&File.ReadAllBytes(source).SequenceEqual(original),"TV input untouched");
            File.Copy(Path.Combine(output,"tv",name),"converted.mp4");
            File.Copy("converted.mp4","tv.mp4",true);
        }
        var secret=(string)Kind("Invitation").GetMethod("NewSecret",Flags).Invoke(null,null);
        var host=Make("MediaSync");var guest=Make("MediaSync");
        using((IDisposable)host)using((IDisposable)guest){
            Set(host,"Active",Path.Combine(folder,"host"));Set(host,"AllowGuest",true);
            Set(guest,"Cache",Path.Combine(folder,"guest"));
            string share=(string)Get(host,"Active"),offer=Path.Combine(folder,"offer");
            Directory.CreateDirectory(Path.Combine(share,"tv"));Directory.CreateDirectory(Path.Combine(offer,"radio"));
            File.Copy("tv.mp4",Path.Combine(share,"tv","Clip.mp4"));File.Copy("radio.mp3",Path.Combine(offer,"radio","Audio.mp3"));
            Call(host,"Start","127.0.0.1",secret,47622);
            var port=Kind("MediaSync").GetProperty("BoundPort",Flags).GetValue(host,null);
            var invite=Make("Invitation");Set(invite,"Address","127.0.0.1");Set(invite,"Secret",secret);Set(invite,"Content",true);
            bool forwarded=args.Length==3;
            if(forwarded){
                int mapped=Int32.Parse(args[2]);
                Check(mapped>1023&&mapped<=65535&&mapped!=47622,"expected remapped TCP port");
                // UDP/game endpoint deliberately differs from the accepted local port.
                Set(invite,"Address","127.0.0.2");
                Set(guest,"Route",Make("AssetRoute","127.0.0.2",mapped));
                Set(guest,"Personal",offer);
                Call(guest,"JoinSelected",invite,null);
                Check((long)Get(guest,"LastSentBytes")>0&&(long)Get(guest,"LastReceivedBytes")>0,"two way mapping");
                Call(guest,"JoinSelected",invite,null);
                Check((long)Get(guest,"LastSentBytes")==0&&(long)Get(guest,"LastReceivedBytes")==0,"repeat join bytes");
                Check((string)Get(guest,"Digest")== (string)Get(host,"Digest"),"same Assets catalog");
                Console.WriteLine("OK / Porthole core / host MP4, guest MP3, remapped TCP and zero repeat payload");
            }
            else if(current)Call(guest,"JoinLibrary","127.0.0.1",secret,port,offer,null);
            else {
                Call(guest,"Join","127.0.0.1",secret,port,null,null);
                Check((int)Get(guest,"Count")==1,"Join");
                Call(guest,"Join","127.0.0.1",secret,port,offer,null);
            }
            string copy=(string)Get(guest,"Active");
            Check((int)Get(guest,"Count")==2,"Audio contribution");
            foreach(string item in new[]{@"tv\Clip.mp4",@"radio\Audio.mp3"}){
                foreach(string map in item.EndsWith(".mp4")?new[]{"0:v:0","0:a:0"}:new[]{"0:a:0"}){
                    Func<string,string> hash=dir=>Hash(Path.Combine(home,"ffmpeg.exe"),"-nostdin -v error -i \""+Path.Combine(dir,item)+"\" -map "+map+" -f hash -hash sha256 -");
                    string expected=hash(share);Check(hash(copy)==expected,item);
                    Console.WriteLine("OK / decoded media on host and guest "+item+" "+map+" "+expected);
                }
            }
            bool artAvailable=app.GetType("StoryCoop.PosterBridge")!=null;
            if(artAvailable)ArtRoundtrip(host,guest,invite,folder,forwarded);
            // Exercise the real background timer and notification, without invoking Sync or faking changes on the guest.
            // Use an already downloaded clip as the damaged active file. Its bytes must survive separately.
            byte[] broken=new byte[]{3,1,4,1,5,9};
            File.WriteAllBytes(Path.Combine(copy,"tv","Clip.mp4"),broken);
            string marker=Path.Combine(folder,"StoryCoop.media");
            Set(guest,"NoticeFile",marker);
            Call(guest,"Follow",invite);
            string extra=Path.Combine("tv","Later.mp4");
            File.Copy("tv.mp4",Path.Combine(share,extra));
            Call(host,"Changed");
            var timer=Stopwatch.StartNew();
            while(!File.Exists(marker)&&timer.ElapsedMilliseconds<20000)System.Threading.Thread.Sleep(125);
            Check(File.Exists(marker)&&(int)Get(guest,"Count")== (artAvailable?4:3)&&File.ReadAllText(marker).Length==32,"automatic guest download");
            Check(File.ReadAllBytes(Path.Combine(copy,extra)).SequenceEqual(File.ReadAllBytes(Path.Combine(share,extra))),"late video intact");
            string backup=Directory.GetFiles((string)Get(guest,"Cache"),"recovered-*.bin").Single();
            Check(File.ReadAllBytes(backup).SequenceEqual(broken),"damaged clip not preserved");
            Check(File.ReadAllBytes(Path.Combine(copy,"tv","Clip.mp4")).SequenceEqual(File.ReadAllBytes("tv.mp4")),"damaged clip not repaired");
            Console.WriteLine("OK / verified previous MP4 restored and broken bytes retained");
            Console.WriteLine("OK / live host MP4 without manual sync, "+timer.ElapsedMilliseconds+" ms / two local folders");
            var s=Make("Session");Set(s,"Share",guest);
            for(int i=0;i<3;i++){
                app.GetType("L",true).GetField("Index",Flags).SetValue(null,i);
                Panel(s);
                using(var dialog=(Form)(current?Make("ContentChoice",share,offer,false):Make("ContentChoice",share,offer)))
                    Check(dialog.Controls.OfType<CheckBox>().Count()==(app.GetType("StoryCoop.PosterBridge")!=null?3:2),"Consent controls");
                if(current)using(var dialog=(Form)Make("ContentChoice",share,offer,true)){
                    var boxes=dialog.Controls.OfType<CheckBox>().ToArray();
                    var ok=dialog.Controls.OfType<Button>().Single(b=>b.DialogResult==DialogResult.OK);
                    Check(boxes.Length==2&&boxes.Count(b=>b.Checked)==1,"trusted content not preauthorized");
                    var label=ok.Text;
                    boxes.Single(b=>b.Checked).Checked=false;
                    Check(ok.Text!=label&&dialog.GetType().GetProperty("Source",Flags).GetValue(dialog,null)==null,"receive only");
                }
            }
            Console.WriteLine("OK / released StoryCoop.exe, RU EN UK, TV, radio, shared library and host choices");
        }
        CheckMix(home,args[1],true);CheckMix(home,args[1],false);
        return 0;
    }
}
