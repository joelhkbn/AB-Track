using System;
using System.Drawing;
using System.Windows.Forms;
using System.Reflection;
using CunTrack;

class DemoChecks {
    static Control Find(Control root, string name) {
        var items = root.Controls.Find(name, true);
        if (items.Length != 1) throw new Exception("Kontrol tidak ditemukan: " + name);
        return items[0];
    }
    static void Check(bool pass, string message) {
        if (!pass) throw new Exception(message);
        Console.WriteLine("PASS " + message);
    }
    static void Drag(Preview p, string stage, int x, int y) {
        float s = Math.Min(p.Width / 320f, p.Height / 180f);
        var e = new MouseEventArgs(MouseButtons.Left, 1,
            (int)Math.Round(p.Width / 2f + (x-160)*s),
            (int)Math.Round(p.Height / 2f + (y-90)*s), 0);
        typeof(Preview).GetMethod("OnMouse"+stage, BindingFlags.NonPublic|BindingFlags.Instance).Invoke(p,new object[]{e});
    }
    [STAThread] public static int Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string qaDir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"AB-Track-QA-Demo-"+System.Diagnostics.Process.GetCurrentProcess().Id);
        System.IO.Directory.CreateDirectory(qaDir);
        AppSettings.OverridePath=System.IO.Path.Combine(qaDir,"settings.json");
        AutoStart.OverrideKeyPath="Software\\AB-Track-QA\\demo-"+System.Diagnostics.Process.GetCurrentProcess().Id;
        try {
            using(var f=new AppForm()) {
                f.Show(); Application.DoEvents();
                Check(f.Width==900 && f.Height==650 && f.MinimumSize.Width==500 && f.MinimumSize.Height==580, "Jendela awal 900 x 650 dan minimum 500 x 580. Aktual " + f.Size);
                var p=(Preview)Find(f,"preview");
                var start=(Button)Find(f,"lock");
                var state=Find(f,"tracking");
                Check(p.Pic!=null && !start.Enabled, "Demo awal tanpa pilihan");
                using(var view=new Bitmap(p.Width,p.Height)) {
                    p.DrawToBitmap(view,new Rectangle(Point.Empty,view.Size));
                    Color side=view.GetPixel(p.Width/14,p.Height*3/4);
                    Check(side.B>side.G+20,"Panggung ungu hanya untuk Demo");
                }
                using(var tile=new Bitmap(p.Width,p.Height)) {
                    p.DrawToBitmap(tile,new Rectangle(Point.Empty,tile.Size));
                    Check(tile.GetPixel(0,0).R>170,"Sudut preview membulat");
                }
                p.SetImage(Demo.Frame(125,67,true,230));
                Drag(p,"Down",125,67); Drag(p,"Move",150,106); Drag(p,"Up",150,106);
                Check(start.Enabled, "Kunci pilihan aktif setelah tarik kotak");
                start.PerformClick();
                Check(state.Text.Contains("TRACKING") && ((StudioButton)Find(f,"obs")).PillTitle.Contains("Demo"),"Tracking dan demo tampil terpisah");
                ((Button)Find(f,"pause")).PerformClick();
                Check(state.Text.Contains("PAUSED"),"Tahan menghentikan gerak");
                ((Button)Find(f,"wide")).PerformClick();
                Check(!start.Enabled && p.Tracking == Rectangle.Empty,"Lebar tidak mengunci ulang");
                using(var b=new Bitmap(p.Width,p.Height)) {
                    p.View=new Window{X=.5,Y=.5,Z=1.5};
                    p.HasWindow=true;
                    using(var g=Graphics.FromImage(p.Pic)) g.Clear(Color.White);
                    p.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
                    Check(b.GetPixel(p.Width/12,p.Height/2).R<235 && b.GetPixel(p.Width/2,p.Height/2).R==255,"Area luar bingkai redup, isi tetap asli");
                }
                f.Close();
            }
            using(var demo=new AppForm()){
                string file=System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"CheckExport.png");
                demo.ExportDemo(file);
                using(var shot=new Bitmap(file)){
                    int dark=0;
                    for(int y=153;y<171;y++)for(int x=380;x<450;x++)if(shot.GetPixel(x,y).R<140)dark++;
                    Check(dark>20,"Detail tracking terbaca pada ekspor demo");
                }
            }
            try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree("Software\\AB-Track-QA\\demo-"+System.Diagnostics.Process.GetCurrentProcess().Id,false);}catch{}
            try{System.IO.Directory.Delete(qaDir,true);}catch{}
            AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null;
            return 0;
        } catch(Exception e) { Console.WriteLine("FAIL "+e.Message); try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree("Software\\AB-Track-QA\\demo-"+System.Diagnostics.Process.GetCurrentProcess().Id,false);}catch{} AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null; return 1; }
    }
}






