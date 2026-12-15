using System;
using System.IO;
using System.Text;
using System.Globalization;
using System.Windows.Forms;
using System.Drawing;

internal static partial class L {
    internal static readonly string[] Names={"Русский","English","Українська"};
    static readonly string[] Tags={"ru_RU","en_US","uk_UA"};
    internal static int Index=DefaultLanguage();
    internal static string Tag {get{return Tags[Index];}}
    static int DefaultLanguage(){
        var system=CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return system=="uk"?2:system=="ru"?0:1;
    }
    internal static string T(string ru){
        if(Index==0)return ru;
        string[] pair;
        return Texts.TryGetValue(ru,out pair)?pair[Index-1]:ru;
    }
    internal static void Read(string root){
        string path=Path.Combine(root,"language.txt");
        if(File.Exists(path)){
            int choice=Array.IndexOf(Tags,File.ReadAllText(path,Encoding.UTF8).Trim());
            if(choice>=0)Index=choice;
        }
    }
    internal static void Save(string root,int choice){
        string path=Path.Combine(root,"language.txt");
        if(File.Exists(path)&&(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)throw new IOException(path);
        File.WriteAllText(path,Tags[choice]+Environment.NewLine,new UTF8Encoding(false));
        Index=choice;
    }
    internal static bool Choose(){
        string folder=AppDomain.CurrentDomain.BaseDirectory;
        Read(folder);
        using(var form=new Form{Text="StoryCoop   /   Language",StartPosition=FormStartPosition.CenterScreen,
            FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(444,115),
            MaximizeBox=false,MinimizeBox=false,ShowIcon=false,Font=new Font("Segoe UI",10),
            BackColor=Color.FromArgb(17,21,26),ForeColor=Color.White}){
            form.Controls.Add(new Label{Text="Язык  /  Language  /  Мова",Left=14,Top=12,Width=414,Height=27});
            for(int i=0;i<Names.Length;i++){
                int n=i;
                var b=new Button{Text=Names[n],Left=14+n*140,Top=50,Width=134,Height=45,FlatStyle=FlatStyle.Flat,
                    BackColor=n==Index?Color.FromArgb(138,232,194):Color.FromArgb(41,52,61),
                    ForeColor=n==Index?Color.Black:Color.White};
                b.FlatAppearance.BorderSize=0;
                b.Click+=delegate{Index=n;form.DialogResult=DialogResult.OK;};
                form.Controls.Add(b);if(n==Index){form.AcceptButton=b;form.ActiveControl=b;}
            }
            if(form.ShowDialog()!=DialogResult.OK)return false;
            Save(folder,Index);return true;
        }
    }
    internal static void Check(){
        foreach(var pair in Texts){
            if(pair.Value.Length!=2||String.IsNullOrWhiteSpace(pair.Value[0])||String.IsNullOrWhiteSpace(pair.Value[1]))
                throw new InvalidDataException(pair.Key);
        }
    }
}
