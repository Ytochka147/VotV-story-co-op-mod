using System;
using System.IO;
using System.Text;

namespace StoryCoop {
    // Read only top-level UE4 SaveGame property tags. Unknown payloads are skipped
    // by their declared lengths. No object deserialization or changes to the save.
    internal sealed class StoryInfo {
        internal int Day=-1,Hour,Minute;
        internal string TimeLabel {
            get{return Day<0?L.T("Начало игры"):String.Format(L.T("День {0}   ·   {1:00}:{2:00}"),Day,Hour,Minute);}
        }
        static string ReadName(BinaryReader r){
            int n=r.ReadInt32();
            if(n==0)return "";
            if(n>4096 || n< -4096)throw new InvalidDataException();
            int len=n<0?-2*n:n;
            byte[] raw=r.ReadBytes(len);
            if(raw.Length!=len || raw[len-1]!=0 || (n<0 && raw[len-2]!=0))throw new InvalidDataException();
            return (n<0?Encoding.Unicode:Encoding.UTF8).GetString(raw,0,len-(n<0?2:1));
        }
        internal static StoryInfo Read(string file){
            try{
                using(var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read))
                using(var r=new BinaryReader(f)) {
                    if(f.Length<64 || r.ReadUInt32()!=0x53415647)return null;
                    f.Position=22;
                    ReadName(r);r.ReadInt32();
                    int count=r.ReadInt32();
                    if(count<0 || count>4096)return null;
                    f.Position+=count*20;
                    if(ReadName(r)!="/Game/main/saveSlot.saveSlot_C")return null;
                    var result=new StoryInfo();
                    for(int i=0;i<2048 && f.Position<f.Length;i++){
                        string key=ReadName(r);
                        if(key=="None"){
                            if(f.Length-f.Position!=4 || r.ReadInt32()!=0)return null;
                            return result;
                        }
                        string type=ReadName(r);
                        int size=r.ReadInt32();
                        r.ReadInt32();
                        if(size<0 || !type.EndsWith("Property",StringComparison.Ordinal))return null;
                        string structure=null;
                        switch(type){
                            case "MapProperty":ReadName(r);ReadName(r);break;
                            case "EnumProperty":case "ArrayProperty":case "ByteProperty":case "SetProperty":ReadName(r);break;
                            case "StructProperty":structure=ReadName(r);f.Position+=16;break;
                            case "BoolProperty":r.ReadByte();break;
                        }
                        int guid=r.ReadByte();
                        if(guid==1)f.Position+=16;
                        else if(guid!=0)return null;
                        long next=f.Position+size;
                        if(next>f.Length)return null;
                        if(key=="savedtime" && structure=="IntVector" && size==12){
                            int h=r.ReadInt32(),m=r.ReadInt32(),day=r.ReadInt32();
                            if(h>=0 && h<=23 && m>=0 && m<60 && day>=0) {
                                result.Hour=h;result.Minute=m;result.Day=day;
                            }
                        }
                        f.Position=next;
                    }
                }
            }catch(IOException){}catch(InvalidDataException){}catch(UnauthorizedAccessException){}
            return null;
        }
    }
}
