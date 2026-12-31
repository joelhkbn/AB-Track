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
    static Control Find(Control root,string name){
        var items=root.Controls.Find(name,true);
        if(items.Length==0)throw new Exception("Missing "+name);
        return items[0];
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
                new Shot("basic",new Size(900,650),"01-dasar-900x650.png"),
                new Shot("advanced",new Size(900,650),"02-lanjutan-900x650.png"),
                new Shot("expert",new Size(900,650),"03-ahli-900x650.png"),
                new Shot("basic",new Size(500,580),"04-dasar-500x580.png"),
                new Shot("advanced",new Size(500,580),"05-lanjutan-500x580.png"),
                new Shot("expert",new Size(500,580),"06-ahli-500x580.png")
            }) {
                using(var f=new AppForm()){
                    f.ExportStudioShot(Path.Combine(dir,item.File),item.Tier,item.Size);
                }
            }
            foreach(var item in new[]{
                new KeyValuePair("settings","07-setelan-900x650.png"),
                new KeyValuePair("obs","08-koneksi-obs-900x650.png")
            }) {
                using(var f=new AppForm()){
                    f.StartPosition=FormStartPosition.Manual;
                    f.Location=new Point(-4000,-4000);
                    f.ShowInTaskbar=false;f.Opacity=0;
                    f.Show();Application.DoEvents();
                    ((Timer)Field(f,"timer")).Stop();
                    Tier(f,"basic");Application.DoEvents();
                    ((Button)Find(f,item.Key)).PerformClick();Application.DoEvents();
                    Save(f,Path.Combine(dir,item.Value));
                    f.Close();
                }
            }
            return 0;
        } catch(Exception ex){Console.WriteLine("ERROR "+ex);return 1;}
        finally {
            try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree(keyPath,false);}catch{}
            try{Directory.Delete(qaDir,true);}catch{}
            AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null;
        }
    }
    sealed class Shot {
        public readonly string Tier,File;public readonly Size Size;
        public Shot(string t,Size s,string f){Tier=t;Size=s;File=f;}
    }
    sealed class KeyValuePair {
        public readonly string Key,Value;
        public KeyValuePair(string k,string v){Key=k;Value=v;}
    }
}
