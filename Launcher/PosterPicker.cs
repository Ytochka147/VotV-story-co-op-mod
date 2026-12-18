using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
namespace StoryCoop {
    internal sealed class PosterPicker:Form {
        static string T(string ru,string en,string uk){return MediaFiles.T(ru,en,uk);}
        internal static string Permission {get{return T(
            "Разреши изображения в Multivoid. Для доверенной группы можно включить доверие всему контенту при входе.",
            "Allow pictures in Multivoid. With a trusted group, you can opt to trust all content when joining.",
            "Дозволь зображення в Multivoid. У перевіреній групі можна дозволити весь вміст під час входу.");}}
        readonly Label status=new Label{Left=20,Top=321,Width=565,Height=61};
        readonly PictureBox picture=new PictureBox{Left=297,Top=56,Width=283,Height=250,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.FromArgb(11,20,30)};
        readonly ListBox list=new ListBox{Left=20,Top=56,Width=264,Height=250,HorizontalScrollbar=true,IntegralHeight=false,
            BorderStyle=BorderStyle.None,BackColor=Color.FromArgb(27,43,61),ForeColor=Color.WhiteSmoke};
        readonly Button apply=new Button{Left=297,Top=390,Width=283,Height=42,Enabled=false,BackColor=Color.Aquamarine,ForeColor=Color.Black,FlatStyle=FlatStyle.Flat};
        void Preview(Image image){
            var old=picture.Image;picture.Image=image;
            if(old!=null)old.Dispose();
        }
        internal PosterPicker(Session session,string target){
            var share=session.Share;
            var invite=session.IsHost?null:session.Invite;
            var files=share.Art.List();
            bool allow=session.IsHost||share.Art.Approved;
            Text="StoryCoop   /   "+T("Плакат","Poster","Плакат");
            Font=new Font("Segoe UI",10);ClientSize=new Size(600,452);
            FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=MinimizeBox=false;
            StartPosition=FormStartPosition.CenterScreen;BackColor=Color.FromArgb(18,30,44);ForeColor=Color.WhiteSmoke;
            Controls.Add(new Label{Left=20,Top=16,Width=560,Height=28,ForeColor=Color.Aquamarine,
                Text=(target[0]=='w'?T("Плакат на стене","Wall poster","Плакат на стіні"):T("Переносной плакат","Portable poster","Переносний плакат"))+
                    "    /    Assets / posters    •    "+files.Length+" PNG"});
            var close=new Button{Left=20,Top=390,Width=264,Height=42,FlatStyle=FlatStyle.Flat,Text=T("Закрыть","Close","Закрити")+"   Esc"};
            close.Click+=delegate{Close();};CancelButton=close;
            apply.Text=T("Применить для всех","Apply for everyone","Застосувати для всіх");
            Controls.AddRange(new Control[]{picture,status,list,apply,close});
            Disposed+=delegate{Preview(null);};
            if(!allow){status.Text=Permission;return;}
            if(files.Length==0){status.Text=Explain("missing");return;}
            list.Items.AddRange(files.Select(x=>(object)x.Value).ToArray());
            list.SelectedIndexChanged+=delegate{
                apply.Enabled=false;Preview(null);status.Text=Explain("missing");
                if(list.SelectedIndex<0)return;
                var path=share.Art.Verified(files[list.SelectedIndex].Key);
                if(path==null)return;
                try{
                    using(var stream=File.OpenRead(path))
                    using(var img=Image.FromStream(stream,false,true)){
                        double scale=Math.Min(280.0/img.Width,247.0/img.Height);
                        Preview(new Bitmap(img,Math.Max(1,(int)(img.Width*scale)),Math.Max(1,(int)(img.Height*scale))));
                    }
                    status.Text=T("Оставайся рядом с плакатом до подтверждения хоста.",
                        "Stay near this poster until the host confirms the change.",
                        "Залишайся біля плаката до підтвердження хоста.");
                    apply.Enabled=true;
                }catch(Exception){status.Text=Explain("missing");}
            };
            apply.Click+=async delegate{
                if(!apply.Enabled||list.SelectedIndex<0)return;
                string action=target+"/"+files[list.SelectedIndex].Key;
                list.Enabled=apply.Enabled=false;
                status.Text=T("Жду подтверждения хоста…","Waiting for host confirmation…","Чекаю підтвердження хоста…");
                string code;
                try{code=await Task.Run(()=>share.Pick(invite,action));}
                catch(Exception){code="timeout";}
                if(IsDisposed||Disposing)return;
                if(code=="ok"){Close();return;}
                status.Text=Explain(code);
                if(code=="busy"||code=="far"||code=="failed")list.Enabled=apply.Enabled=true;
            };
            list.SelectedIndex=0;AcceptButton=apply;
        }
        static string Explain(string code){
            switch(code){
            case "policy":return Permission;
            case "denied":return T("Хост отключил смену плакатов гостями.","Guest poster changes are disabled by the host.","Хост вимкнув зміну плакатів для гостей.");
            case "busy":return T("Закройте игровые меню и повторите выбор.","Close in-game menus and try again.","Закрийте ігрові меню й повторіть вибір.");
            case "far":return T("Подойди ближе к плакату.","Move closer to the poster.","Підійди ближче до плаката.");
            case "closed":return T("Нужна общая партия с обменом Assets и Lab9 у всех.","Use Lab9 and join the same world with Assets enabled.","Усі мають увійти до одного світу з Lab9 та обміном Assets.");
            case "missing":return T("Проверь общий PNG в Assets/posters. Нажми Ctrl+F9 → Сверить.","Check the shared PNG in Assets/posters. Press Ctrl+F9 → Sync.","Перевір спільний PNG в Assets/posters. Натисни Ctrl+F9 → Звірити.");
            case "pending":return T("Хост сменил плакат. Проверь его после обновления каталога.","The host changed the poster. Check after the library refreshes.","Хост змінив плакат. Перевір його після оновлення теки.");
            case "timeout":return T("Нет подтверждения. Проверь плакат и связь с хостом.","No confirmation. Check the poster and connection.","Немає підтвердження. Перевір плакат і зв’язок із хостом.");
            case "target":case "stale":return T("Плакат изменился или не найден. Наведи прицел и снова нажми Ctrl+Y.","Poster changed or missing. Aim again and press Ctrl+Y.","Плакат змінився або його не знайдено. Наведи приціл і знову натисни Ctrl+Y.");
            default:return T("Игра не подтвердила картинку. Проверь разрешение на изображения.","Picture unconfirmed. Check picture permissions.","Гра не підтвердила зображення. Перевір дозвіл на зображення.");
            }
        }
    }
}
