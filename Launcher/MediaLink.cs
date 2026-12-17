// TCP endpoints for the shared library. The game's UDP address stays in Invitation.
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Globalization;

namespace StoryCoop {
    internal sealed class AssetRoute {
        internal readonly string Address;
        internal readonly int Port;
        internal readonly bool Local;
        internal AssetRoute(string host,int forwardedPort){
            if(!Invitation.ValidAddress(host)||forwardedPort!=0&&(forwardedPort<1024||forwardedPort>65535))
                throw new ArgumentOutOfRangeException("endpoint");
            Local=forwardedPort!=0||host=="127.0.0.1";
            Address=forwardedPort!=0?"127.0.0.1":host;
            Port=forwardedPort!=0?forwardedPort:MediaSync.Port;
        }
        internal string Display { get {return Address+":"+Port.ToString(CultureInfo.InvariantCulture);} }
    }

    // Only transport setup may retry automatically. Never repeat an upload, bypass
    // authentication or switch to another endpoint on the basis of network input.
    internal sealed class AssetConnectError : IOException {
        internal readonly bool Connected,WrongSession;
        internal readonly SocketError Reason;
        internal AssetConnectError(bool connected,Exception error)
            :base(Explain(connected,error),error){
            Connected=connected;WrongSession=error is InvalidDataException;Reason=Code(error);
        }
        static SocketError Code(Exception e){
            for(;e!=null;e=e.InnerException){
                if(e is TimeoutException)return SocketError.TimedOut;
                var socket=e as SocketException;
                if(socket!=null)return socket.SocketErrorCode;
            }
            return SocketError.SocketError;
        }
        static string Explain(bool connected,Exception error){
            if(error is InvalidDataException)return MediaFiles.T(
                "TCP подключён, но код партии не подошёл. Скопируй свежий код у хоста и проверь лобби.",
                "TCP connected but the session did not match. Check the lobby and get a new host code.",
                "TCP підключено, але код сесії не підійшов. Перевір лобі й попроси новий код хоста.");
            if(connected)return MediaFiles.T(
                "TCP подключён, но StoryCoop не ответил при проверке кода. Проверь адрес и назначение порта.",
                "TCP connected but StoryCoop did not complete verification. Check the port mapping and address.",
                "TCP підключено, але StoryCoop не завершив перевірку коду. Перевір адресу й порт.");
            switch(Code(error)){
                case SocketError.ConnectionRefused:return MediaFiles.T(
                    "TCP отклонён. Проверь, что хост включил обмен и порт принят.",
                    "TCP refused. Check that sharing is running and the port was accepted.",
                    "TCP відхилено. Перевір, чи хост увімкнув обмін і чи прийнято порт.");
                case SocketError.TimedOut:return MediaFiles.T(
                    "Нет ответа по TCP. Сверка файлов ещё не началась.",
                    "No TCP response. File comparison has not started yet.",
                    "Немає відповіді TCP. Звірка файлів ще не почалася.");
                default:return MediaFiles.T("Соединение TCP не установлено.","Could not connect via TCP.","Не вдалося підключитися через TCP.");
            }
        }
        internal bool Transient {
            get {
                if(WrongSession)return false;
                return Reason==SocketError.TimedOut||Reason==SocketError.ConnectionRefused||
                    Reason==SocketError.ConnectionReset||Reason==SocketError.ConnectionAborted||
                    Reason==SocketError.HostUnreachable||Reason==SocketError.NetworkUnreachable||
                    InnerException is EndOfStreamException;
            }
        }
    }

    internal sealed partial class MediaSync {
        internal AssetRoute Route;
        internal void JoinSelected(Invitation inv,Action<string> note){
            var route=Route??new AssetRoute(inv.Address,0);
            JoinLibraries(route.Address,inv.Secret,route.Port,Personal,note,Extra);
        }
        internal void SendSelected(Invitation inv,string stage,Action<string> note){
            var route=Route??new AssetRoute(inv.Address,0);
            Join(route.Address,inv.Secret,route.Port,stage,note);
        }
        internal void PollSelected(Invitation inv){
            var route=Route??new AssetRoute(inv.Address,0);
            CheckChanges(route.Address,inv.Secret,route.Port);
        }
        static void SetTimeout(TcpClient c,int ms){c.ReceiveTimeout=ms;c.SendTimeout=ms;}
        internal const int HelloTimeout=12000;
        internal const int TransferTimeout=600000;
        internal static void CompleteConnect(TcpClient client,IAsyncResult pending,int ms){
            using(var wait=pending.AsyncWaitHandle){
                if(!wait.WaitOne(ms))throw new TimeoutException();
                client.EndConnect(pending);
            }
        }
        MediaWire OpenWire(string address,int port,string secret,bool retry,Action<string> note,out TcpClient client){
            int tries=retry?2:1;
            for(int i=1;;i++){
                if(closed)throw new ObjectDisposedException("MediaSync");
                if(note!=null)note(MediaFiles.T("Подключаю Assets","Connecting to Assets","Підключаю Assets")+
                    "    TCP "+address+":"+port+"    "+i+" / "+tries);
                client=new TcpClient(AddressFamily.InterNetwork);peer=client;
                bool connected=false,ready=false;
                try{
                    if(closed)throw new ObjectDisposedException("MediaSync");
                    var pending=client.BeginConnect(IPAddress.Parse(address),port,null,null);
                    CompleteConnect(client,pending,i==1?6500:10000);
                    connected=true;client.NoDelay=true;SetTimeout(client,HelloTimeout);
                    if(note!=null)note(MediaFiles.T("Проверяю код партии…","Verifying the session…","Перевіряю код сесії…"));
                    var wire=new MediaWire(client.GetStream(),secret,false);
                    SetTimeout(client,TransferTimeout);
                    ready=true;return wire;
                }catch(Exception e){
                    if(closed||!(e is SocketException||e is TimeoutException||e is IOException||e is InvalidDataException))throw;
                    var failure=new AssetConnectError(connected,e);
                    if(i>=tries||!failure.Transient)throw failure;
                }finally{
                    if(!ready){peer=null;client.Close();}
                }
                if(note!=null)note(MediaFiles.T("Повторяю подключение TCP…","Retrying TCP connection…","Повторюю підключення TCP…"));
                for(int n=0;n<10&&!closed;n++)Thread.Sleep(100);
            }
        }

        // A Porthole port share connects to localhost on the host. A Virtual LAN
        // session can opt in to a second, loopback-only listener for that port.
        TcpListener localServer;
        internal string BoundAddress {get{return ((IPEndPoint)server.LocalEndpoint).Address.ToString();}}
        internal bool LocalAvailable {get{return localServer!=null||server!=null&&BoundAddress=="127.0.0.1";}}
        internal void AddLocalListener(string secret){
            if(closed||server==null)throw new InvalidOperationException();
            if(!LocalAvailable)localServer=Listen("127.0.0.1",secret,BoundPort);
        }
        TcpListener Listen(string address,string secret,int port){
            var ip=IPAddress.Parse(address);
            if(ip.Equals(IPAddress.Any))throw new InvalidOperationException();
            var listener=new TcpListener(ip,port);
            try{
                listener.Server.ExclusiveAddressUse=true;
                listener.Start(WorkerCount);
                for(int i=0;i<WorkerCount;i++){
                    var thread=new Thread(delegate(){Serve(listener,secret);});
                    thread.IsBackground=true;thread.Start();
                }
                return listener;
            }catch{listener.Stop();throw;}
        }
    }
}
