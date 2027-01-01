using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace CunTrack {
public struct Window {
 public double X,Y,Z;
 public Window(double x,double y,double z){X=x;Y=y;Z=z;}
 public static Window Wide {get{return new Window(.5,.5,1);}}
}
public sealed class Pixels {
 public readonly int W,H; readonly byte[] rgb; readonly int stride; public readonly int[] L,U,V; public readonly int[] IL,IU,IV;public readonly int Pitch;
 public Pixels(Bitmap src){ W=src.Width; H=src.Height;
  using(var pic=new Bitmap(W,H,PixelFormat.Format24bppRgb)){using(var g=Graphics.FromImage(pic)){g.DrawImageUnscaled(src,0,0);}
   var d=pic.LockBits(new Rectangle(0,0,W,H),ImageLockMode.ReadOnly,PixelFormat.Format24bppRgb);
   try{stride=d.Stride;rgb=new byte[stride*H];Marshal.Copy(d.Scan0,rgb,0,rgb.Length);}finally{pic.UnlockBits(d);}
  }
  L=new int[W*H];U=new int[W*H];V=new int[W*H];for(int y=0;y<H;y++)for(int x=0;x<W;x++){int p=y*W+x,i=y*stride+x*3,b=rgb[i],g=rgb[i+1],r=rgb[i+2];int l=(b+2*g+r)/4;L[p]=l;U[p]=(b-g)*96/(l+36);V[p]=(r-g)*96/(l+36);}Pitch=W+1;IL=Integral(L);IU=Integral(U);IV=Integral(V);
 }
 int[] Integral(int[] src){int[] d=new int[(W+1)*(H+1)];for(int y=0;y<H;y++){int sum=0;for(int x=0;x<W;x++){sum+=src[y*W+x];int p=(y+1)*(W+1)+x+1;d[p]=sum+d[p-(W+1)];}}return d;}
 public static int Average(int[] data,int a,int b,int c,int d,int area){return (data[d]-data[b]-data[c]+data[a])/area;}
 public int Get(int x,int y,int c){return rgb[y*stride+x*3+c];}
}
public class Controller {
 public string State="PAUSED"; public string Info="Pilih orangnya di preview."; public string RelockReason="";
 public Window View=Window.Wide;public Window Goal=Window.Wide;public bool ExternalMotion=false;double panVX,panVY,zoomV;public Rectangle Box; public double Score; public double Zoom=1.5;
 public double AlternateScore,AnchorColor,AnchorParts;public int PartsAgreed;public double HoldSeconds=2.4;public int Sensitivity=1; // 0 strict, 1 balanced, 2 tolerant; independent of re-identification thresholds
 public bool KeepSubjectSize=true;public double KeepSizeMaxZoom=2.0;double sizeRefH,sizeRatio=1,sizeBand=1,sizeZoom=1.5;
 public string TrackingMode="sermon";
 Rectangle wlLastGood;double wlLastVx,wlLastVy;bool wlHoldActive;double wlHoldElapsed;double wlShirtU,wlShirtV,wlHeadU,wlHeadV;bool wlMotionOk;double wlMotionDx,wlMotionDy,wlMotionConf;double[] wlMotionRef=new double[96],wlMotionRefU=new double[96],wlMotionRefV=new double[96];Rectangle wlMotionBox;bool wlMotionValid;double wlMotionSad,wlTrySad,wlTryZero;int wlTryDx,wlTryDy;bool wlTryOk;bool wlBlobReady;int wlAnchorBot,wlAnchorW,wlLockY;double wlSoloT;double wlAnchorC,wlKalX,wlKalV,wlKalP00,wlKalP01,wlKalP11,wlColorTol=16.0,wlShirtL=110,wlShirtAng=-1;int wlRecoverCount,wlRecoverW,wlRecoverBot,wlLowSusRun;double wlRecoverC;string wlDebug="";public string DebugWl{get{return wlDebug;}}
 bool Worship{get{return String.Equals(TrackingMode,"worship",StringComparison.OrdinalIgnoreCase);}}
 internal bool RequiresSelection {get{return ambiguityHold && (State=="HOLD" || State=="LOST");}}
 internal bool Confirming {get{return (relockCount==1||(relockCount>=2&&relockElapsed<.125)) && (State=="HOLD" || State=="LOST");}}
 public bool Armed{get{return State=="TRACKING"||State=="DEGRADED"||State=="HOLD"||State=="LOST";}}
 const int NX=10,NY=12,N=NX*NY;
 static readonly int[] Weight=GridWeights();static readonly int Total=SumWeights();
 int w,h,origW,origH; double lost,vx,vy,priorQuality,priorColor,weakSpan,partialEvidence;Rectangle lastTrackBox;double[] stepHistX=new double[4],stepHistY=new double[4];int stepHistI;double recentStepX,recentStepY;double strongRun,everStrong,stable,relockElapsed,wlRecoverElapsed;int lastWeakMask;double lastWeakTop;bool ambiguityHold;Rectangle relockBox;int relockCount;bool relockVisible;Template anchor,adapt;double[] partA=new double[40],partF=new double[40],partTmp=new double[40];bool[] fg=new bool[N];
 double[] motionRef=new double[24];Rectangle motionBox;bool motionValid;
 public bool Emit{get;private set;}
 static int[] GridWeights(){var v=new int[N];for(int y=0;y<NY;y++)for(int x=0;x<NX;x++)v[y*NX+x]=(x==0||x==NX-1?1:2)*(y==NY-1?1:2);return v;}
 static int SumWeights(){int n=0;foreach(int x in Weight)n+=x;return n;}
 static double Clamp(double x,double a,double b){return Math.Max(a,Math.Min(b,x));}
 sealed class Template {
  public readonly double[] L=new double[N],U=new double[N],V=new double[N],Norm=new double[N];
  public double Std;
  public void Read(Pixels f,Rectangle r,double blend){double sum=0,ss=0;int k=0;
   for(int j=0;j<NY;j++){int y=r.Y+(2*j+1)*r.Height/(2*NY);for(int i=0;i<NX;i++,k++){int x=r.X+(2*i+1)*r.Width/(2*NX);int rx=Math.Max(0,(int)(r.Width/(double)NX*.34)),ry=Math.Max(0,(int)(r.Height/(double)NY*.34)),a=(y-ry)*f.Pitch+x-rx,b=a+2*rx+1,c=a+(2*ry+1)*f.Pitch,d=c+2*rx+1,area=(2*rx+1)*(2*ry+1);
   L[k]+=(Pixels.Average(f.IL,a,b,c,d,area)-L[k])*blend;U[k]+=(Pixels.Average(f.IU,a,b,c,d,area)-U[k])*blend;V[k]+=(Pixels.Average(f.IV,a,b,c,d,area)-V[k])*blend;sum+=L[k]*Weight[k];ss+=L[k]*L[k]*Weight[k];}}
   double mean=sum/Total;Std=Math.Sqrt(Math.Max(0,ss/Total-mean*mean));for(int i=0;i<N;i++)Norm[i]=(L[i]-mean)*Weight[i]/Math.Max(6,Std);
  }
 }
 struct Match {public Rectangle R;public double A,T,C,Quality,Rank; public bool Valid;}
 int[] offsets=new int[N];int cachedW,cachedH,spanX,spanY,area;
 void Offsets(int rw,int rh){if(rw==cachedW&&rh==cachedH)return;int k=0,rx=Math.Max(0,(int)(rw/(double)NX*.34)),ry=Math.Max(0,(int)(rh/(double)NY*.34));spanX=2*rx+1;spanY=(2*ry+1)*(w+1);area=(2*rx+1)*(2*ry+1);for(int y=0;y<NY;y++)for(int x=0;x<NX;x++,k++)offsets[k]=((2*y+1)*rh/(2*NY)-ry)*(w+1)+(2*x+1)*rw/(2*NX)-rx;cachedW=rw;cachedH=rh;}
 Match Eval(Pixels f,Rectangle r,double px,double py,int radius){
  Offsets(r.Width,r.Height);int start=r.Y*(w+1)+r.X;int s=0,ss=0;double da=0,dt=0,ca=0,ct=0;
  for(int k=0;k<N;k++){int i=start+offsets[k],b=i+spanX,c=i+spanY,d=c+spanX,l=Pixels.Average(f.IL,i,b,c,d,area),u=Pixels.Average(f.IU,i,b,c,d,area),v=Pixels.Average(f.IV,i,b,c,d,area),weight=Weight[k];s+=l*weight;ss+=l*l*weight;da+=anchor.Norm[k]*l;dt+=adapt.Norm[k]*l;
   ca+=weight*(Math.Min(55,Math.Abs(u-anchor.U[k]))+Math.Min(55,Math.Abs(v-anchor.V[k])));
   ct+=weight*(Math.Min(55,Math.Abs(u-adapt.U[k]))+Math.Min(55,Math.Abs(v-adapt.V[k])));
  }
  double mean=s/(double)Total,sd=Math.Sqrt(Math.Max(0,ss/(double)Total-mean*mean));if(sd<5)return new Match{R=r,Rank=-1};
  double qa=Clamp(da/(Total*sd),0,1),qt=Clamp(dt/(Total*sd),0,1);
  double cola=Clamp(1-ca/(Total*90),0,1),colt=Clamp(1-ct/(Total*90),0,1);
  double a=.61*qa+.39*cola,t=.61*qt+.39*colt;
  double val=.55*a+.45*t;double dx=r.X+r.Width*.5-px,dy=r.Y+r.Height*.5-py;double dist=Math.Sqrt(dx*dx+dy*dy);
  double rank=val-.045*Math.Min(1.5,dist/Math.Max(1,radius))-.035*Math.Abs(Math.Log(r.Width/(double)Math.Max(1,Box.Width)));
  return new Match{R=r,A=a,T=t,C=cola,Quality=val,Rank=rank,Valid=true};
 }
 bool In(Rectangle r){return r.X>=0&&r.Y>=0&&r.Width>=12&&r.Height>=16&&r.Right<=w&&r.Bottom<=h;}
 static bool Separate(Rectangle a,Rectangle b){return Math.Abs(a.X+a.Width*.5-b.X-b.Width*.5)>Math.Max(7,Math.Min(a.Width,b.Width)*.60)||Math.Abs(a.Y+a.Height*.5-b.Y-b.Height*.5)>Math.Max(9,Math.Min(a.Height,b.Height)*.60);}
 Match Refine(Pixels f,Match seed,double px,double py,int radius,int step,Rectangle separateFrom){
  if(!seed.Valid)return seed;Match best=seed;Rectangle q=seed.R;
  foreach(double m in new double[]{.92,.96,1,1.04,1.08}){int rw=(int)Math.Round(q.Width*m),rh=(int)Math.Round(origH*rw/(double)origW);rw=Math.Max(12,Math.Min((int)(origW*1.90),rw));rh=Math.Max(16,Math.Min((int)(origH*1.90),rh));int cx=(int)Math.Round(q.X+q.Width*.5-rw*.5),cy=(int)Math.Round(q.Y+q.Height*.5-rh*.5);
   for(int y=cy-step;y<=cy+step;y++)for(int x=cx-step;x<=cx+step;x++){var r=new Rectangle(x,y,rw,rh);if(!In(r)||(!separateFrom.IsEmpty&&!Separate(r,separateFrom)))continue;Match v=Eval(f,r,px,py,radius);if(v.Valid&&v.Rank>best.Rank)best=v;}
  }return best;
 }
 Match Search(Pixels f,double seconds,out Match alternative){
  double centerX=Box.X+Box.Width*.5,centerY=Box.Y+Box.Height*.5;
  double extrapolate=Math.Min(.30,Math.Max(.01,seconds));
  double px=centerX+Clamp(vx*extrapolate,-27,27),py=centerY+Clamp(vy*extrapolate,-22,22);
  int r=(int)Clamp(Math.Max(24,w*.125)+14+Math.Min(20,Math.Abs(vx*seconds)*.7),24,64);
  int step=r>48?6:(r>36?5:4);var all=new System.Collections.Generic.List<Match>(6400);Match best=new Match{Rank=-2};
  foreach(double scale in new double[]{.88,.95,1,1.06,1.14,origW/(double)Box.Width}){
   int rw=(int)Clamp(Math.Round(Box.Width*scale),Math.Max(12,origW*.58),Math.Min(w*.60,origW*1.90));int rh=(int)Clamp(Math.Round(origH*rw/(double)origW),Math.Max(16,origH*.58),Math.Min(h*.93,origH*1.90));if(rw>w||rh>h)continue;
   int ox0=(int)Math.Round(Math.Min(centerX,px)-rw*.5),ox1=(int)Math.Round(Math.Max(centerX,px)-rw*.5);
   int oy0=(int)Math.Round(Math.Min(centerY,py)-rh*.5),oy1=(int)Math.Round(Math.Max(centerY,py)-rh*.5);
   int x0=Math.Max(0,ox0-r),x1=Math.Min(w-rw,ox1+r),y0=Math.Max(0,oy0-r),y1=Math.Min(h-rh,oy1+r);
   for(int y=y0;y<=y1;y+=step)for(int x=x0;x<=x1;x+=step){var a=Eval(f,new Rectangle(x,y,rw,rh),px,py,r);if(a.Valid){all.Add(a);if(a.Rank>best.Rank)best=a;}}
  }
  var exact=Eval(f,Box,px,py,r);if(exact.Valid){all.Add(exact);if(exact.Rank>best.Rank)best=exact;}
  best=Refine(f,best,px,py,r,Math.Min(3,step),Rectangle.Empty);alternative=new Match{Rank=-2};
  // Search multiple non-overlapping peaks rather than allowing a motion penalty to conceal an identical nearby candidate.
  var peaks=new System.Collections.Generic.List<Match>();foreach(var m in all)if(m.Valid&&Separate(m.R,best.R))peaks.Add(m);
  peaks.Sort((a,b)=>b.Quality.CompareTo(a.Quality));var refined=new System.Collections.Generic.List<Rectangle>();
  foreach(var m in peaks){bool close=false;foreach(var q in refined)if(Math.Abs(q.X+q.Width*.5-m.R.X-m.R.Width*.5)<5&&Math.Abs(q.Y+q.Height*.5-m.R.Y-m.R.Height*.5)<5&&Math.Abs(q.Width-m.R.Width)<3){close=true;break;}if(close)continue;refined.Add(m.R);
   var q1=Refine(f,m,px,py,r,Math.Min(3,step),best.R);if(q1.Valid&&(!alternative.Valid||q1.Quality>alternative.Quality))alternative=q1;
   int cx=(int)Math.Round(m.R.X+m.R.Width*.5-best.R.Width*.5),cy=(int)Math.Round(m.R.Y+m.R.Height*.5-best.R.Height*.5);
   for(int yy=cy-3;yy<=cy+3;yy++)for(int xx=cx-3;xx<=cx+3;xx++){var q=new Rectangle(xx,yy,best.R.Width,best.R.Height);if(!In(q)||!Separate(q,best.R))continue;var t=Eval(f,q,px,py,r);if(t.Valid&&(!alternative.Valid||t.Quality>alternative.Quality))alternative=t;}
   if(refined.Count>=6||alternative.Quality>=.99)break;
  }
  return best;
 }
 struct PartMatch {public double Head,Middle,Lower,ColorHead,ColorMiddle,ColorLower,TopTwo,Core,ColorCore;public int Strong,Mask;public bool Reliable;}
 // A flat-coloured shirt has almost no luminance texture; judge it by colour alone instead of scoring it zero.
 bool MostlyFlat(double[] v){
  Array.Copy(v,partTmp,40);Array.Sort(partTmp);double med=(partTmp[19]+partTmp[20])*.5;
  int near=0;for(int i=0;i<40;i++)if(Math.Abs(v[i]-med)<=12)near++;
  return near>=36;
 }
 PartMatch Parts(Pixels f,Rectangle r){
  if(!In(r))return new PartMatch();Offsets(r.Width,r.Height);int start=r.Y*(w+1)+r.X;double[] q=new double[3],col=new double[3];
  double csum=0,css=0,casum=0,cass=0,cdot=0,ccc=0,cweight=0;
  for(int part=0;part<3;part++){int first=part*4*NX,last=first+4*NX;double sum=0,ss=0,asum=0,ass=0,dot=0,cc=0,weight=0;for(int k=first;k<last;k++){int a=start+offsets[k],b=a+spanX,c=a+spanY,d=c+spanX,vl=Pixels.Average(f.IL,a,b,c,d,area),u=Pixels.Average(f.IU,a,b,c,d,area),v=Pixels.Average(f.IV,a,b,c,d,area),wk=Weight[k];
   double refL=anchor.L[k],color=Math.Min(55,Math.Abs(u-anchor.U[k]))+Math.Min(55,Math.Abs(v-anchor.V[k]));partA[k-first]=refL;partF[k-first]=vl;weight+=wk;sum+=wk*vl;ss+=wk*vl*vl;asum+=wk*refL;ass+=wk*refL*refL;dot+=wk*vl*refL;cc+=wk*color;
   if(k<6*NX){cweight+=wk;csum+=wk*vl;css+=wk*vl*vl;casum+=wk*refL;cass+=wk*refL*refL;cdot+=wk*vl*refL;ccc+=wk*color;}}
   double sa=Math.Sqrt(Math.Max(0,ass/weight-(asum/weight)*(asum/weight))),sf=Math.Sqrt(Math.Max(0,ss/weight-(sum/weight)*(sum/weight)));col[part]=Clamp(1-cc/(weight*90),0,1);
   bool aFlat=sa<7||MostlyFlat(partA),fFlat=sf<6||MostlyFlat(partF);
   if(aFlat||fFlat){q[part]=(aFlat&&fFlat)?col[part]:0;continue;}
   double corr=Clamp((dot/weight-asum*sum/(weight*weight))/(sa*sf),0,1);q[part]=.72*corr+.28*col[part];
  }
  double csa=Math.Sqrt(Math.Max(0,cass/cweight-(casum/cweight)*(casum/cweight))),csf=Math.Sqrt(Math.Max(0,css/cweight-(csum/cweight)*(csum/cweight)));double ccol=Clamp(1-ccc/(cweight*90),0,1),cq;
  if(csa<7||csf<6)cq=(csa<7&&csf<6)?ccol:0;else cq=.72*Clamp((cdot/cweight-casum*csum/(cweight*cweight))/(csa*csf),0,1)+.28*ccol;
  int strong=0,mask=0;for(int i=0;i<3;i++)if(q[i]>=.75&&col[i]>=.73){strong++;mask|=1<<i;}
  double top=(q[0]+q[1]+q[2]-Math.Min(q[0],Math.Min(q[1],q[2])))*.5;
  bool reliable=strong>=2&&top>=.80&&(q[0]>=.75&&col[0]>=.73||q[1]>=.84&&q[2]>=.84&&col[1]>=.82&&col[2]>=.82);
  return new PartMatch{Head=q[0],Middle=q[1],Lower=q[2],ColorHead=col[0],ColorMiddle=col[1],ColorLower=col[2],TopTwo=top,Core=cq,ColorCore=ccol,Strong=strong,Mask=mask,Reliable=reliable};
 }
 bool MotionConsistent(Rectangle r,double dt){if(!In(r))return false;double cx=Box.X+Box.Width*.5,cy=Box.Y+Box.Height*.5,px=cx+Clamp(vx*Math.Min(.24,dt),-13,13),py=cy+Clamp(vy*Math.Min(.24,dt),-10,10);
  double dx=r.X+r.Width*.5-px,dy=r.Y+r.Height*.5-py;double ratio=r.Width/(double)Box.Width;
  return Math.Abs(dx)<=Math.Max(9,Box.Width*.32)&&Math.Abs(dy)<=Math.Max(7,Box.Height*.23)&&ratio>=.82&&ratio<=1.20;
 }
 bool VisibleConsistent(Rectangle r,double dt){if(!In(r))return false;double cx=Box.X+Box.Width*.5,cy=Box.Y+Box.Height*.5;
  double dx=r.X+r.Width*.5-cx,dy=r.Y+r.Height*.5-cy;double ratio=r.Width/(double)Box.Width,ratioH=r.Height/(double)Box.Height;
  return Math.Abs(dx)<=Math.Max(12,Box.Width*.48)&&Math.Abs(dy)<=Math.Max(11,Box.Height*.32)&&ratio>=.78&&ratio<=1.28&&ratioH>=.78&&ratioH<=1.28;
 }
 double MinWeak{get{return Sensitivity==0?.62:Sensitivity==2?.50:.55;}}
 bool WeakCandidate(Pixels f,Match candidate,Match alt,double dt,out PartMatch parts){
  parts=new PartMatch();if(!candidate.Valid||candidate.Quality<MinWeak||candidate.A<MinWeak-.055||candidate.C<.44||!MotionConsistent(candidate.R,dt))return false;
  parts=Parts(f,candidate.R);if(!parts.Reliable)return false;if(State=="DEGRADED"&&lastWeakMask!=0){int shared=lastWeakMask&parts.Mask;if(shared!=3&&shared!=5&&shared!=6&&shared!=7)return false;if(parts.TopTwo<lastWeakTop-.115)return false;}
  if(alt.Valid&&Separate(candidate.R,alt.R)&&alt.Quality>=candidate.Quality-.10){var other=Parts(f,alt.R);if(other.Reliable&&other.TopTwo>=parts.TopTwo-.07)return false;if(alt.Quality>candidate.Quality+.12)return false;}
  return true;
 }
 Match FindPartial(Pixels f,Match best,Match alt,double dt,out PartMatch evidence){
  evidence=new PartMatch();Match found=new Match{Rank=-2};double rank=-2;
  PartMatch pm;if(WeakCandidate(f,best,alt,dt,out pm)){found=best;evidence=pm;rank=pm.TopTwo+.20*best.Quality;}
  double px=Box.X+Box.Width*.5+Clamp(vx*Math.Min(.24,dt),-13,13),py=Box.Y+Box.Height*.5+Clamp(vy*Math.Min(.24,dt),-10,10);
  int radius=Math.Min(9,Math.Max(4,(int)(w*.021)));
  foreach(double scale in new double[]{.94,1,1.06}){int rw=(int)Math.Round(Box.Width*scale),rh=(int)Math.Round(origH*rw/(double)origW),cx=(int)Math.Round(px-rw*.5),cy=(int)Math.Round(py-rh*.5);
   for(int y=cy-radius;y<=cy+radius;y+=2)for(int x=cx-radius;x<=cx+radius;x+=2){var r=new Rectangle(x,y,rw,rh);if(!MotionConsistent(r,dt))continue;
    var a=Eval(f,r,px,py,radius);PartMatch p;if(!WeakCandidate(f,a,alt,dt,out p))continue;double rr=p.TopTwo+.20*a.Quality-.020*(Math.Abs(x-cx)+Math.Abs(y-cy))/Math.Max(1,radius);if(rr>rank){rank=rr;found=a;evidence=p;}
   }
  }return found;
 }
 // Sparse torso motion: 24 luminance samples in the immutable torso ROI, local integer block search only.
 void CaptureTorsoMotion(Pixels f,Rectangle r){
  if(r.Width<12||r.Height<16)return;motionBox=r;int k=0;
  for(int row=0;row<6;row++){
   int y=r.Y+(int)Math.Round(r.Height*(4+(row+.5)*8/6.0)/12.0);if(y<0)y=0;if(y>=f.H)y=f.H-1;
   for(int col=0;col<4;col++){int x=r.X+(int)Math.Round(r.Width*(col+.5)/4.0);if(x<0)x=0;if(x>=f.W)x=f.W-1;motionRef[k++]=f.L[y*f.W+x];}
  }
  motionValid=true;
 }
 double MotionSad(Pixels f,int sx,int sy){
  int k=0;double sad=0;
  for(int row=0;row<6;row++){
   int y=motionBox.Y+(int)Math.Round(motionBox.Height*(4+(row+.5)*8/6.0)/12.0)+sy;if(y<0||y>=f.H)return 1e9;
   for(int col=0;col<4;col++){int x=motionBox.X+(int)Math.Round(motionBox.Width*(col+.5)/4.0)+sx;if(x<0||x>=f.W)return 1e9;sad+=Math.Abs(f.L[y*f.W+x]-motionRef[k++]);}
  }
  return sad/24.0;
 }
 bool EstimateTorsoMotion(Pixels f,double dt,out double dx,out double dy,out double confidence){
  dx=dy=0;confidence=0;if(!motionValid)return false;
  double mean=0;for(int i=0;i<24;i++)mean+=motionRef[i];mean/=24;double var=0;for(int i=0;i<24;i++){double d=motionRef[i]-mean;var+=d*d;}if(var<36)return false;
  int pdx=(int)Math.Round(Clamp(vx*dt,-14,14)),pdy=(int)Math.Round(Clamp(vy*dt,-12,12));
  int bx=0,by=0;double best=1e9;
  for(int ox=-6;ox<=6;ox++)for(int oy=-6;oy<=6;oy++){double s=MotionSad(f,ox,oy);if(s<best){best=s;bx=ox;by=oy;}}
  for(int ox=-3;ox<=3;ox++)for(int oy=-3;oy<=3;oy++){int sx=pdx+ox,sy=pdy+oy;double s=MotionSad(f,sx,sy);if(s<best){best=s;bx=sx;by=sy;}}
  if(best>14)return false;
  dx=bx;dy=by;confidence=Clamp(1-best/24.0,0,1);return true;
 }
 double TorsoConsensus(PartMatch p,out bool bothStrong){
  double mid=.62*p.Middle+.38*p.ColorMiddle,low=.62*p.Lower+.38*p.ColorLower;
  bool midStrong=p.Middle>=.80&&p.ColorMiddle>=.72,lowStrong=p.Lower>=.80&&p.ColorLower>=.72;
  bothStrong=midStrong&&lowStrong;
  if(bothStrong)return Math.Max(mid,low);
  if(midStrong&&p.ColorLower>=.52&&p.Lower>=.32)return mid-.12*(1-p.Lower);
  if(lowStrong&&p.ColorMiddle>=.52&&p.Middle>=.32)return low-.12*(1-p.Middle);
  return 0;
 }
 // Torso anchor ignores head/mouth/mic/arm outliers and rejects a separate comparable rival.
 Match FindTorso(Pixels f,Match best,Match alt,double dt,out PartMatch evidence,out double torsoScore,out bool bothStrong){
  evidence=new PartMatch();torsoScore=0;bothStrong=false;Match none=new Match();
  if(ambiguityHold)return none;
  double mx=0,my=0,mconf=0;bool motionOk=EstimateTorsoMotion(f,dt,out mx,out my,out mconf);
  double cx=Box.X+Box.Width*.5,cy=Box.Y+Box.Height*.5;
  double px=cx+(motionOk?Clamp(mx,-20,20):Clamp(vx*Math.Min(.24,dt),-18,18));
  double py=cy+(motionOk?Clamp(my,-16,16):Clamp(vy*Math.Min(.24,dt),-12,12));
  int radius=Math.Min(10,Math.Max(5,(int)Math.Round(w*.026)));
  int topN=0;var topR=new Rectangle[6];var topP=new PartMatch[6];var topT=new double[6];var topRank=new double[6];var topBoth=new bool[6];
  foreach(double scale in new double[]{.96,1,1.04}){
   int rw=(int)Math.Round(Box.Width*scale),rh=(int)Math.Round(origH*rw/(double)origW);
   int x0=(int)Math.Round(px-rw*.5),y0=(int)Math.Round(py-rh*.5);
   for(int y=y0-radius;y<=y0+radius;y+=2)for(int x=x0-radius;x<=x0+radius;x+=2){
    var r=new Rectangle(x,y,rw,rh);if(!In(r)||!MotionConsistent(r,dt))continue;
    double rx=r.X+r.Width*.5,ry=r.Y+r.Height*.5;
    if(Math.Abs(rx-px)>Math.Max(12,Box.Width*.32)||Math.Abs(ry-py)>Math.Max(10,Box.Height*.24))continue;
    if(motionOk&&mconf>.55&&(Math.Abs(rx-px)>Math.Max(8,Box.Width*.26)||Math.Abs(ry-py)>Math.Max(7,Box.Height*.20)))continue;
    var p=Parts(f,r);bool both;double ts=TorsoConsensus(p,out both);if(ts<=0)continue;
    double rank=ts-.012*(Math.Abs(rx-px)+Math.Abs(ry-py));
    int low=-1;double lowRank=rank;
    if(topN<6){low=topN++;lowRank=-9;}
    else{int wi=0;for(int i=1;i<6;i++)if(topRank[i]<topRank[wi])wi=i;if(rank<=topRank[wi])continue;low=wi;lowRank=topRank[wi];}
    topR[low]=r;topP[low]=p;topT[low]=ts;topRank[low]=rank;topBoth[low]=both;
   }
  }
  if(topN==0)return none;
  Rectangle bestR=Rectangle.Empty;PartMatch bestP=new PartMatch();double bestTorso=0;bool bestBoth=false;Match cand=new Match();double bestCombined=-9;
  for(int i=0;i<topN;i++){
   var m=Eval(f,topR[i],px,py,radius);if(!m.Valid||m.Quality<MinWeak)continue;
   double rx=topR[i].X+topR[i].Width*.5,ry=topR[i].Y+topR[i].Height*.5;
   double combined=topT[i]+.30*m.Quality-.012*(Math.Abs(rx-px)+Math.Abs(ry-py));
   if(combined>bestCombined){bestCombined=combined;bestR=topR[i];bestP=topP[i];bestTorso=topT[i];bestBoth=topBoth[i];cand=m;}
  }
  if(bestR.IsEmpty)return none;
  if(alt.Valid&&Separate(bestR,alt.R)){
   var ap=Parts(f,alt.R);bool ab;double ats=TorsoConsensus(ap,out ab);
   if(ats>0&&ats>=bestTorso-.07&&alt.Quality>=cand.Quality-.10)return none;
   if(alt.Quality>cand.Quality+.12)return none;
  }
  if(best.Valid&&Separate(bestR,best.R)){
   var bp=Parts(f,best.R);bool bb;double bts=TorsoConsensus(bp,out bb);
   if(bts>0&&bts>=bestTorso-.07&&best.Quality>=cand.Quality-.10)return none;
  }
  evidence=bestP;torsoScore=bestTorso;bothStrong=bestBoth;return cand;
 }
 // Cells that stood out from the local background at lock time; background/pulpit matches must not carry the lock.
 void BuildForegroundMask(Pixels f,Rectangle r){
  int count=0;
  for(int row=0;row<NY;row++)for(int col=0;col<NX;col++){
   int k=row*NX+col,y=r.Y+(2*row+1)*r.Height/(2*NY);
   double sl=0,su=0,sv=0;int n=0;
   for(int side=0;side<2;side++){
    int bx=side==0?r.X-3:r.Right+2;
    for(int j=0;j<3;j++){
     int xx=bx+(side==0?-j*2:j*2);if(xx<0||xx>=f.W)continue;
     int p=y*f.W+xx;sl+=f.L[p];su+=f.U[p];sv+=f.V[p];n++;
    }
   }
   if(n==0){fg[k]=true;count++;continue;}
   double bl=sl/n,bu=su/n,bv=sv/n;
   double dl=Math.Abs(anchor.L[k]-bl),dc=Math.Abs(anchor.U[k]-bu)+Math.Abs(anchor.V[k]-bv);
   fg[k]=(dl>20||dc>24);if(fg[k])count++;
  }
  if(count<16)for(int k=0;k<N;k++)fg[k]=true;
 }
 // Robust visible-patch consensus: intact head/shoulder/side/lower patches vote; covered chest is an outlier.
 int VisibleConsensus(Pixels f,Rectangle r,out double score,out int regions){
  score=0;regions=0;if(!In(r))return 0;
  Offsets(r.Width,r.Height);int start=r.Y*f.Pitch+r.X;
  int hm=0,hn=0,lm=0,ln=0,rm=0,rn=0,bm=0,bn=0,colorMatched=0,both=0,fgCount=0,fgColor=0,fgBoth=0,coreColor=0;
  for(int row=0;row<NY;row++)for(int col=0;col<NX;col++){
   int k=row*NX+col,a=start+offsets[k],b=a+spanX,c=a+spanY,d=c+spanX;
   int vl=Pixels.Average(f.IL,a,b,c,d,area),u=Pixels.Average(f.IU,a,b,c,d,area),v=Pixels.Average(f.IV,a,b,c,d,area);
   double dl=Math.Abs(vl-anchor.L[k]),dc=Math.Abs(u-anchor.U[k])+Math.Abs(v-anchor.V[k]);
   bool cm=dc<=32,lumaOk=dl<=42;
   if(cm){colorMatched++;if(lumaOk)both++;}
   if(row>=4&&row<=9&&col>=2&&col<=7&&cm)coreColor++;
   if(fg[k]){fgCount++;if(cm){fgColor++;if(lumaOk)fgBoth++;}}
   if(row<4){hn++;if(cm)hm++;}
   else{
    if(col<=2){ln++;if(cm)lm++;}
    if(col>=7){rn++;if(cm)rm++;}
    if(row>=10){bn++;if(cm)bm++;}
   }
  }
  double hr=hm/(double)hn,lr=lm/(double)ln,rr=rm/(double)rn,br=bm/(double)bn;
  if(hr>=.45)regions++;if(lr>=.35)regions++;if(rr>=.35)regions++;if(br>=.40)regions++;
  if(colorMatched<36||both<22||regions<2||coreColor<3)return 0;
  if(fgCount>=12&&(fgColor<10||fgColor<fgCount*.28||fgBoth<5))return 0;
  score=(colorMatched+.5*both+.8*fgColor+.8*coreColor)/120.0+.08*regions;return colorMatched;
 }
 Match FindVisible(Pixels f,Match best,Match alt,double dt,out PartMatch evidence,out double visScore){
  evidence=new PartMatch();visScore=0;Match none=new Match();
  if(ambiguityHold)return none;
  double mx=0,my=0,mconf=0;bool motionOk=EstimateTorsoMotion(f,dt,out mx,out my,out mconf);
  double cx=Box.X+Box.Width*.5,cy=Box.Y+Box.Height*.5;
  double px=cx+(motionOk?Clamp(mx,-20,20):Clamp(vx*Math.Min(.24,dt),-18,18));
  double py=cy+(motionOk?Clamp(my,-16,16):Clamp(vy*Math.Min(.24,dt),-12,12));
  int radius=Math.Min(9,Math.Max(5,(int)Math.Round(w*.026)));
  int radiusX=Math.Min(13,radius+(int)Math.Ceiling(Math.Abs(px-cx)));
  int radiusY=Math.Min(11,radius+(int)Math.Ceiling(Math.Abs(py-cy)));
  int topN=0;var topR=new Rectangle[4];var topV=new double[4];var topRaw=new double[4];
  foreach(double scale in new double[]{.92,1,1.08}){
   int rw=(int)Math.Round(Box.Width*scale),rh=(int)Math.Round(origH*rw/(double)origW);
   int x0=(int)Math.Round(cx-rw*.5),y0=(int)Math.Round(cy-rh*.5);
   for(int y=y0-radiusY;y<=y0+radiusY;y++)for(int x=x0-radiusX;x<=x0+radiusX;x++){
    var r=new Rectangle(x,y,rw,rh);if(!In(r)||!VisibleConsistent(r,dt))continue;
    double rx=r.X+r.Width*.5,ry=r.Y+r.Height*.5;
    double dPred=Math.Abs(rx-px)+Math.Abs(ry-py),dLast=Math.Abs(rx-cx)+Math.Abs(ry-cy);
    double vs;int rg;int mc=VisibleConsensus(f,r,out vs,out rg);if(mc==0)continue;
    double rank=vs-.012*Math.Min(dPred,dLast);
    int low=-1;double lowRank=rank;
    if(topN<4){low=topN++;lowRank=-9;}
    else{int wi=0;for(int i=1;i<4;i++)if(topV[i]<topV[wi])wi=i;if(rank<=topV[wi])continue;low=wi;}
    topR[low]=r;topV[low]=rank;topRaw[low]=vs;
   }
  }
  Rectangle bestR=Rectangle.Empty;double bestV=0,bestRaw=0;Match cand=new Match();double bestCombined=-9;
  for(int i=0;i<topN;i++){
   var m=Eval(f,topR[i],px,py,radius);if(!m.Valid||m.Quality<.15||m.C<.30)continue;
   double combined=topV[i]+m.Quality;
   if(combined>bestCombined){bestCombined=combined;bestR=topR[i];bestV=topV[i];bestRaw=topRaw[i];cand=m;}
  }
  for(int gi=0;gi<2;gi++){
   var g=gi==0?best:alt;
   if(!g.Valid||!In(g.R))continue;
   if((weakSpan<=0||gi!=0)&&(Math.Abs(g.R.X+g.R.Width*.5-(Box.X+Box.Width*.5))>Math.Max(12,Box.Width*.48)+recentStepX||Math.Abs(g.R.Y+g.R.Height*.5-(Box.Y+Box.Height*.5))>Math.Max(11,Box.Height*.32)+recentStepY))continue;
   double gvs;int grg;int gmc=VisibleConsensus(f,g.R,out gvs,out grg);
   if(gmc<=0||g.Quality<.15||g.C<.30)continue;
   double brx=g.R.X+g.R.Width*.5,bry=g.R.Y+g.R.Height*.5;
   double dPred=Math.Abs(brx-px)+Math.Abs(bry-py),dLast=Math.Abs(brx-cx)+Math.Abs(bry-cy);
   double grank=gvs-.004*Math.Min(dPred,dLast);
   double gcombined=grank+g.Quality;
   if(gcombined>bestCombined){bestCombined=gcombined;bestR=g.R;bestV=grank;bestRaw=gvs;cand=g;}
  }
  if(bestR.IsEmpty)return none;
  if(alt.Valid&&Separate(bestR,alt.R)){
   double avs;int arg;int am=VisibleConsensus(f,alt.R,out avs,out arg);
   var ap=Parts(f,alt.R);bool altIdentity=ap.ColorMiddle+ap.ColorLower>=.95||ap.Strong>=1||ap.TopTwo>=.75;
   if(am>0&&altIdentity&&(avs>=bestRaw-.10||(alt.Quality>cand.Quality+.12&&avs>=bestRaw-.25)))return none;
  }
  if(best.Valid&&Separate(bestR,best.R)){
   double bvs;int brg;int bm=VisibleConsensus(f,best.R,out bvs,out brg);
   var bp=Parts(f,best.R);bool bestIdentity=bp.ColorMiddle+bp.ColorLower>=.95||bp.Strong>=1||bp.TopTwo>=.75;
   if(bm>0&&bestIdentity&&bvs>=bestRaw-.10)return none;
  }
  evidence=Parts(f,bestR);visScore=bestRaw;return cand;
 }
 public void Lock(Pixels f,Rectangle r){
  r=Rectangle.Intersect(new Rectangle(0,0,f.W,f.H),r);
  if(r.Width<16||r.Height<20||r.Width>f.W*.58||r.Height>f.H*.92)throw new Exception("Kotak terlalu kecil atau besar. Pilih kepala dan dada satu orang saja.");
  var a=new Template();a.Read(f,r,1);if(a.Std<8.5)throw new Exception("Kotaknya terlalu polos. Sertakan kepala dan detail baju.");
  anchor=a;BuildForegroundMask(f,r);adapt=new Template();adapt.Read(f,r,1);w=f.W;h=f.H;origW=r.Width;origH=r.Height;cachedW=cachedH=0;vx=vy=0;Box=r;lastTrackBox=r;stepHistI=0;for(int si=0;si<4;si++){stepHistX[si]=0;stepHistY[si]=0;}recentStepX=recentStepY=0;lost=0;relockCount=0;relockElapsed=0;wlRecoverElapsed=0;wlSoloT=0;relockBox=Rectangle.Empty;ambiguityHold=false;priorQuality=priorColor=1;weakSpan=0;partialEvidence=0;lastWeakMask=0;lastWeakTop=0;strongRun=everStrong=0;PartsAgreed=0;AnchorParts=0;AlternateScore=0;AnchorColor=0;stable=0;State="TRACKING";Goal=View;panVX=panVY=zoomV=0;Info="Target terkunci.";Score=1;sizeRefH=r.Height;sizeRatio=1;sizeBand=1;sizeZoom=Clamp(Zoom,1.1,2.0);motionValid=false;wlLastGood=r;wlLastVx=wlLastVy=0;wlHoldActive=false;wlHoldElapsed=0;wlShirtU=AnchorMedian(anchor.U,4,11,3,6);wlShirtV=AnchorMedian(anchor.V,4,11,3,6);wlHeadU=AnchorMedian(anchor.U,0,3,3,6);wlHeadV=AnchorMedian(anchor.V,0,3,3,6);wlMotionOk=false;wlMotionDx=wlMotionDy=wlMotionConf=0;wlMotionValid=false;wlBlobReady=false;wlRecoverCount=0;wlLowSusRun=0;partialEvidence=0;wlKalX=Box.X+Box.Width*.5;wlKalV=0;wlKalP00=4;wlKalP01=0;wlKalP11=100;if(Worship){LearnWlShirtColor(f,r);CaptureWlMotion(f,Box);InitWlBlob(f);}wlDebug=String.Format(CultureInfo.InvariantCulture,"anchor shirtUV={0:F0},{1:F0} headUV={2:F0},{3:F0} blob={4} bot={5} w={6}",wlShirtU,wlShirtV,wlHeadU,wlHeadV,wlBlobReady?1:0,wlAnchorBot,wlAnchorW);Emit=true;FrameTarget(0,false,0);
 }
 public void Pause(){State="PAUSED";StopMotion();Info="Gerakan otomatis mati.";motionValid=false;wlHoldActive=false;Emit=false;}
 public void Wide(){View=Goal=Window.Wide;panVX=panVY=zoomV=0;Box=Rectangle.Empty;sizeRefH=0;sizeRatio=1;sizeBand=1;sizeZoom=Clamp(Zoom,1.1,2.0);State="PAUSED";Info="Frame lebar. Pilih orang untuk mulai lagi.";motionValid=false;wlHoldActive=false;Emit=true;}
 public void TakeWide(){if(ExternalMotion){Goal=Window.Wide;panVX=panVY=zoomV=0;}else Wide();State="LOST";Info="Target hilang. Pilih ulang; tidak mencari orang baru.";motionValid=false;wlHoldActive=false;}
 public void NoFrame(){Pause();Info="Preview putus. Frame ditahan; sambungkan dan pilih ulang.";motionValid=false;wlHoldActive=false;}
 void Ease(Window aim,double dt){double gain=1-Math.Exp(-dt*4.5),move=Math.Max(.002,Math.Min(.16,.78*dt));double z=View.Z+Clamp((aim.Z-View.Z)*gain,-1.2*dt,1.2*dt);if(Math.Abs(z-aim.Z)<.001)z=aim.Z;double m=.5/z;double x=View.X+Clamp((aim.X-View.X)*gain,-move,move),y=View.Y+Clamp((aim.Y-View.Y)*gain,-move,move);View=new Window(Clamp(x,m,1-m),Clamp(y,m,1-m),z);}
 public void SeedView(Window v){View=Goal=v;panVX=panVY=zoomV=0;}
 void StopMotion(){Goal=View;panVX=panVY=zoomV=0;}
 void Aim(Window v,double dt){Goal=v;if(!ExternalMotion)Ease(v,dt);}
 public bool MotionPending{get{return ExternalMotion&&Armed&&State!="HOLD"&&(Math.Abs(View.X-Goal.X)>.00012||Math.Abs(View.Y-Goal.Y)>.00012||Math.Abs(View.Z-Goal.Z)>.00016||Math.Abs(panVX)+Math.Abs(panVY)+Math.Abs(zoomV)>.003);}}
 static double Approach(double a,double b,double step){return a+Clamp(b-a,-step,step);}
 static double Axis(double pos,double target,ref double velocity,double maxV,double accel,double dt){double d=target-pos;if(Math.Abs(d)<.00012){velocity=0;return target;}double direction=Math.Sign(d);if(velocity*direction<0){velocity=Approach(velocity,0,accel*2.1*dt);return pos+velocity*dt;}double desired=direction*Math.Min(maxV,Math.Min(Math.Abs(d)*6.2,Math.Sqrt(2*accel*Math.Abs(d))));velocity=Approach(velocity,desired,accel*dt);double delta=velocity*dt;if(Math.Abs(delta)>=Math.Abs(d)){velocity=0;return target;}return pos+delta;}
 public bool AdvanceMotion(double elapsed){if(!MotionPending)return false;double dt=Clamp(elapsed,.003,.105);double factor=State=="DEGRADED"?.55:1;var old=View;double z=Axis(old.Z,Goal.Z,ref zoomV,1.16*factor,3.7*factor,dt);z=Clamp(z,1,2);double m=.5/z,tx=Clamp(Goal.X,m,1-m),ty=Clamp(Goal.Y,m,1-m);double x=Axis(old.X,tx,ref panVX,.70*factor,2.5*factor,dt),y=Axis(old.Y,ty,ref panVY,.62*factor,2.4*factor,dt);double nx=Clamp(x,m,1-m),ny=Clamp(y,m,1-m);if(nx!=x)panVX=0;if(ny!=y)panVY=0;View=new Window(nx,ny,z);return Math.Abs(old.X-nx)+Math.Abs(old.Y-ny)+Math.Abs(old.Z-z)>.000001;}
 void Hold(double seconds,double dt,bool ambiguous) {
  partialEvidence=0;
    if(State!="HOLD" && State!="LOST")lost=0;
    ambiguityHold|=ambiguous;
    if(State!="LOST") {
        StopMotion();stable=strongRun=0;
        lost+=Math.Max(.005,seconds);
        State=lost>=Clamp(HoldSeconds,.75,10)?"LOST":"HOLD";
    }
    if(State=="LOST")Aim(Window.Wide,dt);
    Info=ambiguityHold?"Ada dua target mirip. Pilih ulang lewat Kunci pilihan.":
         Confirming?"Target terlihat (1/2). Menunggu konfirmasi.":
         State=="LOST"?"Target hilang. Mencari target yang sama.":"Target meragukan. Menunggu target yang sama.";
 }
 // The outside of the initial box can contain a neighbouring singer.
 // Check the central head and shirt samples independently against the locked appearance.
 bool CoreVisible(Pixels f,Rectangle r) {
    Offsets(r.Width,r.Height);
    int start=r.Y*f.Pitch+r.X;
    int head=0,shirt=0;
    for(int row=0;row<NY;row++)for(int col=3;col<7;col++){
        int k=row*NX+col,a=start+offsets[k],b=a+spanX,c=a+spanY,d=c+spanX;
        double dl=Math.Abs(Pixels.Average(f.IL,a,b,c,d,area)-anchor.L[k]);
        double du=Math.Abs(Pixels.Average(f.IU,a,b,c,d,area)-anchor.U[k]);
        double dv=Math.Abs(Pixels.Average(f.IV,a,b,c,d,area)-anchor.V[k]);
        if(dl<38 && du+dv<34){if(row<4)head++;else shirt++;}
    }
    return head>=11 && shirt>=22;
 }
 // A side turn narrows shoulders without proportionally shrinking the head-to-chest height.
 // Only search around the locked person's projected position. Never use this to acquire a new target.
 double PredictionError(Rectangle r,double dt) {
    double dx=r.X+r.Width*.5-Box.X-Box.Width*.5-Clamp(vx*Math.Min(.24,dt),-18,18);
    double dy=r.Y+r.Height*.5-Box.Y-Box.Height*.5-Clamp(vy*Math.Min(.24,dt),-12,12);
    return Math.Sqrt(dx*dx+dy*dy);
 }
  void ChromaPattern(Pixels f,Rectangle r,out double corrU,out double corrV,out double cdiffU,out double cdiffV){
  corrU=corrV=1;cdiffU=cdiffV=0;if(!In(r))return;
  Offsets(r.Width,r.Height);int start=r.Y*(w+1)+r.X;
  double[] cu=new double[N],cv=new double[N];double au=0,av=0,bu=0,bv=0;
  for(int k=0;k<N;k++){int a=start+offsets[k],b=a+spanX,c=a+spanY,d=c+spanX;double u=Pixels.Average(f.IU,a,b,c,d,area),v=Pixels.Average(f.IV,a,b,c,d,area);cu[k]=u;cv[k]=v;au+=anchor.U[k];av+=anchor.V[k];bu+=u;bv+=v;}
  au/=N;av/=N;bu/=N;bv/=N;double daU=0,dbU=0,dotU=0,daV=0,dbV=0,dotV=0,du=0,dv=0;
  for(int k=0;k<N;k++){double x=anchor.U[k]-au,y=cu[k]-bu;daU+=x*x;dbU+=y*y;dotU+=x*y;du+=Math.Abs(x-y);x=anchor.V[k]-av;y=cv[k]-bv;daV+=x*x;dbV+=y*y;dotV+=x*y;dv+=Math.Abs(x-y);}
  corrU=daU>1&&dbU>1?dotU/Math.Sqrt(daU*dbU):1;corrV=daV>1&&dbV>1?dotV/Math.Sqrt(daV*dbV):1;cdiffU=du/N;cdiffV=dv/N;
 }
 bool IdentityReplaced(Pixels f,Rectangle r){
  if(!In(r))return false;double cu,cv,du,dv;ChromaPattern(f,r,out cu,out cv,out du,out dv);
  return cv>=0.78&&cu<0.45&&cu>-0.15;
 }
 bool IdentityImpostor(Pixels f,Match m){
  if(!m.Valid||m.Quality<.76||m.A<.76||m.C<.70)return false;
  if(Math.Abs(m.R.Width-origW)>Math.Max(4,0.18*origW)||Math.Abs(m.R.Height-origH)>Math.Max(4,0.18*origH))return false;
  if(!IdentityReplaced(f,m.R))return false;
  var p=Parts(f,m.R);
  bool upperIntact=p.Head>=.97&&p.ColorHead>=.96&&p.Core>=.95&&p.ColorCore>=.88;
  return !upperIntact;
 }
 void UpdatePartialEvidence(bool upperStrong,bool lowerMasked,double dt){
  if(!lowerMasked){partialEvidence=0;return;}
  if(upperStrong)partialEvidence=Math.Min(2.5,partialEvidence+dt);else partialEvidence=Math.Max(0,partialEvidence-dt*1.5);
 }
 // Head and upper shirt rows stay clean when a foreground object covers the lower body at lock time.
 // Use them as a fallback identity check when the whole-box template includes the occluder.
 bool UpperMatch(Pixels f,Rectangle r,out double quality,out double color) {
    Offsets(r.Width,r.Height);
    int start=r.Y*(w+1)+r.X;double sum=0,ss=0,asum=0,ass=0,dot=0,cc=0,weight=0;
    for(int row=1;row<6;row++)for(int col=0;col<NX;col++){
        int k=row*NX+col,a=start+offsets[k],b=a+spanX,c=a+spanY,d=c+spanX;
        double vl=Pixels.Average(f.IL,a,b,c,d,area),u=Pixels.Average(f.IU,a,b,c,d,area),v=Pixels.Average(f.IV,a,b,c,d,area),wk=Weight[k],refL=anchor.L[k];
        weight+=wk;sum+=wk*vl;ss+=wk*vl*vl;asum+=wk*refL;ass+=wk*refL*refL;dot+=wk*vl*refL;
        cc+=wk*(Math.Min(55,Math.Abs(u-anchor.U[k]))+Math.Min(55,Math.Abs(v-anchor.V[k])));
    }
    double sa=Math.Sqrt(Math.Max(0,ass/weight-(asum/weight)*(asum/weight))),sf=Math.Sqrt(Math.Max(0,ss/weight-(sum/weight)*(sum/weight)));
    color=Clamp(1-cc/(weight*90),0,1);quality=0;
    if(sa<7||sf<6)return false;
    double corr=Clamp((dot/weight-asum*sum/(weight*weight))/(sa*sf),0,1);
    quality=.72*corr+.28*color;
    return true;
 }
// Global appearance search deliberately ignores the old position and velocity.
 Match Reidentify(Pixels f) {
    Match none=new Match();
    Score=AlternateScore=AnchorColor=AnchorParts=0;PartsAgreed=0;RelockReason="";
    if(ambiguityHold)return none;
    var peaks=new System.Collections.Generic.List<Match>();
    foreach(double sc in new double[]{.88,.94,1,1.06,1.12}) {
        int rw=(int)Math.Round(origW*sc),rh=(int)Math.Round(origH*rw/(double)origW);
        if(rw<12||rh<16||rw>f.W||rh>f.H)continue;
        for(int y=0;y<=f.H-rh;y+=6)for(int x=0;x<=f.W-rw;x+=6) {
            var r=new Rectangle(x,y,rw,rh);var m=Eval(f,r,x+rw*.5,y+rh*.5,1);
            if(!m.Valid)continue;
            int near=-1;for(int i=0;i<peaks.Count;i++)if(!Separate(m.R,peaks[i].R)){near=i;break;}
            if(near>=0){if(m.Quality>peaks[near].Quality)peaks[near]=m;continue;}
            if(peaks.Count<4){peaks.Add(m);continue;}
            int low=0;for(int i=1;i<peaks.Count;i++)if(peaks[i].Quality<peaks[low].Quality)low=i;
            if(m.Quality>peaks[low].Quality)peaks[low]=m;
        }
    }
    if(peaks.Count==0)return none;
    Match best=new Match();
    var refinedPeaks=new System.Collections.Generic.List<Match>();
    foreach(var p in peaks) {
        Match refined=p;
        foreach(int rw in new int[]{origW,p.R.Width}) {
            int rh=(int)Math.Round(origH*rw/(double)origW);
            int bx=p.R.X+p.R.Width/2-rw/2,by=p.R.Y+p.R.Height/2-rh/2;
            for(int y=by-5;y<=by+5;y++)for(int x=bx-5;x<=bx+5;x++) {
                var r=new Rectangle(x,y,rw,rh);if(!In(r))continue;
                var m=Eval(f,r,r.X+r.Width*.5,r.Y+r.Height*.5,1);
                if(m.Valid&&m.Quality>refined.Quality)refined=m;
            }
        }
        if(IdentityImpostor(f,refined))continue;
        refinedPeaks.Add(refined);
        if(!best.Valid || refined.Quality>best.Quality)best=refined;
    }
    if(!best.Valid)return none;
    Score=best.Quality;AnchorColor=best.C;
    var parts=Parts(f,best.R);
    // A box locked while the lower body was behind the pulpit still has a clean head and upper shirt.
    bool coreMatch=parts.Core>=.97 && parts.ColorCore>=.94 && best.Quality>=.80 && best.A>=.80 && best.C>=.64;
    double upperQuality=0,upperColor=0;
    bool upper=best.Quality>=.75 && best.A>=.75 && UpperMatch(f,best.R,out upperQuality,out upperColor) &&
        upperQuality>=.93 && upperColor>=.90;
    AnchorParts=parts.TopTwo;PartsAgreed=parts.Strong;
    // Slight lower-body occlusion needs exceptionally clear head and shirt evidence.
    bool covered=parts.Head>=.90 && parts.Middle>=.90 && parts.ColorHead>=.85 &&
        parts.ColorMiddle>=.85 && parts.Lower>=.62 && parts.ColorLower>=.80;
    bool strong=best.Quality>=.86 && best.A>=.86 && best.C>=.84 &&
        parts.Reliable && parts.TopTwo>=.88 && (parts.Strong>=3 || covered);
    bool torsoBoth=false;double torsoScore=TorsoConsensus(parts,out torsoBoth);
    bool torsoRelock=best.Quality>=.86 && best.A>=.80 && best.C>=.70 && torsoScore>0 &&
        (torsoBoth || parts.Reliable || parts.Strong>=2);
    Match visBest=new Match();double visScore=0;PartMatch visParts=new PartMatch();
    foreach(var p in refinedPeaks){
        if(!p.Valid||!In(p.R))continue;
        if(IdentityImpostor(f,p))continue;
        double vs;int vr;int vm=VisibleConsensus(f,p.R,out vs,out vr);
        if(vm==0||vs<1.45||vr<3)continue;
        var pp=Parts(f,p.R);
        if(pp.Head<.78||pp.ColorHead<.88||pp.ColorMiddle<.42)continue;
        if(!visBest.Valid||vs>visScore){visBest=p;visScore=vs;visParts=pp;}
    }
    if(visBest.Valid){
        bool visRival=false;
        foreach(var p in refinedPeaks){
            if(!Separate(p.R,visBest.R))continue;
            if(IdentityImpostor(f,p))continue;
            var ap=Parts(f,p.R);
            if(p.Quality>=visBest.Quality-.028&&p.A>=visBest.A-.045&&p.Quality>.69&&ap.Reliable)visRival=true;
        }
        if(visRival){ambiguityHold=true;RelockReason="Kandidat "+Math.Round(visBest.Quality*100)+"% ditolak: ada rival mirip.";relockVisible=false;return none;}
    }
    if(!strong && !coreMatch && !upper && !torsoRelock){
        if(visBest.Valid){
            relockVisible=true;Score=visBest.Quality;AnchorColor=visBest.C;AnchorParts=visParts.TopTwo;PartsAgreed=visParts.Strong;
            return visBest;
        }
        relockVisible=false;
        if(best.Quality>=.70)RelockReason="Kandidat "+Math.Round(Score*100)+"% ditolak: bukti anchor/bagian belum cukup.";
        return none;
    }
    bool rivalAmbiguous=false;
    foreach(var rival in refinedPeaks) {
        if(!Separate(rival.R,best.R))continue;
        if(IdentityImpostor(f,rival))continue;
        AlternateScore=Math.Max(AlternateScore,rival.Quality);
        if(rival.Quality>=Score-.028 && rival.A>=best.A-.045 && rival.Quality>.69)rivalAmbiguous|=Parts(f,rival.R).Reliable;
    }
    if(rivalAmbiguous){ambiguityHold=true;RelockReason="Kandidat "+Math.Round(Score*100)+"% ditolak: ada rival mirip.";relockVisible=false;return none;}
    relockVisible=false;
    return best;
 }
 bool TryReidentify(Pixels f,double dt) {
    var re=Reidentify(f);
    if(!re.Valid){relockCount=0;relockElapsed=0;relockVisible=false;return false;}
    bool sameSize=relockCount>0&&Math.Abs(re.R.Width-relockBox.Width)<=4&&Math.Abs(re.R.Height-relockBox.Height)<=4;
    double dx=re.R.X+re.R.Width*.5-relockBox.X-relockBox.Width*.5;
    double dy=re.R.Y+re.R.Height*.5-relockBox.Y-relockBox.Height*.5;
    double maxStep=Math.Max(12,Math.Max(relockBox.Width,re.R.Width)*(relockVisible?1.15:.80));
    bool movingConsistent=sameSize&&Math.Abs(dx)<=maxStep&&Math.Abs(dy)<=maxStep*.75;
    if(movingConsistent){relockCount++;relockElapsed+=dt;}
    else{relockBox=re.R;relockCount=1;relockElapsed=0;}
    if(relockCount<2||relockElapsed<.125)return false;
    Box=re.R;vx=vy=0;lost=0;ambiguityHold=false;stable=0;strongRun=0;relockCount=0;relockElapsed=0;relockVisible=false;relockBox=Rectangle.Empty;
    priorQuality=re.Quality;priorColor=re.C;weakSpan=0;partialEvidence=0;lastWeakMask=0;lastWeakTop=0;RelockReason="";
    State="TRACKING";Info="Target yang sama muncul lagi.";
    CaptureTorsoMotion(f,Box);
    FrameTarget(dt,false,0);
    return true;
 }
 Match FollowTurn(Pixels f,double dt,Match best,Match alt) {
    Match none=new Match();
    if(State!="TRACKING" || everStrong<.375 || ambiguityHold)return none;
    double px=Box.X+Box.Width*.5+Clamp(vx*Math.Min(.24,dt),-18,18);
    double py=Box.Y+Box.Height*.5+Clamp(vy*Math.Min(.24,dt),-12,12);
    int rh=Box.Height;
    int front=(int)Math.Round(origW*rh/(double)origH);
    int margin=Math.Min(10,Math.Max(5,front/5));
    bool narrow=Box.Width<front*.90;
    int wMin=Math.Max(12,(int)Math.Round(front*.50));
    int wMax=Math.Max(wMin,Math.Min(front,(int)Math.Round(Box.Width*(narrow?1.35:1.24))));
    var seeds=new System.Collections.Generic.List<Match>();
    for(int rw=wMin;rw<=wMax;rw++) {
        int x0=(int)Math.Round(px-rw*.5),y0=(int)Math.Round(py-rh*.5);
        Match wbest=new Match{Rank=-2};
        for(int yy=-2;yy<=2;yy+=2)for(int xx=-margin;xx<=margin;xx+=2) {
            var rect=new Rectangle(x0+xx,y0+yy,rw,rh);
            if(!In(rect))continue;
            var m=Eval(f,rect,px,py,margin);
            if(!m.Valid)continue;
            double ratio=rect.Width/(double)Box.Width;
            m.Rank-=(ratio<1?.06:.12)*Math.Abs(Math.Log(ratio))+.008*PredictionError(rect,dt);
            if(m.Rank>wbest.Rank)wbest=m;
        }
        if(wbest.Valid)seeds.Add(wbest);
    }
    if(seeds.Count==0)return none;
    Match local=new Match{Rank=-2};double bestScore=-9;PartMatch localParts=new PartMatch();
    foreach(var seed in seeds) {
        Match rbest=seed;
        for(int x=seed.R.X-1;x<=seed.R.X+1;x++)for(int y=seed.R.Y-1;y<=seed.R.Y+1;y++){
            var rect=new Rectangle(x,y,seed.R.Width,seed.R.Height);
            if(!In(rect))continue;
            var m=Eval(f,rect,px,py,margin);
            if(!m.Valid)continue;
            double ratio=rect.Width/(double)Box.Width;
            m.Rank-=(ratio<1?.06:.12)*Math.Abs(Math.Log(ratio))+.008*PredictionError(rect,dt);
            if(m.Rank>rbest.Rank)rbest=m;
        }
        var pp=Parts(f,rbest.R);
        double ratio2=rbest.R.Width/(double)Box.Width;
        double sc=.50*rbest.Quality+.50*pp.TopTwo-(ratio2<1?.06:.12)*Math.Abs(Math.Log(ratio2))-.008*PredictionError(rbest.R,dt);
        if(sc>bestScore){bestScore=sc;local=rbest;localParts=pp;}
    }
    if(!local.Valid)return none;
    if(local.C<.74 || PredictionError(local.R,dt)>margin+1)return none;
    var parts=localParts;
    bool alongPath=FollowsPath(local,dt);
    bool core=alongPath && parts.Head>.55 && parts.TopTwo>.70 && local.C>.78 && CoreVisible(f,local.R);
    bool profile=core || alongPath && Box.Width<front*.82 && Math.Abs(local.R.Width-Box.Width)<=3 &&
        parts.Head>.60 && parts.TopTwo>.72 && parts.ColorHead>.74 && Math.Min(parts.ColorMiddle,parts.ColorLower)>.70 && parts.ColorMiddle+parts.ColorLower>1.48 && local.C>.76;
    bool steady=alongPath && parts.Reliable && parts.TopTwo>=.86 && local.C>.78;
    bool path=alongPath && local.C>=.74 && local.Quality>=.60 && local.A>=.58 && parts.TopTwo>=.68 &&
        ((parts.Head>=.55?1:0)+(parts.Middle>=.65?1:0)+(parts.Lower>=.60?1:0))>=2;
    if(!path && (local.Quality<(core?.67:profile?.70:steady?.74:.81) || local.A<(core?.66:profile?.69:steady?.73:.80)))return none;
    bool headAndShirt=alongPath && parts.Head>.84 && parts.ColorHead>.78 &&
                       Math.Max(parts.ColorMiddle,parts.ColorLower)>.75 && parts.TopTwo>.79;
    if(!path && !profile && !headAndShirt && (!parts.Reliable || parts.TopTwo<.82 || parts.Head<.68))return none;
    foreach(var rival in new[]{best,alt}) {
        if(!rival.Valid || !Separate(rival.R,local.R) || rival.Quality<local.Quality-.08)continue;
        // A similar jersey is not a reason to move away from a clear, continuous trajectory.
        if((alongPath ? PredictionError(rival.R,dt)<PredictionError(local.R,dt)-1 : PredictionError(rival.R,dt)<Math.Max(Box.Width*.40,margin*1.8)) ||
           PredictionError(local.R,dt)>margin || (!alongPath && local.Quality<.88 && !(parts.TopTwo>.91 && local.C>.90 && local.Quality>.86)) || local.C<(alongPath?.74:.80) ||
           (Math.Abs(vx)*dt<1 && Math.Abs(local.R.X+local.R.Width*.5-Box.X-Box.Width*.5)<2))
            return none;
    }
    return local;
 }
 // A full-width singer may suddenly fill the predicted position of a narrow profile.
 // Compare the two silhouettes before FollowTurn can fit an intermediate box to the singer.
 bool ProfileReplaced(Pixels f,Match wide,double dt) {
    if(wide.R.Width<Box.Width*1.5 || wide.Quality<.82 || wide.C<.86 ||
       PredictionError(wide.R,dt)>Math.Max(3,Box.Width*.14))return false;
    var projected=Box;
    projected.Offset((int)Math.Round(vx*Math.Min(.24,dt)),(int)Math.Round(vy*Math.Min(.24,dt)));
    if(!In(projected))return false;
    var profile=Eval(f,projected,projected.X+projected.Width*.5,projected.Y+projected.Height*.5,1);
    return wide.Quality-profile.Quality>.17 && wide.C-profile.C>.09;
 }
 // Search locally around the projected narrow profile for a full-width body replacing it.
 Match FindWideReplacement(Pixels f,double dt) {
    Match none=new Match();
    if((State!="TRACKING"&&State!="DEGRADED")||everStrong<.375||ambiguityHold)return none;
    int front=(int)Math.Round(origW*Box.Height/(double)origH);
    if(front<Box.Width*1.45)return none;
    double px=Box.X+Box.Width*.5+Clamp(vx*Math.Min(.24,dt),-18,18);
    double py=Box.Y+Box.Height*.5+Clamp(vy*Math.Min(.24,dt),-12,12);
    var projected=Box;projected.Offset((int)Math.Round(Clamp(vx*Math.Min(.24,dt),-18,18)),(int)Math.Round(Clamp(vy*Math.Min(.24,dt),-12,12)));
    if(!In(projected))return none;
    var profile=Eval(f,projected,px,py,1);
    if(!profile.Valid)return none;
    int rh=Box.Height,wMin=(int)Math.Ceiling(Box.Width*1.45),wMax=Math.Max(wMin,Math.Min(front,(int)Math.Round(Box.Width*2.05)));
    int margin=Math.Max(4,Math.Min(10,(int)Math.Round(Box.Width*.30)));
    Match best=none;double bestRank=-1e9;
    for(int rw=wMin;rw<=wMax;rw++){
     int x0=(int)Math.Round(px-rw*.5),y0=(int)Math.Round(py-rh*.5);
     for(int y=y0-3;y<=y0+3;y++)for(int x=x0-margin;x<=x0+margin;x++){
      var r=new Rectangle(x,y,rw,rh);if(!In(r))continue;
      double cx=r.X+r.Width*.5,cy=r.Y+r.Height*.5;
      if(Math.Abs(cx-px)>Math.Max(5,Box.Width*.30)||Math.Abs(cy-py)>Math.Max(4,Box.Height*.18))continue;
      var m=Eval(f,r,px,py,1);
      if(!m.Valid||m.Quality<.82||m.C<.86)continue;
      double rank=m.Quality-.01*(Math.Abs(cx-px)+Math.Abs(cy-py));
      if(rank>bestRank){bestRank=rank;best=m;}
     }
    }
    if(!best.Valid)return none;
    if(best.Quality-profile.Quality<.17||best.C-profile.C<.08)return none;
    return best;
 }
 bool ContinuityCandidate(Pixels f,Match m,double dt,out double err) {
    err=1e9;if(!m.Valid||!In(m.R))return false;
    double wr=m.R.Width/(double)Box.Width,hr=m.R.Height/(double)Box.Height;
    if(wr<.50||wr>1.34||hr<.72||hr>1.28)return false;
    err=PredictionError(m.R,dt);
    if(err>Math.Max(8,Box.Width*.42))return false;
    if(m.Quality<.70||m.A<.68)return false;
    if(IdentityImpostor(f,m))return false;
    var p=Parts(f,m.R);
    bool upperStrong=p.Head>=.95&&p.ColorHead>=.92&&p.Core>=.95&&p.ColorCore>=.92;
    if(m.C<.78&&!upperStrong)return false;
    return p.Reliable||upperStrong||CoreVisible(f,m.R)||(p.TopTwo>=.82&&p.Head>=.65);
 }
 Match FindContinuity(Pixels f,double dt) {
    Match none=new Match();
    if((State!="TRACKING"&&State!="DEGRADED")||everStrong<.375||ambiguityHold)return none;
    double px=Box.X+Box.Width*.5+Clamp(vx*Math.Min(.24,dt),-18,18);
    double py=Box.Y+Box.Height*.5+Clamp(vy*Math.Min(.24,dt),-12,12);
    int front=(int)Math.Round(origW*Box.Height/(double)origH);
    int wMin=Math.Max(12,(int)Math.Round(origW*.50));
    int wMax=Math.Max(wMin,Math.Min(front,Math.Max(Box.Width+4,(int)Math.Round(Box.Width*1.40))));
    if(wMax<wMin)return none;
    int margin=Math.Max(4,Math.Min(10,(int)Math.Round(Box.Width*.30)));
    int radius=Math.Min(9,Math.Max(4,(int)Math.Round(w*.022)));
    var coarse=new System.Collections.Generic.List<Match>();
    foreach(int rh in new int[]{origH}){
     if(rh<16)continue;
     for(int rw=wMin;rw<=wMax;rw+=2)for(int yy=-2;yy<=2;yy+=2)for(int xx=-margin;xx<=margin;xx+=2){
      var r=new Rectangle((int)Math.Round(px-rw*.5)+xx,(int)Math.Round(py-rh*.5)+yy,rw,rh);
      if(!In(r))continue;
      var m=Eval(f,r,px,py,radius);if(!m.Valid||m.Quality<.60||m.A<.58||m.C<.72)continue;
      double cx=r.X+r.Width*.5,cy=r.Y+r.Height*.5;
      if(Math.Abs(cx-px)>margin+1||Math.Abs(cy-py)>Math.Max(4,Box.Height*.16))continue;
      double rough=m.Quality-.015*(Math.Abs(cx-px)+Math.Abs(cy-py))-.03*Math.Abs(Math.Log(rw/(double)Box.Width))-.025*Math.Abs(Math.Log(rh/(double)Box.Height));
      int at=coarse.Count;
      if(at<8){coarse.Add(m);}else{int wi=0;for(int i=1;i<8;i++){double wiScore=coarse[i].Rank;if(wiScore<coarse[wi].Rank)wi=i;}if(rough>coarse[wi].Rank){at=wi;coarse[wi]=m;}else continue;}
      var cm=coarse[at];cm.Rank=rough;coarse[at]=cm;
     }
    }
    if(coarse.Count==0)return none;
    Match best=none;double bestScore=-1e9;PartMatch bestParts=new PartMatch();
    foreach(var seed in coarse){
     for(int dw=-1;dw<=1;dw++)for(int dx=-1;dx<=1;dx++)for(int dy=-1;dy<=1;dy++){
      int rw=seed.R.Width+dw,rh=seed.R.Height;
      var r=new Rectangle(seed.R.X+dx,seed.R.Y+dy,rw,rh);
      if(!In(r)||rw<12||rh<16)continue;
      var m=Eval(f,r,px,py,radius);if(!m.Valid||m.Quality<.60||m.A<.58||m.C<.74)continue;
      double cx=r.X+r.Width*.5,cy=r.Y+r.Height*.5;
      if(Math.Abs(cx-px)>margin+1||Math.Abs(cy-py)>Math.Max(4,Box.Height*.16))continue;
      double wr=rw/(double)Box.Width,hr=rh/(double)Box.Height;
      if(wr<.50||wr>1.34||hr<.72||hr>1.28)continue;
      double err=PredictionError(r,dt);if(err>Math.Max(8,Box.Width*.42))continue;
      if(IdentityImpostor(f,m))continue;
      var p=Parts(f,r);
      if(!(p.Reliable||CoreVisible(f,r)||(p.TopTwo>=.82&&p.Head>=.65)))continue;
      double idScore=Math.Max(p.TopTwo,.5*(p.Head+p.Core));
      double sc=.40*m.Quality+.60*idScore-.015*(Math.Abs(cx-px)+Math.Abs(cy-py))-.015*Math.Abs(Math.Log(wr))-.02*Math.Abs(Math.Log(hr));
      if(sc>bestScore){bestScore=sc;best=m;bestParts=p;}
     }
    }
    return best;
 }
 bool FollowsPath(Match m,double dt) {
    double dx=m.R.X+.5*m.R.Width-Box.X-.5*Box.Width;
    return Math.Abs(vx)*dt>1.0 && dx*vx>0 && PredictionError(m.R,dt)<=Math.Max(4,Box.Width*.14);
 }

 sealed class WlCand {
  public Rectangle R;public double Q,A,C,Head,Middle,Lower,ColorHead,ColorMiddle,ColorLower,TopTwo,Core,Vis,Identity,Score,Hr,Wr,ShirtColor,HeadColor;public int Strong,Mask,VisRegions;public bool Reliable,CoreOk;
 }
 sealed class WlBlob { public int X0,X1,W,MaxBot,N,Y0,Y1,Total;public double C,MedU,MedV,DeepFrac,Ang;public bool Fallback,Ident; }
 bool WlChromaCompat(double u0,double v0,double u1,double v1,double maxAng,double minRatio,double maxRatio){
  double m0=Math.Abs(u0)+Math.Abs(v0),m1=Math.Abs(u1)+Math.Abs(v1);
  if(m0<8||m1<8)return false;
  double ratio=m1/m0;if(ratio<minRatio||ratio>maxRatio)return false;
  if(u0*u1<0&&Math.Abs(u1)>Math.Max(4.0,.25*Math.Abs(v1)))return false;
  if(v0*v1<0&&Math.Abs(v1)>Math.Max(4.0,.25*Math.Abs(u1)))return false;
  double dot=u0*u1+v0*v1,cross=u0*v1-v0*u1;
  double ang=Math.Atan2(Math.Abs(cross),dot)*180.0/Math.PI;
  return ang<=maxAng;
 }
 bool WlColorMatch(int l,int u,int v){
  double du=u-wlShirtU,dv=v-wlShirtV;
  return Math.Abs(du)+Math.Abs(dv)<=wlColorTol;
 }
 List<WlBlob> WlScanBand(Pixels f,int y0,int y1){
  y0=Math.Max(0,y0);y1=Math.Min(f.H,y1);
  var cols=new List<int[]>();
  for(int x=0;x<f.W;x++){
   int cnt=0,maxb=-1;
   for(int y=y0;y<y1;y++){int p=y*f.W+x;if(WlColorMatch(f.L[p],f.U[p],f.V[p])){cnt++;if(y>maxb)maxb=y;}}
   if(cnt>=3)cols.Add(new int[]{x,maxb});
  }
  var raw=new List<List<int[]>>();
  for(int i=0;i<cols.Count;i++){
   if(raw.Count==0||cols[i][0]-raw[raw.Count-1][raw[raw.Count-1].Count-1][0]>3)raw.Add(new List<int[]>());
   raw[raw.Count-1].Add(cols[i]);
  }
  bool changed=true;
  while(changed){
   changed=false;
   for(int i=0;i<raw.Count-1;i++){
    var a=raw[i];var b=raw[i+1];
    int wa=a[a.Count-1][0]-a[0][0]+1,wb=b[b.Count-1][0]-b[0][0]+1;
    int gap=b[0][0]-a[a.Count-1][0];int span=b[b.Count-1][0]-a[0][0]+1;
    if((gap<=Math.Max(6,.45*origW)&&(wa<.35*origW||wb<.35*origW)&&span<=1.5*origW)||(gap<=8&&span<=1.5*origW)){a.AddRange(b);raw.RemoveAt(i+1);changed=true;break;}
   }
  }
  var res=new List<WlBlob>();
  foreach(var c in raw){
   var b=new WlBlob();b.X0=c[0][0];b.X1=c[c.Count-1][0];b.W=b.X1-b.X0+1;b.C=(b.X0+b.X1)*.5;b.N=c.Count;b.MaxBot=0;b.Y0=y0;b.Y1=y1;
   for(int yy=y1-1;yy>=y0;yy--){int rc=0;for(int xx=b.X0;xx<=b.X1;xx++){int p2=yy*f.W+xx;if(WlColorMatch(f.L[p2],f.U[p2],f.V[p2]))rc++;}if(rc>=3){b.MaxBot=yy;break;}}
   res.Add(b);
  }
  return res;
 }
 List<WlBlob> WlScanBlobs(Pixels f){
  int y0=Box.Y+Box.Height-(int)Math.Round(.10*origH),y1=Box.Y+Box.Height+(int)Math.Round(.55*origH);
  var res=WlScanBand(f,y0,y1);
  if(res.Count==0){int fy0=Box.Y+(int)Math.Round(.15*origH);if(fy0<y0){res=WlScanBand(f,fy0,y1);foreach(var b in res)b.Fallback=true;}}
  return res;
 }
 void WlBlobStats(Pixels f,WlBlob b){
  b.Ident=false;var us=new List<int>();var vs=new List<int>();int deep=0;
  int ay0=Math.Max(b.MaxBot-(int)Math.Round(.65*origH),Box.Y+(int)Math.Round(.30*origH));
  int ay1=Math.Min(b.MaxBot-(int)Math.Round(.18*origH),Box.Y+(int)Math.Round(.65*origH));
  if(ay1-ay0<3){ay0=Math.Max(0,b.MaxBot-(int)Math.Round(.65*origH));ay1=Math.Max(ay0+3,b.MaxBot-(int)Math.Round(.18*origH));}
  ay0=Math.Max(0,ay0);ay1=Math.Min(f.H,ay1);
  for(int y=ay0;y<ay1;y++)for(int x=b.X0;x<=b.X1;x++){int p=y*f.W+x;if(WlColorMatch(f.L[p],f.U[p],f.V[p])){us.Add(f.U[p]);vs.Add(f.V[p]);if(f.V[p]<wlShirtV+15.0)deep++;}}
  if(us.Count<6)return;
  us.Sort();vs.Sort();b.Total=us.Count;b.MedU=us[us.Count/2];b.MedV=vs[vs.Count/2];b.DeepFrac=deep/(double)us.Count;
  b.Ang=b.MedV<-5?Math.Atan2(b.MedU,-b.MedV):0;
  bool angOk=true;if(wlShirtAng>0.05)angOk=b.Ang>=wlShirtAng-0.08&&b.Ang<=wlShirtAng+0.042;
  double m0=Math.Abs(wlShirtU)+Math.Abs(wlShirtV),m1=Math.Abs(b.MedU)+Math.Abs(b.MedV);double ratio=m0>1?m1/m0:1;
  bool colorOk=Math.Abs(b.MedU-wlShirtU)+Math.Abs(b.MedV-wlShirtV)<=16.0&&(m0<30.0||(ratio>=0.85&&ratio<=1.18));
  b.Ident=colorOk&&b.DeepFrac>=0.55&&angOk;
 }
 List<WlBlob> WlForegroundBlobs(Pixels f){
  var all=WlScanBlobs(f);var res=new List<WlBlob>();
  double lo=wlAnchorBot-Math.Max(8,.25*origH),loFb=wlAnchorBot-Math.Max(12,.50*origH),hi=wlAnchorBot+Math.Max(14,.45*origH);
  foreach(var b in all){double bl=b.Fallback?loFb:lo;if(b.W>=Math.Max(3,.15*origW)&&b.W<=3.0*origW&&b.MaxBot>=bl&&b.MaxBot<=hi){WlBlobStats(f,b);if(b.Ident)res.Add(b);}}
  return res;
 }
 void LearnWlShirtColor(Pixels f,Rectangle r){
  int x0=Math.Max(0,r.X+(int)Math.Round(.18*r.Width)),x1=Math.Min(f.W-1,r.X+(int)Math.Round(.82*r.Width));
  int y0=Math.Max(0,r.Y+(int)Math.Round(.50*r.Height)),y1=Math.Min(f.H-1,r.Y+(int)Math.Round(.98*r.Height));
  var xs=new List<int>();var ys=new List<int>();var ls=new List<int>();var us=new List<int>();var vs=new List<int>();
  for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
   int p=y*f.W+x,l=f.L[p],u=f.U[p],v=f.V[p];
   if(l>=22&&l<=235&&Math.Abs(u)+Math.Abs(v)>=10){xs.Add(x);ys.Add(y);ls.Add(l);us.Add(u);vs.Add(v);}
  }
  if(us.Count<12)return;
  var bins=new Dictionary<int,List<int>>();
  for(int k=0;k<us.Count;k++){
   int bu=(int)Math.Round(us[k]/8.0),bv=(int)Math.Round(vs[k]/8.0);int key=(bu+128)*512+(bv+128);
   List<int> idx;if(!bins.TryGetValue(key,out idx)){idx=new List<int>();bins[key]=idx;}idx.Add(k);
  }
  double bestScore=-1,bestU=0,bestV=0;int bestL=0;
  foreach(var kv in bins){
   if(kv.Value.Count<6)continue;
   double cu=0,cv=0;foreach(int idx in kv.Value){cu+=us[idx];cv+=vs[idx];}cu/=kv.Value.Count;cv/=kv.Value.Count;
   double su=0,sv=0,sat=0;int cnt=0;var lvals=new List<int>();
   for(int k=0;k<us.Count;k++){
    double du=us[k]-cu,dv=vs[k]-cv;
    if(du*du+dv*dv<=100){cnt++;su+=us[k];sv+=vs[k];sat+=Math.Abs(us[k])+Math.Abs(vs[k]);lvals.Add(ls[k]);}
   }
   if(cnt>=12){
    double mu=su/cnt,mv=sv/cnt;double score=sat;
    if(score>bestScore){bestScore=score;bestU=mu;bestV=mv;lvals.Sort();bestL=lvals[lvals.Count/2];}
   }
  }
  if(bestScore>0){wlShirtU=bestU;wlShirtV=bestV;wlShirtL=bestL;return;}
  var su2=new List<int>(us);var sv2=new List<int>(vs);var sl2=new List<int>(ls);su2.Sort();sv2.Sort();sl2.Sort();
  wlShirtU=su2[su2.Count/2];wlShirtV=sv2[sv2.Count/2];wlShirtL=sl2[sl2.Count/2];
 }
 void InitWlBlob(Pixels f){
  wlBlobReady=false;wlRecoverCount=0;wlRecoverElapsed=0;wlSoloT=0;wlLockY=Box.Y;
  wlColorTol=16.0;var all=WlScanBlobs(f);wlColorTol=16.0;if(all.Count==0)return;
  double cx=Box.X+Box.Width*.5;WlBlob best=null;double bd=1e9;
  foreach(var b in all){double d=Math.Abs(b.C-cx);if(d<bd){bd=d;best=b;}}
  if(best==null)return;
  wlAnchorBot=best.MaxBot;wlAnchorW=best.W;wlAnchorC=best.C;wlBlobReady=true;
  WlBlobStats(f,best);wlShirtAng=(wlShirtV<-5.0&&best.Ang>0.05)?best.Ang:-1;
  wlKalX=cx;wlKalV=0;wlKalP00=4;wlKalP01=0;wlKalP11=100;
 }
 void WlKalPredict(double dt){
  double dt2=dt*dt;wlKalX+=wlKalV*dt;
  wlKalP00+=dt2*wlKalP11+6400*dt2*dt/3.0;
  wlKalP01+=dt*wlKalP11+6400*dt2/2.0;
  wlKalP11+=6400*dt;
 }
 void WlKalUpdate(double z,double dt){
  double H1=.02;double y=z-(wlKalX+H1*wlKalV);
  double S=wlKalP00+2*H1*wlKalP01+H1*H1*wlKalP11+2.0;if(S<1e-6)S=1e-6;
  double K0=(wlKalP00+wlKalP01*H1)/S,K1=(wlKalP01+wlKalP11*H1)/S;
  wlKalX+=K0*y;wlKalV+=K1*y;
  double p00=wlKalP00,p01=wlKalP01,p11=wlKalP11;
  wlKalP00=p00-K0*(p00+p01*H1);
  wlKalP01=p01-K0*(p01+p11*H1);
  wlKalP11=p11-K1*(p01+p11*H1);
  if(wlKalP00<.5)wlKalP00=.5;if(wlKalP11<1)wlKalP11=1;
 }
 void SetWlBlobBox(double centerX){
  int bw=Math.Max(8,origW),bh=Math.Max(12,origH);
  int bx=(int)Math.Round(centerX-bw*.5);if(bx<0)bx=0;if(bx+bw>w)bx=Math.Max(0,w-bw);
  int by=wlLockY;if(by<0)by=0;if(by+bh>h)by=Math.Max(0,h-bh);
  Box=new Rectangle(bx,by,bw,bh);
 }
 void WorshipBlobTick(Pixels f,double dt,double seconds){
  WlKalPredict(dt);
  double lastCx=Box.X+Box.Width*.5;
  var blobs=WlForegroundBlobs(f);
  double predX=wlKalX;
  bool wide=false;
  foreach(var b in blobs){
   if(b.W<=2.0*origW)continue;
   bool rescued=false;
   foreach(var o in blobs){
    if(o!=b&&!(o.W>2.0*origW)&&!(o.MaxBot>wlAnchorBot+2.5)&&!(o.MaxBot<wlAnchorBot-2.5)&&!(o.W<Math.Max(5.0,.35*wlAnchorW))&&Math.Abs(o.C-predX)+Math.Max(4.0,.15*origW)<Math.Abs(b.C-predX)){rescued=true;break;}
   }
   if(!rescued){wide=true;break;}
  }
  WlBlob chosen=null;bool amb=false;string why="";
  if(wide){amb=true;why="wide";}
  else if(blobs.Count==0){why="none";}
  else{
   double tieWin=Math.Max(8.0,.35*origW);
   blobs.Sort(delegate(WlBlob a,WlBlob b){
    double da=Math.Abs(a.C-predX),db=Math.Abs(b.C-predX);
    if(Math.Abs(da-db)>tieWin)return da.CompareTo(db);
    double ua=Math.Abs(a.MedU-wlShirtU)+Math.Abs(a.MedV-wlShirtV),ub=Math.Abs(b.MedU-wlShirtU)+Math.Abs(b.MedV-wlShirtV);
    return Math.Abs(ua-ub)>0.01?ua.CompareTo(ub):da.CompareTo(db);
   });
   var p=blobs[0];double near=Math.Max(55,2.5*origW);
   if(Math.Abs(p.C-predX)>near){amb=true;why="far";}
   else if(blobs.Count>=2){
    var r=blobs[1];double sep=Math.Abs(p.C-r.C);
    bool pGood=p.MaxBot<=wlAnchorBot+1.5&&p.MaxBot>=wlAnchorBot-Math.Max(4.0,.10*origH)&&p.W<=1.8*origW;
    bool rGood=r.MaxBot<=wlAnchorBot+1.5&&r.MaxBot>=wlAnchorBot-Math.Max(4.0,.10*origH)&&r.W<=1.8*origW;
    double d0=Math.Abs(p.C-predX),d1=Math.Abs(r.C-predX);
    if(!pGood&&rGood&&d1<=near){var tmp=p;p=r;r=tmp;blobs[0]=p;blobs[1]=r;sep=Math.Abs(p.C-r.C);pGood=true;rGood=false;d0=d1;d1=Math.Abs(r.C-predX);}
    double cp=Math.Abs(p.MedU-wlShirtU)+Math.Abs(p.MedV-wlShirtV),cr=Math.Abs(r.MedU-wlShirtU)+Math.Abs(r.MedV-wlShirtV);
    bool colorWin=cp+6.0<cr&&d0<=d1+tieWin;
    if(sep<Math.Max(30,1.5*origW)&&(!pGood||rGood)&&!(d0+12<d1)&&!colorWin){amb=true;why="rival";}
    else chosen=p;
   } else chosen=p;
  }
  bool mergedShallow=false;
  if(chosen!=null){
   bool fastMove=Math.Abs(wlKalV)>70.0;
   bool wideSus=!fastMove&&chosen.W>1.35*wlAnchorW;
   bool lowSus=!fastMove&&(chosen.MaxBot>=wlAnchorBot+7||(wideSus&&chosen.MaxBot>=wlAnchorBot+5));
   mergedShallow=wideSus&&!lowSus&&chosen.MaxBot<=wlAnchorBot+1.5&&chosen.W<=1.8*wlAnchorW&&Math.Abs(chosen.C-predX)<=Math.Max(10,.4*origW);
   if(wideSus&&!lowSus&&!mergedShallow){amb=true;why="merged";chosen=null;}
   else if(lowSus){
    bool nearPred=Math.Abs(chosen.C-predX)<=Math.Max(7,.3*origW)||(predX>=chosen.X0-1&&predX<=chosen.X1+1);
    if(wlLowSusRun<1&&chosen.W<=1.8*origW&&chosen.MaxBot<=wlAnchorBot+Math.Max(8,.25*origH)&&nearPred){
     wlLowSusRun=1;
     double cx=predX;SetWlBlobBox(cx);double dx=cx-lastCx;vx=wlKalV;
     priorQuality=.65;priorColor=.9;State="DEGRADED";Info="Cocok rendah; bagian tubuh dan arah gerak masih cocok.";Score=.65;stable=0;strongRun=0;
     wlLastGood=Box;wlLastVx=vx;wlLastVy=vy;lost=0;ambiguityHold=false;wlHoldActive=false;wlHoldElapsed=0;relockCount=0;relockElapsed=0;relockVisible=false;relockBox=Rectangle.Empty;weakSpan=0;lastWeakMask=0;lastWeakTop=0;
     AlternateScore=blobs.Count>1?blobs[1].C:0;AnchorParts=0;PartsAgreed=1;wlSoloT=0;partialEvidence=0;
     wlDebug=String.Format(CultureInfo.InvariantCulture,"blob OCC fg={0} c={1:F1} w={2} bot={3} pred={4:F1} kalv={5:F1} list={6}",blobs.Count,chosen.C,chosen.W,chosen.MaxBot,predX,wlKalV,WlBlobList(blobs));
     CaptureWlMotion(f,Box);FrameTarget(dt,true,dx);return;
    }
    amb=true;why="merged";chosen=null;
   }
  }
  if(chosen!=null){
   WlKalUpdate(chosen.C,dt);
   double cx=wlKalX;SetWlBlobBox(cx);double dx=cx-lastCx;vx=wlKalV;
   bool depthOk=chosen.MaxBot<=wlAnchorBot+2.5&&chosen.W<=1.8*origW;
   bool partialBody=chosen.MaxBot<wlAnchorBot-Math.Max(6,.25*origH);
   double tShirt,tHead;WlStrictColor(f,Box,out tShirt,out tHead);bool headOk=tHead>=0.34;
   if(chosen.Ident&&!mergedShallow&&!partialBody){wlShirtU+=(chosen.MedU-wlShirtU)*.4;wlShirtV+=(chosen.MedV-wlShirtV)*.4;}
   bool upperStrong=partialBody&&headOk&&tHead>=.45&&chosen.W>=Math.Max(4,.35*wlAnchorW)&&chosen.W<=1.7*origW&&chosen.Ident;
   UpdatePartialEvidence(upperStrong,partialBody,dt);
   bool partialRecovered=partialBody&&partialEvidence>=1.25;
   bool strong=depthOk&&!mergedShallow&&!partialBody&&headOk&&chosen.W>=Math.Max(4,.35*wlAnchorW)&&chosen.W<=1.7*origW;
   priorQuality=(strong||partialRecovered)?.9:((partialBody||!headOk)?.65:.7);priorColor=.9;
   if(strong||partialRecovered){State="TRACKING";Info=partialRecovered?"Mengikuti target pilihan; tubuh bawah terhalang, identitas atas terkonfirmasi.":"Mengikuti target pilihan.";Score=strong?.9:.84;stable+=dt;strongRun+=dt;}
   else{State="DEGRADED";Info="Cocok rendah; bagian tubuh dan arah gerak masih cocok.";Score=priorQuality;stable=0;strongRun=0;}
   if(blobs.Count==1&&!mergedShallow&&!partialBody){
    wlSoloT+=dt;
    int db=chosen.MaxBot-wlAnchorBot,dw=chosen.W-wlAnchorW;
    if(wlSoloT>=.5){
     bool downScale=db<0&&dw<=0&&(-db)>=(-dw);
     if(db>0)wlAnchorBot+=(db+1)/2;else if(db<0&&downScale)wlAnchorBot+=(db-1)/2;
     if(dw>0)wlAnchorW+=(dw+1)/2;
    }
   }else wlSoloT=0;
   wlLastGood=Box;wlLastVx=vx;wlLastVy=vy;lost=0;ambiguityHold=false;wlHoldActive=false;wlHoldElapsed=0;relockCount=0;relockElapsed=0;relockVisible=false;relockBox=Rectangle.Empty;weakSpan=0;lastWeakMask=0;lastWeakTop=0;wlLowSusRun=0;
   AlternateScore=blobs.Count>1?blobs[1].C:0;AnchorParts=depthOk?1:0;PartsAgreed=1;
   wlDebug=String.Format(CultureInfo.InvariantCulture,"blob fg={0} c={1:F1} w={2} bot={3} kal={4:F1},{5:F1} aBot={6} aW={7} uv={8:F0},{9:F0} ref={10:F0},{11:F0} pe={12:F2} tS={13:F2} tH={14:F2} list={15}",blobs.Count,chosen.C,chosen.W,chosen.MaxBot,wlKalX,wlKalV,wlAnchorBot,wlAnchorW,chosen.MedU,chosen.MedV,wlShirtU,wlShirtV,partialEvidence,tShirt,tHead,WlBlobList(blobs));
   CaptureWlMotion(f,Box);FrameTarget(dt,!strong,dx);return;
  }
  wlSoloT=0;
  wlDebug=String.Format(CultureInfo.InvariantCulture,"blob HOLD fg={0} why={1} pred={2:F1} kalv={3:F1} aBot={4} ref={5:F0},{6:F0} list={7}",blobs.Count,why,predX,wlKalV,wlAnchorBot,wlShirtU,wlShirtV,WlBlobList(blobs));
  WlHold(dt,amb);
 }
 string WlBlobList(List<WlBlob> bs){
  var sb=new StringBuilder();
  foreach(var b in bs){if(sb.Length>0)sb.Append("|");sb.Append(b.X0+"-"+b.X1+"w"+b.W+"b"+b.MaxBot);}
  return sb.ToString();
 }
 void WlBlobRecover(Pixels f,double dt,double seconds){
  wlSoloT=0;
  WlKalPredict(dt);wlKalX=Clamp(wlKalX,0,w);
  var blobs=WlForegroundBlobs(f);
  string blobList=WlBlobList(blobs);
  bool wide=false;foreach(var b in blobs)if(b.W>2.0*origW)wide=true;
  var good=new List<WlBlob>();
  foreach(var b in blobs)if(b.MaxBot<=wlAnchorBot+2.5&&b.MaxBot>=wlAnchorBot-Math.Max(4.0,.10*origH)&&b.W<=1.8*origW)good.Add(b);
  bool amb=false,separated=false;WlBlob chosen=null;
  if(wide){wlRecoverCount=0;wlRecoverElapsed=0;amb=true;}
  else if(good.Count>0){
   double recNear=Math.Max(55,2.5*origW),recDenom=Math.Max(6,.25*origH);
   Func<WlBlob,double> recScore=delegate(WlBlob b){
    double dc=Math.Abs(b.C-wlKalX)/recNear;
    double dw=Math.Abs(b.W-wlAnchorW)/(double)Math.Max(4,wlAnchorW);
    double db=Math.Abs(b.MaxBot-wlAnchorBot)/recDenom;
    return dc*.6+dw*1.2+db*1.0;
   };
   good.Sort(delegate(WlBlob a,WlBlob b){return recScore(a).CompareTo(recScore(b));});
   chosen=good[0];
   if(good.Count>1){
    var r=good[1];
    double sep=Math.Abs(chosen.C-r.C),d0=Math.Abs(chosen.C-wlKalX),d1=Math.Abs(r.C-wlKalX),scoreDiff=recScore(r)-recScore(chosen);
    if(d0>recNear||sep<Math.Max(30,1.5*origW)||(d1<=recNear&&scoreDiff<.2)){wlRecoverCount=0;wlRecoverElapsed=0;amb=true;chosen=null;}
   }
   if(chosen!=null){
    if(blobs.Count>1){
     double nearest=1e9;
     foreach(var b in blobs){if(b==chosen)continue;double d=Math.Abs(b.C-chosen.C);if(d<nearest)nearest=d;}
     if(nearest>=Math.Max(18,.8*origW))separated=true;
    }
    bool same=wlRecoverCount>0&&Math.Abs(chosen.W-wlRecoverW)<=10&&Math.Abs(chosen.MaxBot-wlRecoverBot)<=3;
    double step=Math.Abs(chosen.C-wlRecoverC);
    double maxStep=Math.Max(Math.Max(14,.9*origW),Math.Abs(wlKalV)*dt*1.8+10);
    bool consistent=same&&step<=maxStep;
    double vObs=Clamp(wlKalV,-340,340);
    double elapsed=Math.Max(dt,wlHoldElapsed+dt);
    double vMiss=Clamp((chosen.C-(Box.X+Box.Width*.5))/elapsed,-340,340);
    vObs=consistent?Clamp((chosen.C-wlRecoverC)/dt,-340,340):vMiss;
    if(consistent){wlRecoverCount++;wlRecoverElapsed+=dt;}else{wlRecoverCount=1;wlRecoverElapsed=0;}
    wlRecoverW=chosen.W;wlRecoverBot=chosen.MaxBot;wlRecoverC=chosen.C;
    if(separated){wlRecoverCount=Math.Max(wlRecoverCount,2);wlRecoverElapsed=Math.Max(wlRecoverElapsed,.125);}
    if(wlRecoverCount>=2&&wlRecoverElapsed>=.125){
     wlKalX=chosen.C-.02*vObs;wlKalV=vObs;wlKalP00=9;wlKalP01=0;wlKalP11=400;
     WlKalUpdate(chosen.C,dt);
     double lastCx=Box.X+Box.Width*.5;
     SetWlBlobBox(wlKalX);
     bool strong=chosen.W>=Math.Max(4,.35*wlAnchorW);
     State=strong?"TRACKING":"DEGRADED";Info="Target yang sama muncul lagi.";Score=strong?.9:.7;priorQuality=Score;priorColor=.9;vx=wlKalV;
     lost=0;ambiguityHold=false;wlHoldActive=false;wlHoldElapsed=0;relockCount=0;relockElapsed=0;relockVisible=false;relockBox=Rectangle.Empty;weakSpan=0;lastWeakMask=0;lastWeakTop=0;
     wlLastGood=Box;wlLastVx=vx;wlLastVy=vy;wlRecoverCount=0;wlRecoverElapsed=0;wlSoloT=0;wlLowSusRun=0;partialEvidence=0;
     wlDebug=String.Format(CultureInfo.InvariantCulture,"blob RELOCK c={0:F1} w={1} bot={2} sep={3} kal={4:F1},{5:F1} uv={6:F0},{7:F0} ref={8:F0},{9:F0} ang={10:F2}/{11:F2} df={12:F2} list={13}",chosen.C,chosen.W,chosen.MaxBot,separated?1:0,wlKalX,wlKalV,chosen.MedU,chosen.MedV,wlShirtU,wlShirtV,chosen.Ang,wlShirtAng,chosen.DeepFrac,blobList);
     CaptureWlMotion(f,Box);FrameTarget(dt,false,wlKalX-lastCx);return;
    }
    wlDebug=String.Format(CultureInfo.InvariantCulture,"blob CONF c={0:F1} w={1} bot={2} n={3} sep={4} list={5}",chosen.C,chosen.W,chosen.MaxBot,wlRecoverCount,separated?1:0,blobList);
    WlHold(dt,false);Info="Target terlihat (1/2). Menunggu konfirmasi. · "+wlDebug;return;
   }
  }else{wlRecoverCount=0;wlRecoverElapsed=0;amb=blobs.Count>0;}
  wlDebug=String.Format(CultureInfo.InvariantCulture,"blob HOLD fg={0} good={1} amb={2} aBot={3} list={4}",blobs.Count,good.Count,amb?1:0,wlAnchorBot,blobList);
  WlHold(dt,amb);
  if(!String.IsNullOrEmpty(wlDebug))Info=Info+" · "+wlDebug;
 }
 double AnchorMedian(double[] v,int r0,int r1,int c0,int c1){
  var a=new List<double>();for(int y=r0;y<=r1;y++)for(int x=c0;x<=c1;x++)a.Add(v[y*NX+x]);a.Sort();return a[a.Count/2];
 }
 void WlRegionMedian(Pixels f,Rectangle r,int r0,int r1,int c0,int c1,out double mu,out double mv){
  Offsets(r.Width,r.Height);int start=r.Y*(w+1)+r.X;var au=new List<double>();var av=new List<double>();
  for(int row=r0;row<=r1;row++)for(int col=c0;col<=c1;col++){
   int k=row*NX+col,a=start+offsets[k],b=a+spanX,c=a+spanY,d=c+spanX;
   au.Add(Pixels.Average(f.IU,a,b,c,d,area));av.Add(Pixels.Average(f.IV,a,b,c,d,area));
  }
  au.Sort();av.Sort();mu=au[au.Count/2];mv=av[av.Count/2];
 }
 void WlStrictColor(Pixels f,Rectangle r,out double shirtColor,out double headColor){
  double su,sv,hu,hv;WlRegionMedian(f,r,4,11,3,6,out su,out sv);WlRegionMedian(f,r,0,3,3,6,out hu,out hv);
  shirtColor=Clamp(1-(Math.Abs(su-wlShirtU)+Math.Abs(sv-wlShirtV))/70.0,0,1);
  headColor=Clamp(1-(Math.Abs(hu-wlHeadU)+Math.Abs(hv-wlHeadV))/55.0,0,1);
 }
 WlCand WlEval(Pixels f,Rectangle r,double px,double py,int radius){
  var m=Eval(f,r,px,py,radius);if(!m.Valid)return null;
  var p=Parts(f,r);double vs=0;int vr=0;int vm=VisibleConsensus(f,r,out vs,out vr);bool core=CoreVisible(f,r);
  var c=new WlCand();c.R=r;c.Q=m.Quality;c.A=m.A;c.C=m.C;c.Head=p.Head;c.Middle=p.Middle;c.Lower=p.Lower;c.ColorHead=p.ColorHead;c.ColorMiddle=p.ColorMiddle;c.ColorLower=p.ColorLower;c.TopTwo=p.TopTwo;c.Core=p.Core;c.Strong=p.Strong;c.Mask=p.Mask;c.Reliable=p.Reliable;c.Vis=vm>0?vs:0;c.VisRegions=vm>0?vr:0;c.CoreOk=core;
  double head=.58*p.Head+.42*p.ColorHead;
  double shirt=.55*(.5*(p.Middle+p.Lower))+.45*(.5*(p.ColorMiddle+p.ColorLower));
  double visN=Clamp((c.Vis-1.0)/1.7,0,1);
  WlStrictColor(f,r,out c.ShirtColor,out c.HeadColor);
  c.Identity=.24*m.Quality+.10*m.C+.18*head+.12*shirt+.10*visN+.14*c.ShirtColor+.12*c.HeadColor;
  c.Hr=r.Height/(double)Math.Max(1,origH);c.Wr=r.Width/(double)Math.Max(1,origW);
  return c;
 }
 bool WlSeparate(Rectangle a,Rectangle b){
  double ax=a.X+a.Width*.5,bx=b.X+b.Width*.5,ay=a.Y+a.Height*.5,by=b.Y+b.Height*.5;
  return Math.Abs(ax-bx)>Math.Max(6,Math.Min(a.Width,b.Width)*.34)||Math.Abs(ay-by)>Math.Max(6,Math.Min(a.Height,b.Height)*.24);
 }
 void CaptureWlMotion(Pixels f,Rectangle r){
  if(r.Width<12||r.Height<16)return;wlMotionBox=r;int k=0;
  for(int row=0;row<12;row++){
   int y=r.Y+(int)Math.Round(r.Height*(row+.5)/12.0);if(y<0)y=0;if(y>=f.H)y=f.H-1;
   for(int col=0;col<8;col++){int x=r.X+(int)Math.Round(r.Width*(col+.5)/8.0);if(x<0)x=0;if(x>=f.W)x=f.W-1;int p=y*f.W+x;wlMotionRef[k]=f.L[p];wlMotionRefU[k]=f.U[p];wlMotionRefV[k]=f.V[p];k++;}
  }
  wlMotionValid=true;
 }
 double WlMotionSad(Pixels f,int sx,int sy){
  int k=0;double sad=0;
  for(int row=0;row<12;row++){
   int y=wlMotionBox.Y+(int)Math.Round(wlMotionBox.Height*(row+.5)/12.0)+sy;if(y<0||y>=f.H)return 1e9;
   for(int col=0;col<8;col++){int x=wlMotionBox.X+(int)Math.Round(wlMotionBox.Width*(col+.5)/8.0)+sx;if(x<0||x>=f.W)return 1e9;int p=y*f.W+x;
    sad+=Math.Abs(f.L[p]-wlMotionRef[k])+.6*(Math.Abs(f.U[p]-wlMotionRefU[k])+Math.Abs(f.V[p]-wlMotionRefV[k]));k++;}
  }
  return sad/96.0;
 }
 bool EstimateWlTorsoMotion(Pixels f,double dt,out double dx,out double dy,out double conf,out double sad){
  dx=dy=0;conf=0;sad=1e9;wlTryOk=false;wlTrySad=1e9;wlTryZero=1e9;wlTryDx=wlTryDy=0;if(!wlMotionValid)return false;
  double mean=0;for(int i=0;i<96;i++)mean+=wlMotionRef[i];mean/=96;double var=0;for(int i=0;i<96;i++){double d=wlMotionRef[i]-mean;var+=d*d;}if(var<48)return false;
  int maxDx=46,maxDy=24;
  int bx=0,by=0;double best=1e9;
  for(int ox=-maxDx;ox<=maxDx;ox+=2)for(int oy=-maxDy;oy<=maxDy;oy+=2){double s=WlMotionSad(f,ox,oy);if(s<best){best=s;bx=ox;by=oy;}}
  for(int ox=bx-1;ox<=bx+1;ox++)for(int oy=by-1;oy<=by+1;oy++){double s=WlMotionSad(f,ox,oy);if(s<best){best=s;bx=ox;by=oy;}}
  double zero=WlMotionSad(f,0,0);wlTrySad=best;wlTryZero=zero;wlTryDx=bx;wlTryDy=by;wlTryOk=true;
  if(best>34.0&&!(best<zero*.78&&best<42.0))return false;
  if(zero-best<1.0&&Math.Abs(bx)+Math.Abs(by)>0){bx=0;by=0;best=zero;}
  dx=bx;dy=by;sad=best;conf=Clamp(1-best/45.0,0,1);wlMotionSad=best;return conf>=.18;
 }
 double WlScore(WlCand c,double predX,double predY,double lastCx,double lastCy,double dt,bool recovering,bool slow,double elapsed){
  double expRatio=1.0;
  double scalePen=1.10*Math.Abs(c.Hr-expRatio)+.15*Math.Abs(Math.Log(Math.Max(.3,c.Hr)/Math.Max(.3,expRatio)));
  double widthPen=.02*Math.Abs(c.Wr-.86);
  double cx=c.R.X+c.R.Width*.5,cy=c.R.Y+c.R.Height*.5;
  double motionPen;
  if(recovering){
   double dPred=Math.Sqrt((cx-predX)*(cx-predX)+(cy-predY)*(cy-predY));
   double norm=Math.Max(10,Box.Width*.55);
   motionPen=.26*Math.Min(2.5,dPred/norm);
  } else if(slow){
   double dPred=Math.Sqrt((cx-predX)*(cx-predX)+(cy-predY)*(cy-predY));
   double norm=Math.Max(10,Box.Width*.55);
   double mw=wlMotionOk?.32:(priorQuality>=.45?2.2:.10);
   motionPen=mw*Math.Min(3.0,dPred/norm);
   double speed=Math.Sqrt(vx*vx+vy*vy);
   if(!wlMotionOk&&priorQuality>=.45&&speed>12){double fx=((cx-lastCx)*vx+(cy-lastCy)*vy)/speed;double expected=speed*dt;if(fx<expected*.25)motionPen+=.10*Math.Min(1.0,(expected-fx)/Math.Max(1,expected));}
  } else {
   double dPred=Math.Sqrt((cx-predX)*(cx-predX)+(cy-predY)*(cy-predY));
   double step=Math.Sqrt(vx*vx+vy*vy)*dt;
   double norm=Math.Max(12,Box.Width*.55+step*.30);
   double mw=wlMotionOk?.38:(priorQuality>=.45?.15:.10);
   motionPen=mw*Math.Min(2.5,dPred/norm);
  }
  c.Score=c.Identity-motionPen-scalePen-widthPen;
  return c.Score;
 }
 void WlAddCoarse(Pixels f,Rectangle r,double predX,double predY,List<WlCand> all){
  if(!In(r))return;var m=Eval(f,r,predX,predY,24);if(!m.Valid)return;
  var c=new WlCand();c.R=r;c.Q=m.Quality;c.A=m.A;c.C=m.C;c.Hr=r.Height/(double)Math.Max(1,origH);c.Wr=r.Width/(double)Math.Max(1,origW);
  WlStrictColor(f,r,out c.ShirtColor,out c.HeadColor);
  c.Identity=.45*m.Quality+.15*m.C+.20*c.ShirtColor+.10*c.HeadColor-.35*Math.Abs(c.Hr-1.0);
  all.Add(c);
 }
 void WlSearch(Pixels f,double dt,bool recovering,double elapsed,out WlCand best,out List<WlCand> peaks){
  best=null;peaks=new List<WlCand>();
  double lastCx=Box.X+Box.Width*.5,lastCy=Box.Y+Box.Height*.5;
  double speed=Math.Sqrt(vx*vx+vy*vy),stepSpeed=speed*dt;
  double predX,predY;wlMotionOk=false;wlMotionDx=wlMotionDy=wlMotionConf=0;
  if(recovering){double ex=Math.Min(elapsed,.85);predX=lastCx+Clamp(vx*ex,-85,85);predY=lastCy+Clamp(vy*ex,-55,55);}
  else{
   double mx=0,my=0,mconf=0,msad=0;
   if(priorQuality>=.45&&EstimateWlTorsoMotion(f,dt,out mx,out my,out mconf,out msad)){wlMotionOk=true;wlMotionDx=mx;wlMotionDy=my;wlMotionConf=mconf;predX=lastCx+Clamp(mx,-36,36);predY=lastCy+Clamp(my,-24,24);stepSpeed=Math.Max(stepSpeed,Math.Sqrt(mx*mx+my*my));}
   else{predX=lastCx+Clamp(vx*dt,-46,46);predY=lastCy+Clamp(vy*dt,-30,30);}
  }
  bool slow=stepSpeed<8.0;
  int baseH=Math.Max(16,origH);
  var widths=new List<int>();
  foreach(double wf in new double[]{.56,.66,.78,.90,1.0,1.08}){int ww=Math.Max(12,(int)Math.Round(origW*wf));if(!widths.Contains(ww))widths.Add(ww);}
  if(!recovering&&Box.Width>=12&&!widths.Contains(Box.Width))widths.Add(Box.Width);
  double cx0,cx1,cy0,cy1;int step;
  if(recovering){
   int rx=(int)Math.Round(Clamp(Math.Max(28,Box.Width*1.1+Math.Abs(vx)*Math.Min(elapsed,.7)*.5),28,92));
   int ry=(int)Math.Round(Clamp(Math.Max(22,Box.Height*.55+Math.Abs(vy)*Math.Min(elapsed,.7)*.5),22,58));
   cx0=predX-rx;cx1=predX+rx;cy0=predY-ry;cy1=predY+ry;step=4;
  } else if(slow){
   int rx=(int)Math.Round(Clamp(Math.Max(16,Math.Max(Box.Width*.70,stepSpeed*1.2+8)),16,24));
   int ry=(int)Math.Round(Clamp(Math.Max(12,Math.Max(Box.Height*.28,Math.Abs(vy)*dt*1.2+6)),12,20));
   cx0=predX-rx;cx1=predX+rx;cy0=predY-ry;cy1=predY+ry;step=3;
  } else {
   int rx=(int)Math.Round(Clamp(Math.Max(26,stepSpeed*1.5+10),26,52));
   int ry=(int)Math.Round(Clamp(Math.Max(18,Math.Abs(vy)*dt*1.4+12),18,34));
   cx0=Math.Min(lastCx,predX)-rx;cx1=Math.Max(lastCx,predX)+rx;cy0=Math.Min(lastCy,predY)-ry;cy1=Math.Max(lastCy,predY)+ry;step=5;
  }
  var coarse=new List<WlCand>();
  foreach(int bw in widths){
   int xlo=Math.Max(0,(int)Math.Round(cx0-bw*.5)),xhi=Math.Min(w-bw,(int)Math.Round(cx1-bw*.5));
   int ylo=Math.Max(0,(int)Math.Round(cy0-baseH*.5)),yhi=Math.Min(h-baseH,(int)Math.Round(cy1-baseH*.5));
   for(int y=ylo;y<=yhi;y+=step)for(int x=xlo;x<=xhi;x+=step)WlAddCoarse(f,new Rectangle(x,y,bw,baseH),predX,predY,coarse);
  }
  coarse.Sort(delegate(WlCand a,WlCand b){return b.Identity.CompareTo(a.Identity);});
  var seeds=new List<WlCand>();
  foreach(var c in coarse){
   bool near=false;foreach(var s in seeds)if(!WlSeparate(c.R,s.R)){near=true;break;}
   if(near)continue;seeds.Add(c);if(seeds.Count>=12)break;
  }
  if(Box.Width>=12&&In(Box)){var bc=WlEval(f,Box,predX,predY,24);if(bc!=null){WlScore(bc,predX,predY,lastCx,lastCy,dt,recovering,slow,elapsed);peaks.Add(bc);}}
  foreach(var seed in seeds){
   Rectangle bestRect=seed.R;double bestQ=seed.Q;
   for(int dy=-2;dy<=2;dy++)for(int dx=-2;dx<=2;dx++){
    var rr=new Rectangle(seed.R.X+dx,seed.R.Y+dy,seed.R.Width,seed.R.Height);if(!In(rr))continue;var mm=Eval(f,rr,predX,predY,24);if(!mm.Valid)continue;double qq=.58*mm.Quality+.42*mm.C;if(qq>bestQ){bestQ=qq;bestRect=rr;}
   }
   var variants=new List<Rectangle>();variants.Add(bestRect);
   variants.Add(new Rectangle(bestRect.X-2,bestRect.Y,bestRect.Width+2,bestRect.Height));
   variants.Add(new Rectangle(bestRect.X-2,bestRect.Y,bestRect.Width-2,bestRect.Height));
   variants.Add(new Rectangle(bestRect.X,bestRect.Y-2,bestRect.Width,bestRect.Height+2));
   variants.Add(new Rectangle(bestRect.X,bestRect.Y+2,bestRect.Width,bestRect.Height-2));
   WlCand bestVar=null;
   foreach(var vr in variants){if(!In(vr))continue;var vc=WlEval(f,vr,predX,predY,24);if(vc==null)continue;WlScore(vc,predX,predY,lastCx,lastCy,dt,recovering,slow,elapsed);if(bestVar==null||vc.Score>bestVar.Score)bestVar=vc;}
   if(bestVar!=null)peaks.Add(bestVar);
  }
  if(recovering&&(peaks.Count==0||!WlAccept(best,false)||elapsed>.30)){
   var globalCoarse=new List<WlCand>();
   foreach(double wf in new double[]{.58,.74,.90,1.04}){int bw=Math.Max(12,(int)Math.Round(origW*wf));for(int y=0;y+baseH<=h;y+=8)for(int x=0;x+bw<=w;x+=8)WlAddCoarse(f,new Rectangle(x,y,bw,baseH),predX,predY,globalCoarse);}
   globalCoarse.Sort(delegate(WlCand a,WlCand b){return b.Identity.CompareTo(a.Identity);});
   int n=0;foreach(var c in globalCoarse){bool near=false;foreach(var p in peaks)if(!WlSeparate(c.R,p.R)){near=true;break;}if(near)continue;var vc=WlEval(f,c.R,predX,predY,24);if(vc==null)continue;WlScore(vc,predX,predY,lastCx,lastCy,dt,recovering,slow,elapsed);peaks.Add(vc);n++;if(n>=8)break;}
  }
  peaks.Sort(delegate(WlCand a,WlCand b){return b.Score.CompareTo(a.Score);});
  var distinct=new List<WlCand>();
  foreach(var p in peaks){bool near=false;foreach(var d in distinct)if(!WlSeparate(p.R,d.R)){near=true;break;}if(near)continue;distinct.Add(p);}
  peaks=distinct;if(peaks.Count>0)best=peaks[0];
  wlDebug=String.Format(CultureInfo.InvariantCulture,"mode={0} slow={1} step={2:F1} pred={3:F1},{4:F1} best={5:F2}/{6:F2} @{7},{8} {9}x{10}",recovering?"rec":"live",slow?"1":"0",stepSpeed,predX,predY,best!=null?best.Identity:0,best!=null?best.Score:0,best!=null?best.R.X:-1,best!=null?best.R.Y:-1,best!=null?best.R.Width:0,best!=null?best.R.Height:0);
  if(best!=null)wlDebug+=String.Format(CultureInfo.InvariantCulture," q={0:F2} c={1:F2} sc={2:F2} hc={3:F2} top={4:F2} ch={5:F2} sum={6:F2} rel={7}",best.Q,best.C,best.ShirtColor,best.HeadColor,best.TopTwo,best.ColorHead,best.ColorMiddle+best.ColorLower,best.Reliable?1:0);
  if(wlMotionOk)wlDebug+=String.Format(CultureInfo.InvariantCulture," mot={0:F0},{1:F0} mc={2:F2} sad={3:F1}",wlMotionDx,wlMotionDy,wlMotionConf,wlMotionSad);
  else if(wlTryOk)wlDebug+=String.Format(CultureInfo.InvariantCulture," motFAIL b={0:F0},{1:F0} sad={2:F1} z={3:F1}",wlTryDx,wlTryDy,wlTrySad,wlTryZero);
  for(int pi=0;pi<Math.Min(3,peaks.Count);pi++){var pp=peaks[pi];wlDebug+=String.Format(CultureInfo.InvariantCulture," |{0}@{1},{2} {3}x{4} id{5:F2} s{6:F2} d{7:F1}",pi,pp.R.X,pp.R.Y,pp.R.Width,pp.R.Height,pp.Identity,pp.Score,Math.Sqrt(Math.Pow(pp.R.X+pp.R.Width*.5-predX,2)+Math.Pow(pp.R.Y+pp.R.Height*.5-predY,2)));}
 }
 bool WlAccept(WlCand c,bool strongOnly){
  if(c==null)return false;
  if(!strongOnly){
   if(c.Identity<.38||c.Q<.20||c.ColorHead<.55||c.ColorMiddle+c.ColorLower<.82||c.TopTwo<.18||c.ShirtColor<.34||c.HeadColor<.30)return false;
   return true;
  }
  if(c.Identity<.52||c.Q<.36||c.ColorHead<.70||c.ColorMiddle+c.ColorLower<1.08||c.TopTwo<.42||c.ShirtColor<.55||c.HeadColor<.42)return false;
  return true;
 }
 bool WlStrong(WlCand c){
  return c!=null&&c.Identity>=.68&&c.Q>=.58&&c.TopTwo>=.68&&c.ColorHead>=.78&&c.ColorMiddle+c.ColorLower>=1.35&&c.ShirtColor>=.65&&c.HeadColor>=.50&&(c.Reliable||c.CoreOk);
 }
 void WlHold(double dt,bool ambiguous){
  partialEvidence=0;
  if(!wlHoldActive){wlHoldActive=true;wlHoldElapsed=0;}
  StopMotion();stable=strongRun=0;ambiguityHold=false;
  lost+=Math.Max(.005,dt);wlHoldElapsed+=Math.Max(.005,dt);
  State=lost>=Clamp(HoldSeconds,.75,10)?"LOST":"HOLD";
  if(State=="LOST")Aim(Window.Wide,dt);
  Info=ambiguous?"Ada dua target mirip. Menunggu target yang sama.":State=="LOST"?"Target hilang. Mencari target yang sama.":"Target meragukan. Menunggu target yang sama.";
 }
 void WlRecover(Pixels f,double dt,double seconds){
  if(wlBlobReady){WlBlobRecover(f,dt,seconds);return;}
  WlCand best;List<WlCand> peaks;WlSearch(f,dt,true,lost,out best,out peaks);
  bool ok=best!=null&&WlAccept(best,true);
  if(ok){
   var close=new List<WlCand>();
   foreach(var p in peaks){if(p==best)continue;if(!WlSeparate(p.R,best.R))continue;if(Math.Abs(p.Hr-best.Hr)>.18)continue;double dx=p.R.X+p.R.Width*.5-(best.R.X+best.R.Width*.5),dy=p.R.Y+p.R.Height*.5-(best.R.Y+best.R.Height*.5);if(dx*dx+dy*dy<Math.Pow(Math.Max(28,Box.Width*1.15),2)&&p.Identity>=Math.Max(.55,best.Identity-.22))close.Add(p);}
   if(close.Count>0)ok=false;
  }
  if(ok){
   bool same=relockCount>0&&Math.Abs(best.R.Width-relockBox.Width)<=4&&Math.Abs(best.R.Height-relockBox.Height)<=4;
   double dx=best.R.X+best.R.Width*.5-relockBox.X-relockBox.Width*.5,dy=best.R.Y+best.R.Height*.5-relockBox.Y-relockBox.Height*.5;
   double maxStep=Math.Max(12,Math.Max(relockBox.Width,best.R.Width)*.90);
   bool consistent=same&&Math.Abs(dx)<=maxStep&&Math.Abs(dy)<=maxStep*.75;
   if(consistent){relockCount++;relockElapsed+=dt;}else{relockBox=best.R;relockCount=1;relockElapsed=0;}
   relockVisible=true;Score=best.Q;AnchorColor=best.C;AnchorParts=best.TopTwo;PartsAgreed=best.Strong;
   if(relockCount>=2&&relockElapsed>=.125){
    Box=best.R;lost=0;ambiguityHold=false;stable=0;strongRun=0;relockCount=0;relockElapsed=0;relockVisible=false;relockBox=Rectangle.Empty;wlHoldActive=false;wlHoldElapsed=0;weakSpan=0;lastWeakMask=0;lastWeakTop=0;RelockReason="";
    priorQuality=best.Q;priorColor=best.C;State=WlStrong(best)?"TRACKING":"DEGRADED";Info="Target yang sama muncul lagi.";
    CaptureWlMotion(f,Box);FrameTarget(dt,State=="DEGRADED",0);return;
   }
   WlHold(dt,false);Info="Target terlihat (1/2). Menunggu konfirmasi.";return;
  }
  relockCount=0;relockElapsed=0;relockVisible=false;relockBox=Rectangle.Empty;
  WlHold(dt,false);
  if(!String.IsNullOrEmpty(wlDebug))Info=Info+" · "+wlDebug;
 }
 void WorshipTick(Pixels f,double dt,double seconds){
  if(State=="HOLD"||State=="LOST"){WlRecover(f,dt,seconds);return;}
  if(wlBlobReady){WorshipBlobTick(f,dt,seconds);return;}
  WlCand best;List<WlCand> peaks;WlSearch(f,dt,false,0,out best,out peaks);
  bool ok=WlAccept(best,false);
  bool ambiguous=false;
  if(ok){
   foreach(var p in peaks){
    if(p==best)continue;if(!WlSeparate(p.R,best.R))continue;if(Math.Abs(p.Hr-best.Hr)>.16)continue;
    double rdx=p.R.X+p.R.Width*.5-(best.R.X+best.R.Width*.5),rdy=p.R.Y+p.R.Height*.5-(best.R.Y+best.R.Height*.5);
    if(rdx*rdx+rdy*rdy>Math.Pow(Math.Max(24,Box.Width*1.05),2))continue;
    if(p.Identity<Math.Max(.55,best.Identity-.24))continue;
    if(p.Score<best.Score-.06)continue;
    double predX=Box.X+Box.Width*.5+Clamp(vx*dt,-46,46),predY=Box.Y+Box.Height*.5+Clamp(vy*dt,-30,30);
    double bestD=Math.Sqrt(Math.Pow(best.R.X+best.R.Width*.5-predX,2)+Math.Pow(best.R.Y+best.R.Height*.5-predY,2));
    double rivalD=Math.Sqrt(Math.Pow(p.R.X+p.R.Width*.5-predX,2)+Math.Pow(p.R.Y+p.R.Height*.5-predY,2));
    if(best.Identity>=.50&&bestD+3<rivalD)continue;
    ambiguous=true;break;
   }
  }
  if(!ok||ambiguous){
   if(!String.IsNullOrEmpty(wlDebug))wlDebug=(ok?"ambiguous ":"reject ")+wlDebug;
   WlHold(dt,ambiguous);return;
  }
  double lastCx=Box.X+Box.Width*.5,lastCy=Box.Y+Box.Height*.5;
  double cx=best.R.X+best.R.Width*.5,cy=best.R.Y+best.R.Height*.5;
  double dx=cx-lastCx,dy=cy-lastCy;
  double speed=Math.Sqrt(vx*vx+vy*vy),stepSpeed=speed*dt;
  bool fast=stepSpeed>=8.0;
  if(fast){vx=.25*vx+.75*Clamp(dx/dt,-340,340);vy=.25*vy+.75*Clamp(dy/dt,-220,220);}
  else{vx=.35*vx+.65*Clamp(dx/dt,-280,280);vy=.35*vy+.65*Clamp(dy/dt,-180,180);}
  Box=best.R;wlLastGood=Box;wlLastVx=vx;wlLastVy=vy;
  priorQuality=.82*priorQuality+.18*best.Q;priorColor=.82*priorColor+.18*best.C;
  bool strong=WlStrong(best);
  if(strong){stable+=dt;strongRun+=dt;weakSpan=0;lastWeakMask=0;lastWeakTop=0;State="TRACKING";Info="Mengikuti target pilihan.";}
  else{stable=0;strongRun=0;weakSpan+=dt;State="DEGRADED";Info="Cocok rendah; bagian tubuh dan arah gerak masih cocok.";}
  lost=0;relockCount=0;relockElapsed=0;relockVisible=false;relockBox=Rectangle.Empty;ambiguityHold=false;wlHoldActive=false;wlHoldElapsed=0;
  Score=best.Q;AnchorColor=best.C;AlternateScore=peaks.Count>1?peaks[1].Score:0;PartsAgreed=best.Strong;AnchorParts=best.TopTwo;
  CaptureWlMotion(f,Box);
  FrameTarget(dt,!strong,dx);
 }

 public void Tick(Pixels f,double seconds){
  Emit=false;if(!Armed)return;Emit=true;double dt=Clamp(seconds,.005,.35);if(f.W!=w||f.H!=h){NoFrame();return;}
  if(Worship){WorshipTick(f,dt,seconds);return;}
  if(lastTrackBox.Width>0){stepHistI=(stepHistI+1)&3;stepHistX[stepHistI]=Math.Abs(Box.X+Box.Width*.5-(lastTrackBox.X+lastTrackBox.Width*.5));stepHistY[stepHistI]=Math.Abs(Box.Y+Box.Height*.5-(lastTrackBox.Y+lastTrackBox.Height*.5));recentStepX=0;recentStepY=0;for(int si=0;si<4;si++){if(stepHistX[si]>recentStepX)recentStepX=stepHistX[si];if(stepHistY[si]>recentStepY)recentStepY=stepHistY[si];}}
  lastTrackBox=Box;
  if(State=="LOST" || State=="HOLD"){
   // A rejected global match must not fall through to the more permissive local tracker.
   if(!TryReidentify(f,dt)){Hold(seconds,dt,false);if(!String.IsNullOrEmpty(RelockReason))Info=Info+" · "+RelockReason;}
   return;
  }
  Match alt;var best=Search(f,seconds,out alt);Score=best.Valid?best.Quality:0;AlternateScore=alt.Valid?alt.Quality:0;AnchorColor=best.Valid?best.C:0;PartsAgreed=0;AnchorParts=0;
  if(Box.Width*origH<Box.Height*origW*.82){
   var wideRep=FindWideReplacement(f,dt);
   if(wideRep.Valid){partialEvidence=0;Hold(seconds,dt,false);Info="Profil target berubah; menunggu target yang sama.";return;}
  }
  bool anchored=false;double contErr=0;
  if(ContinuityCandidate(f,best,dt,out contErr))anchored=true;
  else if(alt.Valid&&ContinuityCandidate(f,alt,dt,out contErr)){
   var oldBest=best;best=alt;alt=oldBest;anchored=true;
   Score=best.Valid?best.Quality:0;AlternateScore=alt.Valid?alt.Quality:0;AnchorColor=best.Valid?best.C:0;
  }
  bool localAnchor=false;
  bool preAmb=best.Valid&&alt.Valid&&alt.Quality>=best.Quality-.028&&alt.A>=best.A-.045&&alt.Quality>.69;
  if(preAmb){var bp0=Parts(f,best.R);var ap0=Parts(f,alt.R);preAmb=bp0.Reliable&&ap0.Reliable;}
  if((preAmb||(recentStepX>3.5&&recentStepX<20&&(best.Quality>=.80||alt.Quality>=.60)))&&(!anchored||Box.Width*origH<Box.Height*origW*.90)){
   var fc=FindContinuity(f,dt);
   if(fc.Valid){
    Match other=new Match();
    if(best.Valid&&Separate(best.R,fc.R))other=best;
    if(alt.Valid&&Separate(alt.R,fc.R)&&(!other.Valid||alt.Quality>other.Quality))other=alt;
    best=fc;alt=other;anchored=true;localAnchor=true;
    Score=best.Quality;AlternateScore=alt.Valid?alt.Quality:0;AnchorColor=best.C;
   }
  }
  bool ambiguous=best.Valid&&alt.Valid&&alt.Quality>=best.Quality-.028&&alt.A>=best.A-.045&&alt.Quality>.69;
  // Two similar targets means two real people, not a person next to a pulpit or background blob.
  if(ambiguous){var bp=Parts(f,best.R);var ap=Parts(f,alt.R);ambiguous=bp.Reliable&&ap.Reliable;}
  if(ambiguous&&anchored&&(everStrong>=.375||best.Quality<.985||alt.Quality<best.Quality-.005||best.A<.97||alt.A<.97)){
   bool peer=Math.Abs(alt.R.Y-best.R.Y)<=Math.Max(3,best.R.Height*.10)&&Math.Abs(alt.R.Height-best.R.Height)<=best.R.Height*.18&&alt.C>=best.C-.10;
   if(peer){ambiguous=false;}
  }
  bool localMatch=false,consistentWalk=false;
  bool shapeJump=best.Valid && best.R.Width>Box.Width*1.34 && Box.Width*origH<Box.Height*origW*.82;
  if(shapeJump && ProfileReplaced(f,best,dt)){Hold(seconds,dt,false);return;}
  bool distant=best.Valid && (shapeJump || PredictionError(best.R,dt)>Math.Max(9,Box.Width*.40));
  if(IdentityImpostor(f,best)){
   partialEvidence=0;Hold(seconds,dt,false);Info="Pola warna pakaian berbeda; menunggu target yang sama.";return;
  }
  if(ambiguous || distant || best.Quality<.925 || alt.Quality>best.Quality-.08 || Box.Width*origH<Box.Height*origW*.91) {
    var candidate=FollowTurn(f,dt,best,alt);
    consistentWalk=candidate.Valid && (FollowsPath(candidate,dt) || (candidate.Quality>.86 && candidate.C>.90 && PredictionError(candidate.R,dt)<=Math.Max(6,Box.Width*.21)));
    bool ambiguousOk=!ambiguous || (candidate.Valid&&candidate.Quality>=best.Quality-.06&&candidate.A>=best.A-.06&&candidate.C>=.74&&(CoreVisible(f,candidate.R)||Parts(f,candidate.R).Reliable));
    if(candidate.Valid && !localAnchor && ambiguousOk && (ambiguous || distant || candidate.Quality>best.Quality+.012 || consistentWalk && (candidate.Quality>=best.Quality-.05 || PredictionError(best.R,dt)>Box.Width*.22))) {
        best=candidate;localMatch=true;ambiguous=false;
        Score=best.Quality;AnchorColor=best.C;
    }
  }
  // Reject a sharp reversal toward a stationary background singer when appearance also changes.
  double step=best.R.X+best.R.Width*.5-Box.X-Box.Width*.5;
  bool reversal=State=="TRACKING" && Math.Abs(vx)*dt>1.5 && step*vx<0 &&
      Math.Abs(step)>1 && best.Quality<.82 && best.Quality>=.68 && PredictionError(best.R,dt)>Math.Max(3,Box.Width*.11);
  bool jumpHold=!localMatch && (reversal || (distant && best.Quality>.70));
  double threshold=Sensitivity==0?.76:Sensitivity==2?.64:.67;
  bool continuing=State=="TRACKING"||State=="DEGRADED";
  // A passer can change the edges while the stationary WL stays visible in the centre.
  bool stationary=best.Valid && best.R==Box && PredictionError(Box,dt)<1 &&
      best.Quality>=.81 && best.C>=.90 && AlternateScore<best.Quality-.08 && CoreVisible(f,Box);
  bool continuityVisible=false;
  if(best.Valid&&(anchored||(best.Quality>=.68&&best.C>=.8&&PredictionError(best.R,dt)<Math.Max(5,Box.Width*.28)&&CoreVisible(f,best.R)))){
   var cp=Parts(f,best.R);
   bool upper=cp.Head>=.95&&cp.ColorHead>=.92&&cp.Core>=.95&&cp.ColorCore>=.92;
   continuityVisible=CoreVisible(f,best.R)||(best.R.Width*origH<best.R.Height*origW*.85)||upper;
  }
  bool cvOverride=continuityVisible && (recentStepX>2.5||recentStepY>2.5||localAnchor);
  bool abrupt=!stationary && (!localMatch||!consistentWalk) && State=="TRACKING"&&everStrong>=.75&&priorQuality>.91&&best.Valid&&best.Quality<priorQuality-.105&&best.C<priorColor-.037;
  bool good=false;
  if(best.Valid){
   if(!localMatch){
    if(!anchored){if(best.Quality>=threshold&&best.A>=threshold-.06)good=best.C>=.56;}
    else if(best.Quality>=.60&&best.A>=.58)good=best.C>=.56;
   }else if(best.Quality>=.60&&best.A>=.58)good=best.C>=.70;
   good=good&&!ambiguous;
  }
  bool preReconfirmGood=good;
  bool reconfirm=State=="DEGRADED"&&good&&(best.C<priorColor-.075||best.A<priorQuality-.095);if(reconfirm)good=false;
  bool weak=false;PartMatch part=new PartMatch();
  // Low whole-box confidence alone is not enough to take control. Two immutable local anchors, motion and uniqueness must agree.
  if(!ambiguous&&(!good||abrupt)&&continuing&&everStrong>=.375&&!ambiguityHold&&weakSpan<Clamp(HoldSeconds+.65,1.4,10.0)){
   var partial=FindPartial(f,best,alt,dt,out part);
   if(partial.Valid){bool maskedPart=(part.Head<.66||part.Middle<.66||part.Lower<.66);
    if((!abrupt&&!reconfirm)||maskedPart&&part.TopTwo>=.85&&part.Strong>=2){best=partial;weak=true;good=false;Score=best.Quality;AnchorColor=best.C;PartsAgreed=part.Strong;AnchorParts=part.TopTwo;}}
  }
  // Torso anchor bridge: head bow, hand/mic, pointing arm, and bounded occlusion must not drop a valid locked body.
  if(!weak&&!ambiguous&&continuing&&everStrong>=.375&&!ambiguityHold&&(!good||abrupt||reconfirm||jumpHold)){
   PartMatch tp;double ts;bool both;
   var torso=FindTorso(f,best,alt,dt,out tp,out ts,out both);
   if(torso.Valid){
    bool headCompromised=tp.Head<.70||tp.ColorHead<.75;
    bool overrideGate=(!abrupt&&!reconfirm)||headCompromised;
    double cap=Clamp(HoldSeconds+.65,1.4,10.0);
    if(overrideGate&&(weakSpan<cap||both||headCompromised||jumpHold)){best=torso;weak=true;good=false;Score=best.Quality;AnchorColor=best.C;PartsAgreed=tp.Strong;AnchorParts=tp.TopTwo;part=tp;}
   }
  }
  // Visible-patch bridge when chest/torso anchor is covered by hand+mic; intact parts + continuity + uniqueness only.
  if(!weak&&!ambiguous&&continuing&&everStrong>=.375&&!ambiguityHold&&(!good||abrupt||reconfirm||jumpHold)){
   PartMatch vp;double vs;double rawBefore=best.Valid?best.Quality:0;
   var vis=FindVisible(f,best,alt,dt,out vp,out vs);
   if(vis.Valid){
    bool headCompromised=vp.Head<.78||vp.ColorHead<.78;
    bool strongVisible=vs>=1.15&&(vp.Head>=.75||vp.ColorHead>=.80);
    bool overrideGate=(!abrupt&&!reconfirm)||headCompromised||rawBefore<.72||strongVisible;
    bool visIdentity=vp.ColorHead>=.75;
    if(overrideGate&&visIdentity){best=vis;weak=true;good=false;Score=best.Quality;AnchorColor=best.C;PartsAgreed=vp.Strong;AnchorParts=vp.TopTwo;part=vp;}
   }
  }
  if(weak&&IdentityImpostor(f,best)){partialEvidence=0;Hold(seconds,dt,false);Info="Pola warna pakaian berbeda; menunggu target yang sama.";return;}
  bool partialRecovered=false;
  if(weak){
   bool lowerMasked=part.Head>=.74&&part.ColorHead>=.75&&part.Middle>=.50&&part.ColorMiddle>=.55&&part.Lower<=.35&&part.ColorLower<=.65;
   UpdatePartialEvidence(lowerMasked,lowerMasked,dt);
   partialRecovered=lowerMasked&&partialEvidence>=1.25;
  } else partialEvidence=0;
  wlDebug=String.Format(CultureInfo.InvariantCulture,"legacy bestQ={0:F2} A={1:F2} C={2:F2} altQ={3:F2} weakSpan={4:F2} pe={5:F2} good={6} weak={7} mask={8} parts={9:F2}/{10:F2} hml={11:F2}/{12:F2}/{13:F2} chml={14:F2}/{15:F2}/{16:F2} box={17} local={18} amb={19}",best.Valid?best.Quality:0,best.Valid?best.A:0,best.Valid?best.C:0,alt.Valid?alt.Quality:0,weakSpan,partialEvidence,good?1:0,weak?1:0,part.Mask,part.Strong,part.TopTwo,part.Head,part.Middle,part.Lower,part.ColorHead,part.ColorMiddle,part.ColorLower,best.R,localMatch?1:0,ambiguous?1:0);
  if(reconfirm&&cvOverride&&preReconfirmGood&&!weak){good=true;reconfirm=false;}
  if((jumpHold||reconfirm||(abrupt&&!(cvOverride&&good)))&&!weak){Hold(seconds,dt,false);return;}
  if(!good&&!weak){Hold(seconds,dt,ambiguous);return;}
  Info=weak?"Cocok rendah; bagian tubuh dan arah gerak masih cocok.":"Mengikuti target pilihan.";
  double dx=(best.R.X+best.R.Width*.5)-(Box.X+Box.Width*.5),dy=(best.R.Y+best.R.Height*.5)-(Box.Y+Box.Height*.5);
  if(weak){vx=.82*vx+.18*Clamp(dx/dt,-170,170);vy=.82*vy+.18*Clamp(dy/dt,-120,120);weakSpan+=Math.Max(.005,seconds);lastWeakMask=part.Mask;lastWeakTop=part.TopTwo;strongRun=0;stable=0;
   if(partialRecovered){double upperConf=.45*part.Head+.20*part.ColorHead+.20*part.Middle+.15*part.ColorMiddle;State="TRACKING";Score=Clamp(upperConf,.70,.92);Info="Mengikuti target pilihan; tubuh bawah terhalang, identitas atas terkonfirmasi.";weakSpan=0;}
   else{State="DEGRADED";Info="Cocok rendah; bagian tubuh dan arah gerak masih cocok.";}}
  else{vx=.60*vx+.40*Clamp(dx/dt,-240,240);vy=.60*vy+.40*Clamp(dy/dt,-170,170);priorQuality=.82*priorQuality+.18*best.Quality;priorColor=.82*priorColor+.18*best.C;stable+=dt;strongRun+=dt;everStrong=Math.Min(12.5,everStrong+dt);if(strongRun>=.25){weakSpan=0;lastWeakMask=0;lastWeakTop=0;}State="TRACKING";}

  Box=best.R;lost=0;relockCount=0;ambiguityHold=false;
  // Never learn from degraded or uncertain observations.
  if(!weak&&!localMatch&&stable>=.5&&best.A>.84&&best.Quality>.88&&best.C>.80&&(!alt.Valid||best.Quality-alt.Quality>.045)){adapt.Read(f,Box,.06);}
  if(!weak)CaptureTorsoMotion(f,Box);
  FrameTarget(dt,weak,dx);
 }
 void UpdateSize(double dt) {
  if(sizeRefH<=0)return;
  double ratio=Clamp(sizeRefH/Math.Max(1.0,Box.Height),.35,2.85);
  double gain=1-Math.Exp(-Math.Max(.005,dt)/.85);
  sizeRatio+=(ratio-sizeRatio)*gain;
  if(sizeBand<=0)sizeBand=1;
  if(sizeRatio>sizeBand*1.07||sizeRatio<sizeBand/1.07)sizeBand=sizeRatio;
  double baseZoom=Clamp(Zoom,1.1,2.0),cap=Clamp(Math.Max(baseZoom,KeepSizeMaxZoom),1.1,2.0);
  double desired=Clamp(baseZoom*sizeBand,1.1,cap);
  double maxStep=.60*Math.Max(.005,dt);
  sizeZoom=Clamp(sizeZoom+Clamp(desired-sizeZoom,-maxStep,maxStep),1.1,cap);
  if(Math.Abs(desired-sizeZoom)<.0015)sizeZoom=desired;
 }
 void FrameTarget(double dt,bool weak,double dx) {
  double baseZoom=Clamp(Zoom,1.1,2.0),z=baseZoom;
  if(KeepSubjectSize&&sizeRefH>0){
   if(!weak&&State=="TRACKING")UpdateSize(dt);
   z=Clamp(sizeZoom,1.1,2.0);
  }
  double m=.5/z,tx=Clamp((Box.X+.5*Box.Width)/w,m,1-m),ty=Clamp((Box.Y+.5*Box.Height)/h,m,1-m);
  if(!weak && strongRun>=.375 && Math.Abs(vx)>w*.045 && Math.Sign(vx)==Math.Sign(dx))
      tx=Clamp(tx+Clamp(vx*.075/w,-.021,.021),m,1-m);
  tx=Clamp(tx,m,1-m);ty=Clamp(ty,m,1-m);
  Aim(new Window(tx,ty,z),weak?dt*.5:dt);
 }

}
public static class Demo {
 public static Bitmap Frame(int x,int y,bool visible,int other){var b=new Bitmap(320,180);using(var g=Graphics.FromImage(b)){using(var sky=new System.Drawing.Drawing2D.LinearGradientBrush(new Rectangle(0,0,320,180),Color.FromArgb(34,51,65),Color.FromArgb(62,84,86),90f))g.FillRectangle(sky,0,0,320,180);
 using(var fin=new SolidBrush(Color.FromArgb(57,75,79)))for(int k=0;k<19;k++)g.FillRectangle(fin,k*18+5,20,2,120);
 using(var warm=new SolidBrush(Color.FromArgb(246,209,150))){g.FillRectangle(warm,157,21,3,27);g.FillRectangle(warm,149,29,19,3);}
 using(var wood=new SolidBrush(Color.FromArgb(104,82,67)))g.FillRectangle(wood,0,142,320,38);
 using(var edge=new Pen(Color.FromArgb(153,120,90))){g.DrawLine(edge,0,143,320,143);g.DrawLine(edge,0,164,320,164);}
 if(other>=0){g.FillRectangle(Brushes.DarkSlateGray,other+3,121,8,19);g.FillRectangle(Brushes.DarkSlateGray,other+15,121,8,19);}if(visible){g.FillRectangle(Brushes.MidnightBlue,x+3,y+39,7,22);g.FillRectangle(Brushes.MidnightBlue,x+15,y+39,7,22);}if(other>=0){g.FillEllipse(Brushes.Bisque,other+5,69,13,14);g.FillRectangle(Brushes.MediumPurple,other,83,27,38);}
 if(visible){g.FillRectangle(Brushes.DarkSlateBlue,x,y,25,39);g.FillEllipse(Brushes.PeachPuff,x+5,y+1,15,14);g.FillRectangle(Brushes.Teal,x+1,y+16,23,23);g.DrawLine(Pens.White,x+3,y+18,x+20,y+33);g.DrawLine(Pens.Gold,x+4,y+31,x+16,y+18);}
 using(var front=new SolidBrush(Color.FromArgb(119,85,61)))g.FillPolygon(front,new[]{new Point(132,94),new Point(179,94),new Point(175,138),new Point(136,138)});
 using(var top=new SolidBrush(Color.FromArgb(186,143,95)))g.FillRectangle(top,129,90,53,6);
 g.DrawLine(Pens.DarkSlateGray,164,90,161,80);}
 return b;}
}
}
