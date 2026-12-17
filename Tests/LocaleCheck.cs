using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

namespace StoryCoop {
    internal sealed partial class Launcher {
        // Use the real selection handler and the same state-restoration path as Program.Main.
        internal static void LanguageSmokeTest(string root){
            var titles=new HashSet<string>();
            for(int i=0;i<3;i++){
                L.Save(root,i);L.Index=(i+1)%3;L.Read(root);
                if(L.Index!=i)throw new InvalidDataException("language.txt");
                using(var vlan=new AssetPortBox(false,"10.99.0.4"))
                using(var loopback=new AssetPortBox(true,"127.0.0.1"))
                using(var forwarded=new AssetRetry(new AssetConnectError(false,new TimeoutException()),"10.99.0.4",new AssetRoute("10.99.0.4",51209))){
                    if(vlan.Local||vlan.Forward!=0||!loopback.Local||loopback.Forward!=47622||
                       !forwarded.Ports.Local||forwarded.Ports.Forward!=51209||
                       ((Button)forwarded.AcceptButton).DialogResult!=DialogResult.Retry||
                       ((Button)forwarded.CancelButton).DialogResult!=DialogResult.Cancel)
                        throw new InvalidDataException("TCP route selection");
                    var option=forwarded.Ports.Controls.OfType<CheckBox>().Single();
                    option.Checked=false;
                    if(forwarded.Ports.Forward!=0)throw new InvalidDataException("could not restore direct mode");
                }
                using(var first=new Launcher(root)){
                    if(first.HostSeats!=4||first.capacity.Items.Count!=2||first.capacity.Text!=L.T("4 игрока"))
                        throw new InvalidDataException("four seats by default");
                    first.capacity.SelectedIndex=0;
                    titles.Add(first.tabs[0].Text);
                    first.Switch(1);first.nick.Text="Pilot";first.joinCode.Text="sample";
                    first.hostRest.Checked=false;first.voice.Checked=true;first.windowed.Checked=true;
                    first.language.SelectedIndex=(i+1)%3;
                    if(first.RestoreInputs==null||L.Index!=(i+1)%3)throw new InvalidDataException("selector");
                    L.Index=i;L.Read(root);
                    using(var next=new Launcher(root)){
                        first.RestoreInputs(next);
                        if(next.HostSeats!=2||next.capacity.Text!=L.T("2 игрока")||next.tab!=1||next.nick.Text!="Pilot"||next.joinCode.Text!="sample"||next.hostRest.Checked||
                            !next.voice.Checked||!next.windowed.Checked||next.tabs[0].Text==first.tabs[0].Text||
                            next.language.SelectedIndex!=(i+1)%3||next.go.Text!=L.T("Подключиться"))
                            throw new InvalidDataException("language / launcher state");
                    }
                }
            }
            if(titles.Count!=3)throw new InvalidDataException("tabs");
            string prefs=Path.Combine(root,"preferences.txt");
            if(File.Exists(prefs))throw new InvalidDataException("expected private scratch directory");
            try{
                foreach(string limit in new[]{"","2","4","16"}){
                    File.WriteAllLines(prefs,new[]{"Pilot","127.0.0.1","off","","windowed",limit});
                    using(var launch=new Launcher(root)){
                        if(launch.HostSeats!=(limit=="2"?2:4)||!launch.windowed.Checked)throw new InvalidDataException("capacity preference");
                        launch.SetBusy(true);
                        if(launch.network.Enabled||!launch.network.Items.Contains("127.0.0.1"))
                            throw new InvalidDataException("address changed after binding");
                        launch.SetBusy(false);if(!launch.network.Enabled)throw new InvalidDataException("network remained disabled");
                        launch.SetBusy(true);if(launch.capacity.Enabled)throw new InvalidDataException("limit changed during game");
                    }
                }
            }finally{File.Delete(prefs);}
            File.Delete(Path.Combine(root,"language.txt"));
            Console.WriteLine("OK / launcher language switch, preferences and inputs");
            Console.WriteLine("OK / Porthole selection, invitation address lock and retry form RU EN UK");
        }
    }

    internal static class LocaleCheck {
        static readonly Regex Conversion=new Regex(@"%(?:[1-9]\d*\$)?[-+ #0]*\d*(?:\.\d+)?(?:hh|h|ll|l|I64|z)?[a-zA-Z%]");
        static string Signature(string line){
            return String.Join("|",Conversion.Matches(line).Cast<Match>().Select(m=>m.Value))+"#"+Regex.Matches(line,@"\\n").Count;
        }
        internal static void Validate(){
            var sets=new List<HashSet<string>>();
            foreach(string tag in new[]{"uk_UA","ru_RU"}){
                var keys=new HashSet<string>();sets.Add(keys);
                string txt=File.ReadAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Locales",tag+".po"),
                    new UTF8Encoding(false,true)).Replace("\r\n","\n");
                if(!txt.Contains("Language: "+tag+@"\n")||!txt.Contains("nplurals=3"))throw new InvalidDataException(tag);
                int plural=0,context=0;
                foreach(string block in txt.Trim().Split(new[]{"\n\n"},StringSplitOptions.RemoveEmptyEntries).Skip(1)){
                    var rows=block.Split('\n');
                    string source=rows.Single(x=>x.StartsWith("msgid "));
                    bool many=rows.Any(x=>x.StartsWith("msgid_plural "));
                    if(many)plural++;
                    var scope=rows.FirstOrDefault(x=>x.StartsWith("msgctxt "));if(scope!=null)context++;
                    if(!keys.Add(scope+"\n"+source))throw new InvalidDataException(source);
                    for(int i=0;i<(many?3:1);i++){
                        string prefix=many?"msgstr["+i+"] ":"msgstr ";
                        string value=rows.Single(x=>x.StartsWith(prefix));
                        if(value.Length<=prefix.Length+2||!value.EndsWith("\"")||Signature(value)!=Signature(source))
                            throw new InvalidDataException(tag+" "+source);
                    }
                }
                if(keys.Count!=963||plural!=10||context!=33)throw new InvalidDataException("incomplete "+tag);
                Console.WriteLine("OK / "+tag+" / "+keys.Count+" messages / "+plural+" plurals / "+context+" contextual");
            }
            if(!sets[0].SetEquals(sets[1]))throw new InvalidDataException("different catalogues");
        }
    }
}
