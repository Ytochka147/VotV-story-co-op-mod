using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace StoryCoop {
    // No extra server or network traffic. In a two-seat world only slot 1 can
    // be the guest. The unlabeled "puppet world" diagnostic is never used on
    // its own. It must agree with the live, stationary slot and its identity.
    internal sealed class PositionTracker {
        internal sealed class Point {
            public readonly float X,Y,Z;
            public Point(float x,float y,float z){X=x;Y=y;Z=z;}
            public bool Sane {get{return Math.Abs(X)<2000000 && Math.Abs(Y)<2000000 &&
                Math.Abs(Z)<2000000 && (X!=0 || Y!=0 || Z!=0);}}
            public bool Near(Point p,float radius){
                return p!=null && Math.Abs(X-p.X)<=radius && Math.Abs(Y-p.Y)<=radius && Math.Abs(Z-p.Z)<=radius;
            }
        }
        static readonly Regex Sent=new Regex(@"^player_inventory: sent slot 1 guid=([a-fA-F0-9]{32}) its per-player inventory ");
        static readonly Regex Position=new Regex(@"^pos diag: puppet world=\((-?\d{1,7}),(-?\d{1,7}),(-?\d{1,7})\)\s*$");
        static readonly Regex Stream=new Regex(@"^pose-diag\[slot 1\]: fresh=[1-9]\d*/s targetSpeed=0 target=\((-?\d{1,7}),(-?\d{1,7})\) puppet=\(\1,\2\) trail=0cm\s*$");
        static readonly Regex Exact=new Regex(@"^\[\d{4}-\d\d-\d\d (\d\d:\d\d:\d\d)\.\d+\] \[Lua\] \[StoryPosition\] still (-?\d{1,7}\.\d+) (-?\d{1,7}\.\d+) (-?\d{1,7}\.\d+)\s*$");
        static int Clock(string s){
            TimeSpan t;
            return TimeSpan.TryParseExact(s,@"hh\:mm\:ss",CultureInfo.InvariantCulture,out t)?(int)t.TotalSeconds:-1;
        }
        // Both loggers use local time. Each game process starts new logs.
        static int Age(int now,int then){return then<0?86400:(now-then+86400)%86400;}
        static float Number(Group g){return float.Parse(g.Value,CultureInfo.InvariantCulture);}
        string guest;
        bool ready;
        float x,y;
        Point last,exact,captured,unconfirmed;
        int streamTime=-1,pointTime=-1,exactTime=-1,saveTime=-1;
        bool repeated;
        internal string SavedGuest {get;private set;}
        void ClearMotion(){
            streamTime=pointTime=-1;last=null;repeated=false;unconfirmed=null;
        }
        internal void ObserveLocal(string line){
            Match m=Exact.Match(line);
            if(!m.Success)return;
            exactTime=Clock(m.Groups[1].Value);
            exact=new Point(Number(m.Groups[2]),Number(m.Groups[3]),Number(m.Groups[4]));
        }
        internal Point SavedPoint {
            get{
                var match=captured??unconfirmed;
                if(match==null)return null;
                // The exact F5 sample has its own two-frame stability check.
                // A disagreement around the save must not restore a stale point.
                if(exact!=null && (Age(saveTime,exactTime)<=2 || Age(exactTime,saveTime)<=2))
                    return exact.Sane && match.Near(exact,.52f)?exact:null;
                return captured;
            }
        }
        internal void Observe(string line,bool recorded){
            if(recorded){captured=null;unconfirmed=null;SavedGuest=null;saveTime=-1;}
            if(line.Length<19 || line[0]!='[' || line[9]!=']')return;
            if(line.Contains("net: peer slot 1 closed ") || line.Contains("net: session ended") ||
               line.Contains("coop state torn down") || line.Contains("net: all peers gone")){
                guest=null;ready=false;ClearMotion();return;
            }
            if(string.CompareOrdinal(line,11,"[INFO ] ",0,8)!=0)return;
            if(!recorded && !line.Contains("player_inventory: sent slot ") && !line.Contains("rig: READY peer-world-ready") &&
               !line.Contains("pos diag: puppet") && !line.Contains("pose-diag[slot ") && !line.Contains("level-visit:"))return;
            int now=Clock(line.Substring(1,8));
            if(now<0)return;
            string body=line.Substring(19);
            if(body.StartsWith("player_inventory: sent slot ")){
                Match m=Sent.Match(body);
                guest=m.Success?m.Groups[1].Value:null;
                ready=false;ClearMotion();return;
            }
            if(body.StartsWith("rig: READY peer-world-ready")){
                ready=guest!=null && body.TrimEnd()=="rig: READY peer-world-ready slot=1";
                ClearMotion();return;
            }
            if(!ready)return;
            if(body.StartsWith("level-visit:")){ClearMotion();return;}
            if(body.StartsWith("pose-diag[slot ")){
                Match m=Stream.Match(body);
                if(!m.Success){ClearMotion();return;}
                float nx=Number(m.Groups[1]),ny=Number(m.Groups[2]);
                if(Age(now,streamTime)>2 || nx!=x || ny!=y)ClearMotion();
                streamTime=now;x=nx;y=ny;return;
            }
            if(body.StartsWith("pos diag: puppet")){
                Match m=Position.Match(body);
                if(!m.Success || Age(now,streamTime)>2){ClearMotion();return;}
                var p=new Point(Number(m.Groups[1]),Number(m.Groups[2]),Number(m.Groups[3]));
                if(!p.Sane || p.X!=x || p.Y!=y){ClearMotion();return;}
                repeated=p.Near(last,0) && Age(now,pointTime)>=1 && Age(now,pointTime)<=3;
                // A short stop may have only one sample before the save. Use
                // the next sample solely to confirm the same pre-save point.
                // Never use a location reached after saving.
                if(unconfirmed!=null){
                    if(repeated && guest==SavedGuest && Age(now,saveTime)<=2 &&
                       p.Near(unconfirmed,0))captured=unconfirmed;
                    unconfirmed=null;
                }
                last=p;pointTime=now;return;
            }
            if(recorded && body.StartsWith("player_inventory: the host's world was saved to 's_") &&
                last!=null && Age(now,pointTime)<=3 && Age(now,streamTime)<=2){
                if(repeated)captured=last;
                else if(Age(now,pointTime)<=2)unconfirmed=last;
                SavedGuest=guest;saveTime=now;
            }
        }
    }
}
