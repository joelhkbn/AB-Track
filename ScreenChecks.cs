using System;
using System.Drawing;
using System.Windows.Forms;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using CunTrack;

class ScreenChecks {
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point p);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,int flags);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h,out RECT r);
    struct RECT { public int left,top,right,bottom; }
    static Bitmap Capture(Form f) {
        IntPtr old=SetThreadDpiAwarenessContext(new IntPtr(-4));
        try {
            RECT bounds;
            if(old==IntPtr.Zero || !GetWindowRect(f.Handle,out bounds))throw new Exception("DPI measurement unavailable");
            var b=new Bitmap(bounds.right-bounds.left,bounds.bottom-bounds.top);
            using(var g=Graphics.FromImage(b))g.CopyFromScreen(new Point(bounds.left,bounds.top),Point.Empty,b.Size);
            return b;
        } finally { if(old!=IntPtr.Zero)SetThreadDpiAwarenessContext(old); }
    }
    static readonly string path=AppDomain.CurrentDomain.BaseDirectory;
    static int issues;
    static Control Find(Form f,string name){return f.Controls.Find(name,true)[0];}
    static void Settle(int ms) {
        var clock=System.Diagnostics.Stopwatch.StartNew();
        do {Application.DoEvents(); Thread.Sleep(12);}while(clock.ElapsedMilliseconds<ms);
    }
    static void Click(Form f,string name) {((Button)Find(f,name)).PerformClick();}
    static int Diff(Color a,Color b) {
        return Math.Max(Math.Abs(a.R-b.R),Math.Max(Math.Abs(a.G-b.G),Math.Abs(a.B-b.B)));
    }
    static void Check(Form f,string tag) {
        Settle(240);
        var box=f.RectangleToScreen(f.ClientRectangle);
        if(!Screen.FromControl(f).Bounds.Contains(box))throw new Exception("Window outside desktop");
        for(int y=4;y<box.Height;y+=24)for(int x=4;x<box.Width;x+=24)
            if(GetAncestor(WindowFromPoint(new Point(x+box.Left,y+box.Top)),2)!=f.Handle)
                throw new Exception("Test window obstructed "+tag);
        using(var actual=Capture(f))
        using(var expected=new Bitmap(actual.Width,actual.Height))
        using(var reference=new Bitmap(box.Width,box.Height)) {
            actual.Save(Path.Combine(path,tag+(actual.Width==box.Width?"":"Scaled")+".png"));

            f.Controls[0].DrawToBitmap(reference,new Rectangle(Point.Empty,box.Size));
            using(var g=Graphics.FromImage(expected)){
                g.InterpolationMode=System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
                g.DrawImage(reference,new Rectangle(Point.Empty,expected.Size));
            }
            double sx=actual.Width/(double)box.Width,sy=actual.Height/(double)box.Height;
            int diff=0, total=0;
            foreach(var id in new[]{"obs","settings","minimize","close","sideHome","sideObs","sideSettings","sideAbout","demo","disconnect","connect","lock","pause","wide","restore"}) {
                var c=Find(f,id);
                if(!c.Visible)continue;
                var r=f.RectangleToClient(c.RectangleToScreen(c.ClientRectangle));
                r=Rectangle.FromLTRB((int)Math.Round(r.Left*sx),(int)Math.Round(r.Top*sy),(int)Math.Round(r.Right*sx),(int)Math.Round(r.Bottom*sy));
                int wrong=0;
                for(int y=r.Top;y<r.Bottom;y++)for(int x=r.Left;x<r.Right;x++)
                    if(Diff(actual.GetPixel(x,y),expected.GetPixel(x,y))>50)wrong++;
                total++;
                if(wrong>Math.Max(4,r.Width*r.Height/200)){diff++;Console.Write(id+"="+wrong+" ");}
            }
            if(diff!=0)issues++;
            Console.WriteLine((diff==0?"PASS ":"FAIL ")+tag+" "+total+" buttons ("+actual.Width+"px), mismatched="+diff);
        }
    }
    [STAThread] static int Main(string[] args) {

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        try {
            using(var f=new AppForm()) {
                Screen monitor=Screen.PrimaryScreen;
                if(Array.IndexOf(args,"scaled")>=0) {
                    foreach(var target in Screen.AllScreens)if(!target.Primary){monitor=target;break;}
                }
                var area=monitor.WorkingArea;
                Console.WriteLine("Monitor "+monitor.DeviceName);
                f.StartPosition=FormStartPosition.Manual;
                int left=Cursor.Position.X<area.Left+area.Width/2?area.Right-605:area.Left+6;
                f.Location=new Point(Math.Max(area.Left,left),area.Top+Math.Max(0,(area.Height-600)/2));
                f.TopMost=true;
                f.Show();f.Activate();
                Check(f,"LiveStart");
                if(Array.IndexOf(args,"start")>=0)return issues==0?0:1;
                Click(f,"sideSettings");Check(f,"LiveSettings");
                Click(f,"sideHome");Check(f,"LiveTracking");
                Click(f,"sideObs");Check(f,"LiveObs");
                f.Size=new Size(598,598);Check(f,"Live598");
                f.Size=new Size(520,600);f.Refresh();Check(f,"LiveResize");
                Click(f,"minimize");Settle(250);
                f.WindowState=FormWindowState.Normal;f.Activate();Check(f,"LiveRestore");
                for(int i=0;i<5;i++) {
                    Click(f,"sideSettings");Settle(40);Click(f,"sideObs");Settle(40);
                }
                Check(f,"LiveRepeat");
                f.Close();
            }
            return issues==0?0:1;
        }catch(Exception ex){Console.WriteLine("ERROR "+ex);return 2;}
    }
}
