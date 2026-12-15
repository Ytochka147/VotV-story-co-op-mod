// Compare host and guest observations. No object addresses, image data or player IDs are exchanged.
using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Linq;
using System.Globalization;
using System.Security.Cryptography;
using System.Text.RegularExpressions;

internal sealed class Decor {
    static readonly string[] Kinds={"poster","rug","sticker","frame","flag","lights","candle","faucet","wall"};
    static string T(string ru,string en,string uk){return new[]{ru,en,uk}[L.Index];}
    static string Bad {get{return T("Нужны два полных снимка декора одной партии, по одному от каждого игрока.",
        "Select complete host and guest decor snapshots from the same session.",
        "Вибери повні знімки декору хоста та гостя з однієї гри.");}}
    static void Check(bool ok){if(!ok)throw new InvalidDataException(Bad);}
    static readonly Regex Header=new Regex(@"\ASCDEC1 ([a-f0-9]{16}) (host|guest) ([0-9]{1,3}) ([0-9]{1,7})\z");
    static readonly Regex Start=new Regex(@"\ABEGIN ([0-9]{1,3}) ([0-9]{1,7})\z");
    static readonly Regex Number=new Regex(@"\A-?[0-9]{1,8}\z");
    static readonly CultureInfo Inv=CultureInfo.InvariantCulture;
    static int Int(string x){Check(Number.IsMatch(x));return Int32.Parse(x,Inv);}
    static string Tag(string secret){
        using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.ASCII.GetBytes("StoryDecor/1/"+secret)),0,8).Replace("-","").ToLowerInvariant();
    }
    sealed class Item {
        public readonly string Kind;
        public readonly int[] V;
        readonly double[] q;
        public Item(string line){
            Check(line.Length<=130);
            var f=line.Split(' ');Check((f.Length==11||f.Length==12)&&Kinds.Contains(f[0]));Kind=f[0];V=f.Skip(1).Select(Int).ToArray();
            Check(V[9]==0||V[9]==1);Check(V.Length==10||V[10]>=0&&V[10]<=6);
            // Unreal rotator. Compare orientation in 3D, including wrap at 360 and vertical walls.
            double p=V[3]*Math.PI/36000, y=V[4]*Math.PI/36000, r=V[5]*Math.PI/36000;
            double cp=Math.Cos(p),cy=Math.Cos(y),cr=Math.Cos(r),sp=Math.Sin(p),sy=Math.Sin(y),sr=Math.Sin(r);
            q=new[]{cr*cp*cy+sr*sp*sy,cr*sp*sy-sr*cp*cy,-cr*sp*cy-sr*cp*sy,cr*cp*sy-sr*sp*cy};
        }
        public int Texture {get{return V.Length<11?0:V[10];}}
        public double Mm(Item b){
            double x=V[0]-b.V[0],y=V[1]-b.V[1],z=V[2]-b.V[2];
            return Math.Sqrt(x*x+y*y+z*z);
        }
        public double Angle(Item b){
            double dot=0;for(int i=0;i<4;i++)dot+=q[i]*b.q[i];
            return 360*Math.Acos(Math.Min(1,Math.Abs(dot)))/Math.PI;
        }
        public int Scale(Item b){return Math.Max(Math.Abs(V[6]-b.V[6]),Math.Max(Math.Abs(V[7]-b.V[7]),Math.Abs(V[8]-b.V[8])));}
        public bool Same(Item b){return Kind==b.Kind&&V[9]==b.V[9]&&Mm(b)<=30&&Scale(b)<=20&&Angle(b)<=3.000001;}
    }
    sealed class Sample {
        public readonly string Id;
        public readonly bool Host;
        public readonly int Skipped;
        public readonly Item[] Items;
        public Sample(string[] lines){
            Check(lines.Length>=1&&lines.Length<=401);
            var m=Header.Match(lines[0]);Check(m.Success&&Int(m.Groups[3].Value)==lines.Length-1);
            Id=m.Groups[1].Value;Host=m.Groups[2].Value=="host";Skipped=Int(m.Groups[4].Value);
            Items=lines.Skip(1).Select(s=>new Item(s)).ToArray();
        }
    }

    int expected=-1,skipped;
    readonly List<string> rows=new List<string>();
    public string Hint="";
    public DateTime Until;
    void Note(string s){Hint=s;Until=DateTime.UtcNow.AddSeconds(12);}
    public void Reset(){rows.Clear();expected=-1;}
    // Called only for a complete UE4SS log line from this session.
    public void Take(string line,string root,bool host,string secret){
        var m=Regex.Match(line,@"^\s*(?:\[[^\]\r\n]{1,64}\]\s*){0,3}\[StoryDecor\] ([^\r\n]{1,135})\r?$");
        if(!m.Success)return;
        string data=m.Groups[1].Value;
        try{
            var b=Start.Match(data);
            if(b.Success){
                Reset();expected=Int(b.Groups[1].Value);skipped=Int(b.Groups[2].Value);Check(expected<=400);return;
            }
            if(data=="ERROR")throw new InvalidDataException(Bad);
            if(expected<0)return;
            if(data!="END"){
                Check(rows.Count<expected);new Item(data);rows.Add(data);return;
            }
            Check(rows.Count==expected&&Regex.IsMatch(secret??"",@"\A[a-f0-9]{32}\z"));
            string role=host?"host":"guest";
            var dest=Directory.CreateDirectory(Path.Combine(root,"Reports"));
            if((dest.Attributes&FileAttributes.ReparsePoint)!=0)throw new IOException();
            string file="Decor-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff",Inv)+"-"+role+".txt";
            string head=String.Format(Inv,"SCDEC1 {0} {1} {2} {3}",Tag(secret),role,expected,skipped);
            using(var output=new FileStream(Path.Combine(dest.FullName,file),FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using(var writer=new StreamWriter(output,new UTF8Encoding(false))){
                writer.WriteLine(head);foreach(string s in rows)writer.WriteLine(s);
            }
            Note(T("Снимок декора сохранён. ","Decor snapshot saved. ","Знімок декору збережено. ")+@"Reports\"+file);
            Reset();
        }catch(Exception e){
            if(!(e is IOException||e is UnauthorizedAccessException||e is InvalidDataException))throw;
            Reset();Note(T("Снимок декора не сохранён. Повтори Ctrl+F8.","Snapshot failed. Press Ctrl+F8 again.","Знімок не збережено. Натисни Ctrl+F8 ще раз."));
        }
    }

    // Maximum one-to-one matching handles several copies side by side, in arbitrary enumeration order.
    static bool Link(int i,int[][] edges,bool[] seen,int[] owner){
        foreach(int j in edges[i]){
            if(seen[j])continue;
            seen[j]=true;
            if(owner[j]<0||Link(owner[j],edges,seen,owner)){owner[j]=i;return true;}
        }
        return false;
    }
    static int[] Match(Item[] a,Item[] b){
        var edges=a.Select(x=>Enumerable.Range(0,b.Length).Where(j=>x.Same(b[j])).OrderBy(j=>x.Mm(b[j])).ToArray()).ToArray();
        var owner=Enumerable.Repeat(-1,b.Length).ToArray();
        for(int i=0;i<a.Length;i++)Link(i,edges,new bool[b.Length],owner);
        return owner;
    }
    static string Report(Sample a,Sample b){
        Check(a.Host!=b.Host&&a.Id==b.Id);
        if(!a.Host)return Report(b,a);
        var report=new StringBuilder();
        report.AppendLine(T("Декор • хост / гость / совпало","Decor • host / guest / matched","Декор • хост / гість / збіглося"));
        report.AppendLine(T("Допуск 30 мм, 3°, масштаб 0,02. Учитывается скрытие. Проверяется привязка текстуры, без чтения пикселей.",
            "Tolerance 30 mm, 3°, scale 0.02. Hidden flags must match. Texture bindings checked. Pixels are not sampled.",
            "Допуск 30 мм, 3°, масштаб 0,02. Враховано приховування. Перевіряється прив’язка текстури без читання пікселів."));
        if(a.Skipped+b.Skipped>0||a.Items.Length+b.Items.Length==0)
            report.AppendLine(T("? Нет данных или проверены не все объекты. Пропущено ","? Empty or partial observation. Skipped ","? Даних немає або перевірено не всі об’єкти. Пропущено ")+(a.Skipped+b.Skipped));
        var labels=T("Плакаты|Ковры|Наклейки|Картины|Флаги|Гирлянды|Свечи|Краны|Стены",
            "Posters|Rugs|Stickers|Frames|Flags|Lights|Candles|Faucets|Walls",
            "Плакати|Килими|Наліпки|Картини|Прапори|Гірлянди|Свічки|Крани|Стіни").Split('|');
        for(int k=0;k<Kinds.Length;k++){
            var h=a.Items.Where(x=>x.Kind==Kinds[k]).ToArray();var g=b.Items.Where(x=>x.Kind==Kinds[k]).ToArray();
            if(h.Length+g.Length==0)continue;
            var owners=Match(h,g);int count=owners.Count(i=>i>=0);
            report.AppendFormat("{0} {1}  {2} / {3} / {4}\r\n",count==h.Length&&count==g.Length?"+":"!",labels[k],h.Length,g.Length,count);
            int inspected=0,local=0,remote=0,missing=0;
            for(int j=0;j<owners.Length;j++)if(owners[j]>=0){
                int first=h[owners[j]].Texture,second=g[j].Texture;
                if(first==0&&second==0)continue;
                inspected++;
                if(first==3||first==4)local++;
                if(second==3||second==4)remote++;
                if((first!=3&&first!=4)||(second!=3&&second!=4))missing++;
            }
            if(inspected>0)report.AppendLine((missing==0?"  + ":"  ! ")+
                T("Текстуры • хост / гость / пар с проблемами ","Textures • host / guest / uncertain pairs ","Текстури • хост / гість / пар із проблемами ")+local+" / "+remote+" / "+missing);
            var left=g.Where((item,i)=>owners[i]<0).ToList();
            foreach(var x in h.Where((item,i)=>!owners.Contains(i))){
                if(left.Count==0)break;
                var y=left.OrderBy(z=>x.Mm(z)).First();left.Remove(y);
                report.AppendFormat(Inv,T("  Ближайшая пара • {0:F1} мм, {1:F2}°, Δ масштаба {2:F3}","  Nearest pair • {0:F1} mm, {1:F2}°, scale Δ {2:F3}",
                    "  Найближча пара • {0:F1} мм, {1:F2}°, Δ масштабу {2:F3}"),x.Mm(y),x.Angle(y),x.Scale(y)/1000d);
                report.AppendLine(x.V[9]==y.V[9]?"":T(", скрытие различается",", visibility differs",", різна видимість"));
            }
        }
        return report.ToString();
    }
    static Sample Read(string file){
        Check(new FileInfo(file).Length<=65536);
        return new Sample(File.ReadAllLines(file,Encoding.UTF8));
    }
    public static string Compare(string[] paths){Check(paths.Length==2);return Report(Read(paths[0]),Read(paths[1]));}
    public static bool IsSnapshot(string file){
        if(new FileInfo(file).Length>65536)return false;
        using(var f=new StreamReader(file,Encoding.UTF8))return (f.ReadLine()??"").StartsWith("SCDEC1 ",StringComparison.Ordinal);
    }
    public static void SelfTest(){
        string s="poster 0 0 0 0 0 0 1000 1000 1000 0";
        var a=new Item(s);var b=new Item("poster 35 0 0 0 0 0 1000 1000 1000 0");
        var c=new Item("poster 5 0 0 0 35900 0 1020 1000 1000 0");
        var d=new Item("poster -29 0 0 0 10 0 1000 1000 1000 0");
        Check(!a.Same(b)&&a.Same(c)&&a.Same(d)&&!b.Same(d));
        Check(Match(new[]{a,b},new[]{c,d}).SequenceEqual(new[]{1,0}));
        Check(Match(new[]{a,a},new[]{a}).Length==1);
        Check(!a.Same(new Item(s.Replace("poster","rug")))&&!a.Same(new Item(s.Replace("1000","1021"))));
        Check(!a.Same(new Item(s.TrimEnd('0')+"1"))&&!a.Same(new Item("poster 0 0 0 0 301 0 1000 1000 1000 0")));
        const string head="SCDEC1 1234567890abcdef ";
        var h=new Sample(new[]{head+"host 1 0",s});
        Check(Report(new Sample(new[]{head+"guest 1 0",s}),h).Contains("1 / 1 / 1"));
        Check(Report(h,new Sample(new[]{head+"guest 0 0"})).Contains("1 / 0 / 0"));
        Check(Report(new Sample(new[]{head+"host 1 0",s+" 3"}),new Sample(new[]{head+"guest 1 0",s+" 4"})).Contains("1 / 1 / 0"));
        Check(Report(new Sample(new[]{head+"host 1 0",s+" 3"}),new Sample(new[]{head+"guest 1 0",s+" 1"})).Contains("1 / 0 / 1"));
        bool reject=false;
        try{Report(h,new Sample(new[]{head.Replace('1','2')+"guest 1 0",s}));}catch(InvalidDataException){reject=true;}
        Check(reject);
        reject=false;try{Report(h,h);}catch(InvalidDataException){reject=true;}Check(reject);
    }
}
