using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;

namespace StoryCoop {
    internal static class InstallCheck {
        static void Assert(bool ok,string detail){if(!ok)throw new InvalidDataException(detail);}
        static string Seed(string path,string file,byte[] data){
            string dest=Path.Combine(path,file);
            Directory.CreateDirectory(Path.GetDirectoryName(dest));File.WriteAllBytes(dest,data);
            using(var sha=SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(data)).Replace("-","").ToLowerInvariant()+"|"+data.Length+"|"+file+"\r\n";
        }
        public static void Run(string temp){
            string folder=Path.Combine(temp,"clean"),previous=TrialStage.Original;
            Assert(!Directory.Exists(folder),"fresh test directory");
            Directory.CreateDirectory(folder);
            try{
                string plain=Path.Combine(folder,"vanilla"),kit=Path.Combine(folder,"kit");
                TrialStage.Original=kit;
                byte[] pak=new byte[220],exe={1,2,3},script={4,5};
                const string index="56065b874f3bfc685e67b17e96cfcbbad9c55248";
                for(int i=0;i<20;i++)pak[pak.Length-180+i]=Convert.ToByte(index.Substring(i*2,2),16);
                string files=Seed(plain,"VotV.exe",exe)+Seed(plain,Setup.Shipping,exe)+Seed(plain,Setup.Pak,pak);
                const string lua=@"Mods\StoryFurniture\Scripts\main.lua";
                Seed(plain,@"VotV\Binaries\Win64\unknown.dll",script);
                Seed(plain,@"Profile\old.sav",script);
                Seed(kit,@"Source\base.txt",Encoding.UTF8.GetBytes(files));
                Seed(kit,@"Source\mods.txt",Encoding.UTF8.GetBytes(Seed(Path.Combine(kit,"Payload"),lua,script)));
                var setup=new Setup(kit);Action<string> silent=delegate(string s){};
                bool rejected=false;
                Seed(plain,Setup.Shipping,new byte[]{3,2,1});
                try{setup.Prepare(plain,silent);}catch(IOException){rejected=true;}
                Assert(rejected&&!Directory.Exists(setup.Game),"wrong build was accepted");
                Seed(plain,Setup.Shipping,exe);
                setup.Prepare(plain,silent);
                Assert(setup.Installed&&File.Exists(Path.Combine(setup.Bin,lua)),"fresh installation");
                Assert(!File.Exists(Path.Combine(setup.Bin,"unknown.dll"))&&!Directory.Exists(Path.Combine(setup.Game,"Profile")),"unexpected copy");
                Assert(!File.Exists(Path.Combine(plain,@"VotV\Binaries\Win64",lua)),"modified original");
                Seed(setup.Bin,lua,new byte[]{0,0});setup.Prepare("",silent);
                Assert(File.ReadAllBytes(Path.Combine(setup.Bin,lua))[1]==5,"payload repair");
                Seed(setup.Game,"VotV.exe",new byte[]{7,7,7});rejected=false;
                try{setup.Prepare(plain,silent);}catch(IOException){rejected=true;}
                Assert(rejected&&File.ReadAllBytes(Path.Combine(setup.Game,"VotV.exe"))[0]==7,"changed game file replaced");
                var decor=new Decor();
                string secret=new string('a',32);
                foreach(bool host in new[]{true,false}){
                    foreach(string line in new[]{"BEGIN 1 0","poster 91 2 3 0 0 0 1000 1000 1000 0","END"})
                        decor.Take("[20:33:00] [Lua] [StoryDecor] "+line+"\r",kit,host,secret);
                }
                var reports=Directory.GetFiles(Path.Combine(kit,"Reports"));
                Assert(reports.Length==2&&Decor.Compare(reports).Contains("1 / 1 / 1")&&!File.ReadAllText(reports[0]).Contains(secret),"decor integration");
                Console.WriteLine("OK / decor capture, private session matching, read and compare");
                Console.WriteLine("OK / clean install fixture, source isolation, version rejection, repair, game file protection");
            }finally{
                TrialStage.Original=previous;
                if(Path.GetDirectoryName(Path.GetFullPath(folder))==Path.GetFullPath(temp))Directory.Delete(folder,true);
            }
        }
    }
}
