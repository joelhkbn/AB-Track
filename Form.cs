using System.Collections.Generic;
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading.Tasks;
using System.Diagnostics;
using System.Windows.Forms;
[assembly:System.Reflection.AssemblyTitle("AB Track")]
[assembly:System.Reflection.AssemblyProduct("AB Track")]
[assembly:System.Reflection.AssemblyDescription("Dibuat oleh Joel Hukubun")]
[assembly:System.Reflection.AssemblyCopyright("Copyright (c) Joel Hukubun")]
[assembly:System.Reflection.AssemblyVersion("0.8.12.0")]
[assembly:System.Reflection.AssemblyFileVersion("0.8.12.0")]
namespace CunTrack {
public static class Theme {
 public static bool Dark=false;
 public static Color Ink{get{return Dark?Color.FromArgb(244,242,252):Color.FromArgb(28,26,43);}}
 public static Color Slate{get{return Dark?Color.FromArgb(190,186,210):Color.FromArgb(108,104,128);}}
 public static Color Muted{get{return Dark?Color.FromArgb(158,154,182):Color.FromArgb(122,118,142);}}
 public static Color Paper{get{return Dark?Color.FromArgb(16,15,24):Color.FromArgb(244,244,249);}}
 public static Color Card{get{return Dark?Color.FromArgb(26,24,39):Color.White;}}
 public static Color CardBorder{get{return Dark?Color.FromArgb(58,53,82):Color.FromArgb(229,227,239);}}
 public static Color RowLine{get{return Dark?Color.FromArgb(50,46,70):Color.FromArgb(236,234,243);}}
 public static Color Line{get{return Dark?Color.FromArgb(54,50,74):Color.FromArgb(231,230,240);}}
 public static Color Purple{get{return Dark?Color.FromArgb(166,134,255):Color.FromArgb(108,75,232);}}
 public static Color PurpleDeep{get{return Dark?Color.FromArgb(190,170,255):Color.FromArgb(90,57,214);}}
 public static Color PurpleSoft{get{return Dark?Color.FromArgb(58,46,94):Color.FromArgb(240,236,255);}}
 public static Color Green{get{return Dark?Color.FromArgb(84,224,170):Color.FromArgb(26,117,88);}}
 public static Color GreenSoft{get{return Dark?Color.FromArgb(28,64,54):Color.FromArgb(233,247,241);}}
 public static Color Amber{get{return Dark?Color.FromArgb(255,196,90):Color.FromArgb(151,83,2);}}
 public static Color AmberSoft{get{return Dark?Color.FromArgb(72,52,24):Color.FromArgb(255,248,236);}}
 public static Color Danger{get{return Dark?Color.FromArgb(255,116,138):Color.FromArgb(186,38,56);}}
 public static Color DangerSoft{get{return Dark?Color.FromArgb(78,32,44):Color.FromArgb(253,240,243);}}
 public static Color NeutralSoft{get{return Dark?Color.FromArgb(46,43,64):Color.FromArgb(243,242,248);}}
 public static Color Field{get{return Dark?Color.FromArgb(21,19,32):Color.White;}}
 public static Color FieldBorder{get{return Dark?Color.FromArgb(72,66,100):Color.FromArgb(221,217,234);}}
 public static Color Header{get{return Dark?Color.FromArgb(22,20,34):Color.White;}}
 public static Color Hover{get{return Dark?Color.FromArgb(48,42,70):Color.FromArgb(244,242,250);}}
 public static Color SegBack{get{return Dark?Color.FromArgb(38,34,55):Color.FromArgb(238,236,246);}}
 public static Color SegBorder{get{return Dark?Color.FromArgb(66,60,92):Color.FromArgb(226,223,238);}}
 public static Color ButtonFace{get{return Dark?Color.FromArgb(36,33,54):Color.White;}}
 public static Color ButtonHover{get{return Dark?Color.FromArgb(48,42,70):Color.FromArgb(249,248,253);}}
 public static Color ButtonDown{get{return Dark?Color.FromArgb(56,48,84):Color.FromArgb(239,237,248);}}
 public static Color ButtonBorder{get{return Dark?Color.FromArgb(68,62,96):Color.FromArgb(221,219,233);}}
 public static Color PillGreenBack{get{return Dark?Color.FromArgb(28,64,54):Color.FromArgb(246,251,249);}}
 public static Color PillGreenBorder{get{return Dark?Color.FromArgb(50,104,86):Color.FromArgb(214,237,226);}}
 public static Color PillGreenFore{get{return Dark?Color.FromArgb(84,224,170):Color.FromArgb(23,110,81);}}
 public static Color PillPurpleBack{get{return Dark?Color.FromArgb(58,46,94):Color.FromArgb(243,238,255);}}
 public static Color PillPurpleBorder{get{return Dark?Color.FromArgb(92,72,140):Color.FromArgb(223,213,255);}}
 public static Color PillPurpleFore{get{return Dark?Color.FromArgb(190,170,255):Color.FromArgb(90,57,214);}}
 public static Color PillGrayBack{get{return Dark?Color.FromArgb(46,43,64):Color.FromArgb(244,244,249);}}
 public static Color PillGrayBorder{get{return Dark?Color.FromArgb(68,62,96):Color.FromArgb(226,224,235);}}
 public static Color PillGrayFore{get{return Dark?Color.FromArgb(190,186,210):Color.FromArgb(94,90,115);}}
 public static Color PillSubFore{get{return Dark?Color.FromArgb(176,170,200):Color.FromArgb(85,115,105);}}
 public static Color SliderTrack{get{return Dark?Color.FromArgb(64,58,88):Color.FromArgb(231,228,241);}}
 public static Color SliderFill{get{return Dark?Color.FromArgb(166,134,255):Color.FromArgb(112,79,236);}}
 public static Color SliderKnob{get{return Dark?Color.FromArgb(244,242,252):Color.White;}}
 public static Color DisabledText{get{return Dark?Color.FromArgb(126,122,150):Color.FromArgb(150,146,166);}}
 public static Color DisabledText2{get{return Dark?Color.FromArgb(134,130,158):Color.FromArgb(155,151,170);}}
 public static Color SubtleText{get{return Dark?Color.FromArgb(190,186,210):Color.FromArgb(94,90,115);}}
 public static Color Halo1{get{return Dark?Color.FromArgb(48,96,58,150):Color.FromArgb(120,236,230,255);}}
 public static Color Halo2{get{return Dark?Color.FromArgb(40,54,36,86):Color.FromArgb(80,233,246,241);}}
}
public sealed class Preview:Panel {
 public Bitmap Pic;public Rectangle Selection{get;set;} public Rectangle Tracking;public Window View=Window.Wide;public bool Drag,Overlay=true,HasWindow=false,SelectionEnabled=true;public bool Degraded=false,Hold=false;Point anchor;public event Action Began,Selected;
 public string StatusText="",StatusNote=""; public Color StatusDotColor=Color.FromArgb(31,167,116);
 public Preview(){Dock=DockStyle.Fill;DoubleBuffered=true;BackColor=Color.FromArgb(25,33,40);Cursor=Cursors.Cross;}
 RectangleF Dest{get{if(Pic==null)return Rectangle.Empty;float s=Math.Min((float)Width/Pic.Width,(float)Height/Pic.Height);return new RectangleF((Width-Pic.Width*s)/2,(Height-Pic.Height*s)/2,Pic.Width*s,Pic.Height*s);}}
 Point ImagePt(Point p){var r=Dest;return new Point(Math.Max(0,Math.Min(Pic.Width-1,(int)((p.X-r.Left)/r.Width*Pic.Width))),Math.Max(0,Math.Min(Pic.Height-1,(int)((p.Y-r.Top)/r.Height*Pic.Height))));}
 Rectangle Normalize(Point a,Point b){return Rectangle.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),Math.Max(a.X,b.X)+1,Math.Max(a.Y,b.Y)+1);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(!SelectionEnabled||e.Button!=MouseButtons.Left||Pic==null||!Dest.Contains(e.Location))return;if(Began!=null)Began();Drag=true;Capture=true;anchor=ImagePt(e.Location);Selection=Rectangle.Empty;Invalidate();}
 protected override void OnMouseMove(MouseEventArgs e){base.OnMouseMove(e);if(Drag&&Pic!=null){Selection=Normalize(anchor,ImagePt(e.Location));Invalidate();}}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);if(!Drag)return;Drag=false;Capture=false;Selection=Normalize(anchor,ImagePt(e.Location));if(Selected!=null)Selected();Invalidate();}
    Bitmap simulation, backdrop;
    // Only synthetic scenery is cached. Camera frames never enter this list.
    readonly System.Collections.Generic.List<Bitmap> stages=new System.Collections.Generic.List<Bitmap>(3);
    void ClearStages() {
        foreach(var b in stages)b.Dispose();
        stages.Clear();
        backdrop=null;
    }
    int actorX, actorY, companion;
    bool onStage;
    internal void DemoPose(Bitmap frame,int x,int y,bool visible,int other) {
        simulation=frame;actorX=x;actorY=y;onStage=visible;companion=other;
    }
    static void Glow(Graphics g,float x,float y,float rx,float ry,Color color) {
        using(var path=new GraphicsPath()) {
            path.AddEllipse(x-rx,y-ry,rx*2,ry*2);
            using(var fill=new PathGradientBrush(path)) {
                fill.CenterColor=color;fill.SurroundColors=new[]{Color.FromArgb(0,color)};
                g.FillPath(fill,path);
            }
        }
    }
    static void Fade(Graphics g,RectangleF r,Color top,Color bottom) {
        using(var b=new LinearGradientBrush(r,top,bottom,90f))g.FillRectangle(b,r);
    }
    void Stage(RectangleF dest) {
        if(backdrop!=null && backdrop.Size==ClientSize)return;
        foreach(var cached in stages) {
            if(cached.Size==ClientSize){backdrop=cached;return;}
        }
        if(stages.Count==3 || Width*Height>2000000)ClearStages();
        backdrop=new Bitmap(Width,Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
        stages.Add(backdrop);
        using(var g=Graphics.FromImage(backdrop)) {
            g.SmoothingMode=SmoothingMode.AntiAlias;
            g.Clear(Color.FromArgb(28,24,44));
            float s=dest.Width/320;
            g.SetClip(new RectangleF(0,dest.Top,Width,dest.Height));
            g.TranslateTransform(dest.Left,dest.Top);g.ScaleTransform(s,s);
            float x=-dest.Left/s, w=Width/s;
            Fade(g,new RectangleF(x,0,w,180),Color.FromArgb(30,27,49),Color.FromArgb(47,34,68));
            Fade(g,new RectangleF(0,0,320,154),Color.FromArgb(29,30,52),Color.FromArgb(51,49,78));
            using(var line=new Pen(Color.FromArgb(82,95,94,142),1.25f)) {
                for(int i=6;i<320;i+=18)g.DrawLine(line,i,0,i,149);
            }
            foreach(float a in new[]{x+w*.069f,x+w*.931f}) {
                Glow(g,a,158,92,132,Color.FromArgb(168,119,74,188));
                Glow(g,a,162,33,93,Color.FromArgb(210,222,139,237));
                Glow(g,a,164,12,72,Color.FromArgb(137,253,176,255));
            }
            Glow(g,158,30,40,47,Color.FromArgb(134,255,150,127));
            Glow(g,158,30,16,28,Color.FromArgb(117,255,186,131));
            using(var b=new SolidBrush(Color.FromArgb(255,229,176))) {
                g.FillRectangle(b,156,14,3.5f,32);g.FillRectangle(b,147,24,22,3.2f);
            }
            Fade(g,new RectangleF(-3,146,326,19),Color.FromArgb(96,66,77),Color.FromArgb(48,35,55));
            Fade(g,new RectangleF(x,164,w,16),Color.FromArgb(65,46,64),Color.FromArgb(33,27,47));
            using(var p=new Pen(Color.FromArgb(216,156,126),1)) {
                g.DrawLine(p,-3,146,323,146);g.DrawLine(p,x,164,x+w,164);
            }
            Glow(g,71,163,80,19,Color.FromArgb(98,242,139,98));
            Glow(g,260,163,69,16,Color.FromArgb(84,242,139,98));
        }
    }
    void PaintDemo(Graphics g,RectangleF r) {
        Stage(r);
        g.Clear(Color.FromArgb(246,246,255));
        var outer=g.Save();
        using(var path=StudioButton.Round(ClientRectangle,Math.Max(5,Math.Min(Width/60,Height/12))))g.SetClip(path);
        g.DrawImageUnscaled(backdrop,0,0);g.Restore(outer);
        var saved=g.Save();g.SetClip(r);g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TranslateTransform(r.Left,r.Top);g.ScaleTransform(r.Width/320,r.Height/180);
        if(companion>=0) {
            g.FillRectangle(Brushes.DarkSlateGray,companion+3,121,8,19);
            g.FillRectangle(Brushes.DarkSlateGray,companion+15,121,8,19);
            g.FillEllipse(Brushes.Bisque,companion+5,69,14,14);
            Fade(g,new RectangleF(companion,83,27,38),Color.FromArgb(178,129,240),Color.FromArgb(139,99,208));
        }
        if(onStage) {
            int x=actorX,y=actorY;
            g.FillRectangle(Brushes.MidnightBlue,x+3,y+39,7,22);g.FillRectangle(Brushes.MidnightBlue,x+15,y+39,7,22);
            g.FillEllipse(Brushes.PeachPuff,x+5,y+1,15,14);
            Fade(g,new RectangleF(x+1,y+16,23,23),Color.FromArgb(0,154,150),Color.FromArgb(3,104,114));
            g.DrawLine(Pens.White,x+3,y+18,x+20,y+33);g.DrawLine(Pens.Gold,x+4,y+31,x+16,y+18);
        }
        // Same foreground and occlusion boundary as Demo.Frame, outside the cached scenery.
        using(var b=new LinearGradientBrush(new Rectangle(132,94,47,44),Color.FromArgb(116,65,59),Color.FromArgb(198,137,91),80f))
            g.FillPolygon(b,new[]{new Point(132,94),new Point(179,94),new Point(175,138),new Point(136,138)});
        Fade(g,new RectangleF(129,90,53,6),Color.FromArgb(238,170,109),Color.FromArgb(139,76,65));
        g.DrawLine(Pens.DarkSlateGray,164,90,161,80);
        g.Restore(saved);
    }

 void PaintStatus(Graphics g) {
  if(Width<120||Height<90)return;
  float sc=Math.Max(0.58f,Math.Min(1.15f,Math.Min(Width/820f,Height/461f)));
  g.SmoothingMode=SmoothingMode.AntiAlias;
  if(!String.IsNullOrEmpty(StatusText)) {
    using(var f=new Font("Segoe UI Semibold",Math.Max(9f,13f*sc),GraphicsUnit.Pixel)) {
      int tw=TextRenderer.MeasureText(StatusText,f,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;
      int ph=Math.Max(24,(int)Math.Round(34*sc)),dot=Math.Max(6,(int)Math.Round(8*sc)),gap=Math.Max(6,(int)Math.Round(9*sc));
      int pw=Math.Max(64,dot+gap+tw+Math.Max(14,(int)Math.Round(16*sc)));
      int px=Math.Max(10,(int)Math.Round(18*sc)),py=Math.Max(10,(int)Math.Round(18*sc));
      var pill=new Rectangle(px,py,Math.Min(pw,Width-px*2),ph);
      using(var path=StudioButton.Round(pill,ph/2))
      using(var b=new SolidBrush(Color.FromArgb(178,16,18,32)))
      using(var p=new Pen(Color.FromArgb(52,255,255,255))){g.FillPath(b,path);g.DrawPath(p,path);}
      int dx=pill.Left+Math.Max(9,(int)Math.Round(13*sc)),dy=pill.Top+(pill.Height-dot)/2;
      using(var db=new SolidBrush(StatusDotColor))g.FillEllipse(db,dx,dy,dot,dot);
      TextRenderer.DrawText(g,StatusText,f,new Rectangle(dx+dot+gap,pill.Top,Math.Max(4,pill.Right-(dx+dot+gap)-10),pill.Height),Color.White,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
    }
  }
  if(!String.IsNullOrEmpty(StatusNote)) {
    float np=Math.Max(9f,11.5f*sc);
    using(var f=new Font("Segoe UI",np,GraphicsUnit.Pixel)) {
      int maxW=Math.Max(80,Width-(int)Math.Round(36*sc));
      int nh=Math.Max(24,(int)Math.Round(30*sc));
      var bar=new Rectangle((int)Math.Round(18*sc),Height-nh-Math.Max(10,(int)Math.Round(16*sc)),Math.Min(maxW,Width-Math.Max(20,(int)Math.Round(36*sc))),nh);
      using(var path=StudioButton.Round(bar,9))
      using(var b=new SolidBrush(Color.FromArgb(184,16,18,32)))
      using(var p=new Pen(Color.FromArgb(48,255,255,255))){g.FillPath(b,path);g.DrawPath(p,path);}
      TextRenderer.DrawText(g,StatusNote,f,new Rectangle(bar.Left+10,bar.Top,Math.Max(10,bar.Width-20),bar.Height),Color.FromArgb(244,243,250),TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
    }
  }
 }
 protected override void OnPaint(PaintEventArgs e){base.OnPaint(e);var g=e.Graphics;if(Pic!=null)PaintCamera(g);PaintStatus(g);}
 void PaintCamera(Graphics g){var r=Dest;g.InterpolationMode=InterpolationMode.HighQualityBilinear;if(Pic==simulation)PaintDemo(g,r);else g.DrawImage(Pic,r);
 if(!Overlay)return;
 float s=r.Width/Pic.Width;
 if(HasWindow) {
    float dx=(float)(View.X-.5/View.Z),dy=(float)(View.Y-.5/View.Z);
    var frame=new RectangleF(r.X+r.Width*dx,r.Y+r.Height*dy,(float)(r.Width/View.Z),(float)(r.Height/View.Z));
    if(View.Z>1.001) {
        using(var outside=new Region(r))
        using(var shade=new SolidBrush(Color.FromArgb(74,5,13,28))) {
            outside.Exclude(frame);
            g.FillRegion(shade,outside);
        }
        using(var p=new Pen(Color.White,1.7f)) {
            p.DashPattern=new[]{4f,3f};
            g.DrawRectangle(p,frame.X+1,frame.Y+1,Math.Max(1,frame.Width-3),Math.Max(1,frame.Height-3));
        }
    }
 }
 if(!Selection.IsEmpty){
    var selection=new RectangleF(r.X+Selection.X*s,r.Y+Selection.Y*s,Selection.Width*s,Selection.Height*s);
    Color accent=Color.FromArgb(255,210,71);
    using(var line=new Pen(accent,1.2f))
    using(var corner=new Pen(accent,3)) {
        g.DrawRectangle(line,selection.X,selection.Y,selection.Width,selection.Height);
        float len=Math.Min(9,Math.Min(selection.Width,selection.Height)/3);
        for(int i=0;i<4;i++) {
            float x=i%2==0?selection.Left:selection.Right, y=i<2?selection.Top:selection.Bottom;
            g.DrawLines(corner,new[]{new PointF(x+(i%2==0?len:-len),y),new PointF(x,y),new PointF(x,y+(i<2?len:-len))});
        }
    }
    return;
 }
 if(Tracking.IsEmpty)return;
 var target=new RectangleF(r.X+Tracking.X*s,r.Y+Tracking.Y*s,Tracking.Width*s,Tracking.Height*s);
 Color outlineColor=Degraded||Hold?Color.FromArgb(255,210,71):Color.FromArgb(71,255,177);
 using(var outline=new Pen(outlineColor,2.1f)) {
    outline.DashPattern=new[]{7f,4f};
    outline.LineJoin=LineJoin.Round;
    g.DrawRectangle(outline,target.X,target.Y,Math.Max(1,target.Width),Math.Max(1,target.Height));
 }
 }
 public void SetImage(Bitmap b){var old=Pic;if(simulation!=b)simulation=null;Pic=b;if(old!=null)old.Dispose();Invalidate();}
 protected override void Dispose(bool d){if(d)ClearStages();if(d&&Pic!=null){Pic.Dispose();Pic=null;}base.Dispose(d);}
}
public sealed partial class AppForm:Form {
 Preview pane=new Preview(); TextBox camera=new TextBox{Width=145,ReadOnly=true},pwd=new TextBox{Width=110,UseSystemPasswordChar=true};NumericUpDown port=new NumericUpDown{Minimum=1,Maximum=65535,Value=4455,Width=72};
 TrackBar zoom=new ZoomBar{Minimum=110,Maximum=200,Value=150,TickFrequency=10,Width=90,Height=22,AutoSize=false,TickStyle=TickStyle.None,BackColor=Color.White};
 ComboBox detail=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=112};
 ZoomBar motionRate=new ZoomBar{Minimum=0,Maximum=2,Value=2,SmallChange=1,LargeChange=1,TickStyle=TickStyle.None,AutoSize=false,BackColor=Color.White};
 ZoomBar sensitivity=new ZoomBar{Minimum=0,Maximum=2,Value=1,SmallChange=1,LargeChange=1,TickStyle=TickStyle.None,AutoSize=false,BackColor=Color.White};
 NumericUpDown hold=new NumericUpDown{Minimum=.75M,Maximum=10M,Value=2.4M,DecimalPlaces=2,Increment=.25M,Width=68};
 Controller tr=new Controller{HoldSeconds=2.4,ExternalMotion=true}; SocketObs socket;Binding bind;bool demoMode=true,busy=false,selecting=false,closing=false;int epoch=0,tick=0;string external="";Timer timer=new Timer{Interval=10}; Stopwatch clock=Stopwatch.StartNew();double last,lastCaptureStarted,nextDetect,nextMotion,lastMotion;readonly List<double> captureTimes=new List<double>(),analysisTimes=new List<double>();public const double AnalysisCapHz=15.0;public double EffectiveCaptureHz{get;private set;} public double EffectiveAnalysisHz{get;private set;} public double LastCaptureMs{get;private set;} public double LastFrameAgeMs{get;private set;} public double LastProcessingMs{get;private set;} public double LastLatencyMs{get;private set;} public int MotionRate{get{return motionRate.Value==0?15:motionRate.Value==1?24:30;}} public double AutoZoomMaxValue{get{return autoZoomValue;}} 
 public AppForm():this(false){}
 public AppForm(bool autostart){
 autostartLaunch=autostart;InitServices();
 BuildStudio();
 camera.Text="Otomatis";detail.Items.AddRange(new object[]{"320 standar","480 detail"});detail.SelectedIndex=0;
 tips.SetToolTip(detail,"320 standar: preview 960 px. 480 detail: preview 1280 px. Maksimal sesuai ukuran sumber.");
 tr.Sensitivity=sensitivity.Value;
 motionRate.ValueChanged+=(o,e)=>{nextMotion=0;lastMotion=0;UpdateTuningLabels();};
 sensitivity.ValueChanged+=(o,e)=>{tr.Sensitivity=sensitivity.Value;UpdateTuningLabels();};
 zoom.ValueChanged+=(o,e)=>{tr.Zoom=zoom.Value/100.0;if(zoomText!=null){zoomText.Text=tr.Zoom.ToString("0.00")+"×";zoomText.Invalidate();}};
 zoomText.Text="1.50×";
 InitUpdateUi();
 pane.Began+=()=>{if(bind==null&&!demoMode)return;epoch++;selecting=true;tr.Pause();external="Gambar dijeda untuk memilih; tekan Kunci pilihan atau Tahan untuk batal.";RefreshUI();};
 pane.Selected+=()=>{RefreshUI();};timer.Tick+=async(o,e)=>await UpdateFrame();timer.Start();
 Shown+=async(o,e)=>{await UpdateFrame();};KeyDown+=(o,e)=>{
  bool onTier=ActiveControl==tierBasic||ActiveControl==tierAdvanced||ActiveControl==tierExpert;
  if(onTier&&(e.KeyCode==Keys.Left||e.KeyCode==Keys.Right)){
    string next=currentTier=="basic"?(e.KeyCode==Keys.Right?"advanced":"expert"):currentTier=="advanced"?(e.KeyCode==Keys.Right?"expert":"basic"):(e.KeyCode==Keys.Right?"basic":"advanced");
    SelectTier(next);(next=="advanced"?tierAdvanced:next=="expert"?tierExpert:tierBasic).Focus();e.SuppressKeyPress=true;return;
  }
  if(e.KeyCode==Keys.Enter&&ActiveControl is Button&&((Button)ActiveControl).Enabled){e.SuppressKeyPress=true;((Button)ActiveControl).PerformClick();return;}
  if(e.KeyCode==Keys.Space){
    if(ActiveControl is Button||ActiveControl is TextBox||ActiveControl is NumericUpDown||ActiveControl is ComboBox||ActiveControl is TrackBar)return;
    e.SuppressKeyPress=true;Pause();return;
  }
  if(e.KeyCode==Keys.Escape){e.SuppressKeyPress=true;Pause();}
};
 FormClosing+=(o,e)=>{closing=true;epoch++;timer.Stop();CleanupUpdates();if(socket!=null){socket.Dispose();socket=null;}};RefreshUI();}
 void RefreshUI(){if(closing)return;ShowStatus();RefreshDiagnostics();SyncTabStops();
 connect.Enabled=bind==null&&!busy;disconnect.Enabled=bind!=null||socket!=null;port.Enabled=pwd.Enabled=detail.Enabled=bind==null&&socket==null;bool capable=demoMode||(bind!=null&&bind.CanTrack);pane.SelectionEnabled=capable;pane.Cursor=capable?Cursors.Cross:Cursors.Default;start.Enabled=capable&&selecting&&!pane.Selection.IsEmpty;
 pause.Enabled=wide.Enabled=capable;restore.Enabled=bind!=null&&bind.CanTrack;pane.View=tr.View;if(demoMode)pane.HasWindow=true;pane.Degraded=tr.State=="DEGRADED";pane.Hold=tr.State=="HOLD";bool targetVisible=tr.State=="TRACKING"||tr.State=="DEGRADED"||tr.State=="HOLD";pane.Tracking=(targetVisible&&pane.Pic!=null)?Project(tr.Box,AnalysisSize(pane.Pic),pane.Pic.Size):Rectangle.Empty;pane.Invalidate();int pacing=tr.MotionPending&&!selecting?10:20;if(timer.Interval!=pacing)timer.Interval=pacing;UpdateCadenceLabel();}
 void Wipe(){pane.HasWindow=false;epoch++;selecting=false;tr=new Controller{Zoom=zoom.Value/100.0,HoldSeconds=(double)hold.Value,Sensitivity=sensitivity.Value,ExternalMotion=true,KeepSubjectSize=appSettings.KeepSubjectSize,KeepSizeMaxZoom=AutoZoomMaxValue,TrackingMode=appSettings.TrackingMode};pane.Selection=Rectangle.Empty;pane.Tracking=Rectangle.Empty;pane.Degraded=false;pane.Hold=false;pane.SetImage(null);last=lastCaptureStarted=nextDetect=nextMotion=lastMotion=0;captureTimes.Clear();analysisTimes.Clear();EffectiveCaptureHz=EffectiveAnalysisHz=0;LastCaptureMs=LastFrameAgeMs=LastProcessingMs=LastLatencyMs=0;UpdateCadenceLabel();}
 void Detach(bool showDemo){Wipe();if(socket!=null){socket.Dispose();socket=null;}bind=null;camera.Text="Otomatis";demoMode=showDemo;external=showDemo?"Simulasi saja. Tarik kotak pada figur baju hijau.":"Terputus. Frame terakhir di OBS tidak diubah.";RefreshUI();}
 public void ExportDemo(string path){timer.Stop();ShowInTaskbar=false;Opacity=0;ClientSize=new Size(900,650);Show();PerformLayout();ArrangeStudio();int x=125,y=67;using(var b=Demo.Frame(x,y,true,230)){tr.Lock(new Pixels(b),new Rectangle(x,y,25,39));for(int i=0;i<16;i++){tr.Tick(new Pixels(b),.125);for(int j=0;j<4;j++)tr.AdvanceMotion(.03125);}pane.SetImage(new Bitmap(b));pane.DemoPose(pane.Pic,x,y,true,230);}external="Contoh sintetis: figur hijau dikunci. Bagian di dalam garis putih yang ditayangkan.";RefreshUI();shell.PerformLayout();using(var shot=new Bitmap(shell.Width,shell.Height)){shell.DrawToBitmap(shot,new Rectangle(0,0,shot.Width,shot.Height));shot.Save(path,System.Drawing.Imaging.ImageFormat.Png);}Hide();}
 Candidate Choose(System.Collections.Generic.List<Candidate> candidates){Candidate suggested=Binding.Obvious(candidates);
 if(suggested!=null)return suggested;if(candidates.Count==0)throw new Exception("Tidak ada sumber kamera/video langsung yang terlihat di scene CunTrack - Frame. Tambahkan kamera yang sudah ada (Add Existing), hidupkan ikon mata, lalu coba lagi.");
 using(var dlg=new Form{Text="Pilih sumber kamera",StartPosition=FormStartPosition.CenterParent,Size=new Size(520,320),Padding=new Padding(16,0,16,0),Icon=Icon,MinimumSize=new Size(470,280),BackColor=Paper,ForeColor=Ink,Font=Font,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false}){
 var list=new ListBox{Dock=DockStyle.Fill,AccessibleName="Sumber OBS",DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=36,HorizontalScrollbar=true,BorderStyle=BorderStyle.None,IntegralHeight=false,BackColor=Theme.Field,ForeColor=Theme.Ink};list.Font=Font;list.DrawItem+=DrawCamera;
 foreach(var c in candidates) {
    list.Items.Add(c);
    list.HorizontalExtent=Math.Max(list.HorizontalExtent,TextRenderer.MeasureText(c.ToString(),list.Font).Width+24);
 }
 var note=Caption("prompt","Pilih kamera pembicara. Pastikan yang dipilih adalah sumber video kamera, bukan layar ayat.",10,true); note.Dock=DockStyle.Top;note.Height=64;note.Padding=new Padding(0,4,0,4);
 var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=58,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(0,8,0,8),BackColor=Theme.Paper};var ok=ButtonFor("choose","Pilih sumber",null,true,"");ok.Enabled=false;ok.Size=new Size(124,36);ok.DialogResult=DialogResult.OK;var cancel=ButtonFor("cancel","Batal",null,false,"");cancel.Size=new Size(88,36);cancel.DialogResult=DialogResult.Cancel;buttons.Controls.Add(ok);buttons.Controls.Add(cancel);dlg.AcceptButton=ok;dlg.CancelButton=cancel;list.SelectedIndexChanged+=(o,e)=>ok.Enabled=list.SelectedIndex>=0;dlg.Controls.Add(list);dlg.Controls.Add(buttons);dlg.Controls.Add(note);list.SelectedIndex=-1;
 return dlg.ShowDialog(this)==DialogResult.OK?(Candidate)list.SelectedItem:null;}}
 async void ConnectNow(){if(busy||socket!=null)return;Detach(false);busy=true;int g=epoch;var s=new SocketObs();socket=s;string pass=pwd.Text;pwd.Clear();external="Menghubungkan ke komputer ini…";RefreshUI();
 try{await s.Open((int)port.Value,pass);pass=null;if(g!=epoch||closing)return;external="Login berhasil. Mencari sumber kamera di CunTrack - Frame...";RefreshUI();
 var choices=await Binding.Discover(s);if(g!=epoch||closing)return;var choice=Choose(choices);if(choice==null){Detach(false);external="Pilihan sumber dibatalkan. Tidak ada perubahan OBS.";return;}
 var b=new Binding(s,choice){PreviewWidth=detail.SelectedIndex==1?1280:960};await b.Attach();if(g!=epoch||closing)return;
 using(var first=await b.Frame()){if(g!=epoch||closing)return;pane.SetImage(new Bitmap(first));}
 bind=b;tr.SeedView(b.InitialView());camera.Text=choice.Name;external=b.CanTrack?"OBS "+s.ServerVersion+" / "+choice.Name+" terhubung. Tarik kotak di pembicara untuk mulai.":"Gambar tersedia; tracking belum aktif. Rasio "+b.SW+"x"+b.SH+" vs kanvas "+b.CW+"x"+b.CH+" berbeda. Samakan rasio kamera dan kanvas di OBS."; }
 catch(Exception ex){if(g==epoch&&!closing){bool authed=s.Phase=="TERSAMBUNG";Detach(false);external=(authed?"Login berhasil; scene/sumber perlu diperiksa: ":"Tidak tersambung: ")+ex.Message;RefreshUI();ShowNotice("AB Track "+AppInfo.Version+" — bantuan koneksi",external);}}finally{busy=false;RefreshUI();}}
 void Pause(){epoch++;selecting=false;pane.Selection=Rectangle.Empty;tr.Pause();external="Frame ditahan. Pilih kotak baru untuk lanjut.";AddDebugLog("Frame ditahan manual.");RefreshUI();}
 // Use one OBS screenshot for the display and the matching analysis, so selection never trails the preview.
 Size AnalysisSize(Bitmap frame) {
    if(bind==null)return frame.Size;
    int width=Math.Min(frame.Width,detail.SelectedIndex==1?480:320);
    return new Size(width,(int)Math.Round(frame.Height*(double)width/frame.Width));
 }
 static Rectangle Project(Rectangle box,Size from,Size to) {
    if(box.IsEmpty || from==to)return box;
    double sx=to.Width/(double)from.Width, sy=to.Height/(double)from.Height;
    return Rectangle.FromLTRB((int)Math.Round(box.Left*sx),(int)Math.Round(box.Top*sy),
        (int)Math.Round(box.Right*sx),(int)Math.Round(box.Bottom*sy));
 }
 Pixels Analyze(Bitmap frame) {
    Size size=AnalysisSize(frame);
    if(size==frame.Size)return new Pixels(frame);
    using(var reduced=new Bitmap(size.Width,size.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb)){
        using(var g=Graphics.FromImage(reduced)){
            g.InterpolationMode=InterpolationMode.HighQualityBilinear;
            g.PixelOffsetMode=PixelOffsetMode.Half;
            g.DrawImage(frame,new Rectangle(Point.Empty,size),0,0,frame.Width,frame.Height,GraphicsUnit.Pixel);
        }
        return new Pixels(reduced);
    }
 }

 void Lock(){if(!selecting||pane.Pic==null||(bind!=null&&!bind.CanTrack))return;try{if(bind!=null)tr.SeedView(bind.CurrentView());tr.Lock(Analyze(pane.Pic),Project(pane.Selection,pane.Pic.Size,AnalysisSize(pane.Pic)));pane.HasWindow=true;pane.Selection=Rectangle.Empty;external="";AddDebugLog("Kunci pilihan diterapkan.");selecting=false;last=clock.Elapsed.TotalSeconds;nextDetect=last;nextMotion=last;lastMotion=0;}catch(Exception e){external=e.Message;}RefreshUI();}
 async void Manual(bool original){if((bind==null&&!demoMode)||closing)return;Pause();int g=epoch;external="Menunggu perubahan…";RefreshUI();
 while(busy&&!closing&&g==epoch)await Task.Delay(15);if(closing||g!=epoch)return;busy=true;try{if(bind!=null)await bind.Write(Window.Wide,()=>!closing&&epoch==g,original);if(g==epoch){tr.Wide();if(original&&bind!=null)tr.SeedView(bind.InitialView());pane.HasWindow=!original;external=original?"Transform sebelum hubung dipulihkan.":"Frame lebar; tracking mati.";AddDebugLog(original?"Transform awal dipulihkan.":"Frame lebar; tracking mati.");}}
 catch(Exception e){if(g==epoch&&!closing){if(bind!=null&&bind.Disowned){tr.Pause();pane.HasWindow=false;external=e.Message+" Preview mentah tetap berjalan.";}else{var still=pane.Pic!=null?new Bitmap(pane.Pic):null;Detach(false);if(still!=null)pane.SetImage(still);external="Gambar terakhir (bukan live): "+e.Message;}}}finally{busy=false;RefreshUI();}}
 public static double MotionStepDt(double elapsed,double period){return Math.Min(Math.Max(.003,elapsed),period*1.35);}
 public static double NextDeadline(double deadline,double now,double period){if(deadline<=0||now-deadline>period*3)return now+period;return deadline+(Math.Floor(Math.Max(0,now-deadline)/period)+1)*period;}
 bool PermitMotion(int g){return !closing&&g==epoch&&tr.Armed&&tr.State!="HOLD"&&!selecting;} bool FreshForMotion(int g){return PermitMotion(g)&&lastCaptureStarted>0&&clock.Elapsed.TotalSeconds-lastCaptureStarted<=.45;}
 async Task MoveFrame(int g,double now){if(!PermitMotion(g)||!tr.MotionPending)return;double period=1.0/MotionRate;if(nextMotion>now||(lastMotion>0&&now-lastMotion<period*.70))return;
  if(!FreshForMotion(g)){lastMotion=0;nextMotion=0;return;}
  double elapsed=lastMotion>0?Math.Max(.003,now-lastMotion):period;lastMotion=now;nextMotion=NextDeadline(nextMotion,now,period);
  bool moved=tr.AdvanceMotion(MotionStepDt(elapsed,period));if(moved&&bind!=null&&bind.NeedsWrite(tr.View)&&PermitMotion(g)){var active=bind;bool wrote=await active.Write(tr.View,()=>FreshForMotion(g),false);if(g==epoch){if(!wrote){tr.SeedView(active.CurrentView());nextDetect=0;nextMotion=lastMotion=0;}else nextMotion=Math.Max(nextMotion,clock.Elapsed.TotalSeconds+period*.48);} }
 }

 void RecordCapture(double t){captureTimes.Add(t);TrimTimes(captureTimes,t);EffectiveCaptureHz=RateHz(captureTimes);}
 void RecordAnalysis(double t){analysisTimes.Add(t);TrimTimes(analysisTimes,t);EffectiveAnalysisHz=RateHz(analysisTimes);}
 static void TrimTimes(List<double> times,double now){int drop=0;while(drop<times.Count&&(now-times[drop]>3.0||times.Count-drop>120))drop++;if(drop>0)times.RemoveRange(0,drop);}
 static double RateHz(List<double> times){if(times.Count<2)return 0;double span=times[times.Count-1]-times[0];return span>0.05?(times.Count-1)/span:0;}
 void UpdateCadenceLabel(){if(optInfo==null||optInfo.IsDisposed)return;string txt=EffectiveAnalysisHz>0?"Analisis cap "+AnalysisCapHz.ToString("0",Inv)+" Hz · aktual "+EffectiveAnalysisHz.ToString("0.0",Inv)+" Hz · frame tetap":"Analisis cap "+AnalysisCapHz.ToString("0",Inv)+" Hz · frame tetap";if(optInfo.Text!=txt){optInfo.Text=txt;optInfo.Invalidate();}}
 async Task UpdateFrame(){if(closing||busy||selecting||(!demoMode&&bind==null))return;double first=clock.Elapsed.TotalSeconds;bool detectDue=nextDetect<=first;
  if(!detectDue&&(!tr.MotionPending||nextMotion>first||lastCaptureStarted<=0||first-lastCaptureStarted>.45))return;busy=true;int g=epoch;Bitmap b=null;
  try{
   // Prioritize a due move while analysis is still fresh, then do at most one analysis. Never queue parallel RPCs.
   if(tr.MotionPending&&lastCaptureStarted>0&&first-lastCaptureStarted<=.32)await MoveFrame(g,first);
   if(closing||g!=epoch)return;double start=clock.Elapsed.TotalSeconds;
   if(nextDetect<=start){
    nextDetect=NextDeadline(nextDetect,start,1.0/AnalysisCapHz);lastCaptureStarted=start;double capStart=clock.Elapsed.TotalSeconds;
    if(demoMode){tick++;int n=tick%300;int x=(int)(135+88*Math.Sin(tick*.026));int y=(int)(61+8*Math.Sin(tick*.017));b=Demo.Frame(x,y,n<235||n>249,290-(tick*2%285));pane.DemoPose(b,x,y,n<235||n>249,290-(tick*2%285));}else{b=await bind.Frame();}
    if(closing||g!=epoch)return;double captured=clock.Elapsed.TotalSeconds;LastCaptureMs=(captured-capStart)*1000.0;RecordCapture(captured);
    double now=clock.Elapsed.TotalSeconds,dt=last>0?Math.Max(.001,now-last):.125;last=now;bool old=tr.MotionPending;
    if(tr.Armed){if(dt>1.6){tr.Pause();external="Preview tersendat. Frame ditahan; pilih ulang.";}else{double procStart=clock.Elapsed.TotalSeconds;LastFrameAgeMs=Math.Max(0,(procStart-captured)*1000.0);tr.Tick(Analyze(b),dt);double procEnd=clock.Elapsed.TotalSeconds;LastProcessingMs=(procEnd-procStart)*1000.0;LastLatencyMs=(procEnd-capStart)*1000.0;RecordAnalysis(procEnd);}}
    pane.SetImage(b);b=null;if(!old&&tr.MotionPending){nextMotion=now;lastMotion=0;}
   }
   if(closing||g!=epoch)return;double after=clock.Elapsed.TotalSeconds;if(tr.MotionPending)await MoveFrame(g,after);else{nextMotion=lastMotion=0;}
  }catch(Exception ex){if(g==epoch&&!closing){if(bind!=null&&bind.Disowned){tr.Pause();selecting=false;pane.HasWindow=false;pane.Selection=Rectangle.Empty;external=ex.Message+" Preview mentah tetap berjalan.";}else{var still=pane.Pic!=null?new Bitmap(pane.Pic):null;Detach(false);if(still!=null)pane.SetImage(still);external="Koneksi/kontrol berhenti. Gambar terakhir (bukan live): "+ex.Message;}}}finally{if(b!=null)b.Dispose();busy=false;RefreshUI();}
 }

}
}








