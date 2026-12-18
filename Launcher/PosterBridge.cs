// Only a target token, a previous-state guard and an indexed picture ID cross
// the authenticated Assets connection. Local files are resolved independently.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
namespace StoryCoop {
    internal sealed class PosterBridge {
        internal const string Target=@"[wp][0-9a-f]{32}";
        static readonly Regex Valid=new Regex(@"\A"+Target+@"/[0-9a-f]{16}\z",RegexOptions.CultureInvariant);
        internal volatile bool Ready,Approved,GuestsAllowed;
        volatile bool closed;
        internal string Mailbox;
        readonly object index=new object(),reply=new object(),serial=new object(),events=new object();
        Dictionary<string,MediaFiles.Row> rows=new Dictionary<string,MediaFiles.Row>();
        string folder,pending,result;
        readonly List<string> history=new List<string>();
        string cursor;
        internal string Since {get{return cursor==null?"":"/"+cursor;}}
        internal void Index(string root,IEnumerable<MediaFiles.Row> items){
            var next=items.Where(x=>MediaFiles.Listed(x,"posters")&&MediaFiles.SharedName(x)==x.Name&&MediaFiles.Allowed(x.Name))
                .GroupBy(MediaFiles.PickKey).Where(g=>g.Count()==1).ToDictionary(g=>g.Key,g=>g.First());
            lock(index){folder=root;rows=next;}
        }
        internal KeyValuePair<string,string>[] List(){
            lock(index)return rows.Select(k=>new KeyValuePair<string,string>(k.Key,Path.GetFileName(k.Value.Name)))
                .OrderBy(k=>k.Value,StringComparer.OrdinalIgnoreCase).ToArray();
        }
        internal string Verified(string id){
            MediaFiles.Row row;string root;
            lock(index){if(!rows.TryGetValue(id,out row))return null;root=folder;}
            try{
                var path=MediaFiles.At(root,row.Name);
                MediaFiles.Validate(path,row.Name);
                return MediaFiles.Digest(path)==row.Hash?path:null;
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
            return null;
        }
        internal void Bind(ProcessStartInfo start,string picks){
            string token=Guid.NewGuid().ToString("N");
            Mailbox=MediaFiles.Plain(Path.Combine(Path.GetDirectoryName(picks),"sc-art-"+token+".txt"));
            start.EnvironmentVariables["STORYCOOP_ART_V1"]=token;
        }
        internal void Report(string id,string value){
            lock(reply)if(id==pending&&result==null){result=value;Monitor.PulseAll(reply);}
        }
        internal void Close(){
            lock(reply){closed=true;Ready=false;Monitor.PulseAll(reply);}
        }
        static void Remove(string path){
            try{File.Delete(path);}catch(IOException){}catch(UnauthorizedAccessException){}
        }
        internal string Deliver(string action,char role){
            if(!Valid.IsMatch(action))return "target";
            if(role=='R'&&!GuestsAllowed)return "denied";
            if(role=='G'&&!Approved)return "policy";
            if(!Ready||closed||Mailbox==null)return "closed";
            if(!Monitor.TryEnter(serial))return "busy";
            try{
                string path=Verified(action.Substring(34));
                if(path==null)return "missing";
                string request=Guid.NewGuid().ToString("N");
                string tmp=MediaFiles.Plain(Mailbox+"."+request+".tmp");
                long expires=(DateTime.UtcNow.Ticks-621355968000000000L)/TimeSpan.TicksPerSecond+7;
                string body="SCA1 "+request+" "+role+" "+expires.ToString(CultureInfo.InvariantCulture)+" "+action.Substring(0,33)+" "+Path.GetFileName(path);
                bool sent=false;
                try{
                    using(var stream=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        byte[] bytes=Encoding.ASCII.GetBytes(body);stream.Write(bytes,0,bytes.Length);
                    }
                    lock(reply){
                        if(closed||!Ready)return "closed";
                        pending=request;result=null;
                        File.Move(tmp,Mailbox);sent=true;
                        var watch=Stopwatch.StartNew();
                        while(!closed&&result==null&&watch.ElapsedMilliseconds<7500)Monitor.Wait(reply,150);
                        var status=closed?"closed":result??"timeout";
                        if(status=="ok"&&role!='G')lock(events){
                            history.Add(request+"/"+action);
                            if(history.Count>96)history.RemoveAt(0);
                        }
                        return status;
                    }
                }finally{
                    lock(reply)pending=null;
                    Remove(sent?Mailbox:tmp);
                }
            }catch(IOException){return "busy";}catch(UnauthorizedAccessException){return "failed";}
            finally{Monitor.Exit(serial);}
        }
        // Keep short-lived, ordered changes for existing peers. The native
        // world snapshot remains authoritative for a new connection.
        internal void ServeHistory(MediaWire wire,string after){
            string[] list;
            lock(events){
                int pos=after==null?-1:history.FindIndex(x=>x.StartsWith(after+"/",StringComparison.Ordinal));
                list=history.Skip(pos+1).ToArray();
            }
            wire.Say(String.Join("\n",list));
        }
        internal void ReceiveHistory(MediaWire wire){
            string data=MediaFiles.Utf.GetString(wire.Get(96*84));
            if(data.Length==0)return;
            string[] batch=data.Split('\n');
            foreach(string item in batch)
                MediaFiles.Require(item.Length==83&&Regex.IsMatch(item,@"\A[0-9a-f]{32}/")&&Valid.IsMatch(item.Substring(33)));
            int pos=cursor==null?-1:Array.FindIndex(batch,x=>x.StartsWith(cursor+"/",StringComparison.Ordinal));
            // Polls only transfer the delta. Sync and manual imports can return
            // a full window, so also check the cursor before invoking the game.
            var clock=Stopwatch.StartNew();
            foreach(string item in batch.Skip(pos+1)){
                if(Ready&&Approved){
                    if(clock.ElapsedMilliseconds>3500)break;
                    string status=Deliver(item.Substring(33),'G');
                    if(status=="busy"||status=="timeout"||status=="closed")break;
                }
                cursor=item.Substring(0,32);
            }
        }
    }
    internal sealed partial class MediaSync {
        internal readonly PosterBridge Art=new PosterBridge();
        internal string Pick(Invitation inv,string action){
            if(inv==null)return Art.Deliver(action,'H');
            if(!Art.Approved)return "policy";
            if(!Art.Ready||closed)return "closed";
            if(!Monitor.TryEnter(Gate))return "busy";
            try{
                if(!Regex.IsMatch(action,@"\A"+PosterBridge.Target+@"/[0-9a-f]{16}\z"))return "target";
                if(Art.Verified(action.Substring(34))==null)return "missing";
                var route=Route??new AssetRoute(inv.Address,0);
                TcpClient client;
                var wire=OpenWire(route.Address,route.Port,inv.Secret,false,null,out client);
                using(client){
                    if(!wire.CanPaint)return "closed";
                    SetTimeout(client,HelloTimeout);
                    wire.Say("art/"+action);
                    string status=wire.Text();
                    if(status!="ok")return status;
                }
                string outcome=Art.Deliver(action,'G');
                return outcome=="ok"?"ok":"pending";
            }finally{peer=null;Monitor.Exit(Gate);}
        }
    }
}
