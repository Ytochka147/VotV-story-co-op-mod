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
    [STAThread] static int Main(string[] args){
        string home=Directory.GetCurrentDirectory(),folder=Path.Combine(home,"pair");
        Directory.CreateDirectory(folder);
        app=Assembly.LoadFrom(Path.GetFullPath(args[0]));
        Check(app.GetName().Version.ToString()=="1.4.0.0","Version");
        var secret=(string)Kind("Invitation").GetMethod("NewSecret",Flags).Invoke(null,null);
        var host=Make("MediaSync");var guest=Make("MediaSync");
        using((IDisposable)host)using((IDisposable)guest){
            Set(host,"Active",Path.Combine(folder,"host"));Set(host,"AllowGuest",true);
            Set(guest,"Cache",Path.Combine(folder,"guest"));
            string share=(string)Get(host,"Active"),offer=Path.Combine(folder,"offer");
            Directory.CreateDirectory(Path.Combine(share,"tv"));Directory.CreateDirectory(Path.Combine(offer,"radio"));
            File.Copy("tv.mp4",Path.Combine(share,"tv","Clip.mp4"));File.Copy("radio.mp3",Path.Combine(offer,"radio","Audio.mp3"));
            Call(host,"Start","127.0.0.1",secret,0);
            var port=Kind("MediaSync").GetProperty("BoundPort",Flags).GetValue(host,null);
            Call(guest,"Join","127.0.0.1",secret,port,null,null);
            Check((int)Get(guest,"Count")==1,"Join");
            string copy=(string)Get(guest,"Active");
            Call(guest,"Join","127.0.0.1",secret,port,offer,null);
            Check((int)Get(guest,"Count")==2,"Audio contribution");
            foreach(string item in new[]{@"tv\Clip.mp4",@"radio\Audio.mp3"}){
                foreach(string map in item.EndsWith(".mp4")?new[]{"0:v:0","0:a:0"}:new[]{"0:a:0"}){
                    Func<string,string> hash=dir=>Hash(Path.Combine(home,"ffmpeg.exe"),"-nostdin -v error -i \""+Path.Combine(dir,item)+"\" -map "+map+" -f hash -hash sha256 -");
                    string expected=hash(share);Check(hash(copy)==expected,item);
                    Console.WriteLine("OK / decoded media on host and guest "+item+" "+map+" "+expected);
                }
            }
            var s=Make("Session");Set(s,"Share",guest);
            for(int i=0;i<3;i++){
                app.GetType("L",true).GetField("Index",Flags).SetValue(null,i);
                Panel(s);
                using(var dialog=(Form)Make("ContentChoice",share,offer))Check(dialog.Controls.OfType<CheckBox>().Count()==2,"Consent controls");
            }
            Console.WriteLine("OK / released StoryCoop.exe, RU EN UK, TV, radio, shared library and host choices");
        }
        return 0;
    }
}
