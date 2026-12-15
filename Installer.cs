// Installer for the side-by-side StoryCoop ATV build. No elevation or registry edits.
using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Net;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Collections.Generic;

internal static class InstallATV {
    const string Release="Multivoid-0.9.0n-bg447-dev.zip";
    const string Link="https://github.com/Ghezra/Multivoid/releases/download/bg447-dev/"+Release;
    const string Digest="58e8ce7183891f4b85cd818d187bec3ec981332cd12f89df1aa3bea949a809ec";
    const long Bytes=20155725;
    const string LauncherHash="1d357df6d50695be5006407e951780c1304523ad822f5236173397214fd12fcb";
    const string Bin=@"Game\VotV\Binaries\Win64";
    const string Mod=Bin+@"\Mods\Multivoid";
    const string Dll=@"Mods\Multivoid\dlls\main.dll";
    const string Core="AssemblyInfo Catalog Checkpoints GuestFix Launcher PositionTracker Run Session Setup StoryInfo Worlds";
    static string kit=AppDomain.CurrentDomain.BaseDirectory;
    static string root, stage, target;
    static readonly UTF8Encoding utf8=new UTF8Encoding(false,true);
    static string P(string a,string b){return Path.Combine(a,b);}
    static void Say(string s){Console.WriteLine(s);}
    static void Need(bool b,string message){if(!b)throw new InvalidDataException(message);}
    static string Hash(Stream stream){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
    }
    static string Sha(string file){using(var r=File.OpenRead(file))return Hash(r);}
    static void Plain(string item){
        if((File.GetAttributes(item)&FileAttributes.ReparsePoint)!=0)throw new IOException(L.T("Папка или файл перенаправлены. Выбери обычную установку. ")+item);
    }
    static void CheckParents(string path){
        for(var d=new DirectoryInfo(path);d!=null;d=d.Parent)if(d.Exists)Plain(d.FullName);
    }
    static void Copy(string from,string to){
        Plain(from);CheckParents(Path.GetDirectoryName(from));
        Directory.CreateDirectory(Path.GetDirectoryName(to));File.Copy(from,to,false);
    }
    static void Text(string path,string value){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        using(var fs=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        using(var w=new StreamWriter(fs,utf8))w.Write(value);
    }
    static string Resource(Assembly a,string name){
        using(var s=a.GetManifestResourceStream(name)){
            Need(s!=null,L.T("Нет списка ")+name);
            using(var t=new StreamReader(s,utf8))return t.ReadToEnd();
        }
    }
    static string Pick(string title,string exe) {
        using(var d=new OpenFileDialog{Title=title,Filter=exe+"|"+exe,CheckFileExists=true,RestoreDirectory=true}){
            if(d.ShowDialog()!=DialogResult.OK)throw new OperationCanceledException();
            return Path.GetDirectoryName(d.FileName);
        }
    }
    static string FindRoot(){
        var up=new DirectoryInfo(kit);
        for(int i=0;i<3 && up!=null;i++,up=up.Parent)
            if(File.Exists(P(up.FullName,"StoryCoop.exe")) && Directory.Exists(P(up.FullName,"Payload")))return up.FullName;
        return Pick(L.T("Укажи свою распакованную StoryCoop 1.1 для VotV 0.9.0n"),"StoryCoop.exe");
    }
    static void CheckGameIsClosed() {
        foreach(string name in new[]{"StoryCoop","StoryCoop_1.2.1","VotV-Win64-Shipping"})foreach(var proc in Process.GetProcessesByName(name)){
            using(proc){
                try{
                    string loc=proc.MainModule.FileName;
                    if(loc.StartsWith(root+@"\",StringComparison.OrdinalIgnoreCase))
                        throw new IOException(L.T("Сохранись и закрой VotV и лаунчер этой установки, затем повтори."));
                }catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
            }
        }
    }
    static byte[] GetFile(){
        string local=P(kit,Release);
        byte[] raw;
        if(File.Exists(local)){
            Plain(local);Need(new FileInfo(local).Length==Bytes,L.T("Размер локального архива не совпадает. ")+Release);
            raw=File.ReadAllBytes(local);
        } else {
            Say(L.T("Скачиваю сетевой мод bg447 с GitHub (около 20 МБ)..."));
            ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
            var req=(HttpWebRequest)WebRequest.Create(Link);
            req.Timeout=60000;req.ReadWriteTimeout=60000;req.UserAgent="StoryCoop-ATV/1.2.1";
            using(var response=(HttpWebResponse)req.GetResponse()){
                Need(response.StatusCode==HttpStatusCode.OK && response.ResponseUri.Scheme=="https",L.T("Не удалось получить архив bg447."));
                using(var data=response.GetResponseStream())using(var buf=new MemoryStream()){
                    var b=new byte[65536];int n;
                    while((n=data.Read(b,0,b.Length))>0){Need(buf.Length+n<=Bytes,L.T("Неверный размер bg447."));buf.Write(b,0,n);}
                    raw=buf.ToArray();
                }
            }
        }
        using(var bytes=new MemoryStream(raw,false))Need(raw.LongLength==Bytes && Hash(bytes)==Digest,
            L.T("Контрольная сумма SHA-256 не совпадает. Установка остановлена."));
        Say("bg447-dev   /   SHA-256 OK");
        return raw;
    }
    static void Payload(Assembly original, byte[] raw){
        string payload=P(stage,"Payload");
        var list=new List<string>();
        foreach(string row in Resource(original,"mods.txt").Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries)){
            var a=row.TrimEnd('\r').Split('|');
            Need(a.Length==3 && !Path.IsPathRooted(a[2]) && !a[2].Contains("..") && !a[2].Contains(":"),L.T("Неверный список модов."));
            string name=a[2];
            if(String.Equals(name,Dll,StringComparison.OrdinalIgnoreCase)||String.Equals(name,Dll+".sig",StringComparison.OrdinalIgnoreCase))continue;
            string dest=P(payload,name);
            Copy(P(P(root,"Payload"),name),dest);
            Need(new FileInfo(dest).Length==long.Parse(a[1]) && Sha(dest)==a[0],L.T("В StoryCoop изменён файл ")+name);
            list.Add(row.TrimEnd('\r'));
        }
        string outDll=P(payload,Dll);
        Directory.CreateDirectory(Path.GetDirectoryName(outDll));
        using(var zip=new ZipArchive(new MemoryStream(raw,false),ZipArchiveMode.Read,false)){
            var files=zip.Entries.Where(x=>{
                var rel=x.FullName.Replace('\\','/');
                return rel.Equals("mod/dlls/main.dll",StringComparison.OrdinalIgnoreCase) ||
                       rel.EndsWith("/mod/dlls/main.dll",StringComparison.OrdinalIgnoreCase) ||
                       rel.Equals("Mods/Multivoid/dlls/main.dll",StringComparison.OrdinalIgnoreCase);
            }).ToArray();
            Need(files.Length==1 && files[0].Length>1000000 && files[0].Length<160000000,L.T("Отсутствует мод bg447 в архиве."));
            using(var input=files[0].Open())using(var output=new FileStream(outDll,FileMode.CreateNew,FileAccess.Write,FileShare.None))input.CopyTo(output);
            foreach(var e in zip.Entries){
                string n=e.Name;
                if((n=="LICENSE"||n=="LICENSE.md"||n=="THIRD-PARTY-NOTICES.md"||n=="README.md")&&e.Length<3000000){
                    string dest=P(P(stage,"Licenses"),"bg447-"+n);
                    if(!File.Exists(dest)){
                        Directory.CreateDirectory(Path.GetDirectoryName(dest));
                        using(var src=e.Open())using(var dst=File.Open(dest,FileMode.CreateNew,FileAccess.Write))src.CopyTo(dst);
                    }
                }
            }
        }
        list.Add(Sha(outDll)+"|"+new FileInfo(outDll).Length+"|"+Dll);
        Text(P(stage,@"Source\mods.txt"),String.Join("\r\n",list)+"\r\n");
        Text(P(stage,@"Source\base.txt"),Resource(original,"base.txt"));
        Text(P(stage,@"Licenses\ATV-origin.txt"),Link+"\r\nSHA-256 "+Digest+"\r\nhttps://github.com/Ghezra/Multivoid/tree/bg447-dev\r\n");
    }
    static void CopyTree(string relative,string mask,bool includeChildren) {
        string from=P(root,relative);
        if(!Directory.Exists(from))return;
        CheckParents(from);
        foreach(string input in Directory.GetFiles(from,mask,SearchOption.TopDirectoryOnly)){
            string name=Path.GetFileName(input);
            if(name.StartsWith("zcoop_",StringComparison.OrdinalIgnoreCase))continue;
            Copy(input,P(P(stage,relative),name));
        }
        if(includeChildren)foreach(string sub in Directory.GetDirectories(from)){
            Plain(sub);CopyTree(P(relative,Path.GetFileName(sub)),mask,true);
        }
    }
    static void BringProfile(string vanilla){
        Say(L.T("Копирую локальные сохранения и данные игроков..."));
        CopyTree(@"Profile\Saved\SaveGames","*.sav",false);
        CopyTree(@"Profile\Saved\Config\WindowsNoEditor","*.ini",false);
        if(File.Exists(P(root,"preferences.txt"))){
            var v=File.ReadAllLines(P(root,"preferences.txt"));
            if(v.Length>=4){
                v[3]=vanilla;
                Text(P(stage,"preferences.txt"),String.Join("\r\n",v)+"\r\n");
            }
        }
    }
    static void BringPlayers(){
        CopyTree(Mod+@"\coop_players","*.json",true);
        string identity=Mod+@"\multivoid_identity.key";
        var sid=WindowsIdentity.GetCurrent().User;
        Need(sid!=null,L.T("Не найден текущий пользователь Windows."));
        byte[] binary=new byte[sid.BinaryLength];sid.GetBinaryForm(binary,0);
        string alternate;
        using(var m=new MemoryStream(binary))alternate=Mod+@"\multivoid_identity_"+Hash(m).Substring(0,16)+".key";
        string src=P(root,identity);
        if(File.Exists(src)){
            try{Plain(src);using(var test=File.OpenRead(src)){}}
            catch(UnauthorizedAccessException){src=P(root,alternate);}
        }else src=P(root,alternate);
        if(!File.Exists(src))return;
        CheckParents(Path.GetDirectoryName(src));Plain(src);
        var acl=new FileSecurity();
        acl.SetAccessRuleProtection(true,false);
        acl.AddAccessRule(new FileSystemAccessRule(sid,FileSystemRights.FullControl,AccessControlType.Allow));
        acl.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid,null),FileSystemRights.FullControl,AccessControlType.Allow));
        using(var input=File.OpenRead(src))
        using(var output=new FileStream(P(stage,identity),FileMode.CreateNew,FileSystemRights.Write,FileShare.None,4096,FileOptions.None,acl))
            input.CopyTo(output);
    }
    static void Build(){
        Say(L.T("Собираю StoryCoop ATV 1.2.1 и диагностику предметов..."));
        foreach(var stem in (Core+" ATV").Split(' ')){
            string file=stem+".cs";
            Copy(P(P(kit,"Launcher"),file),P(P(stage,"Source"),file));
        }
        foreach(string f in new[]{"ItemCheck.cs","Language.cs","Translations.cs"})Copy(P(kit,f),P(stage,@"Source\"+f));
        foreach(string doc in new[]{"README.md","ItemSources.tsv","README_EN.md","README_UK.md","StoryCoop_ItemSync_EN.md","StoryCoop_ItemSync_UK.md"})
            Copy(P(kit,doc),P(stage,doc));
        L.Save(stage,L.Index);
        Copy(P(kit,"StoryCoop_ItemSync_RU.md"),P(stage,"StoryCoop_ItemSync_RU.md"));
        Copy(P(kit,"README_RU.md"),P(stage,"README_RU.md"));
        CopyTree("Licenses","*.txt",false);
        string compiler=P(Environment.GetFolderPath(Environment.SpecialFolder.Windows),@"Microsoft.NET\Framework64\v4.0.30319\csc.exe");
        string args=@"/nologo /target:winexe /define:STORYCOOP /main:StoryCoop.Program /platform:x64 /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /resource:Source\base.txt,base.txt /resource:Source\mods.txt,mods.txt /out:StoryCoop.exe Source\*.cs";
        using(var proc=Process.Start(new ProcessStartInfo(compiler,args){UseShellExecute=false,WorkingDirectory=stage,CreateNoWindow=true,RedirectStandardOutput=true})){
            string output=proc.StandardOutput.ReadToEnd();
            proc.WaitForExit();Need(proc.ExitCode==0,L.T("Не удалось собрать лаунчер. ")+output);
        }
    }
    static void CheckAndInstall(string vanilla){
        Say(L.T("Проверяю чтение журнала, коды и настройки запуска. Затем будет создана отдельная копия игры."));
        var launcher=Assembly.Load(File.ReadAllBytes(P(stage,"StoryCoop.exe")));
        var verify=launcher.GetType("StoryCoop.AtvCheck",true).GetMethod("Prepare");
        verify.Invoke(null,new object[]{stage,vanilla,new Action<string>(Say)});
        Need(Sha(P(stage,Bin+@"\"+Dll))==Sha(P(stage,@"Payload\"+Dll)) &&
             !File.Exists(P(stage,Bin+@"\"+Dll+".sig")),L.T("Не совпадают копии мода."));
        CheckGameIsClosed();
        BringPlayers();
        InstallLanguages(stage);
        Need(!Directory.Exists(target),L.T("Папка ATV уже создана. Проверь её."));
        Directory.Move(stage,target);stage=null;
    }
    static void InstallLanguages(string folder){
        string locale=P(P(folder,Bin),"multivoid_locale");
        CheckParents(locale);
        foreach(var name in new[]{"uk_UA.po","ru_RU.po","LICENSE-Multivoid.txt"}){
            string dst=P(locale,name);
            if(!File.Exists(dst))Copy(P(P(kit,"Locales"),name),dst);
            else if(Sha(dst)!=Sha(P(P(kit,"Locales"),name)))Say(L.T("Сохранён ваш перевод ")+dst);
        }
    }
    static int Upgrade(){
        CheckParents(target);
        string exe=P(target,"StoryCoop_1.2.1.exe");
        string primary=P(target,"StoryCoop.exe");
        CheckParents(P(target,"Game"));CheckParents(P(target,"Source"));
        Need(File.ReadAllText(P(target,@"Game\StoryCoop.install"))=="StoryCoop/0.9.0n/bg447/ATV1",L.T("Нужна установленная StoryCoop ATV на базе bg447."));
        CheckGameIsClosed();
        if(FileVersionInfo.GetVersionInfo(primary).FileVersion=="1.2.1.0")exe=primary;
        if(File.Exists(exe)){
            Need(FileVersionInfo.GetVersionInfo(exe).FileVersion=="1.2.1.0",L.T("Имя файла уже занято. ")+exe);
            InstallLanguages(target);
            MessageBox.Show(L.T("Установка ATV уже существует. Для запуска открой ")+exe,"StoryCoop ATV");
            return 0;
        }
        if(MessageBox.Show(L.T("Добавить новый лаунчер и переводы к установленной ATV? Оба лаунчера будут использовать один профиль.\r\n")+exe,
                "StoryCoop ATV 1.2.1",MessageBoxButtons.OKCancel,MessageBoxIcon.Question)!=DialogResult.OK)return 2;
        using(var guard=new FileStream(P(target,"launcher.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None)){
            string tmp=P(root,"atv-tmp-"+Guid.NewGuid().ToString("N"));
            Need(!Directory.Exists(tmp),L.T("Временная папка занята."));
            Directory.CreateDirectory(tmp);stage=tmp;
            foreach(string item in new[]{@"Source\base.txt",@"Source\mods.txt"})Copy(P(target,item),P(stage,item));
            Build();
            var app=Assembly.Load(File.ReadAllBytes(P(stage,"StoryCoop.exe")));
            app.GetType("StoryCoop.AtvCheck",true).GetMethod("SelfTest").Invoke(null,new object[]{stage});
            CheckGameIsClosed();InstallLanguages(target);
            if(!File.Exists(P(target,"language.txt")))L.Save(target,L.Index);
            Copy(P(stage,"StoryCoop.exe"),exe);
        }
        MessageBox.Show(L.T("Готово. Запускай новую копию\r\n")+exe,"StoryCoop ATV 1.2.1");return 0;
    }
    static void Cleanup(){
        // Only a fresh staging directory made by this process, never an old install.
        if(stage==null || root==null || !Directory.Exists(stage))return;
        try{
            var d=new DirectoryInfo(stage);
            Guid id;
            if(d.Parent==null || !String.Equals(d.Parent.FullName,root,StringComparison.OrdinalIgnoreCase) ||
                !d.Name.StartsWith("atv-tmp-") || !Guid.TryParseExact(d.Name.Substring(8),"N",out id))return;
            CheckParents(stage);Directory.Delete(d.FullName,true);
        }catch(Exception){Say(L.T("Осталась временная папка ")+stage);}
    }
    static int Run(){
        root=new DirectoryInfo(FindRoot()).FullName;
        CheckParents(root);
        if(new DirectoryInfo(root).Name.Equals("StoryCoop-ATV",StringComparison.OrdinalIgnoreCase)&&File.Exists(P(root,@"Game\StoryCoop.install")))
            root=new DirectoryInfo(root).Parent.FullName;
        target=P(root,"StoryCoop-ATV");
        if(File.Exists(P(target,"StoryCoop.exe")))return Upgrade();
        Need(!Directory.Exists(target) && !File.Exists(target),L.T("Папка StoryCoop-ATV занята. Существующие файлы сохранены."));
        string old=P(root,"StoryCoop.exe");
        Plain(old);
        Need(Sha(old)==LauncherHash,L.T("Нужна распакованная StoryCoop 1.1 b359. Выбери её исходную папку, где есть StoryCoop.exe и Payload."));
        Need(root.Length<=136,L.T("Слишком длинный путь. Выбери короткий путь к папке StoryCoop."));
        CheckGameIsClosed();
        string vanilla=P(root,"Game");
        if(!File.Exists(P(vanilla,@"VotV\Content\Paks\VotV-WindowsNoEditor.pak")))vanilla=Pick(L.T("Укажи свою игру Voices of the Void 0.9.0n"),"VotV.exe");
        CheckParents(vanilla);
        if(MessageBox.Show(L.T("Создать StoryCoop ATV в новой папке?\r\n")+target+
            L.T("\r\n\r\nНужно около 9 ГБ и место для копии сохранений. Исходная установка останется на месте. Личные данные игрока копируются только локально.\r\n\r\nСетевой мод Ghezra/Multivoid bg447-dev — неподписанная сборка сообщества. Установщик проверит SHA-256 архива. При отсутствии ZIP рядом с установщиком он скачает его с GitHub.\r\n\r\nОба игрока должны установить эту версию каждый у себя."),
            "StoryCoop ATV 1.2.1",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return 2;
        var pkg=Assembly.Load(File.ReadAllBytes(old));
        string marker=P(root,"launcher.lock");
        using(var guard=File.Exists(marker)?new FileStream(marker,FileMode.Open,FileAccess.Read,FileShare.None):null){
            CheckGameIsClosed();
            byte[] raw=GetFile();
            string tmp=P(root,"atv-tmp-"+Guid.NewGuid().ToString("N"));
            Need(!Directory.Exists(tmp),L.T("Временная папка занята."));
            Directory.CreateDirectory(tmp);stage=tmp;
            Payload(pkg,raw);
            Build();
            BringProfile(vanilla);
            CheckAndInstall(vanilla);
        }
        string msg=L.T("Готово. Запускай новую копию\r\n")+P(target,"StoryCoop.exe")+
            L.T("\r\n\r\nСначала водитель садится и останавливается. Затем пассажир смотрит на квадроцикл и нажимает клавишу взаимодействия.\r\n\r\nПрогресс в старой и новой копиях хранится отдельно.");
        Say(msg);MessageBox.Show(msg,"StoryCoop ATV 1.2.1");
        return 0;
    }
    static int Offline(){
        // Compile the actual installer payload with empty fixture manifests. No network or game.
        string sandbox=P(Path.GetTempPath(),"storycoop-test-"+Guid.NewGuid().ToString("N"));
        Need(!Directory.Exists(sandbox),sandbox);
        Directory.CreateDirectory(sandbox);root=sandbox;
        try{
            stage=P(root,"atv-tmp-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            Text(P(stage,@"Source\mods.txt"),"");Text(P(stage,@"Source\base.txt"),"");
            Build();InstallLanguages(stage);
            var app=Assembly.Load(File.ReadAllBytes(P(stage,"StoryCoop.exe")));
            Need(app.GetManifestResourceNames().Contains("mods.txt")&&app.GetManifestResourceNames().Contains("base.txt"),"manifest");
            app.GetType("StoryCoop.AtvCheck",true).GetMethod("SelfTest").Invoke(null,new object[]{stage});
            Say("OK / installer layout, launcher build, embedded manifests and local language files");
            return 0;
        }finally{Cleanup();stage=null;Directory.Delete(sandbox,false);}
    }
    [STAThread] static int Main(string[] args){
        try{
            Console.OutputEncoding=Encoding.UTF8;
            if(args.Length==1&&args[0]=="--selftest")return Offline();
            Application.EnableVisualStyles();
            if(!L.Choose())return 0;
            return Run();
        }catch(OperationCanceledException){return 2;}
        catch(Exception ex){
            if(args.Contains("--selftest")){Console.Error.WriteLine(ex);return 1;}
            string msg=ex.GetBaseException().Message;
            if(ex is WebException)msg+=L.T("\r\nСкачай ZIP со страницы bg447-dev и положи рядом с Install.cmd под именем ")+Release;
            Say(msg);MessageBox.Show(msg,L.T("Установка остановлена"),MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return 1;
        }finally{Cleanup();}
    }
}
