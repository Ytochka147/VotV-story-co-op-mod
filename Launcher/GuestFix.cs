using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.ComponentModel;

namespace StoryCoop {
    // Only the b359/bg447 VCPI v1 envelope with inventory_wire version 3 is
    // supported. Its fixed trailer is valid:u8, xyz:f32[3], yaw:f32.
    // All item records, vitals, flags, yaw, nick and identity stay intact.
    internal sealed class GuestFix {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool MoveFileEx(string from,string to,int flags);
        const int ReplaceExisting=1, WriteThrough=8;
        static readonly UTF8Encoding Utf8=new UTF8Encoding(false,true);
        const string Header="{\"magic\":\"VCPI\",\"ver\":1,\"fnv\":\"";
        const string Blob="\"blob\":\"";
        readonly byte[] before,after;
        readonly string fileName,slot;
        readonly long worldStamp,worldSize;
        static string Hash(byte[] bytes){
            // Same offset basis as coop::blob_chunks::Fnv64 in b359.
            ulong h=1469598103934665603UL;
            foreach(byte b in bytes)h=unchecked((h^b)*1099511628211UL);
            return h.ToString("x16",CultureInfo.InvariantCulture);
        }
        static byte[] Revise(byte[] data,PositionTracker.Point p){
            string s;
            try{s=Utf8.GetString(data);}catch(DecoderFallbackException){return null;}
            if(!s.StartsWith(Header,StringComparison.Ordinal) || s.Length<120 ||
               !s.EndsWith("\"}\n",StringComparison.Ordinal) || s[Header.Length+16]!='"')return null;
            int start=s.LastIndexOf(Blob,StringComparison.Ordinal);
            if(start<Header.Length+17)return null;
            start+=Blob.Length;
            int size=s.Length-start-3;
            if(size<62 || size%2!=0)return null;
            byte[] b=new byte[size/2];
            for(int i=0;i<b.Length;i++){
                if(!byte.TryParse(s.Substring(start+2*i,2),NumberStyles.AllowHexSpecifier,CultureInfo.InvariantCulture,out b[i]))return null;
            }
            int at=b.Length-16;
            if(b[0]!=3 || b[at-1]!=1 || Hash(b)!=s.Substring(Header.Length,16))return null;
            var old=new PositionTracker.Point(BitConverter.ToSingle(b,at),BitConverter.ToSingle(b,at+4),BitConverter.ToSingle(b,at+8));
            if(!old.Sane || !p.Sane || p.Near(old,.52f))return null;
            Buffer.BlockCopy(new float[]{p.X,p.Y,p.Z},0,b,at,12);
            string changes=BitConverter.ToString(b,at,12).Replace("-","").ToLowerInvariant();
            return Utf8.GetBytes(s.Remove(start+at*2,24).Insert(start+at*2,changes)
                .Remove(Header.Length,16).Insert(Header.Length,Hash(b)));
        }
#if TRIALS
        internal static void TestPose(){
            // A synthetic opaque payload with a v3 pose trailer. Never access a save.
            var b=Enumerable.Range(1,96).Select(i=>(byte)i).ToArray();
            b[0]=3;int at=b.Length-16;b[at-1]=1;
            Buffer.BlockCopy(new float[]{100,200,300,42},0,b,at,16);
            Func<byte[]> encode=()=>Utf8.GetBytes(Header+Hash(b)+"\",\"nick\":\"Pilot\",\"lastSeen\":0,\"blob\":\""+
                BitConverter.ToString(b).Replace("-","").ToLowerInvariant()+"\"}\n");
            var point=new PositionTracker.Point(510,-32,41);
            byte[] original=encode(),changed=Revise(original,point);
            Buffer.BlockCopy(new float[]{510,-32,41},0,b,at,12);
            if(changed==null||!changed.SequenceEqual(encode())||Revise(changed,point)!=null)
                throw new InvalidDataException("VCPI / position only");
            var other=new PositionTracker.Point(60,40,30);
            changed[Header.Length]=(byte)'X';
            if(Revise(changed,other)!=null)throw new InvalidDataException("VCPI / checksum");
            b[at-1]=0;if(Revise(encode(),other)!=null)throw new InvalidDataException("VCPI / invalid pose");
            b[at-1]=1;b[0]=4;if(Revise(encode(),other)!=null)throw new InvalidDataException("VCPI / version");
            Console.WriteLine("OK / VCPI position, unchanged inventory and yaw, checksum and version guards");
        }
#endif
        GuestFix(string name,string playerFile,FileInfo world,byte[] oldData,byte[] newData){
            slot="s_"+name;fileName=playerFile;
            worldStamp=world.LastWriteTimeUtc.Ticks;worldSize=world.Length;
            before=oldData;after=newData;
        }
        static bool Regular(string path){
            return (File.GetAttributes(path)&FileAttributes.ReparsePoint)==0;
        }
        internal static GuestFix Prepare(Worlds worlds,string name,PositionTracker tracker){
            string id=tracker.SavedGuest;
            var p=tracker.SavedPoint;
            if(p==null || !Worlds.SlotName(name) || !Regex.IsMatch(id??"",@"\A[0-9a-fA-F]{32}\z"))return null;
            var world=new FileInfo(worlds.WorldFile(name));
            string dir=Path.Combine(worlds.Players,"s_"+name),file=Path.Combine(dir,id+".json");
            if(!File.Exists(file) || !world.Exists || !Regular(world.FullName) || !Regular(worlds.Players) ||
               !Regular(dir) || !Regular(file) || new FileInfo(file).Length>8*1024*1024)return null;
            byte[] oldData=File.ReadAllBytes(file);
            var newData=Revise(oldData,p);
            return newData==null?null:new GuestFix(name,id+".json",world,oldData,newData);
        }
        internal void Apply(string saves,string players,string backups){
            var world=new FileInfo(Path.Combine(saves,slot+".sav"));
            string dir=Path.Combine(players,slot),file=Path.Combine(dir,fileName);
            if(!world.Exists || world.Length!=worldSize || world.LastWriteTimeUtc.Ticks!=worldStamp ||
               !File.Exists(file) || !Regular(players) || !Regular(dir) || !Regular(file) ||
               !File.ReadAllBytes(file).SequenceEqual(before))
                throw new IOException(L.T("Сохранение изменилось. Позиция гостя оставлена без изменений."));
            // The live profile is only replaced once the host process is gone.
            // For a daily archive we work solely in its unpublished staging area.
            string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
            if(backups!=null){
                string folder=Path.Combine(backups,"OriginalPositions",slot);
                Directory.CreateDirectory(folder);
                string original=Path.Combine(folder,Guid.NewGuid().ToString("N")+"-"+fileName);
                File.Copy(file,original,false);
                if(!File.ReadAllBytes(original).SequenceEqual(before))throw new IOException(L.T("Не удалось проверить исходный профиль."));
            }
            try{
                using(var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    f.Write(after,0,after.Length);f.Flush(true);
                }
                if(!File.ReadAllBytes(tmp).SequenceEqual(after))throw new IOException(L.T("Не удалось проверить позицию гостя."));
                // Same-directory rename, without copying security descriptors
                // or requiring permissions to rewrite them on a private profile.
                if(!File.ReadAllBytes(file).SequenceEqual(before))throw new IOException(L.T("Профиль обновился."));
                if(!MoveFileEx(tmp,file,ReplaceExisting|WriteThrough))throw new Win32Exception(Marshal.GetLastWin32Error());
            }finally{if(File.Exists(tmp))File.Delete(tmp);}
        }
    }
}
