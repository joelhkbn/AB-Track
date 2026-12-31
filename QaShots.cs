using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using CunTrack;

class QaShots {
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static object Field(Form f,string name){return typeof(AppForm).GetField(name,Private).GetValue(f);}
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
            using(var main=new AppForm()){
                main.ExportDemo(Path.Combine(dir,"01-layar-utama-demo.png"));
            }
            using(var f=new AppForm()){
                f.StartPosition=FormStartPosition.Manual;
                f.Location=new Point(-4000,-4000);
                f.ShowInTaskbar=false;f.Opacity=0;
                f.Show();Application.DoEvents();
                ((Timer)Field(f,"timer")).Stop();
                ((Button)f.Controls.Find("sideSettings",true)[0]).PerformClick();Application.DoEvents();
                Save(f,Path.Combine(dir,"02-setelan.png"));
                ((Button)f.Controls.Find("advancedToggle",true)[0]).PerformClick();Application.DoEvents();
                Save(f,Path.Combine(dir,"03-setelan-lanjutan.png"));
                ((Button)f.Controls.Find("advancedBack",true)[0]).PerformClick();Application.DoEvents();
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
}
