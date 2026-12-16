// Optional, explicitly requested local import. Only a canonical public video ID reaches the helper.
// The game opens the finished file itself. No web view, other player's URL, cookies or plugins.
using System;
using System.IO;
using System.IO.Compression;
using System.Diagnostics;
using System.Net;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace StoryCoop {
    internal static class MediaFetch {
        static string T(string ru,string en,string uk){return MediaFiles.T(ru,en,uk);}
        static readonly string[] FileNames={"yt-dlp.exe","deno.exe","ffmpeg.exe","ffprobe.exe"};
        static readonly string[] ExeHashes={
            "4ecf269cf8d492df9a1e5c8b52658a2b531bb18cb7739045229707fa3d8c76b6",
            "0c4af03c7512cd49fb3133539a75d4df13359ea4dc60fbf0029c8303ec061b88",
            "ed8f66cb877087a96f5bbb40a2944f0e764f2ad8870d5cb647360d912e62bc07",
            "df0199f606faa88e9ad192732a7c3987acfb647663534c297772e17730611a08",
        };
        static readonly string[] Sources={
            "https://github.com/yt-dlp/yt-dlp/releases/download/2026.12.12/yt-dlp.exe",
            "https://github.com/denoland/deno/releases/download/v2.9.9/deno-x86_64-pc-windows-msvc.zip",
            "https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip",
        };
        static readonly string[] Hashes={
            "4ecf269cf8d492df9a1e5c8b52658a2b531bb18cb7739045229707fa3d8c76b6",
            "efdeb5d780faba02b4af2dddaaae6b360c188f97f0e43774df56e0240b7aeade",
            "b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd",
        };
        static readonly int[] Lengths={23676803,44360302,119467219};
        internal static string Parse(string text){
            text=(text??"").Trim();
            if(text.Length>2048||Regex.IsMatch(text,@"[^\x21-\x7e]|[\\#]"))return null;
            var parts=text.Split(new[]{'?'},2);
            var match=Regex.Match(parts[0],@"\Ahttps://(?:(?:www\.|m\.|music\.)?youtube\.com/(?:(?:shorts/|live/|embed/)([a-zA-Z0-9_-]{11})/?|watch)|youtu\.be/([a-zA-Z0-9_-]{11})/?)\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
            if(!match.Success)return null;
            string id=match.Groups[1].Value+match.Groups[2].Value;
            if(parts.Length==2)foreach(string q in parts[1].Split('&')){
                if(!q.StartsWith("v=",StringComparison.Ordinal))continue;
                if(id!="")return null;
                id=q.Substring(2);
            }
            return Regex.IsMatch(id,@"\A[A-Za-z0-9_-]{11}\z")?id:null;
        }
        static bool Ready(string dir,int i){
            string path=MediaFiles.Plain(Path.Combine(dir,FileNames[i]));
            return File.Exists(path)&&MediaFiles.Digest(path)==ExeHashes[i];
        }
        static void Tools(string dir,string temp,Action<string> note,CancellationToken cancel,bool videoOnly=false){
            for(int i=videoOnly?2:0;i<3;i++){
                if(Ready(dir,i)&&(i!=2||Ready(dir,3)))continue;
                string file=Path.Combine(temp,"bundle-"+i);
                var request=(HttpWebRequest)WebRequest.Create(Sources[i]);
                request.UserAgent="StoryCoop/1.4.2";request.Timeout=60000;request.ReadWriteTimeout=60000;
                using(cancel.Register(request.Abort))
                using(var reply=(HttpWebResponse)request.GetResponse())
                using(var from=reply.GetResponseStream())
                using(var to=new FileStream(file,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                    MediaFiles.Require(reply.ResponseUri.Scheme=="https");
                    var buffer=new byte[131072];int n,last=-1;
                    while((n=from.Read(buffer,0,buffer.Length))>0){
                        cancel.ThrowIfCancellationRequested();to.Write(buffer,0,n);MediaFiles.Require(to.Length<=Lengths[i]);
                        int pct=(int)(to.Length*100/Lengths[i]);
                        if(pct!=last){last=pct;note(FileNames[i]+"  "+pct+"%");}
                    }
                }
                MediaFiles.Require(MediaFiles.Digest(file)==Hashes[i]);
                if(i==0){MediaFiles.CopyNew(file,Path.Combine(dir,FileNames[i]),ExeHashes[i]);continue;}
                using(var pack=new ZipArchive(File.OpenRead(file),ZipArchiveMode.Read,false)){
                    for(int j=i;j<=(i==1?1:3);j++){
                        var entry=pack.Entries.Single(e=>e.Name==FileNames[j]);
                        MediaFiles.Require(entry.Length<400000000);
                        string path=Path.Combine(temp,"tool-"+j);
                        using(var src=entry.Open())using(var dst=File.Create(path))src.CopyTo(dst);
                        MediaFiles.CopyNew(path,Path.Combine(dir,FileNames[j]),ExeHashes[j]);
                    }
                }
            }
        }
        static void Call(string dir,string temp,int index,string args,CancellationToken token){
            token.ThrowIfCancellationRequested();
            MediaFiles.Require(Ready(dir,index));
            var psi=new ProcessStartInfo(Path.Combine(dir,FileNames[index]),args){
                WorkingDirectory=temp,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,
                RedirectStandardError=true,RedirectStandardOutput=true
            };
            psi.EnvironmentVariables["DENO_NO_UPDATE_CHECK"]="1";
            psi.EnvironmentVariables["DENO_DIR"]=Path.Combine(temp,"deno-cache");
            psi.EnvironmentVariables["PATH"]=dir+";"+Environment.SystemDirectory;
            using(var p=new Process{StartInfo=psi}){
                p.ErrorDataReceived+=delegate{};p.OutputDataReceived+=delegate{};
                p.Start();p.BeginErrorReadLine();p.BeginOutputReadLine();
                DateTime until=DateTime.UtcNow.AddMinutes(15);
                while(!p.WaitForExit(500)){
                    if(!token.IsCancellationRequested&&DateTime.UtcNow<until)continue;
                    try{p.Kill();p.WaitForExit(2500);}catch(InvalidOperationException){}
                    throw new OperationCanceledException();
                }
                if(p.ExitCode!=0)throw new IOException(index==0?
                    T("Не удалось получить запись с YouTube. Проверь доступность видео или выбери свой MP4/MP3.","No compatible public stream. Check the video or add your own MP4/MP3.","Немає доступного запису. Перевір відео або додай власний MP4/MP3."):
                    T("Файл не удалось подготовить.","Could not prepare the media file.","Не вдалося підготувати файл."));
            }
        }
        internal static string ConvertArgs(bool tv){
            return "-v error -nostdin -protocol_whitelist file -f mov -i source.mp4 "+
                (tv?"-map 0:v:0 -map 0:a:0? -map_metadata -1 -map_chapters -1 "+
                 "-vf \"scale=w='min(1280,iw)':h='min(720,ih)':force_original_aspect_ratio=decrease:force_divisible_by=2:reset_sar=1,format=yuv420p\" "+
                 "-c:v libx264 -preset veryfast -threads 3 -crf 21 -fpsmax 30 -maxrate 1850k -bufsize 3700k "+
                 "-c:a aac -ac 2 -ar 48000 -b:a 128k -movflags +faststart -fs 545259520 tv.mp4":
                "-map 0:a:0 -map_metadata -1 -c:a libmp3lame -b:a 160k radio.mp3");
        }
        // Convert only a file explicitly selected here. The other player's
        // downloads, the original and the rest of Assets are never transcoded.
        internal static string LocalTv(string root,string output,string chosen,Action<string> note,CancellationToken token){
            MediaFiles.Validate(chosen,"tv/source.mp4");
            string tools=MediaFiles.Folder(Path.Combine(root,"MediaTools","20261212"));
            string temp=MediaFiles.Folder(Path.Combine(root,".incoming-"+Guid.NewGuid().ToString("N")));
            try{
                Tools(tools,temp,note,token,true);
                note(T("Готовлю копию H.264 для телевизора…","Preparing an H.264 copy for TV…","Готую копію H.264 для телевізора…"));
                MediaFiles.CopyNew(chosen,Path.Combine(temp,"source.mp4"),MediaFiles.Digest(chosen));
                Call(tools,temp,2,ConvertArgs(true),token);
                string file=Path.Combine(temp,"tv.mp4");
                MediaFiles.Validate(file,"tv/converted.mp4");
                string digest=MediaFiles.Digest(file);
                string name="tv/SC_TV_"+digest.Substring(0,16)+".mp4";
                token.ThrowIfCancellationRequested();
                MediaFiles.CopyNew(file,MediaFiles.At(output,name),digest);
                return Path.GetFileName(name);
            }finally{try{MediaFiles.ClearStage(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
        internal static string Fetch(string root,string output,string url,bool tv,Action<string> note,CancellationToken token){
            var id=Parse(url);
            if(id==null)throw new FormatException(T("Вставь HTTPS-ссылку на один ролик YouTube.","Paste an HTTPS link to one YouTube video.","Встав HTTPS-посилання на одне відео YouTube."));
            string tools=MediaFiles.Folder(Path.Combine(root,"MediaTools","20261212"));
            string temp=MediaFiles.Folder(Path.Combine(root,".incoming-"+Guid.NewGuid().ToString("N")));
            try{
                Tools(tools,temp,note,token);
                note(T("Загрузка ролика…","Downloading media…","Завантаження відео…"));
                string fmt=tv?"bv[ext=mp4][vcodec^=avc1][height<=720]+ba[ext=m4a][acodec^=mp4a]/b[ext=mp4][vcodec^=avc1][height<=720]/bv[ext=mp4][height<=720]+ba[ext=m4a]/b[ext=mp4][height<=720]":"ba[ext=m4a][acodec^=mp4a]/b[ext=mp4]";
                Call(tools,temp,0,"--ignore-config --no-plugin-dirs --no-remote-components --no-js-runtimes --js-runtimes \"deno:"+
                    Path.Combine(tools,"deno.exe")+"\" --no-cache-dir --no-playlist --no-progress --no-warnings --socket-timeout 20 --retries 2 "+
                    "--max-filesize 384M --match-filter \"!is_live & duration <= 1800\" --ffmpeg-location \""+tools+
                    "\" --merge-output-format mp4 --no-write-info-json --no-write-thumbnail -f \""+fmt+"\" -o \"source.%(ext)s\" -- https://www.youtube.com/watch?v="+id,token);
                string m4a=Path.Combine(temp,"source.m4a"),input=Path.Combine(temp,"source.mp4");
                if(!tv&&File.Exists(m4a)&&!File.Exists(input))File.Move(m4a,input);
                if(!File.Exists(input))throw new IOException(T("Нужна запись до 30 минут и до 384 МБ.","Use a recording under 30 minutes and 384 MB.","Потрібен запис до 30 хвилин і до 384 МБ."));
                note(T("Подготовка для VotV…","Preparing for VotV…","Підготовка для VotV…"));
                Call(tools,temp,2,ConvertArgs(tv),token);
                string file=Path.Combine(temp,tv?"tv.mp4":"radio.mp3");
                string digest=MediaFiles.Digest(file);
                string name=(tv?"tv/":"radio/")+"SC_"+MediaFiles.Id(id).Substring(0,8)+"_"+digest.Substring(0,8)+(tv?".mp4":".mp3");
                MediaFiles.Validate(file,name);
                token.ThrowIfCancellationRequested();MediaFiles.CopyNew(file,MediaFiles.At(output,name),digest);return Path.GetFileName(name);
            }finally{try{MediaFiles.ClearStage(temp);}catch(IOException){}catch(UnauthorizedAccessException){}}
        }
    }
}
