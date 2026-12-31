using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using CunTrack;

class SwitchChecks {
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr handle);
    [DllImport("user32.dll")] static extern IntPtr WindowFromPoint(Point point);
    [DllImport("user32.dll")] static extern IntPtr GetAncestor(IntPtr h,int flags);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd,out RECT r);
    struct RECT { public int left,top,right,bottom; }
    static volatile bool running;
    static int samples, flashes, unchangedPaints, frames;
    static Control Get(Form f,string name){return f.Controls.Find(name,true)[0];}
    static void Wait(int ms) {
        var t=Stopwatch.StartNew();do { Application.DoEvents(); Thread.Sleep(2); }while(t.ElapsedMilliseconds<ms);
    }
    static void Observe(IntPtr hwnd) {
        SetThreadDpiAwarenessContext(new IntPtr(-4));
        RECT r;
        if(!GetWindowRect(hwnd,out r))return;
        int w=r.right-r.left, h=r.bottom-r.top;
        Point pt=new Point(r.left+w*3/10,r.top+h*61/100);
        using(var image=new Bitmap(144,10))
        using(var g=Graphics.FromImage(image)) {
            while(running) {
                if(GetAncestor(WindowFromPoint(pt),2)==hwnd) {
                    g.CopyFromScreen(pt,Point.Empty,image.Size);
                    int white=0;
                    for(int x=0;x<144;x+=4) {
                        Color c=image.GetPixel(x,5);
                        if(c.R>182 && c.G>182 && c.B>182)white++;
                    }
                    samples++;
                    if(white>29)flashes++;
                }
                Thread.Sleep(5);
            }
        }
    }
    [STAThread] public static int Main(string[] args) {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using(var f=new AppForm()) {
            f.StartPosition=FormStartPosition.Manual;
            var area=Screen.PrimaryScreen.WorkingArea;
            f.Location=new Point(area.Left+28,area.Top+24);
            if(Array.IndexOf(args,"large")>=0)f.Size=new Size(830,924);
            f.TopMost=true;
            f.Show();f.Activate();Wait(250);
            Console.WriteLine("Size "+f.Size);
            var nav=new Button[]{(Button)Get(f,"settings"),(Button)Get(f,"obs"),(Button)Get(f,"obs")};
            var preview=Get(f,"preview");
            foreach(var button in nav){button.PerformClick();Wait(75);}
            foreach(string id in new[]{"title","subtitle","close","tierBasic","tierAdvanced","tierExpert","lock","pause","wide"})
                Get(f,id).Paint+=(s,e)=>unchangedPaints++;
            preview.Paint+=(s,e)=>frames++;
            var watch=Stopwatch.StartNew();
            var times=new double[30];int bad=0;
            IntPtr hwnd=f.Handle;
            var thread=new Thread(()=>Observe(hwnd)){IsBackground=true};
            running=true;
            thread.Start();
            try{
                for(int i=0;i<times.Length;i++) {
                    watch.Restart();
                    nav[i%3].PerformClick();
                    f.Update();Application.DoEvents();
                    times[i]=watch.Elapsed.TotalMilliseconds;
                    if(Get(f,"network").Visible!=(i%3==1) || Get(f,"options").Visible!=(i%3==0) || !preview.Visible)bad++;
                    Wait(35);
                }
            }finally{running=false;thread.Join(2000);}
            Array.Sort(times);
            Console.WriteLine("30 switches ms median={0:F1} p95={1:F1} max={2:F1}; fixedControlPaints={3}; badPanels={4}; previewPaints={5}; brightSamples={6}/{7}",
                times[14],times[28],times[29],unchangedPaints,bad,frames,flashes,samples);
            bool ok=times[28]<60 && unchangedPaints<30 && bad==0 && frames>=25 && flashes==0 && samples>=15;
            Console.WriteLine(ok?"PASS":"FAIL");
            f.Close();
            return ok?0:1;
        }
    }
}
