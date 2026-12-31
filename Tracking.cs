using System;
using System.Drawing;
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
 internal bool RequiresSelection {get{return ambiguityHold && (State=="HOLD" || State=="LOST");}}
 internal bool Confirming {get{return relockCount==1 && (State=="HOLD" || State=="LOST");}}
 public bool Armed{get{return State=="TRACKING"||State=="DEGRADED"||State=="HOLD"||State=="LOST";}}
 const int NX=10,NY=12,N=NX*NY;
 static readonly int[] Weight=GridWeights();static readonly int Total=SumWeights();
 int w,h,origW,origH; double lost,vx,vy,priorQuality,priorColor,weakSpan;int strongRun,everStrong,lastWeakMask;double lastWeakTop;int stable;bool ambiguityHold;Rectangle relockBox;int relockCount;bool relockVisible;Template anchor,adapt;double[] partA=new double[40],partF=new double[40],partTmp=new double[40];bool[] fg=new bool[N];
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
  int step=r>48?6:(r>36?5:4);var all=new System.Collections.Generic.List<Match>(3200);Match best=new Match{Rank=-2};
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
  foreach(var g in new[]{best,alt}){
   if(!g.Valid||!In(g.R))continue;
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
  anchor=a;BuildForegroundMask(f,r);adapt=new Template();adapt.Read(f,r,1);w=f.W;h=f.H;origW=r.Width;origH=r.Height;cachedW=cachedH=0;vx=vy=0;Box=r;lost=0;relockCount=0;relockBox=Rectangle.Empty;ambiguityHold=false;priorQuality=priorColor=1;weakSpan=0;lastWeakMask=0;lastWeakTop=0;strongRun=everStrong=0;PartsAgreed=0;AnchorParts=0;AlternateScore=0;AnchorColor=0;stable=0;State="TRACKING";Goal=View;panVX=panVY=zoomV=0;Info="Target terkunci.";Score=1;sizeRefH=r.Height;sizeRatio=1;sizeBand=1;sizeZoom=Clamp(Zoom,1.1,2.0);motionValid=false;Emit=true;FrameTarget(0,false,0);
 }
 public void Pause(){State="PAUSED";StopMotion();Info="Gerakan otomatis mati.";motionValid=false;Emit=false;}
 public void Wide(){View=Goal=Window.Wide;panVX=panVY=zoomV=0;Box=Rectangle.Empty;sizeRefH=0;sizeRatio=1;sizeBand=1;sizeZoom=Clamp(Zoom,1.1,2.0);State="PAUSED";Info="Frame lebar. Pilih orang untuk mulai lagi.";motionValid=false;Emit=true;}
 public void TakeWide(){if(ExternalMotion){Goal=Window.Wide;panVX=panVY=zoomV=0;}else Wide();State="LOST";Info="Target hilang. Pilih ulang; tidak mencari orang baru.";motionValid=false;}
 public void NoFrame(){Pause();Info="Preview putus. Frame ditahan; sambungkan dan pilih ulang.";motionValid=false;}
 void Ease(Window aim,double dt){double gain=1-Math.Exp(-dt*4.5),move=Math.Max(.002,Math.Min(.16,.78*dt));double z=View.Z+Clamp((aim.Z-View.Z)*gain,-1.2*dt,1.2*dt);if(Math.Abs(z-aim.Z)<.001)z=aim.Z;double m=.5/z;double x=View.X+Clamp((aim.X-View.X)*gain,-move,move),y=View.Y+Clamp((aim.Y-View.Y)*gain,-move,move);View=new Window(Clamp(x,m,1-m),Clamp(y,m,1-m),z);}
 public void SeedView(Window v){View=Goal=v;panVX=panVY=zoomV=0;}
 void StopMotion(){Goal=View;panVX=panVY=zoomV=0;}
 void Aim(Window v,double dt){Goal=v;if(!ExternalMotion)Ease(v,dt);}
 public bool MotionPending{get{return ExternalMotion&&Armed&&State!="HOLD"&&(Math.Abs(View.X-Goal.X)>.00012||Math.Abs(View.Y-Goal.Y)>.00012||Math.Abs(View.Z-Goal.Z)>.00016||Math.Abs(panVX)+Math.Abs(panVY)+Math.Abs(zoomV)>.003);}}
 static double Approach(double a,double b,double step){return a+Clamp(b-a,-step,step);}
 static double Axis(double pos,double target,ref double velocity,double maxV,double accel,double dt){double d=target-pos;if(Math.Abs(d)<.00012){velocity=0;return target;}double direction=Math.Sign(d);if(velocity*direction<0){velocity=Approach(velocity,0,accel*2.1*dt);return pos+velocity*dt;}double desired=direction*Math.Min(maxV,Math.Min(Math.Abs(d)*6.2,Math.Sqrt(2*accel*Math.Abs(d))));velocity=Approach(velocity,desired,accel*dt);double delta=velocity*dt;if(Math.Abs(delta)>=Math.Abs(d)){velocity=0;return target;}return pos+delta;}
 public bool AdvanceMotion(double elapsed){if(!MotionPending)return false;double dt=Clamp(elapsed,.003,.105);double factor=State=="DEGRADED"?.55:1;var old=View;double z=Axis(old.Z,Goal.Z,ref zoomV,1.16*factor,3.7*factor,dt);z=Clamp(z,1,2);double m=.5/z,tx=Clamp(Goal.X,m,1-m),ty=Clamp(Goal.Y,m,1-m);double x=Axis(old.X,tx,ref panVX,.70*factor,2.5*factor,dt),y=Axis(old.Y,ty,ref panVY,.62*factor,2.4*factor,dt);double nx=Clamp(x,m,1-m),ny=Clamp(y,m,1-m);if(nx!=x)panVX=0;if(ny!=y)panVY=0;View=new Window(nx,ny,z);return Math.Abs(old.X-nx)+Math.Abs(old.Y-ny)+Math.Abs(old.Z-z)>.000001;}
 void Hold(double seconds,double dt,bool ambiguous) {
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
            double avs;int avr;int amc=VisibleConsensus(f,p.R,out avs,out avr);
            var ap=Parts(f,p.R);
            bool ident=ap.ColorMiddle+ap.ColorLower>=.95||ap.Strong>=1||ap.TopTwo>=.75;
            if(amc>0&&ident&&(avs>=visScore-.10||(p.Quality>visBest.Quality+.12&&avs>=visScore-.25)))visRival=true;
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
        AlternateScore=Math.Max(AlternateScore,rival.Quality);
        if(rival.Quality>=Score-.028 && rival.A>=best.A-.045 && rival.Quality>.69)rivalAmbiguous|=Parts(f,rival.R).Reliable;
    }
    if(rivalAmbiguous){ambiguityHold=true;RelockReason="Kandidat "+Math.Round(Score*100)+"% ditolak: ada rival mirip.";relockVisible=false;return none;}
    relockVisible=false;
    return best;
 }
 bool TryReidentify(Pixels f,double dt) {
    var re=Reidentify(f);
    if(!re.Valid){relockCount=0;relockVisible=false;return false;}
    bool sameSize=relockCount>0&&Math.Abs(re.R.Width-relockBox.Width)<=4&&Math.Abs(re.R.Height-relockBox.Height)<=4;
    double dx=re.R.X+re.R.Width*.5-relockBox.X-relockBox.Width*.5;
    double dy=re.R.Y+re.R.Height*.5-relockBox.Y-relockBox.Height*.5;
    double maxStep=Math.Max(12,Math.Max(relockBox.Width,re.R.Width)*(relockVisible?1.15:.80));
    bool movingConsistent=sameSize&&Math.Abs(dx)<=maxStep&&Math.Abs(dy)<=maxStep*.75;
    if(movingConsistent)relockCount++;
    else{relockBox=re.R;relockCount=1;}
    if(relockCount<2)return false;
    Box=re.R;vx=vy=0;lost=0;ambiguityHold=false;stable=0;strongRun=0;relockCount=0;relockVisible=false;relockBox=Rectangle.Empty;
    priorQuality=re.Quality;priorColor=re.C;weakSpan=0;lastWeakMask=0;lastWeakTop=0;RelockReason="";
    State="TRACKING";Info="Target yang sama muncul lagi.";
    CaptureTorsoMotion(f,Box);
    FrameTarget(dt,false,0);
    return true;
 }
 Match FollowTurn(Pixels f,double dt,Match best,Match alt) {
    Match none=new Match();
    if(State!="TRACKING" || everStrong<3 || ambiguityHold)return none;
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
 bool FollowsPath(Match m,double dt) {
    double dx=m.R.X+.5*m.R.Width-Box.X-.5*Box.Width;
    return Math.Abs(vx)*dt>1.0 && dx*vx>0 && PredictionError(m.R,dt)<=Math.Max(4,Box.Width*.14);
 }

 public void Tick(Pixels f,double seconds){
  Emit=false;if(!Armed)return;Emit=true;double dt=Clamp(seconds,.005,.35);if(f.W!=w||f.H!=h){NoFrame();return;}if(State=="LOST" || State=="HOLD"){
   // A rejected global match must not fall through to the more permissive local tracker.
   if(!TryReidentify(f,dt)){Hold(seconds,dt,false);if(!String.IsNullOrEmpty(RelockReason))Info=Info+" · "+RelockReason;}
   return;
  }
  Match alt;var best=Search(f,seconds,out alt);Score=best.Valid?best.Quality:0;AlternateScore=alt.Valid?alt.Quality:0;AnchorColor=best.Valid?best.C:0;PartsAgreed=0;AnchorParts=0;
  bool ambiguous=best.Valid&&alt.Valid&&alt.Quality>=best.Quality-.028&&alt.A>=best.A-.045&&alt.Quality>.69;
  // Two similar targets means two real people, not a person next to a pulpit or background blob.
  if(ambiguous){var bp=Parts(f,best.R);var ap=Parts(f,alt.R);ambiguous=bp.Reliable&&ap.Reliable;}
  bool localMatch=false,consistentWalk=false;
  bool shapeJump=best.Valid && best.R.Width>Box.Width*1.34 && Box.Width*origH<Box.Height*origW*.82;
  if(shapeJump && ProfileReplaced(f,best,dt)){Hold(seconds,dt,false);return;}
  bool distant=best.Valid && (shapeJump || PredictionError(best.R,dt)>Math.Max(9,Box.Width*.40));
  if(ambiguous || distant || best.Quality<.925 || alt.Quality>best.Quality-.08 || Box.Width*origH<Box.Height*origW*.91) {
    var candidate=FollowTurn(f,dt,best,alt);
    consistentWalk=candidate.Valid && (FollowsPath(candidate,dt) || (candidate.Quality>.86 && candidate.C>.90 && PredictionError(candidate.R,dt)<=Math.Max(6,Box.Width*.21)));
    if(candidate.Valid && (ambiguous || distant || candidate.Quality>best.Quality+.012 || consistentWalk && (candidate.Quality>=best.Quality-.05 || PredictionError(best.R,dt)>Box.Width*.22))) {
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
  bool abrupt=!stationary && !(localMatch && consistentWalk) && State=="TRACKING"&&everStrong>=6&&priorQuality>.91&&best.Valid&&best.Quality<priorQuality-.105&&best.C<priorColor-.037;
  bool good=best.Valid&&(localMatch?best.Quality>=.60&&best.A>=.58&&best.C>=.70:best.Quality>=threshold&&best.A>=threshold-.06&&best.C>=.56)&&!ambiguous;bool reconfirm=State=="DEGRADED"&&good&&(best.C<priorColor-.075||best.A<priorQuality-.095);if(reconfirm)good=false;
  bool weak=false;PartMatch part=new PartMatch();
  // Low whole-box confidence alone is not enough to take control. Two immutable local anchors, motion and uniqueness must agree.
  if(!ambiguous&&(!good||abrupt)&&continuing&&everStrong>=3&&!ambiguityHold&&weakSpan<Clamp(HoldSeconds+.65,1.4,10.0)){
   var partial=FindPartial(f,best,alt,dt,out part);
   if(partial.Valid){bool maskedPart=(part.Head<.66||part.Middle<.66||part.Lower<.66);
    if((!abrupt&&!reconfirm)||maskedPart&&part.TopTwo>=.85&&part.Strong>=2){best=partial;weak=true;good=false;Score=best.Quality;AnchorColor=best.C;PartsAgreed=part.Strong;AnchorParts=part.TopTwo;}}
  }
  // Torso anchor bridge: head bow, hand/mic, pointing arm, and bounded occlusion must not drop a valid locked body.
  if(!weak&&!ambiguous&&continuing&&everStrong>=3&&!ambiguityHold&&(!good||abrupt||reconfirm||jumpHold)){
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
  if(!weak&&!ambiguous&&continuing&&everStrong>=3&&!ambiguityHold&&(!good||abrupt||reconfirm||jumpHold)){
   PartMatch vp;double vs;double rawBefore=best.Valid?best.Quality:0;
   var vis=FindVisible(f,best,alt,dt,out vp,out vs);
   if(vis.Valid){
    bool headCompromised=vp.Head<.78||vp.ColorHead<.78;
    bool strongVisible=vs>=1.15&&(vp.Head>=.75||vp.ColorHead>=.80);
    bool overrideGate=(!abrupt&&!reconfirm)||headCompromised||rawBefore<.72||strongVisible;
    if(overrideGate){best=vis;weak=true;good=false;Score=best.Quality;AnchorColor=best.C;PartsAgreed=vp.Strong;AnchorParts=vp.TopTwo;part=vp;}
   }
  }
  if((jumpHold||abrupt||reconfirm)&&!weak){Hold(seconds,dt,false);return;}
  if(!good&&!weak){Hold(seconds,dt,ambiguous);return;}
  Info=weak?"Cocok rendah; bagian tubuh dan arah gerak masih cocok.":"Mengikuti target pilihan.";
  double dx=(best.R.X+best.R.Width*.5)-(Box.X+Box.Width*.5),dy=(best.R.Y+best.R.Height*.5)-(Box.Y+Box.Height*.5);
  if(weak){vx=.82*vx+.18*Clamp(dx/dt,-170,170);vy=.82*vy+.18*Clamp(dy/dt,-120,120);weakSpan+=Math.Max(.005,seconds);lastWeakMask=part.Mask;lastWeakTop=part.TopTwo;strongRun=0;stable=0;State="DEGRADED";}
  else{vx=.60*vx+.40*Clamp(dx/dt,-240,240);vy=.60*vy+.40*Clamp(dy/dt,-170,170);priorQuality=.82*priorQuality+.18*best.Quality;priorColor=.82*priorColor+.18*best.C;stable++;strongRun++;everStrong=Math.Min(100,everStrong+1);if(strongRun>=2){weakSpan=0;lastWeakMask=0;lastWeakTop=0;}State="TRACKING";}

  Box=best.R;lost=0;relockCount=0;ambiguityHold=false;
  // Never learn from degraded or uncertain observations.
  if(!weak&&!localMatch&&stable>=4&&best.A>.84&&best.Quality>.88&&best.C>.80&&(!alt.Valid||best.Quality-alt.Quality>.045)){adapt.Read(f,Box,.06);}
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
  if(!weak && strongRun>=3 && Math.Abs(vx)>w*.045 && Math.Sign(vx)==Math.Sign(dx))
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
