using System;
using System.IO;
using System.Text;
using System.Linq;

namespace StoryCoop {
    internal static class Catalog {
        // A fresh -UserDir has no previousVersion. VotV then discards even
        // a complete icon cache shared with the single-player installation.
        // Seed an empty NEW profile with only a stock header and version.
        // No existing data.sav is edited. Unrecognized layouts fall back to
        // normal generation followed by the in-game StoryIcons refresh.
        public static bool SeedNew(string saves, string vanilla, string icons) {
            string target=Path.Combine(saves,"data.sav");
            string original=Path.Combine(vanilla,"data.sav");
            if(File.Exists(target)||!File.Exists(original)||!Directory.Exists(icons))return false;
            if(new FileInfo(original).Length>64L*1024*1024)return false;
            var files=new DirectoryInfo(icons).GetFiles("*.vimg");
            if(files.Length!=2471 || files.Any(f=>f.Length<64))return false;
            var raw=File.ReadAllBytes(original);
            const int headerSize=1190;
            if(raw.Length<headerSize+13 || Encoding.ASCII.GetString(raw,0,4)!="GVAS" ||
               Encoding.ASCII.GetString(raw,headerSize-33,33)!="/Game/main/save_main.save_main_C\0")return false;
            string version="\u0010\0\0\0previousVersion\0\f\0\0\0StrProperty\0\n\0\0\0\0\0\0\0\0\u0006\0\0\00.9.0\0";
            string terminator="\u0005\0\0\0None\0\0\0\0\0";
            string data=Encoding.ASCII.GetString(raw);
            int off=data.IndexOf(version,headerSize,StringComparison.Ordinal);
            if(off<0 || !data.EndsWith(terminator,StringComparison.Ordinal))return false;
            Directory.CreateDirectory(saves);
            string temp=target+"."+Guid.NewGuid().ToString("N")+".part";
            try{
                using(var writer=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    writer.Write(raw,0,headerSize);
                    writer.Write(raw,off,version.Length);
                    writer.Write(raw,raw.Length-terminator.Length,terminator.Length);
                }
                File.Move(temp,target);
                return true;
            }finally{if(File.Exists(temp))File.Delete(temp);}
        }
        public static bool SeedNew(string saves){
            try {
                string icons=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"VotV\Assets\icons\items");
                return SeedNew(saves,Worlds.Vanilla,icons);
            } catch(IOException){return false;}catch(UnauthorizedAccessException){return false;}
        }
    }
}
