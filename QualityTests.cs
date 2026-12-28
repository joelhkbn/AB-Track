using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using System.IO;
using System.Text;
namespace CunTrack {
public static class QualityFixtures {
 public sealed class Sample:IDisposable {public Bitmap Image;public Rectangle Target,Other;public bool Visible;public void Dispose(){Image.Dispose();}}
 static Rectangle Rect(int cx,int cy,double scale){int w=(int)Math.Round(34*scale),h=(int)Math.Round(50*scale);return new Rectangle(cx-w/2,cy-h/2,w,h);}
 static void Figure(Graphics g,Rectangle r,int style,double turn){if(r.IsEmpty)return;var save=g.Save();g.TranslateTransform(r.X,r.Y);g.ScaleTransform(r.Width/34f,r.Height/50f);
  var shirt=style==0?Color.FromArgb(26,106,125):style==1?Color.FromArgb(45,99,119):Color.FromArgb(92,57,122);
  using(var baseBrush=new SolidBrush(shirt))using(var dark=new SolidBrush(Color.FromArgb(shirt.R*2/3,shirt.G*2/3,shirt.B*2/3)))using(var bright=new SolidBrush(Color.FromArgb(Math.Min(shirt.R+38,255),Math.Min(shirt.G+38,255),Math.Min(shirt.B+38,255)))){
   float hx=(float)(17+3*turn);g.FillEllipse(Brushes.DarkSlateGray,hx-9,0,18,20);using(var skin=new SolidBrush(style==1?Color.FromArgb(182,126,94):Color.FromArgb(209,158,116)))g.FillEllipse(skin,hx-7.8f,3,15.6f,16.4f);g.FillEllipse(Brushes.Black,hx+(float)(turn*2)-3,9,1.7f,1.3f);g.FillEllipse(Brushes.Black,hx+(float)(turn*2)+2,9,1.7f,1.3f);g.FillRectangle(Brushes.SaddleBrown,hx-2,15,5,5);
   g.FillPolygon(baseBrush,new[]{new PointF(7,17),new PointF(27,17),new PointF(33,28),new PointF(29,50),new PointF(5,50),new PointF(1,28)});
   g.FillPolygon(dark,new[]{new PointF(0,28),new PointF(8,24),new PointF(8,44),new PointF(3,47)});g.FillPolygon(bright,new[]{new PointF(26,21),new PointF(33,28),new PointF(29,44),new PointF(25,42)});
   using(var pen=new Pen(style==1?Color.FromArgb(230,205,130):Color.FromArgb(200,230,220),1.2f)){for(int y=24;y<48;y+=7)g.DrawLine(pen,8,y,26,y+3*(float)turn);}
   g.FillPolygon(Brushes.Gainsboro,new[]{new PointF(hx-5,17),new PointF(hx+5,17),new PointF(hx,24)});g.FillRectangle(style==1?Brushes.DarkSlateBlue:Brushes.Goldenrod,hx-1.4f,23,3,16);
   g.DrawLine(Pens.DarkSlateGray,(float)(8+turn*3),44,12,49);g.DrawLine(Pens.DarkSlateGray,23,43,25,49);
  }g.Restore(save);}
 public static Sample Make(string scenario,int k){
  int cx=90,cy=91,ox=250,oy=92;double scale=1,turn=0,gain=1,offset=0;bool visible=true;int otherStyle=2;bool partial=false;int maskMode=0;
  if(scenario=="motion"){cx=(int)(135+63*Math.Sin(k*.044-0.79));cy=89+(int)(7*Math.Sin(k*.091));scale=1+.25*Math.Sin(k*.042);turn=Math.Sin(k*.10);gain=1+.26*Math.Sin(k*.061);offset=12*Math.Sin(k*.045);ox=264-(k*2%210);otherStyle=2;partial=(k>=46&&k<=48);}
  if(scenario=="scale_light"){cx=120+(int)(39*Math.Sin(k*.095));cy=92+(int)(5*Math.Cos(k*.074));scale=1+.25*Math.Sin(k*.083);turn=.85*Math.Sin(k*.14);gain=.98+.32*Math.Sin(k*.12);offset=11*Math.Sin(k*.15);ox=260;otherStyle=2;}
  if(scenario=="cross"){cx=80+Math.Min(k,60)*2;cy=89;ox=220-Math.Min(k,60)*2;oy=91;otherStyle=1;scale=1+.10*Math.Sin(k*.08);turn=.3*Math.Sin(k*.10);gain=1+.12*Math.Sin(k*.1);}
  if(scenario.StartsWith("occlude")){cx=115+(int)(13*Math.Sin(k*.08));cy=88;ox=240;otherStyle=2;int length=scenario=="occlude03"?3:scenario=="occlude10"?8:24;visible=k<23||k>=23+length;}
  if(scenario.StartsWith("partial_body")||scenario=="partial_long"||scenario=="partial_replace"){cx=105+(int)(22*Math.Sin(k*.07));cy=91;scale=1+.08*Math.Sin(k*.06);turn=.20*Math.Sin(k*.09);ox=247;otherStyle=2;gain=1+.10*Math.Sin(k*.06);int finish=scenario=="partial_long"?68:scenario=="partial_body_tolerant"?45:40;maskMode=k>=22&&k<finish?1:0;if(scenario=="partial_replace"&&k>=30){visible=false;ox=cx;oy=cy;otherStyle=1;}}
  if(scenario=="partial_head"){cx=115+(int)(15*Math.Sin(k*.075));cy=88;ox=250;maskMode=k>=25&&k<37?2:0;gain=1+.08*Math.Sin(k*.1);}
  if(scenario=="replace_similar"){cx=115+(int)(8*Math.Sin(k*.10));cy=88;visible=k<28;ox=k<28?245:115+(int)(8*Math.Sin(k*.10));oy=88;otherStyle=1;}
  if(scenario=="exit"){cx=k<48?80+k*4:272-(k-48)*3;visible=k<48||k>=75;ox=60;otherStyle=1;}
  var r=Rect(cx,cy,scale);var o=Rect(ox,oy,1.02);var b=new Bitmap(320,180,PixelFormat.Format24bppRgb);
  using(var g=Graphics.FromImage(b)){g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Color.FromArgb(43,58,70));using(var bg=new LinearGradientBrush(new Rectangle(0,0,320,180),Color.FromArgb(38,42,52),Color.FromArgb(85,84,89),90f))g.FillRectangle(bg,0,0,320,180);
   for(int i=0;i<11;i++){int x=29*i-1;using(var wood=new SolidBrush(i%2==0?Color.FromArgb(91,83,72):Color.FromArgb(62,65,67)))g.FillRectangle(wood,x,8,4,129);g.DrawLine(Pens.DimGray,x+18,6,x+18,131);}
   g.FillRectangle(Brushes.DarkSlateGray,0,135,320,45);g.DrawLine(Pens.SlateGray,0,135,320,135);g.FillRectangle(Brushes.DimGray,148,80,55,61);g.FillRectangle(Brushes.SlateGray,143,78,65,7);g.DrawLine(Pens.Black,173,78,168,65);
   Figure(g,o,otherStyle,-.4);if(visible&&r.X>=0&&r.Right<=320)Figure(g,r,0,turn);else visible=false;
   if((partial||maskMode!=0)&&visible){using(var screen=new SolidBrush(maskMode==1?(scenario=="partial_body_tolerant"?Color.FromArgb(255,235,135):Color.FromArgb(245,218,115)):Color.FromArgb(63,65,70))){if(maskMode==1)g.FillRectangle(screen,r.X-2,r.Y+r.Height*2/3,r.Width+4,r.Height-r.Height*2/3+2);else if(maskMode==2)g.FillRectangle(screen,r.X-2,r.Y-1,r.Width+4,r.Height/3+2);else g.FillRectangle(screen,r.X-1,r.Y+r.Height*3/4,r.Width+2,r.Height/4);}}
  }
  var bd=b.LockBits(new Rectangle(0,0,320,180),ImageLockMode.ReadWrite,PixelFormat.Format24bppRgb);try{byte[] raw=new byte[bd.Stride*180];Marshal.Copy(bd.Scan0,raw,0,raw.Length);var random=new Random(7129+k*13+scenario.Length*99);for(int y=0;y<180;y++)for(int x=0;x<320;x++){int i=y*bd.Stride+x*3;int n=random.Next(-4,5);double local=gain+(scenario=="motion"||scenario=="scale_light"?.10*Math.Sin(x*.025+k*.07):0);for(int channel=0;channel<3;channel++){double c=raw[i+channel]*local+offset+n+(channel==2?4*Math.Sin(k*.1):0);raw[i+channel]=(byte)Math.Max(0,Math.Min(255,(int)c));}}Marshal.Copy(raw,0,bd.Scan0,raw.Length);}finally{b.UnlockBits(bd);}
  Bitmap jpeg;using(var ms=new MemoryStream()){b.Save(ms,ImageFormat.Jpeg);ms.Position=0;using(var temp=new Bitmap(ms))jpeg=new Bitmap(temp);}b.Dispose();
  return new Sample{Image=jpeg,Target=r,Other=o,Visible=visible};
 }
 interface ITracker {void Lock(Bitmap f,Rectangle r);void Tick(Bitmap f);Rectangle Box{get;}string State{get;}Window View{get;} double Score{get;}}
 sealed class Current:ITracker {readonly Controller c=new Controller{ExternalMotion=true};public Current(bool tolerant=false){if(tolerant){c.Sensitivity=2;c.HoldSeconds=3;}}public void Lock(Bitmap f,Rectangle r){c.Lock(new Pixels(f),r);}public void Tick(Bitmap f){c.Tick(new Pixels(f),.125);for(int i=0;i<4;i++)c.AdvanceMotion(.03125);}public Rectangle Box{get{return c.Box;}}public string State{get{return c.State;}}public Window View{get{return c.View;}}public double Score{get{return c.Score;}}}
 sealed class Previous:ITracker {
  readonly object c;readonly Type t,p; readonly MethodInfo tick,lck; readonly FieldInfo box,state,view,score;
  public Previous(string path,bool tolerant=false){var a=Assembly.LoadFrom(path);t=a.GetType("CunTrack.Controller",true);p=a.GetType("CunTrack.Pixels",true);c=Activator.CreateInstance(t);tick=t.GetMethod("Tick");lck=t.GetMethod("Lock");box=t.GetField("Box");state=t.GetField("State");view=t.GetField("View");score=t.GetField("Score");if(tolerant){t.GetField("Sensitivity").SetValue(c,2);t.GetField("HoldSeconds").SetValue(c,3.0);}}
  object P(Bitmap b){return Activator.CreateInstance(p,new object[]{b});}public void Lock(Bitmap f,Rectangle r){lck.Invoke(c,new object[]{P(f),r});}public void Tick(Bitmap f){tick.Invoke(c,new object[]{P(f),.125});}public double Score{get{return (double)score.GetValue(c);}}public Rectangle Box{get{return (Rectangle)box.GetValue(c);}}public string State{get{return (string)state.GetValue(c);}}public Window View{get{object v=view.GetValue(c);var type=v.GetType();return new Window((double)type.GetField("X").GetValue(v),(double)type.GetField("Y").GetValue(v),(double)type.GetField("Z").GetValue(v));}}
 }
 sealed class Result {public int Visible,Good,Hold,Lost,Wrong,OccludedTrack,WeakFrames,DegradedGood,LongestMiss,LongestDegraded,RecoveredAt=-1,LastGood=-1;public readonly List<double> Errors=new List<double>(),Times=new List<double>();public double Coverage{get{return Good/(double)Math.Max(1,Visible);}}}
 static double Distance(Rectangle a,Rectangle b){double x=a.X+a.Width*.5-b.X-b.Width*.5,y=a.Y+a.Height*.5-b.Y-b.Height*.5;return Math.Sqrt(x*x+y*y);}
 static double Perc(List<double> a,double p){if(a.Count==0)return 0;a.Sort();return a[(int)Math.Ceiling((a.Count-1)*p)];}
 static Result Run(string name,int length,ITracker track){var z=new Result();using(var f=Make(name,0))track.Lock(f.Image,f.Target);int miss=0,degradedRun=0;bool hidden=false;for(int n=1;n<length;n++){using(var s=Make(name,n)){var sw=Stopwatch.StartNew();track.Tick(s.Image);sw.Stop();z.Times.Add(sw.Elapsed.TotalMilliseconds);bool live=track.State=="TRACKING"||track.State=="DEGRADED";if(track.Score>=.50&&track.Score<.70)z.WeakFrames++;if(track.State=="DEGRADED"){degradedRun++;z.LongestDegraded=Math.Max(z.LongestDegraded,degradedRun);}else degradedRun=0;if(track.State=="HOLD")z.Hold++;if(track.State=="LOST")z.Lost++;
  if(!s.Visible){hidden=true;if(live)z.OccludedTrack++;continue;}
  z.Visible++;double err=Distance(track.Box,s.Target);
  if(live&&err<=s.Target.Width*.40){z.Good++;if(track.State=="DEGRADED")z.DegradedGood++;z.Errors.Add(err);miss=0;z.LastGood=n;if(hidden&&z.RecoveredAt<0)z.RecoveredAt=n;}else{miss++;z.LongestMiss=Math.Max(z.LongestMiss,miss);}
  if(live&&Distance(track.Box,s.Other)+4<err&&err>Math.Max(13,s.Target.Width*.40))z.Wrong++;
 }}return z;}
 static string Line(string n,string v,Result r){return String.Format(System.Globalization.CultureInfo.InvariantCulture,"{0,-13} {1,-4} cover={2,6:P1} good={3}/{4} wrong={5} hold/lost={6}/{7} hidden-track={8} center err p50/p95={9:F1}/{10:F1}px latency p50/p95={11:F2}/{12:F2}ms recovery-frame={13} low-score={14} degraded-good={15} longest-degraded={16}",n,v,r.Coverage,r.Good,r.Visible,r.Wrong,r.Hold,r.Lost,r.OccludedTrack,Perc(r.Errors,.50),Perc(r.Errors,.95),Perc(r.Times,.50),Perc(r.Times,.95),r.RecoveredAt,r.WeakFrames,r.DegradedGood,r.LongestDegraded);}
 public static string Trace(string name){var r=new StringBuilder();var tracker=new Controller();if(name=="partial_body_tolerant"){tracker.Sensitivity=2;tracker.HoldSeconds=3;}using(var f=Make(name,0))tracker.Lock(new Pixels(f.Image),f.Target);for(int k=1;k<65;k++){using(var f=Make(name,k)){tracker.Tick(new Pixels(f.Image),.125);r.AppendLine(k+" "+tracker.State+" q="+tracker.Score.ToString("F3")+" alt="+tracker.AlternateScore.ToString("F3")+" chroma="+tracker.AnchorColor.ToString("F3")+" parts="+tracker.PartsAgreed+"/"+tracker.AnchorParts.ToString("F3")+" box="+tracker.Box+" true="+f.Target+" "+tracker.Info);}}return r.ToString();}
 public static string DetailSpeed(){var c=new Controller();var timings=new List<double>();using(var b=Demo.Frame(45,65,true,250))using(var large=new Bitmap(b,480,270)){c.Lock(new Pixels(large),new Rectangle(67,97,38,59));}for(int i=1;i<=75;i++){using(var b=Demo.Frame(45+2*i,65,true,255-2*i))using(var large=new Bitmap(b,480,270)){var t=Stopwatch.StartNew();c.Tick(new Pixels(large),.125);t.Stop();timings.Add(t.Elapsed.TotalMilliseconds);}}return String.Format(System.Globalization.CultureInfo.InvariantCulture,"480x270 optional preview: synthetic upscale + 75 updates; tracker state {0}, pixel conversion + tracker p50={1:F2}ms p95={2:F2}ms. No OBS/camera latency measured.",c.State,Perc(timings,.50),Perc(timings,.95));}
 public static string Evaluate(bool assert,bool compare){var report=new StringBuilder();string old=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"CunTrack-0.6.exe");foreach(var name in new[]{"motion","scale_light","cross","occlude03","occlude10","occlude30","exit","replace_similar","partial_body","partial_head","partial_long","partial_replace","partial_body_tolerant"}){
  int n=name=="motion"?120:name=="scale_light"?100:name=="cross"?80:95;
  bool tolerant=name=="partial_body_tolerant";var cur=Run(name,n,new Current(tolerant));if(compare&&File.Exists(old)){var prior=Run(name,n,new Previous(old,tolerant));report.AppendLine(Line(name,"0.6",prior));}report.AppendLine(Line(name,"0.7",cur));
  if(assert){if(cur.Wrong!=0||((name.StartsWith("occlude")||name=="replace_similar"||name=="partial_replace")&&cur.OccludedTrack!=0))throw new Exception("Wrong target in "+name+"\n"+report);if((name=="motion"||name=="scale_light")&&cur.Coverage<.78)throw new Exception("Low retention in "+name+"\n"+report);if(name=="partial_body"||name=="partial_body_tolerant"){if(cur.WeakFrames<8||cur.DegradedGood<8||cur.Coverage<.85)throw new Exception("Insufficient low-score retention "+name+"\n"+report);}if(name=="partial_head"&&cur.DegradedGood<6)throw new Exception("Partial-head continuation too low\n"+report);if(cur.LongestDegraded>25)throw new Exception("Degraded continued beyond bounded duration\n"+report);if(name=="occlude03"||name=="occlude10"){if(cur.RecoveredAt<0||cur.Coverage<.75)throw new Exception("Short occlusion did not recover "+name+"\n"+report);}if((name=="occlude30"||name=="exit")&&cur.RecoveredAt<0)throw new Exception("Same person returning after LOST was not reacquired "+name+"\n"+report);}
 }report.AppendLine(DetailSpeed());return report.ToString();}
}
}