// Genuine loopback TCP, independent folders, generated test models. No game installation required.
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using System.Linq;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.Text;
using System.Collections.Generic;

namespace StoryCoop {
    internal static class MediaCheck {
        static void Assert(bool ok,string detail){if(!ok)throw new InvalidDataException("Media: "+detail);}
        internal static void LiveFixture(string hostDir,string input,string cache,out string cabinet,bool namedMaterial=false){
            Seed(hostDir,false);Seed(input,true);LiveCheck.AddMedia(hostDir,input);
            string baseDir=Path.Combine(input,"meshes","printer");
            string model=MediaFiles.Folder(Path.Combine(baseDir,"mvtest"));
            string material=namedMaterial?"mvtest":"paint";
            File.WriteAllText(Path.Combine(model,"mvtest.obj"),LiveCheck.Cube().Replace("usemtl paint","usemtl "+material));
            var mtl=File.ReadAllText(Path.Combine(baseDir,"Box","Box.mtl")).Replace("Box","mvtest");
            File.WriteAllText(Path.Combine(model,"mvtest.mtl"),mtl.Replace("newmtl paint","newmtl "+material));
            File.Copy(Path.Combine(baseDir,"Box","diffuse_Box.png"),Path.Combine(model,"diffuse_mvtest.png"));
            var key=Invitation.NewSecret();
            using(var h=new MediaSync{Active=hostDir,AllowGuest=true})
            using(var g=new MediaSync{Cache=cache}){
                h.Start("127.0.0.1",key,0);
                g.JoinLibrary("127.0.0.1",key,h.BoundPort,input,null);
                cabinet=g.Active;
                LiveCheck.VerifyMedia(hostDir,cabinet);
                Assert(LiveCheck.ModelHash(input)==LiveCheck.ModelHash(hostDir)&&LiveCheck.ModelHash(input)==LiveCheck.ModelHash(cabinet),"printer identity");
                Assert(MediaFiles.Manifest(MediaFiles.Scan(hostDir,null))==MediaFiles.Manifest(MediaFiles.Scan(cabinet,null)),"live models");
            }
        }
        static void Seed(string dir,bool guest){
            MediaFiles.Library(dir);
            var model=MediaFiles.Folder(Path.Combine(dir,"meshes","printer","Box"));
            var tex=Path.Combine(model,"diffuse_Box.png");
            using(var t=new Bitmap(96,96)){
                using(var g=Graphics.FromImage(t)){
                    g.Clear(guest?Color.OrangeRed:Color.Teal);
                    for(int i=0;i<6;i++)for(int j=0;j<6;j++)if((i+j)%2==0)
                        g.FillRectangle(guest?Brushes.DarkOrange:Brushes.LightSeaGreen,i*16,j*16,16,16);
                    g.FillEllipse(Brushes.MidnightBlue,13,13,70,70);
                    g.DrawEllipse(Pens.White,14,14,68,68);
                    using(var f=new Font("Arial",32,FontStyle.Bold))g.DrawString(guest?"G":"H",f,Brushes.White,24,24);
                }
                t.Save(tex,ImageFormat.Png);
            }
            File.WriteAllText(Path.Combine(model,"Box.mtl"),"newmtl paint\nKd 1 1 1\nmap_Kd diffuse_Box.png\n");
            File.WriteAllText(Path.Combine(model,"Box.obj"),"mtllib Box.mtl\nv 0 0 0\nv 1 0 0\nv 1 1 0\nv 0 1 0\nv 0 0 1\nv 1 0 1\nv 1 1 1\nv 0 1 1\n"+
                "vt 0 1\nvt 1 1\nvt 1 0\nvt 0 0\nusemtl paint\nf 5/1 6/2 7/3 8/4\nf 4/1 3/2 2/3 1/4\nf 8/1 7/2 3/3 4/4\n"+
                "f 1/1 2/2 6/3 5/4\nf 5/1 8/2 4/3 1/4\nf 2/1 3/2 7/3 6/4\n");
            foreach(string d in MediaFiles.Dirs.Take(8))File.Copy(tex,Path.Combine(dir,d,"Sample.png"));
            File.WriteAllText(Path.Combine(dir,"radio","online.txt"),"No remote URLs\n");
            File.WriteAllText(Path.Combine(dir,"posters","private.sav"),"private");
        }
        // Orthographic reference renderer for the fixture's three visible UV-mapped quads.
        static void Model(Graphics g,string folder,int x){
            var obj=File.ReadAllLines(Directory.GetFiles(folder,"*.obj").Single());
            string lib=obj.Single(v=>v.StartsWith("mtllib ")).Substring(7);
            string tex=File.ReadAllLines(Path.Combine(folder,lib)).Single(v=>v.StartsWith("map_Kd ")).Substring(7);
            var points=obj.Where(v=>v.StartsWith("v ")).Select(v=>{
                var p=v.Substring(2).Split(' ').Select(q=>Int32.Parse(q)).ToArray();
                return new Point(x+104*p[0]+54*p[1],112+24*p[0]-38*p[1]-94*p[2]+27);
            }).ToArray();
            Assert(points.Length==8&&obj.Count(v=>v.StartsWith("vt "))==4,"geometry or UVs");
            var faces=obj.Where(v=>v.StartsWith("f ")).ToArray();Assert(faces.Length==6,"six faces");
            using(var image=Image.FromFile(Path.Combine(folder,tex))){
                int n=0;
                foreach(int i in new[]{2,5,0}){
                    var ids=faces[i].Substring(2).Split(' ').Select(v=>int.Parse(v.Split('/')[0])-1).ToArray();
                    var poly=ids.Select(j=>points[j]).ToArray();
                    g.DrawImage(image,new[]{poly[0],poly[1],poly[3]});
                    using(var tint=new SolidBrush(Color.FromArgb(new[]{38,102,0}[n++],Color.Black)))g.FillPolygon(tint,poly);
                    g.DrawPolygon(Pens.White,poly);
                }
            }
        }
        static Bitmap Render(string root){
            var image=new Bitmap(416,200);
            using(var g=Graphics.FromImage(image)){
                g.Clear(Color.FromArgb(21,32,49));
                var folders=Directory.GetDirectories(Path.Combine(root,"meshes","printer")).OrderBy(p=>p,StringComparer.Ordinal).ToArray();
                Assert(folders.Length==2,"guest and host models");
                Model(g,folders[0],30);Model(g,folders[1],228);
            }
            return image;
        }
        static int Compare(Bitmap a,Bitmap b){
            int diff=0;for(int y=0;y<a.Height;y++)for(int x=0;x<a.Width;x++)if(a.GetPixel(x,y)!=b.GetPixel(x,y))diff++;
            return diff;
        }
        static void Evidence(Bitmap a,Bitmap b){
            if(Environment.GetEnvironmentVariable("SC_COMPARE_FIXTURE")!="1")return;
            using(var img=new Bitmap(900,342)){
                using(var g=Graphics.FromImage(img))
                using(var h=new Font("Arial",15,FontStyle.Bold))
                using(var f=new Font("Arial",11)){
                    g.Clear(Color.FromArgb(12,21,34));
                    g.DrawString("STORYCOOP    /    MODEL TRANSFER",h,Brushes.White,24,16);
                    g.DrawString("TCP loopback    /    OBJ + MTL + PNG    /    0 differing pixels",f,Brushes.Aquamarine,440,20);
                    g.DrawString("HOST",f,Brushes.Aquamarine,26,58);g.DrawString("GUEST",f,Brushes.Aquamarine,460,58);
                    g.DrawImageUnscaled(a,24,86);g.DrawImageUnscaled(b,460,86);
                    g.DrawString("Reference render, outside VotV.   H = host model     G = guest model     Same source name, distinct textures.",f,Brushes.LightGray,24,302);
                }
                img.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ModelCheck.png"),ImageFormat.Png);
            }
        }
        static void CheckBoth(string root,string profile,string original){
            var before=MediaFiles.Manifest(MediaFiles.Scan(profile,null))+MediaFiles.Manifest(MediaFiles.Scan(original,null));
            string hostDir=MediaFiles.Library(Path.Combine(root,"bothHost"));
            string cache=Path.Combine(root,"bothGuest");
            string expected=MediaFiles.Library(Path.Combine(root,"bothExpected"));
            MediaFiles.ImportPersonal(profile,original,expected,null);
            var expectedRows=MediaFiles.Scan(expected,null);
            var manifest=MediaFiles.Manifest(expectedRows);
            Assert(expectedRows.Count==22,"both sources with colliding files");
            MediaFiles.ImportPersonal(profile,original,expected,null);
            Assert(MediaFiles.Manifest(MediaFiles.Scan(expected,null))==manifest,"second import created duplicates");
            string secret=Invitation.NewSecret();
            using(var h=new MediaSync{Active=hostDir,AllowGuest=true})
            using(var g=new MediaSync{Cache=cache}){
                h.Start("127.0.0.1",secret,0);
                g.JoinLibraries("127.0.0.1",secret,h.BoundPort,profile,null,original);
                Assert(g.Count==22&&manifest==MediaFiles.Manifest(MediaFiles.Scan(g.Active,null))&&
                       manifest==MediaFiles.Manifest(MediaFiles.Scan(hostDir,null)),"guest sent both libraries to host");
                g.JoinLibraries("127.0.0.1",secret,h.BoundPort,profile,null,original);
                Assert(g.Count==22&&Directory.GetDirectories(cache,".incoming-*").Length==0,"no temporary folders");
                Assert(g.LastSentBytes==0&&g.LastReceivedBytes==0,"two-root reconnect sent unchanged media");
                Assert(before==MediaFiles.Manifest(MediaFiles.Scan(profile,null))+MediaFiles.Manifest(MediaFiles.Scan(original,null)),"source changed");
            }
            string locked=MediaFiles.Library(Path.Combine(root,"receiveOnly"));
            using(var h=new MediaSync{Active=locked,AllowGuest=false})
            using(var g=new MediaSync{Cache=Path.Combine(root,"lockedGuest")}){
                h.Start("127.0.0.1",secret,0);
                g.JoinLibraries("127.0.0.1",secret,h.BoundPort,profile,null,original);
                Assert(!g.CanPush&&g.Count==0&&MediaFiles.Scan(locked,null).Count==0,"host opted out");
            }
            Console.WriteLine("OK / two personal Assets folders, repeat join, both host and guest, opt-out, no leftovers");
        }
        // Use the packaged TCP code, including authentication and acknowledgements.
        // Leave one authenticated client waiting on a transfer while three peers join.
        // Two PCs cannot be assumed in CI. Model an accepted Porthole TCP
        // mapping with separate local ports and a real byte-for-byte relay.
        static void ForwardOnce(TcpListener front,int target,Action join){
            var relay=Task.Run(delegate{
                using(var guest=front.AcceptTcpClient())
                using(var host=new TcpClient(AddressFamily.InterNetwork)){
                    host.Connect(IPAddress.Loopback,target);
                    var a=guest.GetStream();var b=host.GetStream();
                    var up=a.CopyToAsync(b);var down=b.CopyToAsync(a);
                    if(Task.WaitAny(new[]{up,down},25000)<0)throw new TimeoutException("fixture relay");
                    // Flush the direction that reached EOF and unblock the other read.
                    guest.Close();host.Close();
                    try{Task.WaitAll(new[]{up,down},3000);}catch(AggregateException){}
                }
            });
            join();
            Assert(relay.Wait(30000),"forwarder not released");
        }
        static void RouteTests(string root){
            string secret=Invitation.NewSecret(),ip="127.0.0.2";
            var inv=new Invitation{Address=ip,Secret=secret,HostKey="gen:"+new string('b',64),Content=true};
            string code=inv.Encode(),home=Path.Combine(root,"host"),offer=Path.Combine(root,"guest","Assets");
            Seed(Path.Combine(home,"Profile","Assets"),false);Seed(offer,true);
            var direct=new AssetRoute(ip,0);
            Assert(direct.Address==ip&&!direct.Local&&direct.Port==47622&&new AssetRoute("127.0.0.1",0).Local,"default TCP route");
            foreach(int p in new[]{-1,1,1023,65536}){
                bool invalid=false;try{new AssetRoute(ip,p);}catch(ArgumentOutOfRangeException){invalid=true;}
                Assert(invalid,"bad forward port");
            }
            using(var h=new MediaSync{Personal=Path.Combine(home,"Profile","Assets"),AllowGuest=true})
            using(var g=new MediaSync{Personal=offer,Cache=Path.Combine(root,"cache")}){
                h.OpenHost(home,null);h.Start(ip,secret,0);
                Assert(!h.LocalAvailable&&h.BoundAddress==ip,"direct listener");
                h.AddLocalListener(secret);h.AddLocalListener(secret);
                Assert(h.LocalAvailable&&h.BoundAddress==ip,"host binding changed");
                var front=new TcpListener(IPAddress.Loopback,0);
                front.Start();
                try{
                    int port=((IPEndPoint)front.LocalEndpoint).Port;
                    g.Route=new AssetRoute(ip,port);
                    ForwardOnce(front,h.BoundPort,()=>g.JoinSelected(inv,null));
                    Assert(g.Digest==h.Digest&&g.LastSentBytes>0&&g.LastReceivedBytes>0&&inv.Encode()==code,"combined via local port");
                    ForwardOnce(front,h.BoundPort,()=>g.JoinSelected(inv,null));
                    Assert(g.LastSentBytes==0&&g.LastReceivedBytes==0,"remapped repeat");
                    string stage=MediaFiles.Library(Path.Combine(root,"new"));
                    string png=Path.Combine(offer,"posters","Sample.png");
                    File.Copy(png,Path.Combine(stage,"posters","Special.png"));
                    ForwardOnce(front,h.BoundPort,()=>g.SendSelected(inv,stage,null));
                    Assert(File.Exists(Path.Combine(h.Active,"posters","Special.png")),"Ctrl+F9 upload over mapped route");
                    File.Copy(png,Path.Combine(h.Active,"posters","Next.png"));h.Changed();
                    ForwardOnce(front,h.BoundPort,()=>g.PollSelected(inv));
                    Assert(File.Exists(Path.Combine(g.Active,"posters","Next.png"))&&g.Digest==h.Digest,"follow over mapped route");
                    Assert(g.Route.Port==port&&g.Route.Address=="127.0.0.1"&&inv.Encode()==code,"UDP endpoint or credentials changed");
                    ForwardOnce(front,h.BoundPort,()=>g.PollSelected(inv));
                }finally{front.Stop();}
                using(var other=new MediaSync{Cache=Path.Combine(root,"direct")}){
                    other.JoinLibrary(ip,secret,h.BoundPort,null,null);
                    Assert(other.Digest==h.Digest,"direct still works");
                }
            }
            Console.WriteLine("OK / Porthole TCP relay model, remapped local port, two-way merge, zero repeat, upload, poll, parallel direct listener and unchanged UDP invitation");
        }
        static void ConnectTests(string root){
            using(var probe=new TcpClient(AddressFamily.InterNetwork)){
                var blocked=new TaskCompletionSource<bool>();
                bool timed=false;
                try{MediaSync.CompleteConnect(probe,blocked.Task,25);}
                catch(TimeoutException e){
                    var problem=new AssetConnectError(false,e);
                    timed=problem.Reason==SocketError.TimedOut&&!problem.Connected&&problem.Transient;
                }
                Assert(timed,"timeout classification");
            }
            var endpoint=new TcpListener(IPAddress.Loopback,0);
            endpoint.Start();int port=((IPEndPoint)endpoint.LocalEndpoint).Port;
            endpoint.Stop();
            string ip="127.0.0.1",secret=Invitation.NewSecret();
            int attempts=0;
            using(var h=new MediaSync{Active=MediaFiles.Library(Path.Combine(root,"origin"))})
            using(var g=new MediaSync{Cache=Path.Combine(root,"temp")}){
                string prefix="TCP "+ip+":"+port;
                g.JoinLibrary(ip,secret,port,null,delegate(string s){
                    if(!s.Contains(prefix))return;
                    attempts++;
                    if(attempts==2)h.Start(ip,secret,port);
                });
                Assert(attempts==2&&h.LocalAvailable&&g.Digest==h.Digest,"late port acceptance");
                attempts=0;bool rejected=false;
                try{
                    g.JoinLibrary(ip,Invitation.NewSecret(),port,Path.Combine(root,"never-offer"),delegate(string s){if(s.Contains(prefix))attempts++;});
                }catch(AssetConnectError e){rejected=e.Connected&&e.WrongSession&&!e.Transient;}
                Assert(attempts==1&&rejected,"stale code repeated or misreported");
            }
            Console.WriteLine("OK / connect deadline, guest succeeds on second attempt after port opens, wrong code never retried");
        }
        static void ConcurrentGuests(string root){
            string ip="127.0.0.1",secret=Invitation.NewSecret();
            var active=MediaFiles.Library(Path.Combine(root,"Host"));
            using(var h=new MediaSync{Active=active,AllowGuest=true})
            using(var a=new MediaSync{Cache=Path.Combine(root,"A")})
            using(var b=new MediaSync{Cache=Path.Combine(root,"B")})
            using(var c=new MediaSync{Cache=Path.Combine(root,"C")})
            using(var waiting=new System.Net.Sockets.TcpClient()){
                var players=new[]{a,b,c};
                var folders=new string[3];
                var colors=new[]{Color.Teal,Color.Blue,Color.Orange,Color.Lime};
                for(int i=0;i<4;i++){
                    string folder=i==0?active:(folders[i-1]=MediaFiles.Library(Path.Combine(root,"offer"+i)));
                    using(var picture=new Bitmap(40,40)){
                        using(var g=Graphics.FromImage(picture))g.Clear(colors[i]);
                        picture.Save(Path.Combine(folder,"posters","shared.png"),ImageFormat.Png);
                    }
                }
                h.Start(ip,secret,0);int port=h.BoundPort;
                waiting.ReceiveTimeout=10000;waiting.SendTimeout=10000;waiting.Connect(IPAddress.Loopback,port);
                var hold=new MediaWire(waiting.GetStream(),secret,false);
                hold.Say("sync");Assert(hold.Text()=="both","parallel server");
                Action<Action<int>> parallel=delegate(Action<int> work){
                    var jobs=Enumerable.Range(0,3).Select(i=>System.Threading.Tasks.Task.Run(()=>work(i))).ToArray();
                    Assert(System.Threading.Tasks.Task.WaitAll(jobs,25000),"stalled client delayed other guests");
                };
                parallel(i=>players[i].JoinLibrary(ip,secret,port,folders[i],null));
                parallel(i=>players[i].CheckChanges(ip,secret,port));
                var rows=MediaFiles.Scan(active,null);
                Assert(rows.Count==4&&rows.Select(x=>x.Hash).Distinct().Count()==4,"three colliding offers preserved");
                foreach(var p in players)Assert(p.Revision==h.Revision&&MediaFiles.Manifest(MediaFiles.Scan(p.Active,null))==MediaFiles.Manifest(rows),"four libraries converge");
                waiting.Close();
                parallel(i=>players[i].JoinLibrary(ip,secret,port,folders[i],null));
                Assert(MediaFiles.Scan(active,null).Count==4&&players.All(p=>p.Count==4&&p.LastReceived==0&&p.LastSent==0),"concurrent rejoin idempotent");
                Console.WriteLine("OK / four TCP libraries, three simultaneous guest uploads, colliding names, stalled connection and reconnect");
            }
        }
        static void ValidateLaunch(string dir){
            var host=Path.Combine(dir,"Home");var primary=MediaFiles.Library(Path.Combine(host,"Profile","Assets"));
            var guest=MediaFiles.Library(Path.Combine(dir,"Friend","Assets"));
            var legacy=MediaFiles.Library(Path.Combine(host,"SharedAssets"));
            Seed(primary,false);Seed(guest,true);
            File.Copy(Path.Combine(primary,"rugs","Sample.png"),Path.Combine(legacy,"rugs","Legacy.png"));
            var code=Invitation.NewSecret();
            using(var h=new MediaSync{Personal=primary,AllowGuest=true})
            using(var g=new MediaSync{Cache=Path.Combine(dir,"GuestCache","abcdef123456")}){
                h.OpenHost(host,null);h.Start("127.0.0.1",code,0);
                File.Copy(Path.Combine(primary,"flags","Sample.png"),Path.Combine(primary,"flags","BeforeJoin.png"));
                g.JoinLibrary("127.0.0.1",code,h.BoundPort,guest,null);
                Assert(g.Digest==h.Digest&&g.Count==24&&g.Posters==2,"shared and legacy plus late personal");
                foreach(var side in new[]{h,g}){
                    var start=new System.Diagnostics.ProcessStartInfo();
                    side.Bind(start);
                    Assert(start.EnvironmentVariables["VOTVCOOP_RIG_ASSET_FOLDER"]==side.Active&&
                        start.EnvironmentVariables["STORYCOOP_ASSETS_V2"]==side.Active&&
                        Path.GetFileName(side.Active)=="Assets"&&side.Active!=primary&&side.Active!=guest,"binding");
                    Assert(File.Exists(Path.Combine(side.Active,"flags","BeforeJoin.png"))&&
                           File.Exists(Path.Combine(side.Active,"rugs","Legacy.png")),"actual game folders");
                }
            }
            Console.WriteLine("OK / merged Assets bound for both games, legacy host import and a file added before join");
        }
        static void DifferentialAssets(string root){
            string ip="127.0.0.1",secret=Invitation.NewSecret();
            var active=MediaFiles.Library(Path.Combine(root,"Host","Assets"));
            var guest=MediaFiles.Library(Path.Combine(root,"Visitor","Assets"));
            var cache=Path.Combine(root,"Download");
            Seed(active,false);Seed(guest,true);
            var nested=MediaFiles.Folder(Path.Combine(guest,"tv","Shows","Season1"));
            byte[] film=new byte[660000];new Random(8).NextBytes(film);Encoding.ASCII.GetBytes("ftyp").CopyTo(film,4);
            var episode=Path.Combine(nested,"Episode.mp4");
            File.WriteAllBytes(episode,film);
            var radio=Path.Combine(active,"radio","Theme.mp3");
            var song=new byte[36000];new Random(9).NextBytes(song);Encoding.ASCII.GetBytes("ID3").CopyTo(song,0);
            File.WriteAllBytes(radio,song);
            string extras=MediaFiles.Folder(Path.Combine(guest,"Other","Events"));
            File.Copy(Path.Combine(guest,"posters","Sample.png"),Path.Combine(extras,"Extra.png"));
            File.WriteAllText(Path.Combine(extras,"notes.txt"),"do not send");
            File.WriteAllText(Path.Combine(extras,"hidden.dll"),"do not send");
            string saves=MediaFiles.Folder(Path.Combine(guest,"Saved"));
            File.Copy(Path.Combine(guest,"posters","Sample.png"),Path.Combine(saves,"private.png"));
            string original=MediaFiles.Manifest(MediaFiles.Scan(guest,null)),last=null;
            string lab6=MediaFiles.Library(Path.Combine(cache,"bfa932ac1098ee787100"));
            File.Copy(radio,Path.Combine(lab6,"radio","Theme.mp3"));
            var scratch=MediaFiles.Folder(Path.Combine(root,".incoming-"+Guid.NewGuid().ToString("N")));
            try{
                var plan=MediaFiles.Offer(guest,active,scratch,null);
                Assert(plan.Single(r=>r.Name=="tv/Shows/Season1/Episode.mp4").LocalFile==episode&&
                    !File.Exists(Path.Combine(scratch,"tv","Episode.mp4")),"films are indexed without pre-copy");
            }finally{MediaFiles.ClearStage(scratch);}
            using(var h=new MediaSync{Active=active,AllowGuest=true}){
                h.Start(ip,secret,0);
                for(int n=0;n<6;n++){
                    if(n==2){
                        var track=(byte[])song.Clone();track[300]++;
                        File.WriteAllBytes(Path.Combine(active,"radio","New.mp3"),track);
                    }
                    if(n==3){film[500]++;File.WriteAllBytes(episode,film);}
                    if(n==5){
                        File.WriteAllBytes(Path.Combine(lab6,"radio","Theme.mp3"),new byte[]{7,7});
                        File.WriteAllBytes(Path.Combine(last,"radio","Theme.mp3"),new byte[]{7,7});
                    }
                    using(var g=new MediaSync{Cache=cache}){
                        g.JoinLibrary(ip,secret,h.BoundPort,guest,null);
                        Assert(g.Digest==h.Digest&&g.Digest==MediaFiles.Manifest(MediaFiles.Scan(g.Active,null)),"same contents");
                        Assert(g.Active.EndsWith("Assets")&&g.Count==h.Count&&h.Count>22,"real Assets folder");
                        Assert(File.Exists(Path.Combine(g.Active,"tv","Shows","Season1","Episode.mp4"))&&
                            File.Exists(Path.Combine(g.Active,"tv","Episode.mp4"))&&File.Exists(Path.Combine(active,"Other","Events","Extra.png")),"nested media and VotV view");
                        Assert(!File.Exists(Path.Combine(active,"Other","Events","hidden.dll"))&&!File.Exists(Path.Combine(active,"Other","Events","notes.txt"))
                            &&!File.Exists(Path.Combine(active,"Saved","private.png")),"private or executable files");
                        if(n==0)Assert(original==MediaFiles.Manifest(MediaFiles.Scan(guest,null))&&g.LastReceivedBytes<song.Length,"own upload and Lab6 cache reused");
                        if(n==1||n==4)Assert(g.LastReceivedBytes==0&&g.LastSentBytes==0&&g.Active==last,"empty delta on reconnect, including renamed model");
                        if(n==2)Assert(g.LastReceivedBytes==song.Length&&g.LastSent==0&&g.Active==last,"only the new song");
                        if(n==3)Assert(g.LastSentBytes==film.Length&&g.LastReceivedBytes==0&&g.Tv==2&&g.Active==last,"one changed movie and both versions");
                        if(n==5)Assert(g.LastReceivedBytes==song.Length&&g.LastSent==0&&g.Active!=last&&
                            File.ReadAllBytes(Path.Combine(last,"radio","Theme.mp3")).Length==2,"preserve damaged copy, transfer one track");
                        Console.WriteLine("OK / Assets pass "+n+" / upload bytes="+g.LastSentBytes+" / download bytes="+g.LastReceivedBytes+" / local copies="+g.LastLocal);
                        last=g.Active;
                    }
                }
            }
        }
        static Session ArtGame(MediaSync share,string root,Invitation inv){
            var game=new Session{Share=share,Mode=inv==null?Route.New:Route.Join,Invite=inv,Ready=true,Connected=true,Root=root};
            Directory.CreateDirectory(game.Bin);
            var start=new System.Diagnostics.ProcessStartInfo();
            share.Art.Bind(start,Path.Combine(game.Bin,"picks.idx"));
            Assert(Path.GetFileName(share.Art.Mailbox)=="sc-art-"+start.EnvironmentVariables["STORYCOOP_ART_V1"]+".txt","poster mailbox");
            share.Art.Ready=true;
            return game;
        }
        static void AnswerArt(Session game,string target,string side,string code){
            string path=game.Share.Art.Mailbox;
            for(int i=0;i<250&&!File.Exists(path);i++)System.Threading.Thread.Sleep(20);
            Assert(File.Exists(path),"missing "+side+" request");
            string[] fields=File.ReadAllText(path).Split(' ');
            Assert(fields.Length==6&&fields[0]=="SCA1"&&fields[2]==side&&fields[4]==target&&fields[5]=="Sample.png","validated local name");
            File.AppendAllText(Path.Combine(game.Bin,"UE4SS.log"),"[10:32:54] [Lua] [StoryPoster] reply "+fields[1]+" "+code+"\n");
            game.ReadIcons();
        }
        static void PosterTests(string root){
            var inv=new Invitation{Address="127.0.0.2",Secret=Invitation.NewSecret(),Content=true};
            string target="w"+new string('a',32);
            using(var h=new MediaSync{Active=Path.Combine(root,"library","Assets")})
            using(var g=new MediaSync{Cache=Path.Combine(root,"guest")})
            using(var peer=new MediaSync{Cache=Path.Combine(root,"peer")}){
                Seed(h.Active,false);
                h.Start("127.0.0.1",inv.Secret,0);
                peer.Route=g.Route=new AssetRoute(inv.Address,h.BoundPort);
                g.JoinSelected(inv,null);peer.JoinSelected(inv,null);
                var host=ArtGame(h,Path.Combine(root,"h"),null);
                var guest=ArtGame(g,Path.Combine(root,"g"),inv);
                var other=ArtGame(peer,Path.Combine(root,"p"),inv);
                string id=g.Art.List().Single().Key,action=target+"/"+id;
                Assert(h.Art.List().Single().Key==id&&!g.CanPush,"only shared posters, uploads disabled");
                Assert(g.Pick(inv,action)=="policy","guest opt in");
                File.WriteAllText(guest.Log,"[10:32:54] [INFO ] content_policy: pictures fetch=yes show=yes (content.custom all, a client)\n");
                guest.ReadLog();
                Assert(g.Art.Approved&&g.Pick(inv,action)=="denied","host permission");
                File.WriteAllText(Path.Combine(guest.Bin,"UE4SS.log"),"chat: [StoryPoster] aim "+target+"\n");
                guest.ReadIcons();Assert(guest.MediaRequest==null,"chat cannot aim");
                File.AppendAllText(Path.Combine(guest.Bin,"UE4SS.log"),"[10:32:54] [Lua] [StoryPoster] aim "+target+"\n");
                guest.ReadIcons();Assert(guest.MediaRequest=="poster"&&guest.PosterTarget==target,"aimed actor");
                h.Art.GuestsAllowed=true;peer.Art.Approved=true;
                Assert(g.Pick(inv,target+"/../fake.png")=="target","no network paths");
                Assert(h.Art.Deliver(target+"/"+new string('0',16),'R')=="missing","unlisted PNG");
                for(int i=0;i<3;i++){
                    L.Index=i;
                    using(var picker=new PosterPicker(guest,target)){
                        Assert(picker.Controls.OfType<System.Windows.Forms.PictureBox>().Single().Image!=null,"guest preview");
                    }
                }
                L.Index=0;
                var choose=Task.Run(()=>g.Pick(inv,action));
                AnswerArt(host,target,"R","ok");AnswerArt(guest,target,"G","ok");
                Assert(choose.Result=="ok","host then guest ack");
                var copy=Task.Run(()=>peer.PollSelected(inv));
                AnswerArt(other,target,"G","ok");copy.Wait();
                peer.PollSelected(inv);
                Assert(!File.Exists(peer.Art.Mailbox),"history replay guard");
                var stale=Task.Run(()=>g.Pick(inv,action));AnswerArt(host,target,"R","stale");
                Assert(stale.Result=="stale"&&!File.Exists(guest.Share.Art.Mailbox),"stale guest change");
                File.AppendAllText(h.Art.Verified(id),"altered");
                Assert(g.Pick(inv,action)=="missing","changed host file rejected");
                Console.WriteLine("OK / Ctrl+Y poster, 3 locales, TCP host ACK then guest, other guest, policy, stale, tamper and replay");
            }
        }
        internal static void Run(string temp){
            string root=MediaFiles.Folder(Path.Combine(Path.GetTempPath(),".incoming-"+Guid.NewGuid().ToString("N")));
            try{
                foreach(var u in new[]{"https://youtu.be/abcd1234_ab?si=123","https://www.youtube.com/watch?x=a&v=abcd1234_ab","https://m.youtube.com/shorts/abcd1234_ab"})
                    Assert(MediaFetch.Parse(u)=="abcd1234_ab","video id");
                foreach(var u in new[]{"file:///a","https://youtube.com@other.test/watch?v=abcd1234_ab","https://youtube.com.evil/watch?v=abcd1234_ab","https://youtu.be/abcd1234_ab&calc","https://youtube.com/watch?v=abcd1234_ab&v=abcd1234_cd"})
                    Assert(MediaFetch.Parse(u)==null,"unexpected URL");
                PosterTests(Path.Combine(root,"art"));
                ConnectTests(Path.Combine(root,"retry"));
                RouteTests(Path.Combine(root,"forwarded"));
                ConcurrentGuests(Path.Combine(root,"group"));
                DifferentialAssets(Path.Combine(root,"delta"));
                ValidateLaunch(Path.Combine(root,"bind"));
                string home=Path.Combine(root,"home"),local=Path.Combine(root,"local");
                string assets=MediaFiles.Library(Path.Combine(local,"VotV","Assets"));
                string profile=MediaFiles.Library(Path.Combine(home,"Profile","Assets"));
                Seed(assets,false);
                Seed(Path.Combine(home,"SharedAssets"),true);
                Assert(MediaFiles.Personal(home,local)==assets,"empty profile masks original Assets");
                Assert(MediaFiles.OtherPersonal(home,local,assets)==null,"no second source");
                Seed(profile,true);
                Assert(MediaFiles.Personal(home,local)==profile,"user profile priority");
                using(var dialog=new ContentChoice("cache",profile,true)){
                    Assert(dialog.Source==profile&&!dialog.Receive,"selected source, native prompts by default");
                }
                var second=MediaFiles.OtherPersonal(home,local,profile);
                Assert(second==assets,"both VotV asset folders must be visible");
                using(var dialog=new ContentChoice("cache",profile,true,second)){
                    Assert(dialog.Source==profile&&dialog.Extra==assets&&!dialog.Receive,"separate native prompt and both sources");
                }
                CheckBoth(root,profile,assets);
                string rendered;
                LiveFixture(Path.Combine(root,"live"),Path.Combine(root,"offer"),Path.Combine(root,"got"),out rendered);
                Assert(File.Exists(Path.Combine(rendered,"meshes","printer","mvtest","mvtest.obj")),"printer model transfer");
                string named;
                LiveFixture(Path.Combine(root,"namedHost"),Path.Combine(root,"namedIn"),Path.Combine(root,"namedCache"),out named,true);
                string m=Path.Combine(named,"meshes","printer","mvtest","mvtest.");
                Assert(File.ReadAllLines(m+"obj").Contains("usemtl mvtest")&&File.ReadAllLines(m+"mtl").Contains("newmtl mvtest"),"named printer fixture");
                Assert(LiveCheck.ModelHash(named)!=LiveCheck.ModelHash(rendered)&&MediaFiles.Digest(Path.Combine(named,"meshes","printer","mvtest","diffuse_mvtest.png"))==
                    MediaFiles.Digest(Path.Combine(rendered,"meshes","printer","mvtest","diffuse_mvtest.png")),"same pixels, different materials");
                Console.WriteLine("OK / printer test data from guest in separate runtime folders, A/B material names");
                using(var blank=new Bitmap(960,540))
                using(var test=new Bitmap(960,540)){
                    using(var g=Graphics.FromImage(test))
                    using(var brush=new System.Drawing.Drawing2D.LinearGradientBrush(new Point(0,0),new Point(960,540),Color.Coral,Color.Teal))
                        g.FillRectangle(brush,0,0,960,540);
                    Assert(!LiveCheck.VisibleImage(blank),"black frame rejected");
                    Assert(LiveCheck.VisibleImage(test),"visible frame");
                    using(var pair=LiveCheck.Pair(blank,test))
                        Assert(pair.Width==1926&&pair.Height==582&&pair.GetPixel(976,52).ToArgb()==test.GetPixel(10,10).ToArgb(),"frame layout");
                    Console.WriteLine("OK / screenshot layout and blank rejection / synthetic frames only");
                }
                var invite=new Invitation{Address="127.0.0.1",HostKey="gen:"+new string('a',64),HostRest=true,Content=true,Secret=Invitation.NewSecret()};
                var parsed=Invitation.Decode(invite.Encode());
                Assert(parsed.Content&&parsed.HostRest&&parsed.Secret==invite.Secret,"content code");
                var a=Path.Combine(root,"host");var b=Path.Combine(root,"guest");
                Seed(a,false);Seed(b,true);
                var orig=MediaFiles.Digest(Path.Combine(a,"flags","Sample.png"));
                foreach(string p in new[]{"../test.png","flags/CON.png","posters/name.png.exe","radio/online.txt","tv/../../x.mp4","meshes/printer/M/M.dll","paintings/h/n.png:1","tv/aux.mp4","tv\\test.mp4","tv/http://x.mp4"})
                    Assert(!MediaFiles.Allowed(p),p);
                string bad=Path.Combine(root,"test.mtl");
                File.WriteAllText(bad,"map_Kd ../../outside.png\n");
                bool blocked=false;
                try{MediaFiles.Validate(bad,"meshes/printer/test/test.mtl");}catch(InvalidDataException){blocked=true;}
                Assert(blocked,"external material reference");
                var clone=Path.Combine(root,"clone");
                Assert(MediaFiles.Merge(a,clone,MediaFiles.Scan(a,null))==11,"model baseline");
                var cfg=Path.Combine(clone,"meshes","printer","Box","properties.cfg");
                File.WriteAllText(cfg,"local-only");
                Assert(MediaFiles.Merge(a,clone,MediaFiles.Scan(a,null))==0&&File.ReadAllText(cfg)=="local-only","duplicate printer settings");
                Assert(Directory.GetDirectories(Path.Combine(clone,"meshes","printer")).Length==1,"one printer entry");
                File.WriteAllText(Path.Combine(clone,"meshes","printer","Box","Box.mtl"),"newmtl paint\nmap_Kd Missing.png\n");
                Assert(!MediaFiles.Scan(clone,null).Any(r=>r.Model!=null),"unbound texture");
                var incomplete=MediaFiles.Scan(a,null).Where(r=>r.Model!=null&&!r.Name.EndsWith(".mtl")).ToList();
                bool missing=false;
                try{MediaFiles.Merge(a,clone,incomplete);}catch(InvalidDataException){missing=true;}
                Assert(missing&&Directory.GetDirectories(Path.Combine(clone,"meshes","printer")).Length==1,"unbound material");
                Console.WriteLine("OK / native printer settings retained, no duplicate, missing material and texture refused");
                var auth=Invitation.NewSecret();
                var pickH=Path.Combine(root,"host.idx");var pickG=Path.Combine(root,"guest.idx");
                var longName=new MediaFiles.Row{Name="posters/Зірка.png",Hash=new string('a',64)};
                Assert(MediaFiles.SharedName(longName)=="posters/SC_"+new string('a',24)+".png","ASCII fallback");
                Assert(MediaFiles.SharedName(new MediaFiles.Row{Name="stickers/Зірка.png"})=="stickers/Зірка.png","sticker unchanged");
                using(var host=new MediaSync{Active=a,AllowGuest=true,PickFile=pickH})
                using(var guest=new MediaSync{Cache=Path.Combine(root,"remote"),PickFile=pickG}){
                    host.Start("127.0.0.1",auth,0);int port=host.BoundPort;
                    bool failed=false;
                    try{guest.Join("127.0.0.1",Invitation.NewSecret(),port,b,null);}catch(Exception){failed=true;}
                    Assert(failed&&MediaFiles.Scan(a,null).Count==11,"wrong key");
                    guest.JoinLibrary("127.0.0.1",auth,port,b,null);
                    string remote=guest.Active;
                    Assert(guest.Count==22&&guest.CanPush&&MediaFiles.Digest(Path.Combine(a,"flags","Sample.png"))==orig,"two-way transfer");
                    Assert(!File.Exists(Path.Combine(remote,"radio","online.txt"))&&!File.Exists(Path.Combine(remote,"posters","private.sav")),"private files");
                    var one=MediaFiles.Scan(a,null);var two=MediaFiles.Scan(remote,null);
                    Assert(MediaFiles.Manifest(one)==MediaFiles.Manifest(two),"file identities after merge");
                    var index=File.ReadAllLines(pickG);
                    Assert(File.ReadAllText(pickH)==File.ReadAllText(pickG)&&index.Length==16&&index[0]=="SCP1"&&index[15]=="END","two verified lists");
                    Assert(index.Count(x=>x.StartsWith("0 "))==2&&index.Count(x=>x.StartsWith("6 "))==2&&
                        index.All(x=>!x.Contains("/")&&!x.Contains("diffuse_")),"same-name conflicts and categories");
                    using(var h=Render(a))using(var g=Render(remote)){
                        int difference=Compare(h,g);
                        Assert(difference==0,"different pixels "+difference);
                        int left=0,right=0;
                        for(int x=0;x<198;x++)for(int y=0;y<200;y++){
                            var l=h.GetPixel(x,y);var r=h.GetPixel(x+198,y);
                            if(l.G>l.R+40)left++;
                            if(r.R>r.G+40)right++;
                        }
                        Assert(left>3000&&right>3000,"missing texture colors "+left+"/"+right);
                        Evidence(h,g);
                        string texture=Directory.GetFiles(Path.Combine(remote,"meshes","printer","Box"),"*.png").Single();
                        File.Copy(Path.Combine(b,"posters","Sample.png"),texture,true);
                        using(var broken=Render(remote))Assert(Compare(h,broken)>2000,"negative visual control");
                        File.Copy(Path.Combine(a,"posters","Sample.png"),texture,true);
                    }
                    Console.WriteLine("OK / host and guest OBJ + MTL + PNG / 83200 compared pixels, zero differences / wrong texture detected");
                    // Transfer more than two full encrypted frames and refresh in the same game.
                    byte[] video=new byte[600000];new Random(20).NextBytes(video);Encoding.ASCII.GetBytes("ftyp").CopyTo(video,4);
                    File.WriteAllBytes(Path.Combine(a,"tv","test.mp4"),video);
                    guest.Join("127.0.0.1",auth,port,b,null);
                    Assert(guest.Active==remote&&guest.Count==23&&File.ReadAllBytes(Path.Combine(remote,"tv","test.mp4")).SequenceEqual(video),"live update");
                    guest.Join("127.0.0.1",auth,port,b,null);Assert(guest.Count==23,"idempotence");
                    string notice=Path.Combine(root,"StoryCoop.media");guest.NoticeFile=notice;
                    var firstRevision=guest.Revision;
                    guest.CheckChanges("127.0.0.1",auth,port);
                    Assert(guest.Follows&&guest.Revision==firstRevision&&!File.Exists(notice),"unchanged revision");
                    File.Copy(Path.Combine(a,"flags","Sample.png"),Path.Combine(a,"posters","Late.png"));
                    host.Changed();guest.CheckChanges("127.0.0.1",auth,port);
                    Assert(guest.Count==24&&guest.Revision==host.Revision&&File.ReadAllText(notice).Length==32,"automatic host addition");
                    string firstNotice=File.ReadAllText(notice);
                    Assert(firstNotice.StartsWith("5c142fff00010000",StringComparison.Ordinal),"expected count marker");
                    guest.Signal();Assert(firstNotice!=File.ReadAllText(notice),"refresh notice");
                    File.WriteAllText(notice,new string('X',32));guest.Signal();
                    Assert(File.ReadAllText(notice)==new string('X',32),"unrecognized marker untouched");
                    Assert(File.ReadAllText(pickH)==File.ReadAllText(pickG)&&File.ReadAllText(pickG).Contains(" Late.png"),"dynamic pick index");
                    Console.WriteLine("OK / verified picture choices across host, guest, duplicate names and updates");
                    var testImage=Path.Combine(remote,"posters","Late.png");
                    File.WriteAllBytes(testImage,new byte[]{1,2,3});
                    guest.Join("127.0.0.1",auth,port,null,null);
                    Assert(MediaFiles.Digest(testImage)==orig&&Directory.GetFiles(guest.Cache,"recovered-*.bin").Length==1,"active repair");
                    using(var initial=new MediaSync{Cache=guest.Cache}){
                        initial.Join("127.0.0.1",auth,port,null,null);
                        string older=Path.Combine(initial.Active,"flags","Sample.png");
                        File.WriteAllBytes(older,new byte[]{4,5,6});
                        using(var reconnect=new MediaSync{Cache=guest.Cache}){
                            reconnect.Join("127.0.0.1",auth,port,null,null);
                            Assert(reconnect.Active!=initial.Active&&File.ReadAllBytes(older)[0]==4,"preserve changed snapshot");
                            Assert(MediaFiles.Digest(Path.Combine(reconnect.Active,"flags","Sample.png"))==orig,"rejoined repair");
                            host.AllowGuest=false;
                            File.Copy(Path.Combine(b,"posters","Sample.png"),Path.Combine(b,"posters","Denied.png"));
                            reconnect.JoinLibrary("127.0.0.1",auth,port,Path.Combine(root,"never-scan"),null);
                            Assert(!reconnect.CanPush&&reconnect.Count==24,"receive-only host still joins");
                            reconnect.JoinLibrary("127.0.0.1",auth,port,b,null);
                            Assert(!File.Exists(Path.Combine(a,"posters","Denied.png")),"automatic join obeys host policy");
                            bool denied=false;
                            try{reconnect.Join("127.0.0.1",auth,port,b,null);}catch(IOException){denied=true;}
                            Assert(denied&&!File.Exists(Path.Combine(a,"posters","Denied.png")),"guest opt-out");
                        }
                    }
                    Console.WriteLine("OK / reconnect with bad PNG, in-place repair with backup, no-op poll, new host picture and guest opt-out");
                    Console.WriteLine("OK / authenticated TCP, independent folders, 22 matching assets, multi-frame transfer, cache, conflicting names and rejected paths");
                }
            }finally{MediaFiles.ClearStage(root);}
        }
    }
}
