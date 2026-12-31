using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using CunTrack;

class QaShots {
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Field(Form f,string name){return typeof(AppForm).GetField(name,Private).GetValue(f);}
    static void Tier(Form f,string tier){
        typeof(AppForm).GetMethod("SelectTier",Private).Invoke(f,new object[]{tier});
    }
    static void Save(Form f,string path){
        f.Controls[0].PerformLayout();
        using(var shot=new Bitmap(f.Controls[0].Width,f.Controls[0].Height)){
            f.Controls[0].DrawToBitmap(shot,new Rectangle(0,0,shot.Width,shot.Height));
            shot.Save(path,System.Drawing.Imaging.ImageFormat.Png);
        }
        Console.WriteLine("WROTE "+path);
    }
    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string dir=args.Length>0?args[0]:Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"QA-Shots");
        Directory.CreateDirectory(dir);
        string qaDir=Path.Combine(Path.GetTempPath(),"AB-Track-QA-Shots-"+System.Diagnostics.Process.GetCurrentProcess().Id);
        Directory.CreateDirectory(qaDir);
        AppSettings.OverridePath=Path.Combine(qaDir,"settings.json");
        string keyPath="Software\\AB-Track-QA\\shots-"+System.Diagnostics.Process.GetCurrentProcess().Id;
        AutoStart.OverrideKeyPath=keyPath;
        try {
            foreach(var item in new[]{
                new KeyValuePair("basic","01-dasar.png"),
                new KeyValuePair("advanced","02-lanjutan.png"),
                new KeyValuePair("expert","03-ahli.png")
            }) {
                using(var f=new AppForm()){
                    Tier(f,item.Key);
                    f.ExportDemo(Path.Combine(dir,item.Value));
                }
            }
            using(var f=new AppForm()){
                f.StartPosition=FormStartPosition.Manual;
                f.Location=new Point(-4000,-4000);
                f.ShowInTaskbar=false;f.Opacity=0;
                f.Show();Application.DoEvents();
                ((Timer)Field(f,"timer")).Stop();
                Tier(f,"basic");Application.DoEvents();
                ((Button)f.Controls.Find("sideSettings",true)[0]).PerformClick();Application.DoEvents();
                Save(f,Path.Combine(dir,"04-setelan-dasar.png"));
                ((Button)f.Controls.Find("sideObs",true)[0]).PerformClick();Application.DoEvents();
                Save(f,Path.Combine(dir,"05-koneksi-obs.png"));
                f.Close();
            }
            return 0;
        } catch(Exception ex){Console.WriteLine("ERROR "+ex);return 1;}
        finally {
            try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(keyPath,false);}catch{}
            try{Directory.Delete(qaDir,true);}catch{}
            AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null;
        }
    }
    sealed class KeyValuePair {
        public readonly string Key,Value;
        public KeyValuePair(string k,string v){Key=k;Value=v;}
    }
}
