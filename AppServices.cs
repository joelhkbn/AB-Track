using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace CunTrack {
public static class AppInfo {
    public const string Version="0.8.10";
    public const string Product="AB Track";
    public const string Repository="joelhkbn/AB-Track";
    public const string ReleasesApi="https://api.github.com/repos/joelhkbn/AB-Track/releases?per_page=30";
    public const string DownloadPrefix="https://github.com/joelhkbn/AB-Track/releases/download/";
    public const string ReleaseTagPrefix="https://github.com/joelhkbn/AB-Track/releases/tag/";
    public const long MaxZipBytes=80L*1024*1024;
    public const long MaxExtractedBytes=60L*1024*1024;
    public const int MaxZipEntries=16;
    public const int MaxJsonBytes=1024*1024;
    public const string RunKeyPath=@"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string RunValueName="AB-Track";
    public static string[] PackageNames(string version){
        return new[]{"AB-Track-"+version+".exe","Mulai-AB-Track.cmd","Baca-Dulu.txt"};
    }
    public static bool IsAllowedPackageFile(string name,string version){
        if(name=="README.md")return true;
        foreach(string n in PackageNames(version))if(n==name)return true;
        return false;
    }
    public static Version ParseStableTag(string tag){
        if(String.IsNullOrEmpty(tag))return null;
        var m=Regex.Match(tag,"^v(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)\\.(0|[1-9][0-9]*)$");
        if(!m.Success)return null;
        try{return new Version(Int32.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture),Int32.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture),Int32.Parse(m.Groups[3].Value,CultureInfo.InvariantCulture));}catch{return null;}
    }
    public static Version ParseLooseVersion(string text){
        if(String.IsNullOrEmpty(text))return null;
        var m=Regex.Match(text.Trim(),"^(\\d+)\\.(\\d+)\\.(\\d+)(?:\\.(\\d+))?");
        if(!m.Success)return null;
        try{return new Version(Int32.Parse(m.Groups[1].Value,CultureInfo.InvariantCulture),Int32.Parse(m.Groups[2].Value,CultureInfo.InvariantCulture),Int32.Parse(m.Groups[3].Value,CultureInfo.InvariantCulture));}catch{return null;}
    }
    public static string FormatVersion(Version v){return v.Major+"."+v.Minor+"."+Math.Max(0,v.Build);}
}

public sealed class AppSettings {
    public static string OverridePath;
    public bool AutoUpdate;
    public bool KeepSubjectSize=true;
    public string UiTier="basic";
    public string UiTheme="light";
    public string TrackingMode="sermon";
    public static string NormalizeTrackingMode(string raw){
        if(String.IsNullOrEmpty(raw))return "sermon";
        switch(raw.Trim().ToLowerInvariant()){
            case "sermon":case "khotbah":return "sermon";
            case "worship":case "wl":case "grup":case "wl-grup":return "worship";
            default:return "sermon";
        }
    }
    public static string NormalizeTheme(string raw){
        if(String.IsNullOrEmpty(raw))return "light";
        switch(raw.Trim().ToLowerInvariant()){
            case "dark":case "gelap":return "dark";
            case "light":case "terang":return "light";
            default:return "light";
        }
    }
    public static string NormalizeTier(string raw){
        if(String.IsNullOrEmpty(raw))return "basic";
        switch(raw.Trim().ToLowerInvariant()){
            case "basic":case "dasar":return "basic";
            case "advanced":case "lanjutan":return "advanced";
            case "expert":case "ahli":return "expert";
            default:return "basic";
        }
    }
    public static string DefaultPath {
        get {return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"AB-Track","settings.json");}
    }
    public static string ActivePath {get {return String.IsNullOrEmpty(OverridePath)?DefaultPath:OverridePath;}}
    public static AppSettings Load(){
        var s=new AppSettings();
        try {
            string path=ActivePath;
            if(!File.Exists(path))return s;
            var info=new FileInfo(path);
            if(info.Length<=0||info.Length>65536)return s;
            string text=File.ReadAllText(path,Encoding.UTF8);
            var js=new JavaScriptSerializer{MaxJsonLength=65536};
            var map=js.DeserializeObject(text) as Dictionary<string,object>;
            if(map==null)return s;
            object v;
            if(map.TryGetValue("autoUpdate",out v)&&v is bool)s.AutoUpdate=(bool)v;
            if(map.TryGetValue("keepSubjectSize",out v)&&v is bool)s.KeepSubjectSize=(bool)v;
            if(map.TryGetValue("uiTier",out v)&&v!=null)s.UiTier=NormalizeTier(Convert.ToString(v,CultureInfo.InvariantCulture));
            else if(map.TryGetValue("tier",out v)&&v!=null)s.UiTier=NormalizeTier(Convert.ToString(v,CultureInfo.InvariantCulture));
            if(map.TryGetValue("uiTheme",out v)&&v!=null)s.UiTheme=NormalizeTheme(Convert.ToString(v,CultureInfo.InvariantCulture));
            if(map.TryGetValue("trackingMode",out v)&&v!=null)s.TrackingMode=NormalizeTrackingMode(Convert.ToString(v,CultureInfo.InvariantCulture));
        } catch {return new AppSettings();}
        return s;
    }
    public bool TrySave(out string error){
        error=null;
        string tmp=null;
        try {
            string path=ActivePath;
            string dir=Path.GetDirectoryName(path);
            if(!String.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
            var map=new Dictionary<string,object>();
            UiTier=NormalizeTier(UiTier);
            UiTheme=NormalizeTheme(UiTheme);
            TrackingMode=NormalizeTrackingMode(TrackingMode);
            map["autoUpdate"]=AutoUpdate;
            map["keepSubjectSize"]=KeepSubjectSize;
            map["uiTier"]=UiTier;
            map["uiTheme"]=UiTheme;
            map["trackingMode"]=TrackingMode;
            var js=new JavaScriptSerializer();
            string text=js.Serialize(map);
            tmp=path+".tmp-"+Guid.NewGuid().ToString("N");
            File.WriteAllText(tmp,text,new UTF8Encoding(false));
            if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
            tmp=null;
            return true;
        } catch(Exception ex){
            error=ex.Message;
            if(tmp!=null){try{File.Delete(tmp);}catch{}}
            return false;
        }
    }
}

public sealed class AutoStart {
    public static string OverrideKeyPath;
    public static string OverrideValueName;
    readonly string keyPath,valueName;
    public AutoStart():this(OverrideKeyPath,OverrideValueName){}
    public AutoStart(string keyPath,string valueName){
        this.keyPath=String.IsNullOrEmpty(keyPath)?AppInfo.RunKeyPath:keyPath;
        this.valueName=String.IsNullOrEmpty(valueName)?AppInfo.RunValueName:valueName;
    }
    public string KeyPath {get {return keyPath;}}
    public string ValueName {get {return valueName;}}
    public static string CommandFor(string exePath){
        if(String.IsNullOrEmpty(exePath))throw new ArgumentException("Path aplikasi kosong.");
        return "\""+exePath+"\" --autostart";
    }
    public bool IsEnabled(){
        try {
            using(var key=Registry.CurrentUser.OpenSubKey(keyPath,false)) {
                if(key==null)return false;
                string value=key.GetValue(valueName) as string;
                return !String.IsNullOrEmpty(value);
            }
        } catch {return false;}
    }
    public string CurrentCommand(){
        try {
            using(var key=Registry.CurrentUser.OpenSubKey(keyPath,false)) {
                if(key==null)return "";
                return (key.GetValue(valueName) as string)??"";
            }
        } catch {return "";}
    }
    public bool TryEnable(string exePath,out string error){
        error=null;
        try {
            string command=CommandFor(exePath);
            using(var key=Registry.CurrentUser.CreateSubKey(keyPath)) {
                if(key==null){error="Kunci startup Windows tidak dapat dibuka.";return false;}
                key.SetValue(valueName,command,RegistryValueKind.String);
            }
            return true;
        } catch(Exception ex){error=ex.Message;return false;}
    }
    public bool TryDisable(out string error){
        error=null;
        try {
            using(var key=Registry.CurrentUser.OpenSubKey(keyPath,true)) {
                if(key==null)return true;
                key.DeleteValue(valueName,false);
            }
            return true;
        } catch(Exception ex){error=ex.Message;return false;}
    }
}

public sealed class UpdateException : Exception {
    public UpdateException(string message):base(message){}
}

public sealed class UpdateRelease {
    public Version Version;
    public string VersionText;
    public string Tag;
    public string Name;
    public string Notes;
    public string AssetName;
    public string AssetUrl;
    public string Sha256;
    public long Size;
}

public sealed class UpdateCheckResult {
    public bool Available;
    public UpdateRelease Release;
    public Version LatestVersion;
    public string Message;
}

public sealed class StagedUpdate {
    public UpdateRelease Release;
    public string StagingDir;
    public string ZipPath;
    public List<string> Files=new List<string>();
}

public interface IUpdateTransport {
    Task<string> GetStringAsync(string url,int maxBytes,CancellationToken ct);
    Task DownloadAsync(string url,string destination,long maxBytes,Action<long,long> progress,CancellationToken ct);
}

public sealed class HttpUpdateTransport : IUpdateTransport {
    internal bool EnforceOfficialHosts=true;
    const int BufferSize=64*1024;
    public HttpUpdateTransport(){
        try {ServicePointManager.SecurityProtocol=ServicePointManager.SecurityProtocol|SecurityProtocolType.Tls12;} catch{}
    }
    static string FriendlyNetworkError(Exception ex,CancellationToken ct,string action){
        if(ct.IsCancellationRequested)return null;
        var we=ex as WebException;
        if(we!=null){
            if(we.Status==WebExceptionStatus.Timeout)return "Waktu tunggu habis saat "+action+".";
            var resp=we.Response as HttpWebResponse;
            if(resp!=null){
                int code=(int)resp.StatusCode;
                if(code==403)return "GitHub menolak permintaan (403). Coba lagi beberapa saat lagi.";
                if(code==404)return "Rilis resmi tidak ditemukan di GitHub.";
                if(code>=500)return "GitHub sedang bermasalah ("+code+"). Coba lagi nanti.";
                return "Server membalas ("+code+") saat "+action+".";
            }
            return "Tidak dapat terhubung ke GitHub saat "+action+". Periksa internet lalu coba lagi.";
        }
        return "Gagal "+action+": "+ex.Message;
    }
    void EnsureHttps(string url){
        Uri uri;
        if(!Uri.TryCreate(url,UriKind.Absolute,out uri))throw new UpdateException("Alamat pembaruan tidak aman.");
        if(uri.Scheme==Uri.UriSchemeHttps)return;
        if(!EnforceOfficialHosts&&uri.Scheme==Uri.UriSchemeHttp&&(uri.Host=="127.0.0.1"||uri.Host=="localhost"))return;
        throw new UpdateException("Alamat pembaruan tidak aman.");
    }
    HttpWebRequest Request(string url,string accept,int timeoutMs){
        var req=(HttpWebRequest)WebRequest.Create(url);
        req.Method="GET";
        req.UserAgent="AB-Track/"+AppInfo.Version;
        req.Accept=accept;
        req.Timeout=timeoutMs;
        req.ReadWriteTimeout=timeoutMs;
        req.AllowAutoRedirect=true;
        req.AutomaticDecompression=DecompressionMethods.None;
        req.Proxy=WebRequest.DefaultWebProxy;
        return req;
    }
    public Task<string> GetStringAsync(string url,int maxBytes,CancellationToken ct){
        EnsureHttps(url);
        return Task.Run<string>(delegate {
            ct.ThrowIfCancellationRequested();
            var req=Request(url,"application/vnd.github+json",15000);
            using(var reg=ct.Register(delegate {try{req.Abort();}catch{}})) {
                try {
                    using(var resp=(HttpWebResponse)req.GetResponse())
                    using(var stream=resp.GetResponseStream())
                    using(var ms=new MemoryStream()) {
                        if(resp.ContentLength>maxBytes)throw new UpdateException("Respons GitHub terlalu besar.");
                        byte[] buf=new byte[8192];int n;int total=0;
                        while((n=stream.Read(buf,0,buf.Length))>0){
                            ct.ThrowIfCancellationRequested();
                            total+=n;
                            if(total>maxBytes)throw new UpdateException("Respons GitHub terlalu besar.");
                            ms.Write(buf,0,n);
                        }
                        return Encoding.UTF8.GetString(ms.ToArray());
                    }
                } catch(OperationCanceledException){throw;}
                catch(WebException ex){if(ct.IsCancellationRequested)throw new OperationCanceledException(ct);string m=FriendlyNetworkError(ex,ct,"memeriksa pembaruan");throw new UpdateException(m);}
                catch(IOException ex){if(ct.IsCancellationRequested)throw new OperationCanceledException(ct);throw new UpdateException("Koneksi terputus saat memeriksa pembaruan: "+ex.Message);}
            }
        },ct);
    }
    public Task DownloadAsync(string url,string destination,long maxBytes,Action<long,long> progress,CancellationToken ct){
        EnsureHttps(url);
        return Task.Run(delegate {
            ct.ThrowIfCancellationRequested();
            var req=Request(url,"application/octet-stream",20000);
            bool completed=false;
            try {
                using(var reg=ct.Register(delegate {try{req.Abort();}catch{}})) {
                    try {
                        using(var resp=(HttpWebResponse)req.GetResponse()) {
                            if(EnforceOfficialHosts){
                                Uri final=resp.ResponseUri;
                                string host=final==null?"":final.Host.ToLowerInvariant();
                                if(final==null||final.Scheme!=Uri.UriSchemeHttps||!(host=="github.com"||host.EndsWith(".githubusercontent.com")))
                                    throw new UpdateException("Pengalihan unduhan bukan dari server resmi GitHub.");
                            }
                            long total=resp.ContentLength;
                            if(total>maxBytes)throw new UpdateException("Berkas pembaruan terlalu besar.");
                            using(var stream=resp.GetResponseStream())
                            using(var fs=new FileStream(destination,FileMode.CreateNew,FileAccess.Write,FileShare.None)) {
                                byte[] buf=new byte[BufferSize];int n;long done=0;int last=-1;
                                while((n=stream.Read(buf,0,buf.Length))>0){
                                    ct.ThrowIfCancellationRequested();
                                    done+=n;
                                    if(done>maxBytes)throw new UpdateException("Berkas pembaruan terlalu besar.");
                                    fs.Write(buf,0,n);
                                    if(progress!=null){
                                        int pct=total>0?(int)Math.Min(100,done*100/total):-1;
                                        if(pct!=last){last=pct;try{progress(done,total);}catch{}}
                                    }
                                }
                                fs.Flush();
                                if(total>=0&&done!=total)throw new UpdateException("Unduhan tidak lengkap.");
                                completed=true;
                            }
                        }
                    } catch(OperationCanceledException){throw;}
                    catch(WebException ex){if(ct.IsCancellationRequested)throw new OperationCanceledException(ct);string m=FriendlyNetworkError(ex,ct,"mengunduh pembaruan");throw new UpdateException(m);}
                    catch(IOException ex){if(ct.IsCancellationRequested)throw new OperationCanceledException(ct);throw new UpdateException("Koneksi terputus saat mengunduh pembaruan: "+ex.Message);}
                }
            } finally {
                if(!completed){try{if(File.Exists(destination))File.Delete(destination);}catch{}}
            }
        },ct);
    }
}

public sealed class UpdateService {
    public readonly string CurrentVersionText;
    public readonly Version CurrentVersion;
    public readonly IUpdateTransport Transport;
    public readonly string WorkRoot;
    public readonly string InstallDir;
    public readonly string ApiUrl;
    public Func<StagedUpdate,bool> LaunchOverride;
    static readonly Regex AssetPattern=new Regex("^AB-Track-(\\d+\\.\\d+\\.\\d+)(?:-[A-Za-z0-9._-]+)?-Windows\\.zip$",RegexOptions.CultureInvariant);
    static readonly Regex ShortAssetPattern=new Regex("^AB-Track-(\\d+\\.\\d+\\.\\d+)\\.zip$",RegexOptions.CultureInvariant);
    static readonly Regex DigestPattern=new Regex("^sha256:([0-9a-fA-F]{64})$",RegexOptions.CultureInvariant);
    public UpdateService():this(AppInfo.Version,null,null,null){}
    public UpdateService(string currentVersion,IUpdateTransport transport,string workRoot,string installDir){
        CurrentVersionText=String.IsNullOrEmpty(currentVersion)?AppInfo.Version:currentVersion;
        CurrentVersion=AppInfo.ParseLooseVersion(CurrentVersionText);
        if(CurrentVersion==null)throw new ArgumentException("Versi aplikasi tidak valid.");
        Transport=transport??new HttpUpdateTransport();
        WorkRoot=String.IsNullOrEmpty(workRoot)?Path.Combine(Path.GetTempPath(),"AB-Track-Update"):workRoot;
        InstallDir=String.IsNullOrEmpty(installDir)?AppDomain.CurrentDomain.BaseDirectory:installDir;
        ApiUrl=AppInfo.ReleasesApi;
    }
    public static string NormalizeVersion(Version v){return AppInfo.FormatVersion(v);}
    static string Text(Dictionary<string,object> d,string key){
        object v;return d.TryGetValue(key,out v)&&v!=null?Convert.ToString(v,CultureInfo.InvariantCulture):"";
    }
    static bool Bool(Dictionary<string,object> d,string key){
        object v;if(!d.TryGetValue(key,out v)||v==null)return false;
        if(v is bool)return (bool)v;
        bool b;return Boolean.TryParse(Convert.ToString(v,CultureInfo.InvariantCulture),out b)&&b;
    }
    static double Number(Dictionary<string,object> d,string key){
        object v;if(!d.TryGetValue(key,out v)||v==null)return 0;
        double n;return Double.TryParse(Convert.ToString(v,CultureInfo.InvariantCulture),NumberStyles.Any,CultureInfo.InvariantCulture,out n)?n:0;
    }
    public async Task<UpdateCheckResult> CheckAsync(CancellationToken ct){
        string json;
        try {json=await Transport.GetStringAsync(ApiUrl,AppInfo.MaxJsonBytes,ct);}
        catch(UpdateException){throw;}
        catch(OperationCanceledException){throw;}
        catch(Exception ex){throw new UpdateException("Tidak dapat memeriksa pembaruan: "+ex.Message);}
        return ParseReleases(json,CurrentVersion);
    }
    public static UpdateCheckResult ParseReleases(string json,Version current){
        object raw;
        try {
            var js=new JavaScriptSerializer{MaxJsonLength=AppInfo.MaxJsonBytes};
            raw=js.DeserializeObject(json);
        } catch {throw new UpdateException("Respons rilis GitHub tidak dapat dibaca.");}
        var rows=raw as object[];
        if(rows==null)throw new UpdateException("Respons rilis GitHub tidak sesuai.");
        Version best=null;Dictionary<string,object> bestRow=null;int seen=0;
        foreach(object item in rows){
            if(++seen>100)break;
            var d=item as Dictionary<string,object>;
            if(d==null)continue;
            if(Bool(d,"draft")||Bool(d,"prerelease"))continue;
            string tag=Text(d,"tag_name");
            Version v=AppInfo.ParseStableTag(tag);
            if(v==null)continue;
            if(best==null||v>best){best=v;bestRow=d;}
        }
        if(best==null)throw new UpdateException("Belum ada rilis stabil resmi di GitHub.");
        if(best<=current){
            return new UpdateCheckResult{Available=false,LatestVersion=best,Message="Versi terbaru sudah terpasang ("+AppInfo.FormatVersion(best)+")."};
        }
        var release=ValidateRelease(bestRow,best);
        return new UpdateCheckResult{Available=true,LatestVersion=best,Release=release,Message="Pembaruan "+release.VersionText+" tersedia."};
    }
    static UpdateRelease ValidateRelease(Dictionary<string,object> d,Version version){
        string ver=AppInfo.FormatVersion(version);
        string tag=Text(d,"tag_name");
        if(tag!="v"+ver)throw new UpdateException("Tag rilis tidak cocok dengan versi.");
        string html=Text(d,"html_url");
        if(html.Length>0){
            Uri h;if(!Uri.TryCreate(html,UriKind.Absolute,out h)||h.Scheme!=Uri.UriSchemeHttps||!h.Host.Equals("github.com",StringComparison.OrdinalIgnoreCase)||!h.AbsolutePath.StartsWith("/joelhkbn/AB-Track/releases/tag/",StringComparison.Ordinal))
                throw new UpdateException("Tautan rilis bukan dari repositori resmi.");
        }
        object rawAssets;d.TryGetValue("assets",out rawAssets);
        var assets=rawAssets as object[];
        if(assets==null||assets.Length==0)throw new UpdateException("Rilis "+ver+" tidak memiliki aset ZIP resmi.");
        var candidates=new List<Dictionary<string,object>>();
        foreach(object item in assets){
            var a=item as Dictionary<string,object>;
            if(a==null)continue;
            if(Text(a,"state")!="uploaded")continue;
            string name=Text(a,"name");
            string embedded=null;
            var m=AssetPattern.Match(name);
            if(m.Success)embedded=m.Groups[1].Value;
            else {m=ShortAssetPattern.Match(name);if(m.Success)embedded=m.Groups[1].Value;}
            if(embedded==null||embedded!=ver)continue;
            candidates.Add(a);
        }
        if(candidates.Count==0)throw new UpdateException("Aset ZIP resmi untuk versi "+ver+" tidak ditemukan.");
        Dictionary<string,object> chosen=null;
        string exactName="AB-Track-"+ver+"-Windows.zip";
        foreach(var a in candidates)if(Text(a,"name")==exactName){chosen=a;break;}
        if(chosen==null){
            if(candidates.Count>1)throw new UpdateException("Aset ZIP resmi untuk versi "+ver+" ambigu.");
            chosen=candidates[0];
        }
        string assetName=Text(chosen,"name");
        string url=Text(chosen,"browser_download_url");
        Uri uri;
        if(!Uri.TryCreate(url,UriKind.Absolute,out uri)||uri.Scheme!=Uri.UriSchemeHttps||!uri.Host.Equals("github.com",StringComparison.OrdinalIgnoreCase))
            throw new UpdateException("URL aset bukan dari GitHub resmi.");
        string expectedPath="/joelhkbn/AB-Track/releases/download/v"+ver+"/"+assetName;
        if(!Uri.UnescapeDataString(uri.AbsolutePath).Equals(expectedPath,StringComparison.Ordinal))
            throw new UpdateException("URL aset bukan dari rilis resmi joelhkbn/AB-Track.");
        long size=(long)Number(chosen,"size");
        if(size<=0||size>AppInfo.MaxZipBytes)throw new UpdateException("Ukuran aset ZIP tidak wajar.");
        string digest=Text(chosen,"digest");
        var dm=DigestPattern.Match(digest);
        if(!dm.Success)throw new UpdateException("SHA-256 resmi untuk aset tidak tersedia. Pembaruan ditolak.");
        string body=Text(d,"body");
        if(body.Length>4000)body=body.Substring(0,4000);
        return new UpdateRelease{Version=version,VersionText=ver,Tag=tag,Name=Text(d,"name"),Notes=body,AssetName=assetName,AssetUrl=url,Sha256=dm.Groups[1].Value.ToLowerInvariant(),Size=size};
    }
    public string WorkPath(string name){return Path.Combine(WorkRoot,name);}
    public async Task<string> DownloadAsync(UpdateRelease release,Action<long,long> progress,CancellationToken ct){
        if(release==null)throw new UpdateException("Tidak ada pembaruan untuk diunduh.");
        ValidateReleaseUrl(release);
        Directory.CreateDirectory(WorkRoot);
        string final=WorkPath("AB-Track-"+release.VersionText+".zip");
        string part=final+".part";
        try {if(File.Exists(part))File.Delete(part);}catch{}
        try {
            await Transport.DownloadAsync(release.AssetUrl,part,AppInfo.MaxZipBytes,progress,ct);
            ct.ThrowIfCancellationRequested();
            var info=new FileInfo(part);
            if(!info.Exists||info.Length<=0)throw new UpdateException("Berkas unduhan kosong.");
            if(info.Length!=release.Size)throw new UpdateException("Ukuran berkas tidak sesuai dengan rilis resmi.");
            string actual=PackageValidator.Sha256File(part);
            if(!FixedEquals(actual,release.Sha256))throw new UpdateException("SHA-256 tidak cocok. Pembaruan ditolak.");
            if(File.Exists(final))File.Delete(final);
            File.Move(part,final);
            return final;
        } catch(OperationCanceledException){
            TryDelete(part);throw;
        } catch(UpdateException){
            TryDelete(part);throw;
        } catch(Exception ex){
            TryDelete(part);throw new UpdateException("Gagal mengunduh pembaruan: "+ex.Message);
        }
    }
    static void ValidateReleaseUrl(UpdateRelease r){
        Uri uri;
        if(!Uri.TryCreate(r.AssetUrl,UriKind.Absolute,out uri)||uri.Scheme!=Uri.UriSchemeHttps||!uri.Host.Equals("github.com",StringComparison.OrdinalIgnoreCase))
            throw new UpdateException("URL aset bukan dari GitHub resmi.");
        string expected="/joelhkbn/AB-Track/releases/download/v"+r.VersionText+"/"+r.AssetName;
        if(!Uri.UnescapeDataString(uri.AbsolutePath).Equals(expected,StringComparison.Ordinal))
            throw new UpdateException("URL aset bukan dari rilis resmi joelhkbn/AB-Track.");
        if(!DigestPattern.IsMatch("sha256:"+r.Sha256))throw new UpdateException("SHA-256 aset tidak valid.");
        if(!(r.AssetName.StartsWith("AB-Track-"+r.VersionText,StringComparison.Ordinal)&&r.AssetName.EndsWith(".zip",StringComparison.OrdinalIgnoreCase)))
            throw new UpdateException("Nama aset tidak sesuai versi.");
    }
    static bool FixedEquals(string a,string b){
        if(a==null||b==null||a.Length!=b.Length)return false;
        int diff=0;for(int i=0;i<a.Length;i++)diff|=Char.ToLowerInvariant(a[i])^Char.ToLowerInvariant(b[i]);
        return diff==0;
    }
    static void TryDelete(string path){try{if(path!=null&&File.Exists(path))File.Delete(path);}catch{}}
    public StagedUpdate Stage(string zipPath,UpdateRelease release,CancellationToken ct){
        if(release==null)throw new UpdateException("Tidak ada pembaruan untuk dipasang.");
        string staging=WorkPath("stage-"+release.VersionText+"-"+Guid.NewGuid().ToString("N"));
        try {
            Directory.CreateDirectory(staging);
            var files=PackageValidator.ExtractAndValidate(zipPath,staging,release.VersionText,ct);
            return new StagedUpdate{Release=release,StagingDir=staging,ZipPath=zipPath,Files=files};
        } catch(OperationCanceledException){
            TryDeleteDirectory(staging);throw;
        } catch(UpdateException){
            TryDeleteDirectory(staging);throw;
        } catch(Exception ex){
            TryDeleteDirectory(staging);throw new UpdateException("Paket pembaruan tidak aman: "+ex.Message);
        }
    }
    public static void TryDeleteDirectory(string dir){
        try {if(Directory.Exists(dir))Directory.Delete(dir,true);}catch{}
    }
    public bool CanReplaceInstallation(Func<bool> trackingOrLive){
        return trackingOrLive==null?true:!trackingOrLive();
    }
    public static ProcessStartInfo HelperStartInfo(string exePath,string targetDir,StagedUpdate staged,int parentPid,string backupDir,string logPath,bool restart,bool quiet){
        string helperRoot=Path.Combine(Path.GetTempPath(),"AB-Track-Update","helper-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(helperRoot);
        string helperExe=Path.Combine(helperRoot,"AB-Track-updater.exe");
        File.Copy(exePath,helperExe,true);
        var psi=new ProcessStartInfo{FileName=helperExe,UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=helperRoot};
        psi.Arguments="--apply-update --staging "+Quote(staged.StagingDir)+" --target "+Quote(targetDir)+" --backup "+Quote(backupDir)+" --version "+Quote(staged.Release.VersionText)+" --pid "+parentPid.ToString(CultureInfo.InvariantCulture)+" --log "+Quote(logPath);
        if(!restart)psi.Arguments+=" --no-restart";
        if(quiet)psi.Arguments+=" --quiet";
        return psi;
    }
    public static string Quote(string s){return "\""+(s??"").Replace("\"","\\\"")+"\"";}
}

public static class PackageValidator {
    public static string Sha256File(string path){
        using(var sha=SHA256.Create())
        using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)){
            byte[] hash=sha.ComputeHash(stream);
            var sb=new StringBuilder(hash.Length*2);
            foreach(byte b in hash)sb.Append(b.ToString("x2",CultureInfo.InvariantCulture));
            return sb.ToString();
        }
    }
    static bool IsUnsafeName(string name){
        if(String.IsNullOrEmpty(name))return true;
        if(name.IndexOf('/')>=0||name.IndexOf('\\')>=0||name.IndexOf(':')>=0)return true;
        if(name=="."||name==".."||name.StartsWith("."))return true;
        if(name!=Path.GetFileName(name))return true;
        return name.IndexOfAny(Path.GetInvalidFileNameChars())>=0;
    }
    static void ValidateExe(string path,string version){
        if(!File.Exists(path))throw new UpdateException("EXE pembaruan tidak ditemukan di paket.");
        FileVersionInfo info;
        try {info=FileVersionInfo.GetVersionInfo(path);}catch{throw new UpdateException("EXE pembaruan tidak valid.");}
        Version expected=AppInfo.ParseLooseVersion(version);
        if(expected==null)throw new UpdateException("Versi paket tidak valid.");
        if(info.FileMajorPart!=expected.Major||info.FileMinorPart!=expected.Minor||info.FileBuildPart!=Math.Max(0,expected.Build))
            throw new UpdateException("Versi EXE di paket tidak cocok dengan rilis ("+info.FileVersion+").");
        if(!String.Equals(info.ProductName,AppInfo.Product,StringComparison.Ordinal))
            throw new UpdateException("Identitas produk EXE di paket tidak cocok.");
        if(new FileInfo(path).Length<10*1024)throw new UpdateException("EXE pembaruan terlalu kecil.");
    }
    static void ValidateCmd(string path,string version){
        string text=ReadSmallText(path,8192);
        if(text.IndexOf("AB-Track-"+version+".exe",StringComparison.OrdinalIgnoreCase)<0)
            throw new UpdateException("Mulai-AB-Track.cmd tidak merujuk versi "+version+".");
        string lower=text.ToLowerInvariant();
        foreach(string bad in new[]{"http://","https://","powershell","invoke-webrequest","invoke-expression","bitsadmin","certutil","mshta","wscript","curl ","wget "})
            if(lower.IndexOf(bad,StringComparison.Ordinal)>=0)throw new UpdateException("Mulai-AB-Track.cmd berisi perintah yang tidak diizinkan.");
    }
    static void ValidateReadme(string path){
        string text=ReadSmallText(path,200000);
        if(text.IndexOf("AB Track",StringComparison.Ordinal)<0)throw new UpdateException("Baca-Dulu.txt tidak dikenali.");
    }
    static string ReadSmallText(string path,int max){
        var info=new FileInfo(path);
        if(info.Length>max)throw new UpdateException("Berkas teks paket terlalu besar.");
        return File.ReadAllText(path,Encoding.UTF8);
    }
    public static List<string> ExtractAndValidate(string zipPath,string stagingDir,string version,CancellationToken ct){
        if(!File.Exists(zipPath))throw new UpdateException("Berkas ZIP pembaruan tidak ditemukan.");
        var required=new HashSet<string>(AppInfo.PackageNames(version),StringComparer.OrdinalIgnoreCase);
        var allowed=new HashSet<string>(required,StringComparer.OrdinalIgnoreCase);
        allowed.Add("README.md");
        var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var written=new List<string>();
        long totalDeclared=0,totalWritten=0;
        try {
            using(var fs=new FileStream(zipPath,FileMode.Open,FileAccess.Read,FileShare.Read))
            using(var zip=new ZipArchive(fs,ZipArchiveMode.Read,false)) {
                if(zip.Entries.Count==0)throw new UpdateException("ZIP pembaruan kosong.");
                if(zip.Entries.Count>AppInfo.MaxZipEntries)throw new UpdateException("ZIP pembaruan berisi terlalu banyak berkas.");
                foreach(var entry in zip.Entries){
                    ct.ThrowIfCancellationRequested();
                    string name=entry.FullName;
                    if(entry.Name.Length==0||name.EndsWith("/",StringComparison.Ordinal)||name.EndsWith("\\",StringComparison.Ordinal))
                        throw new UpdateException("ZIP pembaruan berisi folder atau entri tidak sah.");
                    if(IsUnsafeName(name))throw new UpdateException("Nama berkas di ZIP tidak aman: "+name);
                    if(!allowed.Contains(name))throw new UpdateException("Berkas di ZIP tidak diizinkan: "+name);
                    if(!seen.Add(name))throw new UpdateException("Berkas ganda di ZIP: "+name);
                    int mode=(entry.ExternalAttributes>>16)&0xFFFF;
                    if((mode&0xF000)==0xA000)throw new UpdateException("ZIP pembaruan berisi tautan simbolik.");
                    if((entry.ExternalAttributes&0x10)!=0)throw new UpdateException("ZIP pembaruan berisi folder.");
                    if(entry.Length<0||entry.Length>AppInfo.MaxZipBytes)throw new UpdateException("Ukuran entri ZIP tidak wajar.");
                    totalDeclared+=entry.Length;
                    if(totalDeclared>AppInfo.MaxExtractedBytes)throw new UpdateException("Isi ZIP terlalu besar setelah diekstrak.");
                    string dest=Path.Combine(stagingDir,name);
                    if(!Path.GetFullPath(dest).StartsWith(Path.GetFullPath(stagingDir)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))
                        throw new UpdateException("Tujuan ekstrak di luar folder staging.");
                    using(var input=entry.Open())
                    using(var output=new FileStream(dest,FileMode.CreateNew,FileAccess.Write,FileShare.None)){
                        byte[] buf=new byte[64*1024];int n;long writtenEntry=0;
                        while((n=input.Read(buf,0,buf.Length))>0){
                            ct.ThrowIfCancellationRequested();
                            writtenEntry+=n;
                            if(writtenEntry>entry.Length||writtenEntry>AppInfo.MaxZipBytes)throw new UpdateException("Entri ZIP melebihi ukuran yang dinyatakan.");
                            totalWritten+=n;
                            if(totalWritten>AppInfo.MaxExtractedBytes)throw new UpdateException("Isi ZIP terlalu besar setelah diekstrak.");
                            output.Write(buf,0,n);
                        }
                        output.Flush();
                    }
                    written.Add(name);
                }
            }
            foreach(string req in required)if(!seen.Contains(req))throw new UpdateException("Paket pembaruan tidak lengkap: "+req);
            ValidateFolder(stagingDir,version);
            return written;
        } catch(OperationCanceledException){throw;}
        catch(UpdateException){throw;}
        catch(InvalidDataException){throw new UpdateException("Berkas ZIP pembaruan rusak.");}
        catch(Exception ex){throw new UpdateException("Gagal membaca ZIP pembaruan: "+ex.Message);}
    }
    public static void ValidateFolder(string folder,string version){
        if(!Directory.Exists(folder))throw new UpdateException("Folder paket pembaruan tidak ditemukan.");
        string full=Path.GetFullPath(folder);
        var files=Directory.GetFiles(full);
        if(Directory.GetDirectories(full).Length>0)throw new UpdateException("Folder paket berisi subfolder yang tidak diizinkan.");
        var names=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(string file in files){
            string name=Path.GetFileName(file);
            if(!AppInfo.IsAllowedPackageFile(name,version))throw new UpdateException("Berkas paket tidak diizinkan: "+name);
            if(!names.Add(name))throw new UpdateException("Berkas ganda di paket: "+name);
        }
        foreach(string req in AppInfo.PackageNames(version))if(!names.Contains(req))throw new UpdateException("Paket pembaruan tidak lengkap: "+req);
        ValidateExe(Path.Combine(full,"AB-Track-"+version+".exe"),version);
        ValidateCmd(Path.Combine(full,"Mulai-AB-Track.cmd"),version);
        ValidateReadme(Path.Combine(full,"Baca-Dulu.txt"));
    }
}

public static class UpdateApply {
    static void Log(string path,string line){
        if(String.IsNullOrEmpty(path))return;
        try {
            string dir=Path.GetDirectoryName(path);
            if(!String.IsNullOrEmpty(dir))Directory.CreateDirectory(dir);
            File.AppendAllText(path,DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss",CultureInfo.InvariantCulture)+" "+line+"\r\n",Encoding.UTF8);
        } catch{}
    }
    static Dictionary<string,string> ParseArgs(string[] args){
        var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
        for(int i=0;i<args.Length;i++){
            string a=args[i];
            if(!a.StartsWith("--",StringComparison.Ordinal))continue;
            string key=a.Substring(2);
            if(key=="no-restart"||key=="quiet"||key=="apply-update"){map[key]="1";continue;}
            if(i+1<args.Length&&!args[i+1].StartsWith("--",StringComparison.Ordinal)){map[key]=args[++i];}
            else map[key]="1";
        }
        return map;
    }
    static string Get(Dictionary<string,string> map,string key){
        string v;return map.TryGetValue(key,out v)?v:"";
    }
    static void UpdateAutoStartAfterInstall(string target,string version,string keyPath,string valueName,string log){
        try {
            var mgr=new AutoStart(String.IsNullOrEmpty(keyPath)?null:keyPath,String.IsNullOrEmpty(valueName)?null:valueName);
            string current=mgr.CurrentCommand();
            if(String.IsNullOrEmpty(current)||current.IndexOf("--autostart",StringComparison.OrdinalIgnoreCase)<0)return;
            string newExe=Path.Combine(target,"AB-Track-"+version+".exe");
            string err;
            if(mgr.TryEnable(newExe,out err))Log(log,"Auto-start diperbarui ke versi "+version);
            else Log(log,"Peringatan: auto-start gagal diperbarui: "+err);
        } catch(Exception ex){Log(log,"Peringatan auto-start: "+ex.Message);}
    }
    public static int Run(string[] args){
        var map=ParseArgs(args);
        string staging=Get(map,"staging"),target=Get(map,"target"),backup=Get(map,"backup"),version=Get(map,"version"),log=Get(map,"log");
        int pid=0;Int32.TryParse(Get(map,"pid"),NumberStyles.Integer,CultureInfo.InvariantCulture,out pid);
        bool restart=!map.ContainsKey("no-restart"),quiet=map.ContainsKey("quiet");
        string failure=null;
        try {
            if(String.IsNullOrEmpty(staging)||String.IsNullOrEmpty(target)||String.IsNullOrEmpty(backup)||String.IsNullOrEmpty(version))
                throw new UpdateException("Argumen pemasang tidak lengkap.");
            string stagingFull=Path.GetFullPath(staging),targetFull=Path.GetFullPath(target),backupFull=Path.GetFullPath(backup);
            if(!Directory.Exists(targetFull))throw new UpdateException("Folder instalasi tidak ditemukan.");
            PackageValidator.ValidateFolder(stagingFull,version);
            Log(log,"Mulai pasang versi "+version+" dari "+stagingFull+" ke "+targetFull);
            if(pid>0){
                try {
                    using(var parent=Process.GetProcessById(pid)) {
                        if(!parent.HasExited&&!parent.WaitForExit(30000))throw new UpdateException("Aplikasi lama belum berhenti.");
                    }
                } catch(ArgumentException){} catch(InvalidOperationException){}
            }
            if(File.Exists(Path.Combine(targetFull,"AB-Track-"+version+".exe"))){
                // Same-version reinstall is allowed only if the file can be replaced safely; backup handles rollback.
            }
            Directory.CreateDirectory(backupFull);
            var stagedFiles=new List<string>();
            foreach(string f in Directory.GetFiles(stagingFull))stagedFiles.Add(Path.GetFileName(f));
            var oldExes=new List<string>();
            foreach(string f in Directory.GetFiles(targetFull,"AB-Track-*.exe")){
                string n=Path.GetFileName(f);
                if(!String.Equals(n,"AB-Track-"+version+".exe",StringComparison.OrdinalIgnoreCase)&&Regex.IsMatch(n,"^AB-Track-\\d+\\.\\d+\\.\\d+\\.exe$",RegexOptions.IgnoreCase))oldExes.Add(n);
            }
            var existed=new Dictionary<string,bool>(StringComparer.OrdinalIgnoreCase);
            var toBackup=new List<string>(stagedFiles);
            foreach(string n in oldExes)if(!toBackup.Contains(n))toBackup.Add(n);
            foreach(string n in toBackup){
                string tgt=Path.Combine(targetFull,n);
                bool ex=File.Exists(tgt);existed[n]=ex;
                if(ex)File.Copy(tgt,Path.Combine(backupFull,n),true);
            }
            var replaced=new List<string>();
            var created=new List<string>();
            try {
                foreach(string n in stagedFiles){
                    string src=Path.Combine(stagingFull,n),tgt=Path.Combine(targetFull,n);
                    if(!existed.ContainsKey(n))existed[n]=File.Exists(tgt);
                    File.Copy(src,tgt,true);
                    if(existed[n]){if(!replaced.Contains(n))replaced.Add(n);}else{if(!created.Contains(n))created.Add(n);}
                    Log(log,"Disalin "+n);
                }
                Log(log,"OK versi "+version+" terpasang.");
            } catch(Exception copyError){
                failure="Gagal menyalin berkas: "+copyError.Message;
                Log(log,"GAGAL "+failure+" — rollback dimulai.");
                bool rollbackOk=true;
                foreach(string n in replaced){
                    try {File.Copy(Path.Combine(backupFull,n),Path.Combine(targetFull,n),true);Log(log,"Rollback "+n);}
                    catch(Exception ex){rollbackOk=false;Log(log,"ROLLBACK GAGAL "+n+": "+ex.Message);}
                }
                foreach(string n in created){
                    try {string p=Path.Combine(targetFull,n);if(File.Exists(p))File.Delete(p);Log(log,"Hapus berkas baru "+n);}
                    catch(Exception ex){rollbackOk=false;Log(log,"ROLLBACK GAGAL hapus "+n+": "+ex.Message);}
                }
                Log(log,rollbackOk?"ROLLBACK SELESAI; instalasi lama dipertahankan.":"ROLLBACK TIDAK LENGKAP; periksa folder instalasi.");
                throw new UpdateException(failure+(rollbackOk?" Instalasi lama dipulihkan.":" Rollback tidak lengkap."));
            }
            foreach(string n in oldExes){
                try {string p=Path.Combine(targetFull,n);if(File.Exists(p))File.Delete(p);Log(log,"Hapus versi lama "+n);}
                catch(Exception ex){Log(log,"Peringatan: versi lama tidak terhapus "+n+": "+ex.Message);}
            }
            UpdateAutoStartAfterInstall(targetFull,version,Get(map,"run-key"),Get(map,"run-value"),log);
            try {if(Directory.Exists(backupFull))Directory.Delete(backupFull,true);}catch{}
            Log(log,"SELESAI.");
            if(restart){
                string newExe=Path.Combine(targetFull,"AB-Track-"+version+".exe");
                try {Process.Start(new ProcessStartInfo{FileName=newExe,WorkingDirectory=targetFull,UseShellExecute=true});}
                catch(Exception ex){Log(log,"Peringatan: gagal membuka ulang aplikasi: "+ex.Message);}
            }
            return 0;
        } catch(Exception ex){
            if(failure==null)failure=ex.Message;
            Log(log,"GAGAL: "+failure);
            if(!quiet&&Environment.UserInteractive){
                try {MessageBox.Show("Pembaruan gagal dipasang.\r\n"+failure+"\r\n\r\nInstalasi lama tetap dipakai.","AB Track",MessageBoxButtons.OK,MessageBoxIcon.Warning);}catch{}
            }
            return 1;
        }
    }
}
}
