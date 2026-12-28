using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Threading.Tasks;
using CunTrack;
using J=System.Collections.Generic.Dictionary<string,object>;

class WorshipChecks {
    static int failed;
    static void Check(bool ok,string message) {
        Console.WriteLine((ok?"PASS ":"FAIL ")+message);
        if(!ok)failed++;
    }
    static void Person(Graphics g,int cx,int width,int dir,bool singer) { Person(g,cx,width,dir,singer,Color.Teal); }
    static void Person(Graphics g,int cx,int width,int dir,bool singer,Color shirt) {
        var state=g.Save();
        g.TranslateTransform(cx-width*.5f,58);
        g.ScaleTransform(width/34f,1);
        g.FillEllipse(Brushes.Black,7,0,20,20);
        g.FillEllipse(singer?Brushes.Bisque:Brushes.PeachPuff,10+dir*2,4,15,15);
        using(var sb=new SolidBrush(shirt))g.FillRectangle(sb,0,19,34,31);
        g.FillPolygon(Brushes.WhiteSmoke,new[]{new Point(9,19),new Point(17,28),new Point(25,19)});
        g.FillRectangle(Brushes.DarkSlateGray,2,33,30,4);
        g.FillRectangle(Brushes.DarkSlateGray,2,44,30,3);
        g.DrawLine(Pens.Gold,6,24,8,44);
        g.FillRectangle(singer?Brushes.Goldenrod:Brushes.Khaki,23,26,7,5);
        g.Restore(state);
    }
    static Bitmap Scene(int center,int width,int direction,int crowd,bool visible,int decoyCenter=-999,int decoyWidth=34,int decoyDir=0,bool decoySinger=false) {
        using(var raw=new Bitmap(320,180))
        using(var g=Graphics.FromImage(raw))
        using(var stream=new MemoryStream()) {
            g.Clear(Color.FromArgb(31,37,57));
            for(int x=0;x<320;x+=17)g.DrawLine(Pens.DarkSlateGray,x,10,x,155);
            g.FillRectangle(Brushes.SaddleBrown,129,102,62,46);
            if(crowd==1)foreach(int x in new[]{31,118,161,206,295})Person(g,x,34,0,true);
            if(crowd==2)Person(g,center-29,34,0,false);
            if(crowd==3)Person(g,center+31,34,0,false);
            if(decoyCenter>-900)Person(g,decoyCenter,decoyWidth,decoyDir,decoySinger);
            if(visible)Person(g,center,width,direction,false);
            raw.Save(stream,ImageFormat.Jpeg);stream.Position=0;
            using(var b=new Bitmap(stream))return new Bitmap(b);
        }
    }
    static void Walk(int direction,bool turn,bool crowd,int speed=5) {
        var tr=new Controller{ExternalMotion=true};
        int on=0,wrong=0,lag=0;double error=0;
        string name=(crowd?"WL":"Solo")+(turn?" turn":" front")+(direction>0?" right":" left");
        for(int i=0;i<=46;i++){
            int center=160+direction*(Math.Max(0,i-6)*speed-speed*20);
            int width=turn?34-Math.Max(0,Math.Min(15,Math.Min((i-9)*3,(36-i)*3))):34;
            using(var b=Scene(center,width,width<=25?direction:0,crowd?1:0,true)) {
                if(i==0){tr.Lock(new Pixels(b),new Rectangle(center-17,58,34,50));continue;}
                tr.Tick(new Pixels(b),.125);
                for(int k=0;k<4;k++)tr.AdvanceMotion(.03125);
                double dx=tr.Box.X+.5*tr.Box.Width-center;
                if(tr.State=="TRACKING" || tr.State=="DEGRADED"){
                    if(Math.Abs(dx)>9)wrong++;
                    else on++;
                    if(i>18&&i<33){error+=Math.Abs(tr.View.X*320-center);lag++;}
                }
                if(Environment.GetEnvironmentVariable("TRACE_WALK")==name)
                    Console.WriteLine("{0} gt={1}/{2} box={3}/{4} dx={5} {6} score={7:F2} alt={8:F2} col={9:F2}",i,center,width,tr.Box.X,tr.Box.Width,dx,tr.State,tr.Score,tr.AlternateScore,tr.AnchorColor);
            }
        }
        Check(on>=43&&wrong==0&&tr.State=="TRACKING",name+(speed!=5?" speed="+speed:"")+" tracked "+on+"/46 wrong="+wrong+" end="+tr.State);
        if(!crowd&&!turn)Check(lag>=12&&error/lag<7.5,name+" mean pan lag="+(error/Math.Max(1,lag)).ToString("F2")+" px");
    }
    static int TurnWidth(int i){return 34-Math.Max(0,Math.Min(15,Math.Min((i-9)*3,(36-i)*3)));}
    static void StationaryTurn() {
        var tr=new Controller{ExternalMotion=true};
        int on=0,wrong=0;
        for(int i=0;i<=46;i++){
            int center=160,width=TurnWidth(i);
            using(var b=Scene(center,width,width<=25?1:0,1,true)){
                if(i==0){tr.Lock(new Pixels(b),new Rectangle(center-17,58,34,50));continue;}
                tr.Tick(new Pixels(b),.125);
                for(int k=0;k<4;k++)tr.AdvanceMotion(.03125);
                double dx=tr.Box.X+.5*tr.Box.Width-center;
                if(tr.State=="TRACKING"||tr.State=="DEGRADED"){if(Math.Abs(dx)>9)wrong++;else on++;}
            }
        }
        Check(on>=40&&wrong==0,"stationary turn tracked "+on+"/46 wrong="+wrong+" end="+tr.State);
    }
    static void DecoyPasses() {
        var tr=new Controller{ExternalMotion=true};
        int on=0,wrong=0;
        for(int i=0;i<=46;i++){
            int center=160,decoy=90+i*3;
            using(var b=Scene(center,34,0,1,true,decoy,34,0)){
                if(i==0){tr.Lock(new Pixels(b),new Rectangle(center-17,58,34,50));continue;}
                tr.Tick(new Pixels(b),.125);
                for(int k=0;k<4;k++)tr.AdvanceMotion(.03125);
                double dx=tr.Box.X+.5*tr.Box.Width-center;
                if(tr.State=="TRACKING"||tr.State=="DEGRADED"){if(Math.Abs(dx)>9)wrong++;else on++;}
            }
        }
        Check(wrong==0 && on>=42 && tr.State=="TRACKING","similar singer passes stationary WL wrong="+wrong+" tracked="+on+"/46 end="+tr.State);
    }
    // WL turns sideways and vanishes directly over a full-width singer in the same outfit.
    static void HiddenAtCrossing(int speed) {
        var tr=new Controller{ExternalMotion=true};
        int tracked=0,wrong=0;
        for(int i=0;i<=46;i++){
            int center=160+(Math.Max(0,i-6)-20)*speed;
            int width=TurnWidth(i);
            using(var b=Scene(center,width,width<=25?1:0,1,i<26,160)){
                if(i==0){tr.Lock(new Pixels(b),new Rectangle(center-17,58,34,50));continue;}
                tr.Tick(new Pixels(b),.125);
                if(tr.State!="TRACKING" && tr.State!="DEGRADED")continue;
                if(i>=26 || Math.Abs(tr.Box.X+tr.Box.Width*.5-center)>9)wrong++;
                else tracked++;
            }
        }
        Check(tracked>=23 && wrong==0 && tr.State=="LOST","hidden WL over singer speed="+speed+
            " tracked="+tracked+"/25 wrong="+wrong+" end="+tr.State);
    }
    static void DecoyCrosses() {
        var tr=new Controller{ExternalMotion=true};
        int on=0,wrong=0;
        for(int i=0;i<=46;i++){
            int center=160+(Math.Max(0,i-6)*4-4*20),decoy=300-i*4;
            using(var b=Scene(center,34,0,1,true,decoy,34,0)){
                if(i==0){tr.Lock(new Pixels(b),new Rectangle(center-17,58,34,50));continue;}
                tr.Tick(new Pixels(b),.125);
                for(int k=0;k<4;k++)tr.AdvanceMotion(.03125);
                double dx=tr.Box.X+.5*tr.Box.Width-center;
                if(tr.State=="TRACKING"||tr.State=="DEGRADED"){if(Math.Abs(dx)>9)wrong++;else on++;}
            }
        }
        Check(wrong==0,"similar singer crosses walking WL wrong="+wrong+" tracked="+on+"/46 end="+tr.State);
    }
    static void DecoyAhead(int speed,int gap) {
        var tr=new Controller{ExternalMotion=true};
        int on=0,wrong=0;
        for(int i=0;i<=46;i++){
            int center=160+(Math.Max(0,i-6)*speed-speed*20),width=TurnWidth(i),decoy=center+gap;
            using(var b=Scene(center,width,width<=25?1:0,1,true,decoy,width,width<=25?1:0)){
                if(i==0){tr.Lock(new Pixels(b),new Rectangle(center-17,58,34,50));continue;}
                tr.Tick(new Pixels(b),.125);
                for(int k=0;k<4;k++)tr.AdvanceMotion(.03125);
                double dx=tr.Box.X+.5*tr.Box.Width-center;
                if(tr.State=="TRACKING"||tr.State=="DEGRADED"){if(Math.Abs(dx)>9)wrong++;else on++;}
            }
        }
        Check(on>=40&&wrong==0&&tr.State=="TRACKING","similar singer ahead gap="+gap+" speed="+speed+" tracked "+on+"/46 wrong="+wrong+" end="+tr.State);
    }
    static void DemoPulpit() {
        var tr=new Controller{ExternalMotion=true};
        int on=0,wrong=0;bool cut=false,recovered=false;
        for(int tick=60;tick<=360;tick++){
            int n=tick%300;
            int x=(int)(135+88*Math.Sin(tick*.026));
            int y=(int)(61+8*Math.Sin(tick*.017));
            bool vis=n<235||n>249;
            int other=290-(tick*2%285);
            using(var b=Demo.Frame(x,y,vis,other)){
                if(tick==60){tr.Lock(new Pixels(b),new Rectangle(x,y,25,39));continue;}
                if(tick==115){var c=b.GetPixel(x+12,y+30);cut=c.R>c.B+20&&c.G<120;}
                tr.Tick(new Pixels(b),.125);
                for(int k=0;k<4;k++)tr.AdvanceMotion(.03125);
                double dx=tr.Box.X+.5*tr.Box.Width-(x+12.5);
                bool live=tr.State=="TRACKING"||tr.State=="DEGRADED";
                if(live){if(Math.Abs(dx)>9)wrong++;else on++;}
                if(tick==260&&tr.State=="TRACKING"&&Math.Abs(dx)<=9)recovered=true;
            }
        }
        Check(cut,"demo pulpit cuts off the WL lower body");
        Check(wrong==0&&on>=284&&recovered&&tr.State=="TRACKING","demo WL behind pulpit and after hiding tracked "+on+"/285 wrong="+wrong+" end="+tr.State);
    }
    static void DemoReappear() {
        foreach(double hold in new[]{1.5,2.4}) {
            var tr=new Controller{ExternalMotion=true,HoldSeconds=hold};
            string before="";bool relocked=false;
            for(int tick=60;tick<=251;tick++){
                int n=tick%300;
                int x=(int)(135+88*Math.Sin(tick*.026));
                int y=(int)(61+8*Math.Sin(tick*.017));
                bool vis=n<235||n>249;
                int other=290-(tick*2%285);
                using(var b=Demo.Frame(x,y,vis,other)){
                    if(tick==60){tr.Lock(new Pixels(b),new Rectangle(x,y,25,39));continue;}
                    tr.Tick(new Pixels(b),.125);
                    if(tick==249)before=tr.State;
                    if(tick==251)relocked=tr.State=="TRACKING"&&tr.Info=="Target yang sama muncul lagi."&&Math.Abs(tr.Box.X+tr.Box.Width*.5-(x+12.5))<=9;
                }
            }
            Check(before==(hold>2.1?"HOLD":"LOST")&&relocked,"demo WL behind pulpit re-locked on first frame after reappearing hold="+hold+" before="+before+" end="+tr.State);
        }
    }
    static void DemoPurpleCrossing() {
        foreach(int lockTick in new[]{10,200}) {
            var tr=new Controller{ExternalMotion=true};
            int relock=-1;bool held=false,relockInfo=false;int wrong=0,on=0;
            for(int tick=lockTick;tick<=lockTick+50;tick++){
                int n=tick%300;
                int x=(int)(135+88*Math.Sin(tick*.026));
                int y=(int)(61+8*Math.Sin(tick*.017));
                bool vis=n<235||n>249;
                int other=290-(tick*2%285);
                using(var b=Demo.Frame(x,y,vis,other)){
                    if(tick==lockTick){tr.Lock(new Pixels(b),new Rectangle(other,69,27,52));continue;}
                    tr.Tick(new Pixels(b),.125);
                    for(int k=0;k<4;k++)tr.AdvanceMotion(.03125);
                    double dx=tr.Box.X+.5*tr.Box.Width-(other+13.5);
                    bool live=tr.State=="TRACKING"||tr.State=="DEGRADED";
                    if(tr.State=="HOLD"||tr.State=="LOST")held=true;
                    if(live){if(Math.Abs(dx)>9)wrong++;else on++;}
                    if(held&&relock<0&&tr.State=="TRACKING"&&Math.Abs(dx)<=9){relock=tick;relockInfo=tr.Info=="Target yang sama muncul lagi.";}
                }
            }
            int full=lockTick==10?48:235;
            Check(held&&relock>=full&&relock<=full+2&&relockInfo&&wrong==0&&on>=38&&tr.State=="TRACKING"&&tr.Box.Width==27,
                "demo purple figure re-locked after WL crossing lock="+lockTick+" relock="+relock+" tracked="+on+"/50 wrong="+wrong+" end="+tr.State);
        }
    }
    static void DemoPulpitLockEdges() {
        foreach(int lockTick in new[]{0,10,100,115,130,234}) {
            var tr=new Controller{ExternalMotion=true};
            int on=0,wrong=0,visible=0;bool candidate=false,relocked=false,crossed=true,ambiguous=false;
            for(int tick=lockTick;tick<=330;tick++){
                int n=tick%300;
                int x=(int)(135+88*Math.Sin(tick*.026));
                int y=(int)(61+8*Math.Sin(tick*.017));
                bool vis=n<235||n>249;
                int other=290-(tick*2%285);
                using(var b=Demo.Frame(x,y,vis,other)){
                    if(tick==lockTick){tr.Lock(new Pixels(b),new Rectangle(x,y,25,39));continue;}
                    tr.Tick(new Pixels(b),.125);
                    double dx=tr.Box.X+.5*tr.Box.Width-(x+12.5);
                    bool live=tr.State=="TRACKING"||tr.State=="DEGRADED";
                    if(tr.Info.Contains("dua target mirip"))ambiguous=true;
                    if(tick==250)candidate=tr.State=="HOLD"&&tr.Score>=.75&&tr.Info.Contains("1/2");
                    if(tick==251)relocked=tr.State=="TRACKING"&&tr.Info=="Target yang sama muncul lagi."&&Math.Abs(dx)<=9;
                    if(tick>=305&&tick<=320&&vis&&(!live||Math.Abs(dx)>9))crossed=false;
                    if(vis){visible++;if(live){if(Math.Abs(dx)>9)wrong++;else on++;}}
                }
            }
            Check(candidate&&relocked&&crossed&&!ambiguous&&wrong==0&&on>=visible-1&&tr.State=="TRACKING",
                "demo lock tick "+lockTick+" behind pulpit re-locks at 251 and crosses purple tracked "+on+"/"+visible+" wrong="+wrong+" end="+tr.State);
        }
    }
    static void ReappearOtherSide() {
        var tr=new Controller{ExternalMotion=true};
        using(var b=Scene(160,34,0,0,true)) tr.Lock(new Pixels(b),new Rectangle(143,58,34,50));
        for(int i=0;i<5;i++)using(var b=Scene(160,34,0,0,true)) tr.Tick(new Pixels(b),.125);
        for(int i=0;i<25;i++)using(var b=Scene(160,34,0,0,false)) tr.Tick(new Pixels(b),.125);
        bool lost=tr.State=="LOST";
        int on=0;
        for(int i=0;i<12;i++)using(var b=Scene(40,34,0,0,true)){
            tr.Tick(new Pixels(b),.125);
            double dx=tr.Box.X+.5*tr.Box.Width-40;
            if(tr.State=="TRACKING"&&Math.Abs(dx)<=9)on++;
        }
        Check(lost&&on>=11,"same person reappearing from the other side is re-tracked tracked="+on+"/12 end="+tr.State);
    }
    static void LongHold() {
        var tr=new Controller{ExternalMotion=true,HoldSeconds=6};
        using(var b=Scene(120,34,0,0,true)) tr.Lock(new Pixels(b),new Rectangle(103,58,34,50));
        for(int i=0;i<5;i++)using(var b=Scene(120,34,0,0,true)) tr.Tick(new Pixels(b),.125);
        for(int i=0;i<32;i++)using(var b=Scene(120,34,0,0,false)) tr.Tick(new Pixels(b),.125);
        bool held=tr.State=="HOLD";
        for(int i=0;i<8;i++)using(var b=Scene(120,34,0,0,true)) tr.Tick(new Pixels(b),.125);
        Check(held&&tr.State=="TRACKING","hold above 3s stays HOLD at 4s and recovers");
        var late=new Controller{ExternalMotion=true,HoldSeconds=6};
        using(var b=Scene(120,34,0,0,true)) late.Lock(new Pixels(b),new Rectangle(103,58,34,50));
        for(int i=0;i<5;i++)using(var b=Scene(120,34,0,0,true)) late.Tick(new Pixels(b),.125);
        for(int i=0;i<56;i++)using(var b=Scene(120,34,0,0,false)) late.Tick(new Pixels(b),.125);
        Check(late.State=="LOST","hold above 3s still latches LOST after 7s");
    }
    static void Safety() {
        var c=new Controller{ExternalMotion=true};
        using(var b=Scene(120,34,0,0,true)) c.Lock(new Pixels(b),new Rectangle(103,58,34,50));
        for(int i=0;i<8;i++)using(var b=Scene(120,34,0,0,true))c.Tick(new Pixels(b),.125);
        double targetY=83/180.0+.105/1.5;
        Check(Math.Abs(c.Goal.Y-targetY)<.004,"framing 5% lower, y="+c.Goal.Y.ToString("F3"));
        using(var b=Scene(120,34,0,3,false))c.Tick(new Pixels(b),.125);
        Check(c.State=="HOLD","no jump to similar person 31px away when speaker disappears");
        for(int i=0;i<23;i++)using(var b=Scene(120,34,0,3,false))c.Tick(new Pixels(b),.125);
        Check(c.State=="TRACKING"&&Math.Abs(c.Box.X+c.Box.Width*.5-151)<4,"identical appearance is re-tracked after confirmation");
    }
    static void DemoPurpleManyTicks() {
        foreach(int lockTick in new[]{0,20,60,150,250,300}) {
            int end=lockTick+(lockTick==60?180:lockTick==150?110:lockTick>=250?180:100);
            var tr=new Controller{ExternalMotion=true};
            int clean=0,cleanTracked=0,wrong=0;bool amb=false,wasOccluded=false,recovered=false;int cleanRun=0;
            for(int tick=lockTick;tick<=end;tick++){
                int n=tick%300;
                int x=(int)(135+88*Math.Sin(tick*.026));
                int y=(int)(61+8*Math.Sin(tick*.017));
                bool vis=n<235||n>249;
                int other=290-(tick*2%285);
                using(var b=Demo.Frame(x,y,vis,other)){
                    if(tick==lockTick){tr.Lock(new Pixels(b),new Rectangle(other,69,27,52));continue;}
                    tr.Tick(new Pixels(b),.125);
                    amb|=tr.RequiresSelection;
                    bool live=tr.State=="TRACKING"||tr.State=="DEGRADED";
                    bool wlOverlap=Math.Abs(other+13.5-(x+12.5))<28;
                    bool pulpitOverlap=other+27>129&&other<182;
                    bool isClean=!wlOverlap&&!pulpitOverlap;
                    if(isClean){
                        clean++;
                        double dx=tr.Box.X+tr.Box.Width*.5-(other+13.5);
                        if(live&&Math.Abs(dx)<=9)cleanTracked++;
                        if(live&&Math.Abs(dx)>9)wrong++;
                        if(live)cleanRun++;else cleanRun=0;
                        if(cleanRun>=3&&wasOccluded)recovered=true;
                    } else { if(!live)wasOccluded=true; cleanRun=0; }
                    if(!live)wasOccluded=true;
                }
            }
            Check(wrong==0&&!amb&&recovered&&cleanTracked>=clean-6&&tr.State=="TRACKING",
                "demo purple figure vs WL lock="+lockTick+" tracked="+cleanTracked+"/"+clean+" wrong="+wrong+" ambiguous="+amb+" recovered="+recovered+" end="+tr.State);
        }
    }
    static void DemoWlManyTicks() {
        foreach(int lockTick in new[]{0,20,110,300}) {
            int end=lockTick<235?252:552;
            var tr=new Controller{ExternalMotion=true};
            int clean=0,cleanTracked=0,wrong=0;bool amb=false,relock=false;
            for(int tick=lockTick;tick<=end;tick++){
                int n=tick%300;
                int x=(int)(135+88*Math.Sin(tick*.026));
                int y=(int)(61+8*Math.Sin(tick*.017));
                bool vis=n<235||n>249;
                int other=290-(tick*2%285);
                using(var b=Demo.Frame(x,y,vis,other)){
                    if(tick==lockTick){tr.Lock(new Pixels(b),new Rectangle(x,y,25,39));continue;}
                    tr.Tick(new Pixels(b),.125);
                    amb|=tr.RequiresSelection;
                    bool live=tr.State=="TRACKING"||tr.State=="DEGRADED";
                    bool isClean=vis&&(x>182||x+25<129);
                    if(isClean){
                        clean++;
                        double dx=tr.Box.X+tr.Box.Width*.5-(x+12.5);
                        if(live&&Math.Abs(dx)<=9)cleanTracked++;
                        if(live&&Math.Abs(dx)>9)wrong++;
                    }
                    if(n==251&&tick>lockTick)relock=tr.State=="TRACKING"&&Math.Abs(tr.Box.X+tr.Box.Width*.5-(x+12.5))<=9;
                }
            }
            Check(wrong==0&&!amb&&relock&&cleanTracked>=clean-2,
                "demo WL lock="+lockTick+" re-locked after pulpit tracked="+cleanTracked+"/"+clean+" wrong="+wrong+" ambiguous="+amb+" relock="+relock);
        }
    }
    static void DistantDecoy() {
        var tr=new Controller{ExternalMotion=true};
        using(var b=Scene(160,34,0,0,true))tr.Lock(new Pixels(b),new Rectangle(143,58,34,50));
        for(int i=0;i<6;i++)using(var b=Scene(160,34,0,0,true))tr.Tick(new Pixels(b),.125);
        using(var b=Scene(160,34,0,0,false,185,34,0))tr.Tick(new Pixels(b),.125);
        bool held=tr.State=="HOLD"&&!tr.RequiresSelection&&!tr.Info.Contains("dua target");
        int on=0;
        for(int i=0;i<12;i++)using(var b=Scene(160,34,0,0,true)){
            tr.Tick(new Pixels(b),.125);
            if(tr.State=="TRACKING"&&Math.Abs(tr.Box.X+tr.Box.Width*.5-160)<=9)on++;
        }
        Check(held&&on>=10&&tr.State=="TRACKING"&&!tr.RequiresSelection,
            "distant similar person during occlusion does not latch ambiguity tracked="+on+"/12 end="+tr.State);
    }
    static void FastReappear() {
        var tr=new Controller{ExternalMotion=true};
        int c=40;
        using(var b=Scene(c,34,0,0,true))tr.Lock(new Pixels(b),new Rectangle(c-17,58,34,50));
        for(int i=0;i<5;i++){c+=8;using(var b=Scene(c,34,0,0,true))tr.Tick(new Pixels(b),.125);}
        for(int i=0;i<20;i++){c+=8;using(var b=Scene(c,34,0,0,false))tr.Tick(new Pixels(b),.125);}
        bool lost=tr.State=="LOST";int on=0;
        for(int i=0;i<8;i++){
            c+=8;
            using(var b=Scene(c,34,0,0,true)){
                tr.Tick(new Pixels(b),.125);
                if(tr.State=="TRACKING"&&Math.Abs(tr.Box.X+tr.Box.Width*.5-c)<=9)on++;
            }
        }
        Check(lost&&on>=6&&tr.State=="TRACKING","fast moving target reappearing is re-locked tracked="+on+"/8 end="+tr.State);
    }
    static void QuickTurnBack() {
        var tr=new Controller{ExternalMotion=true};
        bool amb=false;int on=0;
        for(int i=0;i<=40;i++){
            int center=160+(Math.Max(0,i-6)-20)*3;
            int width=TurnWidth(i);
            if(i>=27){center=160+(i-26)*3;width=34;}
            using(var b=Scene(center,width,width<=25?1:0,0,true)){
                if(i==0){tr.Lock(new Pixels(b),new Rectangle(center-17,58,34,50));continue;}
                tr.Tick(new Pixels(b),.125);
                amb|=tr.RequiresSelection;
                if(i>=29&&tr.State=="TRACKING"&&Math.Abs(tr.Box.X+tr.Box.Width*.5-center)<=9)on++;
            }
        }
        Check(on>=11&&!amb&&tr.State=="TRACKING","quick turn back to front re-locks without sticky ambiguity tracked="+on+"/12 end="+tr.State);
    }
    static void SimilarRival() {
        var tr=new Controller{ExternalMotion=true};
        using(var b=Scene(60,34,0,0,true))tr.Lock(new Pixels(b),new Rectangle(43,58,34,50));
        for(int i=0;i<6;i++)using(var b=Scene(60,34,0,0,true))tr.Tick(new Pixels(b),.125);
        for(int i=0;i<25;i++)using(var b=Scene(60,34,0,0,false))tr.Tick(new Pixels(b),.125);
        bool lost=tr.State=="LOST";int on=0;bool amb=false;
        for(int i=0;i<12;i++)using(var b=Scene(60,34,0,0,true,100,34,0,true)){
            tr.Tick(new Pixels(b),.125);
            amb|=tr.RequiresSelection;
            if(tr.State=="TRACKING"&&Math.Abs(tr.Box.X+tr.Box.Width*.5-60)<=9)on++;
        }
        Check(lost&&on>=10&&!amb&&tr.State=="TRACKING",
            "similar singer nearby does not block re-lock tracked="+on+"/12 ambiguous="+amb+" end="+tr.State);
        var twin=new Controller{ExternalMotion=true};
        using(var b=Scene(60,34,0,0,true))twin.Lock(new Pixels(b),new Rectangle(43,58,34,50));
        for(int i=0;i<6;i++)using(var b=Scene(60,34,0,0,true))twin.Tick(new Pixels(b),.125);
        for(int i=0;i<25;i++)using(var b=Scene(60,34,0,0,false))twin.Tick(new Pixels(b),.125);
        bool twinAmb=false;
        for(int i=0;i<12;i++)using(var b=Scene(60,34,0,0,true,100,34,0,false)){
            twin.Tick(new Pixels(b),.125);
            twinAmb|=twin.RequiresSelection;
        }
        Check(twinAmb&&twin.State=="LOST"&&twin.Info.Contains("dua target mirip"),
            "identical twin still requires manual selection end="+twin.State);
        using(var b=Scene(60,34,0,0,true))twin.Lock(new Pixels(b),new Rectangle(43,58,34,50));
        Check(twin.State=="TRACKING"&&!twin.RequiresSelection,"manual lock clears ambiguity");
    }
    static void HoldRange() {
        foreach(double hold in new[]{0.75,10.0}) {
            var tr=new Controller{ExternalMotion=true,HoldSeconds=hold};
            using(var b=Scene(120,34,0,0,true))tr.Lock(new Pixels(b),new Rectangle(103,58,34,50));
            for(int i=0;i<5;i++)using(var b=Scene(120,34,0,0,true))tr.Tick(new Pixels(b),.125);
            int frames=(int)Math.Round(hold/.125);
            bool held=true;
            for(int i=1;i<frames;i++){using(var b=Scene(120,34,0,0,false))tr.Tick(new Pixels(b),.125);held&=tr.State=="HOLD";}
            using(var b=Scene(120,34,0,0,false))tr.Tick(new Pixels(b),.125);
            Check(held&&tr.State=="LOST","hold boundary "+hold.ToString("0.00")+"s stays HOLD for "+(frames-1)+" frames then LOST");
        }
        var clamp=new Controller{ExternalMotion=true,HoldSeconds=0.1};
        using(var b=Scene(120,34,0,0,true))clamp.Lock(new Pixels(b),new Rectangle(103,58,34,50));
        for(int i=0;i<5;i++)using(var b=Scene(120,34,0,0,true))clamp.Tick(new Pixels(b),.125);
        for(int i=0;i<5;i++)using(var b=Scene(120,34,0,0,false))clamp.Tick(new Pixels(b),.125);
        bool low=clamp.State=="HOLD";
        using(var b=Scene(120,34,0,0,false))clamp.Tick(new Pixels(b),.125);
        Check(low&&clamp.State=="LOST","hold below 0.75s clamps to 0.75s");
        var high=new Controller{ExternalMotion=true,HoldSeconds=20};
        using(var b=Scene(120,34,0,0,true))high.Lock(new Pixels(b),new Rectangle(103,58,34,50));
        for(int i=0;i<5;i++)using(var b=Scene(120,34,0,0,true))high.Tick(new Pixels(b),.125);
        for(int i=0;i<79;i++)using(var b=Scene(120,34,0,0,false))high.Tick(new Pixels(b),.125);
        bool still=high.State=="HOLD";
        using(var b=Scene(120,34,0,0,false))high.Tick(new Pixels(b),.125);
        Check(still&&high.State=="LOST","hold above 10s clamps to 10s");
    }
    sealed class Photo:IObs {
        readonly Fake inner=new Fake();
        public int Shots,Quality;
        public void Dispose(){inner.Dispose();}
        public Task<J> Call(string op,J req) {
            if(op!="GetSourceScreenshot")return inner.Call(op,req);
            int w=(int)req["imageWidth"];Shots++;Quality=(int)req["imageCompressionQuality"];
            using(var b=new Bitmap(w,w*9/16))using(var s=new MemoryStream()){
                b.Save(s,ImageFormat.Jpeg);
                return Task.FromResult(Data.Obj("imageData","data:image/jpeg;base64,"+Convert.ToBase64String(s.ToArray())));
            }
        }
    }
    static void SharpPreview() {
        var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        using(var f=new AppForm()) {
            var pane=(Preview)f.Controls.Find("preview",true)[0];
            var detail=(System.Windows.Forms.ComboBox)f.Controls.Find("detail",true)[0];
            var tr=(Controller)typeof(AppForm).GetField("tr",flags).GetValue(f);
            var binding=new Binding(new Photo(),"Synthetic");binding.Attach().GetAwaiter().GetResult();
            typeof(AppForm).GetField("bind",flags).SetValue(f,binding);
            typeof(AppForm).GetField("demoMode",flags).SetValue(f,false);
            foreach(int width in new[]{960,1280}) {
                detail.SelectedIndex=width==960?0:1;
                binding.PreviewWidth=width;
                using(var pic=Demo.Frame(120,60,true,270))pane.SetImage(new Bitmap(pic,width,width*9/16));
                typeof(AppForm).GetField("selecting",flags).SetValue(f,true);
                Rectangle drawn=new Rectangle(120*width/320,60*width/320,26*width/320,40*width/320);
                pane.Selection=drawn;
                typeof(AppForm).GetMethod("Lock",flags).Invoke(f,null);
                Check(tr.State=="TRACKING" && tr.Box.X==(width==960?120:180) && tr.Box.Width==(width==960?26:39),"Preview "+width+" -> analysis");
                Check(pane.Tracking==drawn,"Analysis -> preview "+width);
            }
        }
    }
    static Bitmap RivalScene(bool wlVisible,int rivalX,Color rivalShirt) {
        using(var raw=new Bitmap(320,180))
        using(var g=Graphics.FromImage(raw))
        using(var stream=new MemoryStream()) {
            g.Clear(Color.FromArgb(31,37,57));
            for(int x=0;x<320;x+=17)g.DrawLine(Pens.DarkSlateGray,x,10,x,155);
            g.FillRectangle(Brushes.SaddleBrown,129,102,62,46);
            if(rivalX>-900)Person(g,rivalX,34,0,false,rivalShirt);
            if(wlVisible)Person(g,160,34,0,false);
            raw.Save(stream,ImageFormat.Jpeg);stream.Position=0;
            using(var b=new Bitmap(stream))return new Bitmap(b);
        }
    }
    static void DistantJumpRecovers() {
        var tr=new Controller{ExternalMotion=true};
        using(var b=Scene(160,34,0,0,true)) tr.Lock(new Pixels(b),new Rectangle(143,58,34,50));
        for(int i=0;i<6;i++)using(var b=Scene(160,34,0,0,true)) tr.Tick(new Pixels(b),.125);
        bool falseAmb=false;int on=0;
        for(int i=0;i<5;i++)using(var b=Scene(190,34,0,0,true)) {
            tr.Tick(new Pixels(b),.125);
            if(tr.Info.Contains("dua target mirip")||tr.RequiresSelection)falseAmb=true;
            if(tr.State=="TRACKING"&&Math.Abs(tr.Box.X+tr.Box.Width*.5-190)<=4)on++;
        }
        Check(!falseAmb&&on>=2&&tr.State=="TRACKING","distant jump is not two similar targets and re-locks tracked="+on+"/5 end="+tr.State);
    }
    static void DemoWideSelectionCrossing() {
        var tr=new Controller{ExternalMotion=true};
        bool falseAmb=false;int on=0;
        for(int tick=42;tick<=342;tick++) {
            int n=tick%300;
            int x=(int)(135+88*Math.Sin(tick*.026));
            int y=(int)(61+8*Math.Sin(tick*.017));
            bool vis=n<235||n>249;
            int other=290-(tick*2%285);
            using(var b=Demo.Frame(x,y,vis,other)) {
                if(tick==42){tr.Lock(new Pixels(b),new Rectangle(x,y,40,49));continue;}
                tr.Tick(new Pixels(b),.125);
                if(tr.Info.Contains("dua target mirip")||tr.RequiresSelection)falseAmb=true;
                if(tick>=330&&tr.State=="TRACKING"&&Math.Abs(tr.Box.X+tr.Box.Width*.5-(x+12.5))<=12)on++;
            }
        }
        Check(!falseAmb&&on>=10&&tr.State=="TRACKING","demo wide selection across crossing does not latch ambiguity tracked="+on+"/13 end="+tr.State);
    }
    static void DifferentShirtRival() {
        var tr=new Controller{ExternalMotion=true};
        var rival=Color.FromArgb(0,90,90);
        using(var b=RivalScene(true,-999,rival)) tr.Lock(new Pixels(b),new Rectangle(143,58,34,50));
        for(int i=0;i<6;i++)using(var b=RivalScene(true,-999,rival)) tr.Tick(new Pixels(b),.125);
        using(var b=RivalScene(false,240,rival)) tr.Tick(new Pixels(b),.125);
        bool falseAmb=false;int on=0;
        for(int i=0;i<4;i++)using(var b=RivalScene(true,240,rival)) {
            tr.Tick(new Pixels(b),.125);
            if(tr.Info.Contains("dua target mirip")||tr.RequiresSelection)falseAmb=true;
            if(tr.State=="TRACKING"&&Math.Abs(tr.Box.X+tr.Box.Width*.5-160)<=4)on++;
        }
        Check(!falseAmb&&on>=2&&tr.State=="TRACKING","different-shirt rival does not latch ambiguity tracked="+on+"/4 end="+tr.State);
    }
    static void PhotoCheck() {
        var p=new Photo();var b=new Binding(p,"Synthetic");b.Attach().GetAwaiter().GetResult();
        foreach(int w in new[]{960,1280}){
            b.PreviewWidth=w;
            using(var frame=b.Frame().GetAwaiter().GetResult())
                Check(frame.Width==w&&frame.Height==w*9/16&&p.Quality>=85,"OBS preview "+w+" JPEG "+p.Quality);
        }
        Check(p.Shots==2,"one screenshot per frame");
    }
    [STAThread] public static int Main() {
        PhotoCheck();SharpPreview();Safety();
        DistantJumpRecovers();DemoWideSelectionCrossing();DifferentShirtRival();
        foreach(int dir in new[]{1,-1}) {Walk(dir,false,false); Walk(dir,true,false);Walk(dir,false,true);Walk(dir,true,true);}
        foreach(int speed in new[]{3,4,6}) {Walk(1,true,true,speed);Walk(-1,true,true,speed);}
        StationaryTurn();DecoyPasses();DecoyCrosses();
        for(int speed=3;speed<=6;speed++)HiddenAtCrossing(speed);
        DemoPulpit();
        DemoReappear();
        DemoPurpleCrossing();
        DemoPulpitLockEdges();
        ReappearOtherSide();
        LongHold();
        DemoPurpleManyTicks();
        DemoWlManyTicks();
        DistantDecoy();
        FastReappear();
        QuickTurnBack();
        SimilarRival();
        HoldRange();
        foreach(int speed in new[]{3,4,5,6}) {DecoyAhead(speed,34);DecoyAhead(speed,40);}
        return failed==0?0:1;
    }
}
