// An invitation authorizes just one closed catalog, never a remote path or command.
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Linq;
using System.Threading;
using System.Globalization;
using System.Security.Cryptography;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace StoryCoop {
    internal sealed class MediaWire {
        readonly Stream stream;
        readonly byte[] send,receive;
        int tx,rx;
        // Advertise the optional change check in an authenticated nonce. Older 1.4 peers keep the original exchange.
        internal bool CanFollow;
        static readonly byte[] Feature=Encoding.ASCII.GetBytes("SCL141");
        const int Chunk=262144;
        static void Check(bool ok){MediaFiles.Require(ok);}
        static byte[] Mac(byte[] key,byte[] b){using(var h=new HMACSHA256(key))return h.ComputeHash(b);}
        static byte[] Key(byte[] key,string name){return Mac(key,Encoding.ASCII.GetBytes("StoryCoop/Assets/1/"+name));}
        static bool Equal(byte[] a,byte[] b){
            if(a.Length!=b.Length)return false;
            int diff=0;for(int i=0;i<a.Length;i++)diff|=a[i]^b[i];return diff==0;
        }
        byte[] Read(int len){
            var b=new byte[len];int i=0;
            while(i<len){int n=stream.Read(b,i,len-i);if(n==0)throw new EndOfStreamException();i+=n;}
            return b;
        }
        void Write(byte[] b){stream.Write(b,0,b.Length);}
        internal MediaWire(Stream s,string secret,bool host){
            stream=s;
            Check(Regex.IsMatch(secret,@"\A[a-f0-9]{32}\z"));
            byte[] nonce=new byte[32];using(var rng=RandomNumberGenerator.Create())rng.GetBytes(nonce);
            Buffer.BlockCopy(Feature,0,nonce,0,Feature.Length);
            Write(nonce);var other=Read(32);
            CanFollow=other.Take(Feature.Length).SequenceEqual(Feature);
            var pair=(host?nonce.Concat(other):other.Concat(nonce)).ToArray();
            var seed=Mac(Key(Encoding.ASCII.GetBytes(secret),"key"),pair);
            string a=host?"host":"guest",b=host?"guest":"host";
            Write(Key(seed,a+"/proof"));Check(Equal(Read(32),Key(seed,b+"/proof")));
            send=Key(seed,a);receive=Key(seed,b);
        }
        static byte[] Crypt(byte[] key,byte[] iv,byte[] b,int at,int len,bool write){
            using(var aes=Aes.Create()){
                aes.Key=Key(key,"enc");aes.IV=iv;aes.Mode=CipherMode.CBC;aes.Padding=PaddingMode.PKCS7;
                using(var c=write?aes.CreateEncryptor():aes.CreateDecryptor())return c.TransformFinalBlock(b,at,len);
            }
        }
        internal void Send(byte[] data,int len){
            Check(len>=0&&len<=Chunk);byte[] iv=new byte[16];
            using(var rng=RandomNumberGenerator.Create())rng.GetBytes(iv);
            var ct=Crypt(send,iv,data,0,len,true);
            var frame=new byte[20+ct.Length];Buffer.BlockCopy(BitConverter.GetBytes(tx++),0,frame,0,4);
            Buffer.BlockCopy(iv,0,frame,4,16);Buffer.BlockCopy(ct,0,frame,20,ct.Length);
            Write(BitConverter.GetBytes(frame.Length));Write(frame);Write(Mac(Key(send,"mac"),frame));
        }
        internal byte[] Get(int max){
            int n=BitConverter.ToInt32(Read(4),0);
            Check(n>=36&&n<=Math.Min(Chunk,max)+36&&(n-20)%16==0);
            var frame=Read(n);Check(Equal(Read(32),Mac(Key(receive,"mac"),frame))&&BitConverter.ToInt32(frame,0)==rx++);
            var data=Crypt(receive,frame.Skip(4).Take(16).ToArray(),frame,20,n-20,false);
            Check(data.Length<=max);return data;
        }
        internal void Say(string s){var b=MediaFiles.Utf.GetBytes(s);Send(b,b.Length);}
        internal string Text(){return MediaFiles.Utf.GetString(Get(1024));}
        internal void Push(string dir,List<MediaFiles.Row> rows,Action<string> note){
            Say(rows.Count.ToString(CultureInfo.InvariantCulture));
            foreach(var r in rows)Say(r.Size.ToString(CultureInfo.InvariantCulture)+" "+r.Hash+" "+r.Name);
            var needed=Get(MediaFiles.Limit);Check(needed.Length==rows.Count);
            var buf=new byte[Chunk];int i=0;
            foreach(var r in rows){
                if(needed[i++]==0)continue;
                if(note!=null)note(MediaFiles.T("Отправка ","Sending ","Надсилання ")+i+" / "+rows.Count);
                using(var f=File.OpenRead(MediaFiles.At(dir,r.Name))){
                    Check(f.Length==r.Size);int got;while((got=f.Read(buf,0,buf.Length))>0)Send(buf,got);
                }
            }
            Check(Text()==MediaFiles.Manifest(rows));
        }
        // Keep damaged, stale or edited snapshots intact. Only reuse a directory whose complete manifest matches.
        static string CacheSlot(string top,string digest,int number){
            var stem=digest.Substring(0,20);
            for(int i=0;i<512;i++){
                string dir=MediaFiles.Plain(Path.Combine(top,stem+(i==0?"":"-"+i)));
                if(!Directory.Exists(dir))return dir;
                try{
                    var old=MediaFiles.Scan(dir,null);
                    if(old.Count==number&&MediaFiles.Manifest(old)==digest)return dir;
                }catch(InvalidDataException){}
                catch(IOException){}
            }
            throw new IOException(MediaFiles.T("Проверь GuestCache.","Check GuestCache.","Перевір GuestCache."));
        }
        internal int Tv,Radio;
        internal List<MediaFiles.Row> Verified;
        internal string Pull(string top,bool fromGuest,bool allow,string active,Action<string> note,out int count,
                             Func<string,List<MediaFiles.Row>,long,int> publish=null){
            int number;Check(int.TryParse(Text(),NumberStyles.None,CultureInfo.InvariantCulture,out number)&&number>=0&&number<=MediaFiles.Limit&&(allow||number==0));
            var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var rows=new List<MediaFiles.Row>();long total=0;
            for(int i=0;i<number;i++){
                string[] f=Text().Split(new[]{' '},3);long size=0;
                Check(f.Length==3&&long.TryParse(f[0],NumberStyles.None,CultureInfo.InvariantCulture,out size)&&
                    size>0&&size<=MediaFiles.Cap(f[2])&&Regex.IsMatch(f[1],@"\A[0-9a-f]{64}\z")&&MediaFiles.Allowed(f[2])&&names.Add(f[2]));
                total+=size;Check(total<=MediaFiles.Max);
                rows.Add(new MediaFiles.Row{Size=size,Hash=f[1],Name=f[2]});
            }
            foreach(var r in rows)if(r.Model!=null)Check(names.Contains("meshes/printer/"+r.Model+"/"+r.Model+".obj"));
            string manifest=MediaFiles.Manifest(rows);
            string dst=fromGuest?top:active??CacheSlot(top,manifest,number);
            MediaFiles.Library(dst);
            string stage=MediaFiles.Folder(Path.Combine(dst,".incoming-"+Guid.NewGuid().ToString("N")));
            try{
                var flags=new byte[number];
                long needed=0;
                for(int i=0;i<number;i++){
                    var r=rows[i];string f=MediaFiles.At(dst,r.Name);
                    if(File.Exists(f)&&MediaFiles.Digest(f)==r.Hash)continue;
                    if(!fromGuest&&File.Exists(f)){
                        // Only the active library created by this guest can be repaired.
                        Check(active!=null&&String.Equals(Path.GetDirectoryName(MediaFiles.Plain(active)),MediaFiles.Plain(top),StringComparison.OrdinalIgnoreCase));
                    }
                    flags[i]=1;needed+=r.Size;
                }
                Check(new DriveInfo(Path.GetPathRoot(dst)).AvailableFreeSpace>(fromGuest?2*total:needed)+33554432L);
                Send(flags,number);long done=0;
                for(int i=0;i<number;i++){
                    var r=rows[i];string p=MediaFiles.At(stage,r.Name);
                    MediaFiles.Folder(Path.GetDirectoryName(p));
                    if(flags[i]==0){
                        if(fromGuest)MediaFiles.CopyNew(MediaFiles.At(dst,r.Name),p,r.Hash);
                        continue;
                    }
                    using(var output=new FileStream(p,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        while(output.Position<r.Size){
                            var b=Get((int)Math.Min(Chunk,r.Size-output.Position));
                            Check(b.Length>0);output.Write(b,0,b.Length);done+=b.Length;
                            if(note!=null&&(done==needed||done%1048576<b.Length))
                                note(MediaFiles.T("Контент ","Content ","Вміст ")+(100*done/needed)+"%   •   "+(i+1)+" / "+number);
                        }
                    }
                    Check(MediaFiles.Digest(p)==r.Hash);MediaFiles.Validate(p,r.Name);
                }
                if(fromGuest){
                    // Bytes are staged and verified in a private directory. Only the
                    // local merge runs under the host's catalogue lock.
                    Check(publish!=null);
                    count=publish(stage,rows,needed);
                }else {
                    for(int i=0;i<number;i++){
                        if(flags[i]==0)continue;
                        var r=rows[i];string f=MediaFiles.At(dst,r.Name);
                        MediaFiles.Folder(Path.GetDirectoryName(f));
                        string source=MediaFiles.At(stage,r.Name);
                        if(File.Exists(f)){
                            string backup=MediaFiles.Plain(Path.Combine(top,"recovered-"+Guid.NewGuid().ToString("N")+".bin"));
                            File.Replace(source,f,backup);
                        }else File.Move(source,f);
                    }
                    var result=MediaFiles.Scan(dst,null);
                    Check(result.Count==number&&MediaFiles.Manifest(result)==manifest);
                    Verified=result;
                    count=rows.Count;
                    Tv=rows.Count(r=>r.Name.StartsWith("tv/",StringComparison.Ordinal));
                    Radio=rows.Count(r=>r.Name.StartsWith("radio/",StringComparison.Ordinal));
                }
                Say(manifest);return dst;
            }finally{MediaFiles.ClearStage(stage);}
        }
    }

    internal sealed class MediaSync:IDisposable {
        internal const int Port=47622;
        internal readonly object Gate=new object();
        internal string Active,Cache;
        internal bool AllowGuest,CanPush;
        internal volatile string Status="";
        internal int Count,Tv,Radio;
        internal void Describe(List<MediaFiles.Row> rows){
            PublishPicks(rows);
            Count=rows.Count;
            Tv=rows.Count(r=>r.Name.StartsWith("tv/",StringComparison.Ordinal));
            Radio=rows.Count(r=>r.Name.StartsWith("radio/",StringComparison.Ordinal));
        }
        // A fresh file per process, in the launcher's own directory. Never read a
        // filename from a request, never import private files into this index.
        internal string PickFile;
        bool published;
        void PublishPicks(List<MediaFiles.Row> rows){
            if(PickFile==null||closed)return;
            string dest=MediaFiles.Plain(PickFile),tmp=MediaFiles.Plain(dest+".part");
            byte[] data=Encoding.ASCII.GetBytes(MediaFiles.Picks(rows));
            using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                f.Write(data,0,data.Length);
            try{
                if(published){
                    for(int i=0;;i++)try{File.Replace(tmp,dest,null);break;}
                    catch(IOException){if(i>=4)throw;Thread.Sleep(25);}
                }else {File.Move(tmp,dest);published=true;}
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
        internal string NoticeFile;
        internal string Revision=Guid.NewGuid().ToString("N");
        internal volatile bool Follows;
        bool started;
        internal void Changed(){
            Revision=Guid.NewGuid().ToString("N");Signal();
        }
        internal void Signal(){
            // The game reads a fixed-size revision only. No path, URL, player data or executable instruction.
            if(NoticeFile==null||closed)return;
            try{
                var path=MediaFiles.Plain(NoticeFile);
                // 32 hex characters, compatible with the original script. The counts
                // distinguish a failed import from a genuinely empty media folder.
                var bytes=Encoding.ASCII.GetBytes("5c142fff"+Tv.ToString("x4")+Radio.ToString("x4")+Guid.NewGuid().ToString("N").Substring(16));
                bool exists=File.Exists(path);
                using(var f=new FileStream(path,exists?FileMode.Open:FileMode.CreateNew,FileAccess.ReadWrite,FileShare.Read)){
                    if(exists){
                        var old=new byte[32];
                        if(f.Length!=32||f.Read(old,0,32)!=32||!Regex.IsMatch(Encoding.ASCII.GetString(old),@"\A[0-9a-f]{32}\z"))return;
                        f.Position=0;
                    }
                    f.Write(bytes,0,bytes.Length);
                }
            }catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
        }
        internal void Follow(Invitation inv){
            if(started||!Follows||closed)return;
            started=true;
            var thread=new Thread(delegate(){
                while(!closed){
                    for(int i=0;i<20&&!closed;i++)Thread.Sleep(250);
                    if(closed)return;
                    try{
                        lock(Gate)if(!closed)Exchange(inv.Address,inv.Secret,Port,null,null,true);
                    }catch(Exception){
                        if(!closed)Status=MediaFiles.T("Нет связи с каталогом. Повторяю…","Library disconnected. Retrying…","Немає зв’язку з текою. Повторюю…");
                    }
                }
            });thread.IsBackground=true;thread.Start();
        }
        TcpListener server;
        volatile bool closed;
        volatile TcpClient peer;
        // Three simultaneous guests plus one retry. Do not hold Gate while a
        // remote player is waiting for input, receiving a film or sending a model.
        const int WorkerCount=4;
        readonly HashSet<TcpClient> clients=new HashSet<TcpClient>();
        internal void Start(string host,string secret,int port){
            var listener=new TcpListener(IPAddress.Parse(host),port);
            listener.Server.ExclusiveAddressUse=true;
            listener.Start(WorkerCount);server=listener;
            for(int i=0;i<WorkerCount;i++){
                var thread=new Thread(delegate(){Serve(listener,secret);});
                thread.IsBackground=true;thread.Start();
            }
        }
        void Serve(TcpListener listener,string secret){
            while(!closed){
                TcpClient client=null;
                try{
                    client=listener.AcceptTcpClient();
                    lock(clients){
                        if(closed)return;
                        clients.Add(client);
                    }
                    ServePeer(client,secret);
                }catch(Exception){
                    if(!closed)Status=MediaFiles.T("Обмен прерван","Transfer interrupted","Обмін перервано");
                }finally{
                    if(client!=null){
                        lock(clients)clients.Remove(client);
                        client.Close();
                    }
                }
            }
        }
        void ServePeer(TcpClient c,string secret){
            c.NoDelay=true;c.ReceiveTimeout=6000;c.SendTimeout=6000;
            var wire=new MediaWire(c.GetStream(),secret,true);
            c.ReceiveTimeout=180000;c.SendTimeout=180000;
            if(wire.CanFollow){
                string action=wire.Text();
                bool same;
                lock(Gate)same=action=="poll/"+Revision;
                if(same){wire.Say("same");return;}
                MediaFiles.Require(action=="sync"||Regex.IsMatch(action,@"\Apoll/[0-9a-f]{32}\z"));
            }
            bool allow=AllowGuest;
            wire.Say(allow?"both":"host");
            int received;
            string version=null;
            List<MediaFiles.Row> snapshot=null;
            wire.Pull(Active,true,allow,null,null,out received,delegate(string stage,List<MediaFiles.Row> rows,long needed){
                lock(Gate){
                    if(closed)throw new ObjectDisposedException("MediaSync");
                    var old=MediaFiles.Scan(Active,null);
                    MediaFiles.Require(old.Count+rows.Count(r=>!old.Any(o=>o.Name==r.Name&&o.Hash==r.Hash))<=MediaFiles.Limit);
                    MediaFiles.Require(old.Sum(r=>r.Size)+needed<=MediaFiles.Max);
                    int added=rows.Count==0?0:MediaFiles.Merge(stage,Active,rows);
                    snapshot=added>0?MediaFiles.Scan(Active,null):old;
                    Describe(snapshot);
                    if(added>0)Changed();
                    version=Revision;
                    return added;
                }
            });
            // Merge is append-only. A later guest may add a file after our snapshot.
            // Send the matching revision, so the first guest polls for that addition.
            wire.Push(Active,snapshot,null);
            if(wire.CanFollow)wire.Say(version);
            Status=received==0?MediaFiles.T("У гостя те же файлы","Guest files match","Файли гостя збігаються")+" · "+snapshot.Count:
                MediaFiles.T("Файлы гостя добавлены. Обнови список в игре.","Guest files added. Refresh the list in game.","Файли гостя додано. Онови список у грі.")+" +"+received;
        }
        internal int BoundPort {get{return ((IPEndPoint)server.LocalEndpoint).Port;}}
        internal void Join(string address,string secret,int port,string offer,Action<string> note){
            lock(Gate)Exchange(address,secret,port,offer,note,false);
        }
        // A receive-only lobby is still a valid destination for a combined join.
        // Never scan the selected folder until the server has authenticated and opted in.
        internal void JoinLibrary(string address,string secret,int port,string offer,Action<string> note){
            JoinLibraries(address,secret,port,offer,note,null);
        }
        internal void JoinLibraries(string address,string secret,int port,string offer,Action<string> note,string extra){
            lock(Gate)Exchange(address,secret,port,offer,note,false,true,extra);
        }
        internal void CheckChanges(string address,string secret,int port){
            lock(Gate)Exchange(address,secret,port,null,null,true);
        }
        void Exchange(string address,string secret,int port,string offer,Action<string> note,bool poll,bool joining=false,string extra=null){
            if(closed)throw new ObjectDisposedException("MediaSync");
            using(var c=new TcpClient(AddressFamily.InterNetwork)){
                peer=c;
                try{
                    var pending=c.BeginConnect(IPAddress.Parse(address),port,null,null);
                    using(var wait=pending.AsyncWaitHandle)if(!wait.WaitOne(6500))throw new TimeoutException();
                    c.EndConnect(pending);c.ReceiveTimeout=180000;c.SendTimeout=180000;c.NoDelay=true;
                    var wire=new MediaWire(c.GetStream(),secret,false);
                    if(wire.CanFollow)wire.Say(poll?"poll/"+Revision:"sync");
                    var mode=wire.Text();
                    if(poll&&mode=="same"){Status=MediaFiles.T("Файлы совпадают","Files match","Файли збігаються")+" · "+Count;return;}
                    MediaFiles.Require(mode=="both"||mode=="host");CanPush=mode=="both";
                    if(joining&&!CanPush)offer=null;
                    if(offer!=null&&!CanPush)throw new IOException(MediaFiles.T("Хост отключил отправку.","Guest uploads are disabled.","Хост вимкнув надсилання."));
                    // Merge into a private, per-join staging directory only after
                    // authentication and host opt-in. The wire still sees one manifest.
                    string scratch=null;
                    try{
                        if(joining&&CanPush&&offer!=null&&extra!=null){
                            scratch=MediaFiles.Folder(Path.Combine(Cache,".incoming-"+Guid.NewGuid().ToString("N")));
                            MediaFiles.ImportPersonal(offer,extra,scratch,note);
                            offer=scratch;
                        }
                        var local=CanPush&&offer!=null?MediaFiles.Scan(offer,note):new List<MediaFiles.Row>();
                        wire.Push(offer,local,note);
                    }finally{if(scratch!=null)MediaFiles.ClearStage(scratch);}
                    int n;Active=wire.Pull(Cache,false,true,Active,note,out n);Count=n;
                    if(wire.CanFollow){
                        string version=wire.Text();MediaFiles.Require(Regex.IsMatch(version,@"\A[0-9a-f]{32}\z"));
                        Revision=version;Follows=true;
                    }
                    PublishPicks(wire.Verified);Tv=wire.Tv;Radio=wire.Radio;Signal();
                    Status=MediaFiles.T("Файлы совпадают","Files match","Файли збігаються")+" · "+n;
                }finally{peer=null;}
            }
        }
        public void Dispose(){
            closed=true;if(server!=null)server.Stop();var p=peer;if(p!=null)p.Close();
            lock(clients)foreach(var client in clients)client.Close();
            if(published)try{File.Delete(MediaFiles.Plain(PickFile));}
            catch(IOException){}catch(UnauthorizedAccessException){}catch(InvalidDataException){}
        }
    }
}
