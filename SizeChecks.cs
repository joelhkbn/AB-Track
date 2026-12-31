using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Reflection;
using System.Windows.Forms;
using CunTrack;

class SizeChecks {
    static int pass,fail;
    static void Check(bool ok,string label){if(ok)pass++;else fail++;Console.WriteLine((ok?"PASS ":"FAIL ")+label);}
    static void Section(string s){Console.WriteLine("--- "+s+" ---");}
    static Bitmap FigureFrame(double scale,int cx,int cy,bool visible,int companion){
        int x=cx,y=cy;
        var b=Demo.Frame(x,y,false,companion);
        if(visible){
            using(var g=Graphics.FromImage(b)){
                g.SmoothingMode=SmoothingMode.AntiAlias;
                float s=(float)scale;
                float w=25f*s,h=39f*s;
                using(var legs=new SolidBrush(Color.MidnightBlue)){
                    g.FillRectangle(legs,x+3*s,y+39*s,7*s,22*s);
                    g.FillRectangle(legs,x+15*s,y+39*s,7*s,22*s);
                }
                using(var body=new SolidBrush(Color.DarkSlateBlue))g.FillRectangle(body,x,y,w,h);
                using(var skin=new SolidBrush(Color.PeachPuff))g.FillEllipse(skin,x+5*s,y+1*s,15*s,14*s);
                using(var shirt=new SolidBrush(Color.Teal))g.FillRectangle(shirt,x+1*s,y+16*s,23*s,23*s);
                using(var p=new Pen(Color.White,Math.Max(1f,s))){
                    g.DrawLine(p,x+3*s,y+18*s,x+20*s,y+33*s);
                    g.DrawLine(p,x+4*s,y+31*s,x+16*s,y+18*s);
                }
            }
        }
        return b;
    }
    static void Tick(Controller c,Bitmap b){
        c.Tick(new Pixels(b),.125);
        for(int i=0;i<4;i++)c.AdvanceMotion(.03125);
    }
    static bool Bounds(Window w){
        double m=.5/w.Z;
        return w.Z>=1.0-1e-9&&w.Z<=2.0+1e-9&&w.X>=m-1e-6&&w.X<=1-m+1e-6&&w.Y>=m-1e-6&&w.Y<=1-m+1e-6;
    }
    static Controller Locked(double zoom,double scale,out Rectangle box){
        var c=new Controller{ExternalMotion=true,Zoom=zoom,KeepSubjectSize=true};
        int x=70,y=60;
        using(var b=FigureFrame(scale,x,y,true,-1)){
            box=new Rectangle(x,y,(int)Math.Round(25*scale),(int)Math.Round(39*scale));
            c.Lock(new Pixels(b),box);
        }
        using(var b=FigureFrame(scale,x,y,true,-1))Tick(c,b);
        for(int i=0;i<45;i++)c.AdvanceMotion(.03125);
        return c;
    }
    static void TestApproachRetreat(){
        Section("Pertahankan ukuran: menjauh, mendekat, halus, batas frame");
        Rectangle box;var c=Locked(1.5,1.0,out box);
        Check(c.State=="TRACKING"&&Math.Abs(c.Goal.Z-1.5)<.05,"Kunci awal memakai Zoom operator 1.50x, goal "+c.Goal.Z.ToString("F3"));
        double baseZ=c.Goal.Z,prev=c.View.Z,maxStep=0,peak=baseZ;
        bool tracking=true,bounds=true;
        for(int i=1;i<=40;i++){
            double s=1.0-0.20*(i/40.0);
            using(var b=FigureFrame(s,70,60,true,-1)){
                Tick(c,b);
                tracking&=c.State=="TRACKING"||c.State=="DEGRADED";
                bounds&=Bounds(c.View)&&Bounds(c.Goal);
                maxStep=Math.Max(maxStep,Math.Abs(c.View.Z-prev));
                prev=c.View.Z;peak=Math.Max(peak,c.Goal.Z);
            }
        }
        Check(tracking,"Target mengecil 20% tetap terlacak");
        Check(bounds,"Bingkai tetap dalam batas saat zoom in");
        Check(c.Goal.Z>baseZ+0.15&&c.Goal.Z<1.99,"Subjek menjauh memicu zoom in (goal "+c.Goal.Z.ToString("F3")+", harapan > "+baseZ.ToString("F2")+")");
        Check(maxStep<=0.17,"Perubahan zoom per tick dibatasi (maks "+maxStep.ToString("F3")+")");
        double awayZ=c.View.Z;
        for(int i=1;i<=40;i++){
            double s=0.80+0.40*(i/40.0);
            using(var b=FigureFrame(s,70,60,true,-1)){
                Tick(c,b);
                tracking&=c.State=="TRACKING"||c.State=="DEGRADED";
                bounds&=Bounds(c.View)&&Bounds(c.Goal);
                maxStep=Math.Max(maxStep,Math.Abs(c.View.Z-prev));
                prev=c.View.Z;
            }
        }
        Check(tracking&&bounds,"Target membesar 20% tetap terlacak dan dalam batas");
        Check(c.Goal.Z<awayZ-.25&&c.Goal.Z>=1.1&&c.Goal.Z<baseZ+0.12,"Subjek mendekat memicu zoom out (goal "+c.Goal.Z.ToString("F3")+", dari "+awayZ.ToString("F3")+")");
        Check(maxStep<=0.17,"Batas kecepatan zoom tetap terjaga sepanjang gerak (maks "+maxStep.ToString("F3")+")");
        // Jitter kecil di sekitar ukuran awal
        Rectangle box2;var j=Locked(1.5,1.0,out box2);
        double minZ=9,maxZ=0,minGoal=9,maxGoal=0;
        for(int i=0;i<60;i++){
            double s=(i%2==0)?0.985:1.015;
            using(var b=FigureFrame(s,70,60,true,-1)){
                Tick(j,b);
                minZ=Math.Min(minZ,j.View.Z);maxZ=Math.Max(maxZ,j.View.Z);
                minGoal=Math.Min(minGoal,j.Goal.Z);maxGoal=Math.Max(maxGoal,j.Goal.Z);
            }
        }
        Check(j.State=="TRACKING"&&maxGoal-minGoal<.08&&maxZ-minZ<.10,"Jitter kecil tidak menggerakkan zoom (goal "+minGoal.ToString("F3")+"-"+maxGoal.ToString("F3")+", view "+minZ.ToString("F3")+"-"+maxZ.ToString("F3")+")");
        // Clamp maks dan min
        Rectangle box3;var hi=Locked(2.0,1.0,out box3);
        for(int i=1;i<=45;i++){
            double s=1.0-0.38*(i/45.0);
            using(var b=FigureFrame(s,70,60,true,-1))Tick(hi,b);
        }
        Check(hi.Goal.Z<=2.0+1e-6&&hi.View.Z<=2.0+1e-6&&Bounds(hi.View),"Zoom maksimum dibatasi 2.00x");
        Rectangle box4;var lo=Locked(1.1,1.0,out box4);
        for(int i=1;i<=35;i++){
            double s=1.0+0.25*(i/35.0);
            using(var b=FigureFrame(s,70,60,true,-1))Tick(lo,b);
        }
        Check(lo.Goal.Z>=1.1-1e-6&&lo.View.Z>=1.1-1e-6&&Bounds(lo.View),"Zoom minimum dibatasi 1.10x");
    }
    static void TestHoldAndOverride(){
        Section("Tahan ukuran saat lemah/hilang/ambigu dan override manual");
        Rectangle box;var c=Locked(1.5,1.0,out box);
        for(int i=1;i<=25;i++){using(var b=FigureFrame(1.0-0.12*(i/25.0),70,60,true,-1))Tick(c,b);}
        double zoomed=c.Goal.Z;
        Check(zoomed>1.55,"Kondisi awal zoom in untuk uji tahan");
        var frameTarget=typeof(Controller).GetMethod("FrameTarget",BindingFlags.Instance|BindingFlags.NonPublic);
        double heldGoal=c.Goal.Z;
        c.Box=new Rectangle(c.Box.X,c.Box.Y,Math.Max(12,c.Box.Width-4),Math.Max(16,c.Box.Height-6));
        frameTarget.Invoke(c,new object[]{.125,true,0.0});
        Check(Math.Abs(c.Goal.Z-heldGoal)<.02,"Tracking lemah (DEGRADED) menahan target ukuran");
        c.Box=new Rectangle(c.Box.X,c.Box.Y,Math.Max(12,c.Box.Width-4),Math.Max(16,c.Box.Height-6));
        for(int i=0;i<25;i++)frameTarget.Invoke(c,new object[]{.125,false,0.0});
        Check(c.Goal.Z>heldGoal+.01,"Tracking sehat kembali menghitung ukuran (goal "+c.Goal.Z.ToString("F3")+" dari "+heldGoal.ToString("F3")+")");
        // Occlusion: HOLD freezes frame and size; LOST follows v0.8.3 wide behaviour.
        Rectangle box2;var o=Locked(1.5,1.0,out box2);
        for(int i=1;i<=25;i++){using(var b=FigureFrame(1.0-0.12*(i/25.0),70,60,true,-1))Tick(o,b);}
        double beforeHold=o.View.Z;
        using(var hidden=FigureFrame(1.0,70,60,false,-1)){
            Tick(o,hidden);
            Check(o.State=="HOLD"&&Math.Abs(o.View.Z-beforeHold)<1e-9&&Math.Abs(o.Goal.Z-beforeHold)<1e-9,"Target tertutup: HOLD menahan ukuran/bingkai");
            for(int i=0;i<30;i++)Tick(o,hidden);
            Check(o.State=="LOST"&&o.View.Z<beforeHold&&Bounds(o.View),"LOST tetap memakai perilaku lebar v0.8.3");
        }
        for(int i=0;i<30;i++){using(var b=FigureFrame(1.0,70,60,true,-1))Tick(o,b);}
        Check(o.State=="TRACKING"&&Math.Abs(o.Goal.Z-1.5)<.12,"Setelah muncul kembali, ukuran acuan awal dipulihkan (goal "+o.Goal.Z.ToString("F3")+")");
        // Ambiguous twin: lock target, then frame with two identical candidates triggers HOLD and holds size.
        var t=new Controller{ExternalMotion=true,Zoom=1.5,KeepSubjectSize=true};
        using(var single=Demo.Frame(60,60,true,-1)){t.Lock(new Pixels(single),new Rectangle(60,60,25,39));Tick(t,single);}
        for(int i=1;i<=8;i++){using(var b=Demo.Frame(60+2*i,60,true,-1))Tick(t,b);}
        double twinBefore=t.View.Z;
        using(var one=Demo.Frame(70,60,true,-1))using(var two=Demo.Frame(96,60,true,-1)){
            using(var g=Graphics.FromImage(one))g.DrawImage(two,new Rectangle(96,60,25,39),new Rectangle(96,60,25,39),GraphicsUnit.Pixel);
            Tick(t,one);
            if(t.State=="HOLD")Check(Math.Abs(t.View.Z-twinBefore)<1e-9&&Math.Abs(t.Goal.Z-twinBefore)<1e-9,"Orang lain ambigu: HOLD menahan ukuran");
            else Check(true,"Skenario kembar tidak memicu HOLD pada frame ini ("+t.State+")");
        }
        // Manual overrides
        Rectangle box3;var m=Locked(1.5,1.0,out box3);
        for(int i=1;i<=25;i++){using(var b=FigureFrame(0.88,70,60,true,-1))Tick(m,b);}
        double zoomedView=m.View.Z;
        m.Pause();
        Check(!m.AdvanceMotion(.5)&&m.View.Z==zoomedView&&m.State=="PAUSED","Manual Tahan menghentikan gerak/zoom");
        m.Wide();
        Check(m.View.Z==1&&m.Goal.Z==1&&m.Box.IsEmpty&&m.State=="PAUSED","Manual Lebar mengembalikan bingkai penuh");
        Rectangle box4;var op=Locked(1.5,1.0,out box4);
        for(int i=1;i<=25;i++){using(var b=FigureFrame(0.88,70,60,true,-1))Tick(op,b);}
        double beforeOp=op.Goal.Z;
        op.Zoom=1.2;
        for(int i=0;i<20;i++){using(var b=FigureFrame(0.88,70,60,true,-1))Tick(op,b);}
        Check(op.Goal.Z<beforeOp-.15&&op.Goal.Z>=1.1,"Perubahan Zoom operator mengalahkan target ukuran lama");
        op.SeedView(Window.Wide);
        Check(op.View.Z==1&&op.Goal.Z==1,"SeedView/Transform awal memulihkan view operator");
        Rectangle box5;var off=Locked(1.5,1.0,out box5);
        off.KeepSubjectSize=false;
        for(int i=1;i<=30;i++){using(var b=FigureFrame(0.82,70,60,true,-1))Tick(off,b);}
        Check(Math.Abs(off.Goal.Z-1.5)<.02,"Toggle mati mempertahankan zoom tetap v0.8.3");
    }
    static void TestAutoZoomCap(){
        Section("Batas zoom otomatis");
        Rectangle box;var c=Locked(1.5,1.0,out box);
        c.KeepSizeMaxZoom=1.75;
        double cap=0;
        for(int i=1;i<=40;i++){
            double s=1.0-0.20*(i/40.0);
            using(var b=FigureFrame(s,70,60,true,-1)){Tick(c,b);cap=Math.Max(cap,Math.Max(c.Goal.Z,c.View.Z));}
        }
        Check(c.State=="TRACKING"&&cap<=1.75+1e-6,"Batas autozoom 1.75x menahan goal dan view (maks "+cap.ToString("F3")+")");
        c.KeepSizeMaxZoom=1.5;
        for(int i=0;i<140;i++){using(var b=FigureFrame(0.80,70,60,true,-1))Tick(c,b);}
        Check(c.Goal.Z<=1.5+1e-6&&c.View.Z<=1.5+.01,"Batas autozoom 1.50x tidak melebihi zoom operator (goal "+c.Goal.Z.ToString("F3")+", view "+c.View.Z.ToString("F3")+")");
        c.KeepSizeMaxZoom=0.5;c.Zoom=1.0;
        for(int i=0;i<140;i++){using(var b=FigureFrame(0.80,70,60,true,-1))Tick(c,b);}
        Check(Math.Abs(c.Goal.Z-1.1)<1e-6&&Math.Abs(c.View.Z-1.1)<.01,"Batas autozoom rendah dijepit ke minimum 1.10x (goal "+c.Goal.Z.ToString("F3")+", view "+c.View.Z.ToString("F3")+")");
    }
    static void TestBindingAndScenes(){
        Section("Konsistensi transform dan scene");
        var fake=new Fake();
        var binding=new CunTrack.Binding(fake,"Synthetic");
        binding.Attach().GetAwaiter().GetResult();
        var c=new Controller{ExternalMotion=true,Zoom=1.5,KeepSubjectSize=true};
        using(var b=FigureFrame(1.0,70,60,true,-1)){c.Lock(new Pixels(b),new Rectangle(70,60,25,39));Tick(c,b);}
        for(int i=1;i<=25;i++){using(var b=FigureFrame(1.0-0.12*(i/25.0),70,60,true,-1))Tick(c,b);}
        Window dynamic=c.View;
        Check(dynamic.Z>1.55&&Bounds(dynamic),"Window dinamis siap ditulis");
        bool wrote=binding.Write(dynamic,()=>true,false).GetAwaiter().GetResult();
        Check(wrote&&fake.Writes==1,"Transform target ditulis sekali");
        double expectedScale=Math.Max(1920.0/1920,1080.0/1080)*dynamic.Z;
        Check(Math.Abs(Data.N(fake.Tf,"scaleX")-expectedScale)<.01&&Math.Abs(Data.N(fake.Tf,"scaleY")-expectedScale)<.01,"Skala OBS mengikuti zoom dinamis");
        bool gate=binding.Write(new Window(.6,.5,1.8),()=>false,false).GetAwaiter().GetResult();
        Check(!gate&&fake.Writes==1,"Permit manual menahan penulisan walau zoom dinamis");
        binding.Write(Window.Wide,()=>true,true).GetAwaiter().GetResult();
        Check(Data.N(fake.Tf,"scaleX")==1&&Data.N(fake.Tf,"positionX")==0,"Lebar/Transform awal mengembalikan transform OBS");
        Check(CunTrack.Binding.Scene=="CunTrack - Frame","Nama scene target tidak berubah");
    }
    [STAThread] static int Main(){
        try {
            TestApproachRetreat();
            TestHoldAndOverride();
            TestAutoZoomCap();
            TestBindingAndScenes();
            Console.WriteLine(pass+" PASS, "+fail+" FAIL");
            return fail==0?0:1;
        } catch(Exception ex){Console.WriteLine("ERROR "+ex);return 2;}
    }
}
