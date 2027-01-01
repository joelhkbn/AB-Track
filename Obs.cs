using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Net.WebSockets;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using J=System.Collections.Generic.Dictionary<string,object>;
namespace CunTrack {
public static class Data {
 public static J Obj(params object[] kv){var d=new J();for(int i=0;i<kv.Length;i+=2)d[(string)kv[i]]=kv[i+1];return d;}
 public static string S(J d,string k){return d.ContainsKey(k)?Convert.ToString(d[k],System.Globalization.CultureInfo.InvariantCulture):"";}
 public static double N(J d,string k){return Convert.ToDouble(d[k],System.Globalization.CultureInfo.InvariantCulture);}
 public static J Map(object o){return (J)o;}
}
public interface IObs:IDisposable{Task<J> Call(string op,J args);}
public sealed class SocketObs:IObs {
 readonly ClientWebSocket sock=new ClientWebSocket();readonly JavaScriptSerializer json=new JavaScriptSerializer{MaxJsonLength=1600000};readonly CancellationTokenSource life=new CancellationTokenSource();readonly SemaphoreSlim rpcGate=new SemaphoreSlim(1,1); public string Phase {get;private set;} public string ServerVersion {get;private set;} public long CompletedRequests{get;private set;}public long CompletedWrites{get;private set;}public long CompletedScreenshots{get;private set;}public event Action<string,long> RequestCompleted;
 static string Hash(string s){using(var sha=SHA256.Create())return Convert.ToBase64String(sha.ComputeHash(Encoding.UTF8.GetBytes(s)));}
 public static string Challenge(string pwd,string salt,string challenge){return Hash(Hash(pwd+salt)+challenge);}
 async Task Send(J obj,CancellationToken ct){var bytes=Encoding.UTF8.GetBytes(json.Serialize(obj));await sock.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,ct);}
 async Task<J> Receive(CancellationToken ct){var buf=new byte[8192];using(var ms=new MemoryStream()){WebSocketReceiveResult r;do{r=await sock.ReceiveAsync(new ArraySegment<byte>(buf),ct);if(r.MessageType==WebSocketMessageType.Close){int code=r.CloseStatus.HasValue?(int)r.CloseStatus.Value:1005;throw new IOException(CloseMessage(code));}if(r.MessageType!=WebSocketMessageType.Text)throw new IOException("OBS mengirim data biner; diperlukan obswebsocket.json.");if(ms.Length+r.Count>1500000)throw new IOException("Respons OBS terlalu besar.");ms.Write(buf,0,r.Count);}while(!r.EndOfMessage);return json.Deserialize<J>(Encoding.UTF8.GetString(ms.ToArray()));}}
 public static string CloseMessage(int code){string reason;
  switch(code){case 4009:reason="Password ditolak OBS. Salin ulang password dari Tools → WebSocket Server Settings.";break;case 4010:reason="Versi RPC tidak didukung (perlu OBS WebSocket v5).";break;case 4002:reason="OBS tidak bisa mendekode pesan.";break;case 4005:case 4006:reason="Data handshake ditolak OBS.";break;case 1000:reason="Server mengakhiri koneksi.";break;case 1006:case 1005:reason="Server menutup tanpa memberikan alasan.";break;default:reason="Server menutup sesi.";break;}return "OBS menutup koneksi ("+code+"). "+reason;}
 CancellationTokenSource Timeout(){var t=CancellationTokenSource.CreateLinkedTokenSource(life.Token);t.CancelAfter(4000);return t;}
 public async Task Open(int port,string password){if(port<1||port>65535)throw new ArgumentOutOfRangeException("port");sock.Options.Proxy=null;sock.Options.AddSubProtocol("obswebsocket.json");
  try{Phase="1/4 • koneksi TCP/WebSocket";using(var t=Timeout()){await sock.ConnectAsync(new Uri("ws://127.0.0.1:"+port+"/"),t.Token);}
  Phase="2/4 • menunggu Hello OBS (op 0)";J h;using(var t=Timeout()){h=await Receive(t.Token);}if(Data.N(h,"op")!=0)throw new IOException("Endpoint ini bukan obs-websocket v5.");var hello=Data.Map(h["d"]);if(Data.N(hello,"rpcVersion")<1)throw new IOException("Versi RPC OBS tidak didukung.");ServerVersion=Data.S(hello,"obsWebSocketVersion");var body=Data.Obj("rpcVersion",1,"eventSubscriptions",0);
  if(hello.ContainsKey("authentication")){var a=Data.Map(hello["authentication"]);if(Data.S(a,"salt")==""||Data.S(a,"challenge")=="")throw new IOException("Tantangan autentikasi OBS tidak lengkap.");if(String.IsNullOrEmpty(password))throw new IOException("OBS mewajibkan password. Salin dari pengaturan server.");body["authentication"]=Challenge(password,Data.S(a,"salt"),Data.S(a,"challenge"));}
  Phase="3/4 • autentikasi Identify (op 1 → 2)";J reply;using(var t=Timeout()){await Send(Data.Obj("op",1,"d",body),t.Token);body.Clear();reply=await Receive(t.Token);}if(Data.N(reply,"op")!=2)throw new IOException("OBS tidak memberi konfirmasi Identified.");if(Data.N(Data.Map(reply["d"]),"negotiatedRpcVersion")!=1)throw new IOException("Negosiasi RPC OBS tidak sesuai.");
  Phase="4/4 • pemeriksaan GetVersion";var v=await Call("GetVersion",new J());ServerVersion=Data.S(v,"obsWebSocketVersion");Phase="TERSAMBUNG";
  }catch(Exception ex){string m=ex is OperationCanceledException?"Waktu tunggu habis.":ex is WebSocketException?"WebSocket terputus ("+((WebSocketException)ex).WebSocketErrorCode+").":ex is IOException?ex.Message:"Respons OBS tidak sesuai ("+ex.GetType().Name+").";throw new IOException(Phase+": "+m);}
 }
 static readonly HashSet<string> allowed=new HashSet<string>{ "GetVersion","GetVideoSettings","GetSceneItemList","GetSceneItemTransform","GetSourceScreenshot","SetSceneItemTransform"};
 public async Task<J> Call(string op,J args){if(!allowed.Contains(op))throw new InvalidOperationException("Operasi tidak diizinkan.");using(var t=Timeout()){await rpcGate.WaitAsync(t.Token);try{string id=Guid.NewGuid().ToString("N");
 await Send(Data.Obj("op",6,"d",Data.Obj("requestType",op,"requestId",id,"requestData",args)),t.Token);var packet=await Receive(t.Token);if(Data.N(packet,"op")!=7)throw new IOException("Respons OBS tidak sesuai.");var d=Data.Map(packet["d"]);if(Data.S(d,"requestId")!=id||Data.S(d,"requestType")!=op)throw new IOException("Respons OBS tidak cocok.");var status=Data.Map(d["requestStatus"]);if(!Convert.ToBoolean(status["result"])){string code=Data.S(status,"code");throw new IOException(op+" ditolak OBS ("+code+"). "+(op=="GetSceneItemList"&&code=="600"?"Buat scene CunTrack - Frame persis seperti panduan.":"Periksa sumber dan konfigurasi scene khusus."));}CompletedRequests++;if(op=="SetSceneItemTransform")CompletedWrites++;if(op=="GetSourceScreenshot")CompletedScreenshots++;var callback=RequestCompleted;if(callback!=null){try{callback(op,System.Diagnostics.Stopwatch.GetTimestamp());}catch{}}return d.ContainsKey("responseData")?Data.Map(d["responseData"]):new J();}finally{rpcGate.Release();}}}
 public void Dispose(){life.Cancel();sock.Abort();sock.Dispose();}
}
public sealed class Candidate {
 public string Name,Uuid,Kind;public int Id;
 public bool IsVideo {get{return Kind=="dshow_input"||Kind=="ffmpeg_source"||Kind=="vlc_source"||Kind=="v4l2_input"||Kind=="av_capture_input";}}
 public bool IsCamera {get{return Kind=="dshow_input"||Kind=="v4l2_input"||Kind=="av_capture_input";}}
 public override string ToString(){return Name+"   ["+(IsCamera?"Kamera/video capture":Kind=="image_source"?"Gambar (uji)":Kind=="ffmpeg_source"||Kind=="vlc_source"?"Media video":Kind)+" • item "+Id+"]";}
}
public sealed class Binding {
 public const string Scene="CunTrack - Frame"; readonly IObs api; public readonly string Camera;
 public int Id,SW,SH,CW,CH;public int PreviewWidth=320;public bool CanTrack{get{return !Disowned&&Math.Abs((double)SW*CH/(SH*(double)CW)-1)<=.012;}} string uuid;Candidate chosen; J original,expected; public bool Disowned;
 static readonly string[] fields={"positionX","positionY","rotation","scaleX","scaleY","alignment","boundsType","boundsAlignment","boundsWidth","boundsHeight","cropLeft","cropRight","cropTop","cropBottom","cropToBounds"};
 public Binding(IObs a,string s){api=a;Camera=s.Trim();if(Camera==""||Camera==Scene)throw new Exception("Pilih sumber video yang sudah ada.");}
 public Binding(IObs a,Candidate item):this(a,item.Name){chosen=item;}
 public static async Task<System.Collections.Generic.List<Candidate>> Discover(IObs api){var list=await api.Call("GetSceneItemList",Data.Obj("sceneName",Scene));var rows=(System.Collections.IList)list["sceneItems"];var result=new System.Collections.Generic.List<Candidate>();
 foreach(object row in rows){var r=Data.Map(row);string kind=Data.S(r,"inputKind"),type=Data.S(r,"sourceType");if((type!="OBS_SOURCE_TYPE_INPUT"&&type!="0")||Data.S(r,"sourceUuid")==""||Convert.ToBoolean(r["isGroup"])||!Convert.ToBoolean(r["sceneItemEnabled"]))continue;
 var c=new Candidate{Name=Data.S(r,"sourceName"),Uuid=Data.S(r,"sourceUuid"),Kind=kind,Id=Convert.ToInt32(r["sceneItemId"])};if(c.IsVideo||kind=="image_source")result.Add(c);}
 return result;}
 public static Candidate Obvious(System.Collections.Generic.List<Candidate> candidates){Candidate only=null;foreach(var c in candidates)if(c.IsVideo){if(only!=null)return null;only=c;}if(only==null||!only.IsCamera)return null;string n=only.Name.ToLowerInvariant();return (n.Contains("kamera")||n.Contains("camera"))&&!n.Contains("hdmi")&&!n.Contains("layar")&&!n.Contains("screen")&&!n.Contains("display")&&!n.Contains("ayat")?only:null;}
 async Task<Candidate> Item(){var rows=await Discover(api);Candidate found=null;foreach(var r in rows){if(chosen!=null?(r.Id!=chosen.Id||r.Uuid!=chosen.Uuid||r.Name!=chosen.Name):r.Name!=Camera)continue;if(found!=null)throw new Exception("Ada lebih dari satu item kamera bernama sama. Pilih item yang tepat setelah login.");found=r;}
 if(found==null){Disowned=true;throw new Exception("Sumber video tidak ditemukan, disembunyikan, atau sudah diganti. Tampilkan kamera langsung di CunTrack - Frame lalu sambungkan ulang.");}return found;}
 J Args(){return Data.Obj("sceneName",Scene,"sceneItemId",Id);}
 public async Task Attach(){var item=await Item();chosen=item;Id=item.Id;uuid=item.Uuid;var v=await api.Call("GetVideoSettings",new J());CW=(int)v["baseWidth"];CH=(int)v["baseHeight"];
 var tf=await Transform();SW=(int)Data.N(tf,"sourceWidth");SH=(int)Data.N(tf,"sourceHeight");if(SW<64||SH<64||CW<=0||CH<=0)throw new Exception("Sumber "+Camera+" belum menghasilkan bingkai. Aktifkan ikon mata dan cek gambar kamera di OBS; lalu hubungkan ulang.");original=Filter(tf);expected=new J(original);Disowned=false;}
 public Window InitialView(){return ViewOf(original);}public Window CurrentView(){return ViewOf(expected);}private Window ViewOf(J snapshot){try{if(snapshot==null||!CanTrack||Data.S(snapshot,"boundsType")!="OBS_BOUNDS_NONE"||Data.N(snapshot,"alignment")!=5||Math.Abs(Data.N(snapshot,"rotation"))>.08)return Window.Wide;foreach(string c in new[]{"cropLeft","cropRight","cropTop","cropBottom"})if(Data.N(snapshot,c)!=0)return Window.Wide;double s=Data.N(snapshot,"scaleX"),sy=Data.N(snapshot,"scaleY"),baseS=Math.Max((double)CW/SW,(double)CH/SH);if(s<=0||Math.Abs(s-sy)>.0002)return Window.Wide;double z=s/baseS;if(z<.999||z>2.001)return Window.Wide;z=Math.Max(1,Math.Min(2,z));double x=(CW*.5-Data.N(snapshot,"positionX"))/(SW*s),y=(CH*.5-Data.N(snapshot,"positionY"))/(SH*s),m=.5/z;if(x<m-.002||x>1-m+.002||y<m-.002||y>1-m+.002)return Window.Wide;return new Window(Math.Max(m,Math.Min(1-m,x)),Math.Max(m,Math.Min(1-m,y)),z);}catch{return Window.Wide;}}
 public async Task<Bitmap> Frame(){
 int desired=PreviewWidth==1280 || PreviewWidth==960 || PreviewWidth==480 ? PreviewWidth : 320;
 int width=desired>480 ? Math.Min(desired,Math.Min(SW,(int)(1500L*SW/Math.Max(1,SH)))) : desired;
 J r;try{r=await api.Call("GetSourceScreenshot",Data.Obj("sourceUuid",uuid,"imageFormat","jpg","imageWidth",width,"imageCompressionQuality",desired>480?88:72));}catch(IOException ex){throw new IOException("Belum bisa mengambil gambar dari "+Camera+". Pastikan kamera aktif dan gambarnya muncul di OBS. "+ex.Message);}string data=Data.S(r,"imageData");int p=data.IndexOf(',');if(p<0||p>100||data.Length>1300000)throw new Exception("Screenshot OBS tidak valid.");using(var ms=new MemoryStream(Convert.FromBase64String(data.Substring(p+1))))using(var tmp=new Bitmap(ms)){if(tmp.Width!=(width)||tmp.Height>1600||tmp.Height<24||Math.Abs((double)tmp.Width*SH/(SW*(double)tmp.Height)-1)>.03)throw new Exception("Dimensi preview tidak sesuai dengan kamera.");return new Bitmap(tmp);}}
 async Task<J> Transform(){var r=await api.Call("GetSceneItemTransform",Args());return Data.Map(r["sceneItemTransform"]);}
 static J Filter(J raw){var x=new J();foreach(string s in fields)if(raw.ContainsKey(s))x[s]=raw[s];return x;}
 static string Difference(J a,J b){foreach(var kv in b){if(!a.ContainsKey(kv.Key))return kv.Key+" tidak tersedia";object v=kv.Value;if(v is bool||v is string){if(Data.S(a,kv.Key)!=Data.S(b,kv.Key))return kv.Key+": "+Data.S(b,kv.Key)+" -> "+Data.S(a,kv.Key);}else{double tol=kv.Key=="scaleX"||kv.Key=="scaleY"?.0002:.08;if(Math.Abs(Data.N(a,kv.Key)-Data.N(b,kv.Key))>tol)return kv.Key+": "+Data.S(b,kv.Key)+" -> "+Data.S(a,kv.Key);}}return null;}
 static bool Same(J a,J b){return Difference(a,b)==null;}
 public static double Pixel(double value){return Math.Floor(value*2+.5)/2;}
 string CheckReadback(J actual,J canonical){if((int)Data.N(actual,"sourceWidth")!=SW||(int)Data.N(actual,"sourceHeight")!=SH)return "Resolusi sumber berubah dari "+SW+"x"+SH+" menjadi "+Data.N(actual,"sourceWidth")+"x"+Data.N(actual,"sourceHeight");return Difference(actual,canonical);}
 void Refuse(string detail){Disowned=true;throw new IOException("Kontrol dilepas: "+detail+". Operator memegang kontrol. Putus dan hubungkan ulang bila siap.");}
 async Task Guard(){if(Disowned)throw new IOException("Kontrol dilepas. Sambungkan ulang.");var item=await Item();if(item.Id!=Id||item.Uuid!=uuid)Refuse("Item kamera diganti");var video=await api.Call("GetVideoSettings",new J());if(Data.N(video,"baseWidth")!=CW||Data.N(video,"baseHeight")!=CH)Refuse("Ukuran kanvas berubah");var now=await Transform();var diff=CheckReadback(now,expected);if(diff!=null)Refuse(diff);}
 J Desired(Window v,bool restore){var dest=restore?new J(original):new J(expected);if(!restore){double scale=Math.Max((double)CW/SW,(double)CH/SH)*v.Z;
   dest["alignment"]=5;dest["positionX"]=Pixel(CW*.5-v.X*SW*scale);dest["positionY"]=Pixel(CH*.5-v.Y*SH*scale);
   dest["scaleX"]=scale;dest["scaleY"]=scale;dest["rotation"]=0;dest["boundsType"]="OBS_BOUNDS_NONE";
   foreach(string c in new[]{"cropLeft","cropRight","cropTop","cropBottom"})dest[c]=0;
  }return dest;}
 public bool NeedsWrite(Window v){return expected!=null&&CanTrack&&!Same(expected,Desired(v,false));}
 public async Task<bool> Write(Window v,Func<bool> permit,bool restore){if(!permit())return false;if(!CanTrack)throw new Exception("Tracking ditahan: rasio kamera dan kanvas berbeda. Samakan rasio di OBS sebelum mengaktifkan tracking.");var dest=Desired(v,restore);
  await Guard();if(!permit())return false;if(Same(expected,dest))return true;var delta=new J();foreach(var kv in dest){if((kv.Key=="boundsWidth"||kv.Key=="boundsHeight")&&Convert.ToDouble(kv.Value)<1)continue;if(!Same(expected,Data.Obj(kv.Key,kv.Value)))delta[kv.Key]=kv.Value;}if(delta.Count==0)return true;var args=Args();args["sceneItemTransform"]=delta;await api.Call("SetSceneItemTransform",args);var actual=await Transform();var changed=CheckReadback(actual,dest);if(changed!=null)Refuse("Nilai setelah penulisan berbeda ("+changed+")");expected=Filter(actual);return true;
 }
}
}
