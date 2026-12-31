using System;
using System.Drawing;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using CunTrack;

// Test the shipping executable, including its actual preview and demo frame loop.
class RecoveryChecks {
    static int failures;
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static FieldInfo Field(string name) { return typeof(AppForm).GetField(name,Private); }
    static void Check(bool ok,string label) {
        if(!ok) failures++;
        Console.WriteLine((ok?"PASS ":"FAIL ")+label);
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr h,int message,IntPtr key,IntPtr position);
    static void Slider(AppForm f) {
        ((Button)f.Controls.Find("settings",true)[0]).PerformClick();
        var bars=f.Controls.Find("holdSlider",true);
        Check(bars.Length==1,"slider Tahan (dtk)");
        if(bars.Length==1) {
            var bar=(TrackBar)bars[0];
            var number=(NumericUpDown)Field("hold").GetValue(f);
            var tracker=(Controller)Field("tr").GetValue(f);
            Check(bar.Visible && bar.Value==240 && bar.Minimum==75 && bar.Maximum==1000 &&
                bar.Width>=80 && bar.Right<=number.Left,"compact slider, range and default");
            SendMessage(bar.Handle,0x201,new IntPtr(1),new IntPtr(bar.Width-1));
            SendMessage(bar.Handle,0x202,IntPtr.Zero,IntPtr.Zero);
            Check(number.Value==10m && tracker.HoldSeconds==10,"slider to controller");
            number.Value=1.37m;
            Check(bar.Value==137 && tracker.HoldSeconds==1.37,"exact input to slider");
            SendMessage(bar.Handle,0x100,new IntPtr((int)Keys.Home),IntPtr.Zero);
            Check(number.Value==.75m && tracker.HoldSeconds==.75,"lower limit");
            SendMessage(bar.Handle,0x100,new IntPtr((int)Keys.End),IntPtr.Zero);
            Check(number.Value==10m && tracker.HoldSeconds==10 && bar.Value==1000,"upper limit");
        }
        ((Button)f.Controls.Find("settings",true)[0]).PerformClick();
    }
    static void Frame(AppForm f) {
        // Force a due frame at the nominal 8 Hz without sleeping between frames.
        Field("last").SetValue(f,0d);
        Field("nextDetect").SetValue(f,0d);
        ((Task)typeof(AppForm).GetMethod("UpdateFrame",Private).Invoke(f,null)).GetAwaiter().GetResult();
    }
    static void Trace(decimal duration) {
        using(var f=new AppForm()) {
            f.Show();
            ((Timer)Field("timer").GetValue(f)).Stop();
            if(duration==1.5m)Slider(f);
            ((NumericUpDown)Field("hold").GetValue(f)).Value=duration;
            var tr=(Controller)Field("tr").GetValue(f);
            var p=(Preview)Field("pane").GetValue(f);
            Field("tick").SetValue(f,59);
            Frame(f);
            p.Selection=new Rectangle(222,67,25,39);
            Field("selecting").SetValue(f,true);
            typeof(AppForm).GetMethod("Lock",Private).Invoke(f,null);
            bool hidden=true;
            for(int t=61;t<=251;t++) {
                Frame(f);
                if(t==115 && duration==1.5m)using(var b=new Bitmap(p.Width,p.Height)) {
                    p.DrawToBitmap(b,p.ClientRectangle);
                    float scale=Math.Min(p.Width/320f,p.Height/180f);
                    Color wood=b.GetPixel((int)(p.Width*.5+3*scale),(int)(p.Height*.5+10*scale));
                    Check(wood.R>wood.B+20,"preview pulpit in front of WL");
                }
                if(t>=235 && t<=249)hidden &= tr.State=="HOLD" || tr.State=="LOST";
                if(t==235 || t>=249)
                    Console.WriteLine("hold={0} tick={1} {2} Q={3:F3} {4}",duration,Field("tick").GetValue(f),tr.State,tr.Score,tr.Info);
                if(t==235)Check(tr.State=="HOLD","first occluded frame");
                if(t==249)Check(hidden && tr.State==(duration==1.5m?"LOST":"HOLD"),"ignore purple figure throughout occlusion");
                if(t==250)Check(tr.State==(duration==1.5m?"LOST":"HOLD") && tr.Score>=.96 && tr.Info.Contains("1/2"),"candidate only, show fresh score");
                if(t==251)Check((int)Field("tick").GetValue(f)==251 && tr.State=="TRACKING" &&
                    Math.Abs(tr.Box.X-156)<=4 && tr.Info=="Target yang sama muncul lagi." && tr.Goal.Z>1,"resume framing on confirmation");
            }
        }
    }
    static void TraceEdge() {
        using(var f=new AppForm()) {
            f.Show();
            ((Timer)Field("timer").GetValue(f)).Stop();
            var tr=(Controller)Field("tr").GetValue(f);
            var p=(Preview)Field("pane").GetValue(f);
            Field("tick").SetValue(f,-1);
            Frame(f);
            p.Selection=new Rectangle(135,61,25,39);
            Field("selecting").SetValue(f,true);
            typeof(AppForm).GetMethod("Lock",Private).Invoke(f,null);
            bool candidate=false,relocked=false,crossed=true,wrong=false,ambiguous=false;
            int on=0,visible=0;
            for(int t=1;t<=320;t++) {
                Frame(f);
                int tick=(int)Field("tick").GetValue(f);
                int n=tick%300;
                int x=(int)(135+88*Math.Sin(tick*.026));
                int y=(int)(61+8*Math.Sin(tick*.017));
                bool vis=n<235||n>249;
                double dx=tr.Box.X+.5*tr.Box.Width-(x+12.5);
                bool live=tr.State=="TRACKING"||tr.State=="DEGRADED";
                if(tr.Info.Contains("dua target mirip"))ambiguous=true;
                if(tick==250)candidate=tr.State=="HOLD"&&tr.Score>=.75&&tr.Info.Contains("1/2");
                if(tick==251)relocked=tr.State=="TRACKING"&&tr.Info=="Target yang sama muncul lagi."&&Math.Abs(dx)<=9;
                if(tick>=305&&tick<=320&&vis&&(!live||Math.Abs(dx)>9))crossed=false;
                if(vis){visible++;if(live){if(Math.Abs(dx)>9)wrong=true;else on++;}}
            }
            Check(candidate&&relocked&&crossed&&!wrong&&!ambiguous&&on>=visible-1&&tr.State=="TRACKING",
                "EXE demo lock tick 0 behind pulpit re-locks at 251 and crosses purple tracked "+on+"/"+visible+" end="+tr.State);
        }
    }
    static void TracePurple() {
        using(var f=new AppForm()) {
            f.Show();
            ((Timer)Field("timer").GetValue(f)).Stop();
            var tr=(Controller)Field("tr").GetValue(f);
            var p=(Preview)Field("pane").GetValue(f);
            Field("tick").SetValue(f,59);
            Frame(f);
            p.Selection=new Rectangle(170,69,27,52);
            Field("selecting").SetValue(f,true);
            typeof(AppForm).GetMethod("Lock",Private).Invoke(f,null);
            bool wrong=false,relocked=false;
            for(int t=61;t<=240;t++) {
                Frame(f);
                int other=290-(t*2%285);
                bool live=tr.State=="TRACKING"||tr.State=="DEGRADED";
                if(live && Math.Abs(tr.Box.X+tr.Box.Width*.5-(other+13.5))>9) wrong=true;
                if(t==240) relocked=tr.State=="TRACKING"&&Math.Abs(tr.Box.X+tr.Box.Width*.5-(other+13.5))<=9;
            }
            Check(relocked&&!wrong,"purple figure re-locks after WL crossing in shipping demo loop");
        }
    }
    static void Identity() {
        using(var target=Demo.Frame(48,60,true,-1))
        using(var absent=Demo.Frame(48,60,false,48))
        using(var other=Demo.Frame(246,60,true,-1))
        using(var twins=new Bitmap(target)) {
            var region=new Rectangle(246,60,25,39);
            using(var g=Graphics.FromImage(twins))g.DrawImage(other,region,region,GraphicsUnit.Pixel);
            foreach(double seconds in new[]{0.1,12}) {
                var limited=new Controller{HoldSeconds=seconds};
                limited.Lock(new Pixels(target),new Rectangle(48,60,25,39));
                var missing=new Pixels(absent);
                int frames=seconds<1?6:80;
                bool paused=true;
                for(int k=1;k<frames;k++){limited.Tick(missing,.125);paused &= limited.State=="HOLD";}
                limited.Tick(missing,.125);
                Check(paused && limited.State=="LOST","hold clamp at "+frames+" frames");
            }
            var fresh=new Controller();
            fresh.Lock(new Pixels(target),new Rectangle(48,60,25,39));
            fresh.Tick(new Pixels(absent),.125);
            fresh.Tick(new Pixels(other),.125);
            fresh.Tick(new Pixels(other),.125);
            Check(fresh.State=="TRACKING" && fresh.Box.X>240,"manual anchor survives an immediate occlusion");
            foreach(bool ambiguous in new[]{true,false}) {
                var c=new Controller();
                c.Lock(new Pixels(target),new Rectangle(48,60,25,39));
                for(int i=0;i<6;i++)c.Tick(new Pixels(target),.125);
                c.Tick(new Pixels(absent),.125);
                if(ambiguous) {
                    for(int i=0;i<3;i++)c.Tick(new Pixels(twins),.125);
                    Check(c.State=="HOLD","nearby fallback cannot bypass a distant twin");
                    for(int i=0;i<21;i++)c.Tick(new Pixels(other),.125);
                    Check(c.State=="LOST","ambiguity requires a manual choice");
                } else {
                    c.Tick(new Pixels(other),.125);
                    c.Tick(new Pixels(absent),.125);
                    c.Tick(new Pixels(other),.125);
                    Check(c.State=="HOLD","interrupted confirmation resets");
                    c.Tick(new Pixels(other),.125);
                    Check(c.State=="TRACKING" && Math.Abs(c.Box.X-246)<=2,"two consecutive frames anywhere");
                }
            }
        }
    }
    static void WideDemo() {
        using(var f=new AppForm()) {
            f.Show();
            ((Timer)Field("timer").GetValue(f)).Stop();
            var tr=(Controller)Field("tr").GetValue(f);
            var p=(Preview)Field("pane").GetValue(f);
            Field("tick").SetValue(f,41);
            Frame(f);
            p.Selection=new Rectangle(213,66,40,49);
            Field("selecting").SetValue(f,true);
            typeof(AppForm).GetMethod("Lock",Private).Invoke(f,null);
            bool falseAmb=false;
            var req=typeof(Controller).GetProperty("RequiresSelection",Private);
            for(int t=43;t<=130;t++) {
                Frame(f);
                if(tr.Info.Contains("dua target mirip")||(req!=null&&(bool)req.GetValue(tr,null)))falseAmb=true;
            }
            Check(!falseAmb&&tr.State=="HOLD","demo wide selection does not latch two-similar-targets");
        }
    }
    [STAThread] static int Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string qaDir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"AB-Track-QA-Recovery-"+System.Diagnostics.Process.GetCurrentProcess().Id);
        System.IO.Directory.CreateDirectory(qaDir);
        AppSettings.OverridePath=System.IO.Path.Combine(qaDir,"settings.json");
        AutoStart.OverrideKeyPath="Software\\AB-Track-QA\\recovery-"+System.Diagnostics.Process.GetCurrentProcess().Id;
        Identity();
        Trace(1.5m);
        Trace(2.1m);
        Trace(2.4m);
        WideDemo();
        TraceEdge();
        TracePurple();
        try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree("Software\\AB-Track-QA\\recovery-"+System.Diagnostics.Process.GetCurrentProcess().Id,false);}catch{}
        try{System.IO.Directory.Delete(qaDir,true);}catch{}
        AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null;
        return failures==0?0:1;
    }
}
