using System;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace CunTrack {
public sealed partial class AppForm {
    AppSettings appSettings;
    AutoStart autoStartManager;
    UpdateService updateService;
    UpdateCheckResult lastCheck;
    CancellationTokenSource updateCts;
    StagedUpdate stagedUpdate;
    bool updateBusy,updateDownloading,updateChecking,autostartLaunch;
    string updateNote="";
    readonly System.Windows.Forms.Timer autoCheckTimer=new System.Windows.Forms.Timer();
    internal Func<StagedUpdate,bool> updateLauncher;
    internal Func<UpdateRelease,bool> confirmInstall;

    void InitServices() {
        appSettings=AppSettings.Load();
        appSettings.UiTheme=AppSettings.NormalizeTheme(appSettings.UiTheme);
        appSettings.TrackingMode=AppSettings.NormalizeTrackingMode(appSettings.TrackingMode);
        Theme.Dark=appSettings.UiTheme=="dark";
        currentTier=AppSettings.NormalizeTier(appSettings.UiTier);
        autoStartManager=new AutoStart();
        updateService=new UpdateService();
        tr.KeepSubjectSize=appSettings.KeepSubjectSize;
        tr.TrackingMode=appSettings.TrackingMode;
        updateLauncher=LaunchStagedUpdate;
        confirmInstall=ConfirmInstallDialog;
        autoCheckTimer.Tick+=(s,e)=>{autoCheckTimer.Stop();if(!closing&&appSettings.AutoUpdate&&!updateBusy&&stagedUpdate==null)StartUpdateCheck(false);};
    }
    void InitUpdateUi() {
        keepSize.Checked=tr.KeepSubjectSize;
        autoStart.Checked=autoStartManager.IsEnabled();
        autoUpdate.Checked=appSettings.AutoUpdate;
        if(themeToggle!=null)themeToggle.Checked=Theme.Dark;
        if(trackingModeToggle!=null)trackingModeToggle.Checked=appSettings.TrackingMode=="worship";
        tips.SetToolTip(keepSize,"Ukuran kepala dan dada saat Kunci jadi acuan. Subjek menjauh: zoom in. Mendekat: zoom out.");
        tips.SetToolTip(autoStart,"Jalankan AB Track saat login Windows untuk pengguna ini. Tidak menyambung ke OBS otomatis.");
        tips.SetToolTip(autoUpdate,"Periksa rilis stabil resmi di GitHub. Pemasangan selalu meminta konfirmasi.");
        tips.SetToolTip(checkUpdate,"Cek rilis stabil resmi di GitHub sekarang, tanpa mengubah framing atau menutup aplikasi.");
        SetUpdateStatus("Terpasang AB Track "+AppInfo.Version+".");
        SyncUpdateControls();
        ApplyTier(false);
        if(appSettings.AutoUpdate)ScheduleAutoCheck(1200);
    }
    void CleanupUpdates() {
        autoCheckTimer.Stop();
        try {if(updateCts!=null)updateCts.Cancel();}catch{}
        try {if(updateCts!=null)updateCts.Dispose();}catch{}
        updateCts=null;
    }
    void ScheduleAutoCheck(int delayMs) {
        if(!appSettings.AutoUpdate||closing)return;
        autoCheckTimer.Stop();
        autoCheckTimer.Interval=Math.Max(100,delayMs);
        autoCheckTimer.Start();
    }
    bool TrackingOrLive() {
        return bind!=null || tr.Armed || selecting || busy;
    }
    void OnToggleChanged(StudioButton t) {
        if(t==themeToggle){
            SetTheme(t.Checked);
        } else if(t==trackingModeToggle){
            SetTrackingMode(t.Checked);
        } else if(t==keepSize){
            tr.KeepSubjectSize=keepSize.Checked;
            appSettings.KeepSubjectSize=keepSize.Checked;
            string err;
            if(!appSettings.TrySave(out err))SetUpdateStatus("Gagal menyimpan setelan: "+err);
        } else if(t==autoStart){
            string err=null;
            bool ok;
            if(autoStart.Checked)ok=autoStartManager.TryEnable(Application.ExecutablePath,out err);
            else ok=autoStartManager.TryDisable(out err);
            if(!ok){
                autoStart.Checked=!autoStart.Checked;
                SetUpdateStatus("Gagal mengubah mulai otomatis: "+err);
            } else {
                SetUpdateStatus(autoStart.Checked?"Mulai otomatis aktif untuk pengguna Windows ini.":"Mulai otomatis dinonaktifkan.");
            }
            autoStart.Invalidate();
        } else if(t==autoUpdate){
            appSettings.AutoUpdate=autoUpdate.Checked;
            string err;
            if(!appSettings.TrySave(out err))SetUpdateStatus("Gagal menyimpan setelan: "+err);
            if(appSettings.AutoUpdate){
                SetUpdateStatus("Pembaruan otomatis aktif. Memeriksa pembaruan...");
                StartUpdateCheck(false);
            } else {
                if(updateChecking&&updateCts!=null){try{updateCts.Cancel();}catch{}}
                SetUpdateStatus("Pembaruan otomatis nonaktif. Versi terpasang "+AppInfo.Version+".");
                SyncUpdateControls();
            }
        }
    }
    void SetUpdateStatus(string text) {
        updateNote=text??"";
        if(updateStatus==null||updateStatus.IsDisposed)return;
        updateStatus.Text=updateNote;
        tips.SetToolTip(updateStatus,updateNote);
    }
    void SyncUpdateControls() {
        if(updateAction==null||checkUpdate==null||cancelUpdate==null||updateStatus==null)return;
        if(updateDownloading){
            updateAction.Visible=true;updateAction.Enabled=false;updateAction.Text="Mengunduh…";
            cancelUpdate.Visible=true;cancelUpdate.Enabled=true;
            checkUpdate.Enabled=false;
        } else if(stagedUpdate!=null){
            updateAction.Visible=true;updateAction.Enabled=!updateBusy;updateAction.Text="Pasang pembaruan";
            cancelUpdate.Visible=false;checkUpdate.Enabled=!updateBusy;
        } else if(lastCheck!=null&&lastCheck.Available){
            updateAction.Visible=true;updateAction.Enabled=!updateBusy;updateAction.Text="Unduh pembaruan";
            cancelUpdate.Visible=false;checkUpdate.Enabled=!updateBusy;
        } else {
            updateAction.Visible=false;cancelUpdate.Visible=false;checkUpdate.Enabled=!updateBusy;
        }
        SyncTabStops();
        options.Invalidate(true);
    }
    void StartUpdateCheck(bool manual) {
        if(closing||updateBusy)return;
        if(updateCts!=null){try{updateCts.Dispose();}catch{}}
        updateCts=new CancellationTokenSource();
        var ct=updateCts.Token;
        updateBusy=true;updateChecking=true;
        SetUpdateStatus(manual?"Memeriksa pembaruan resmi di GitHub...":"Memeriksa pembaruan otomatis...");
        SyncUpdateControls();
        var svc=updateService;
        Task.Run(async delegate {
            UpdateCheckResult res=null;Exception err=null;bool canceled=false;
            try {res=await svc.CheckAsync(ct);}
            catch(OperationCanceledException){canceled=true;}
            catch(Exception ex){err=ex;}
            PostToUi(delegate {FinishUpdateCheck(res,err,canceled);});
        });
    }
    void PostToUi(Action action) {
        if(closing||IsDisposed||!IsHandleCreated)return;
        try {BeginInvoke(new Action(delegate {if(!closing&&!IsDisposed)action();}));}catch{}
    }
    void FinishUpdateCheck(UpdateCheckResult res,Exception err,bool canceled) {
        updateBusy=false;updateChecking=false;
        if(canceled){
            if(!appSettings.AutoUpdate)SetUpdateStatus("Pemeriksaan dibatalkan. Versi terpasang "+AppInfo.Version+".");
        } else if(err!=null){
            lastCheck=null;
            string msg=err is UpdateException?err.Message:"Tidak dapat memeriksa pembaruan: "+err.Message;
            SetUpdateStatus(msg+" Versi terpasang "+AppInfo.Version+".");
        } else if(res!=null){
            lastCheck=res;
            if(res.Available)SetUpdateStatus("Pembaruan "+res.Release.VersionText+" tersedia. Terpasang "+AppInfo.Version+".");
            else SetUpdateStatus("Versi terpasang "+AppInfo.Version+" sudah terbaru ("+AppInfo.FormatVersion(res.LatestVersion)+").");
        }
        SyncUpdateControls();
        if(appSettings.AutoUpdate&&!closing)ScheduleAutoCheck(6*60*60*1000);
    }
    void OnUpdateAction() {
        if(stagedUpdate!=null){ConfirmAndInstall();return;}
        if(lastCheck!=null&&lastCheck.Available){StartDownload();return;}
        StartUpdateCheck(true);
    }
    void StartDownload() {
        if(closing||updateBusy||lastCheck==null||!lastCheck.Available||stagedUpdate!=null)return;
        var release=lastCheck.Release;
        if(updateCts!=null){try{updateCts.Dispose();}catch{}}
        updateCts=new CancellationTokenSource();
        var ct=updateCts.Token;
        updateBusy=true;updateDownloading=true;
        SetUpdateStatus("Mengunduh "+release.VersionText+"… 0%");
        SyncUpdateControls();
        var svc=updateService;
        Task.Run(async delegate {
            StagedUpdate staged=null;Exception err=null;bool canceled=false;
            try {
                string zip=await svc.DownloadAsync(release,delegate(long done,long total) {
                    int pct=total>0?(int)Math.Min(100,done*100/total):-1;
                    PostToUi(delegate {if(updateDownloading)SetUpdateStatus("Mengunduh "+release.VersionText+(pct>=0?"… "+pct+"%":"…"));});
                },ct);
                ct.ThrowIfCancellationRequested();
                staged=svc.Stage(zip,release,ct);
            } catch(OperationCanceledException){canceled=true;}
            catch(Exception ex){err=ex;}
            PostToUi(delegate {FinishDownload(staged,err,canceled);});
        });
    }
    void FinishDownload(StagedUpdate staged,Exception err,bool canceled) {
        updateBusy=false;updateDownloading=false;
        if(canceled){
            if(staged!=null)UpdateService.TryDeleteDirectory(staged.StagingDir);
            SetUpdateStatus("Unduhan dibatalkan. Instalasi tidak diubah.");
        } else if(err!=null){
            string msg=err is UpdateException?err.Message:"Gagal mengunduh pembaruan: "+err.Message;
            SetUpdateStatus(msg+" Instalasi tidak diubah.");
        } else if(staged!=null){
            stagedUpdate=staged;
            SetUpdateStatus("Pembaruan "+staged.Release.VersionText+" siap dipasang. SHA-256 terverifikasi.");
        }
        SyncUpdateControls();
    }
    void CancelUpdateDownload() {
        if(!updateDownloading||updateCts==null)return;
        SetUpdateStatus("Membatalkan unduhan…");
        try {updateCts.Cancel();}catch{}
    }
    void ConfirmAndInstall() {
        if(stagedUpdate==null||closing)return;
        var release=stagedUpdate.Release;
        if(TrackingOrLive()){
            SetUpdateStatus("Pemasangan ditunda: tracking/OBS masih aktif. Tekan Tahan dan Putus dulu.");
            return;
        }
        bool ok=false;
        try {ok=confirmInstall!=null?confirmInstall(release):false;} catch{ok=false;}
        if(!ok){SetUpdateStatus("Pemasangan dibatalkan. Instalasi tidak diubah.");return;}
        if(TrackingOrLive()){
            SetUpdateStatus("Pemasangan ditunda: tracking/OBS aktif kembali. Instalasi tidak diubah.");
            return;
        }
        bool launched=false;string error=null;
        try {launched=updateLauncher!=null&&updateLauncher(stagedUpdate);} catch(Exception ex){error=ex.Message;}
        if(!launched){
            SetUpdateStatus("Gagal memulai pemasang: "+(error??"tidak diketahui")+". Instalasi tidak diubah.");
            return;
        }
        SetUpdateStatus("Menutup AB Track untuk memasang pembaruan "+release.VersionText+"…");
        closing=true;epoch++;timer.Stop();
        if(socket!=null){socket.Dispose();socket=null;}
        Close();
    }
    bool LaunchStagedUpdate(StagedUpdate staged) {
        string backup=System.IO.Path.Combine(updateService.WorkRoot,"backup-"+staged.Release.VersionText);
        string log=System.IO.Path.Combine(updateService.WorkRoot,"update-apply.log");
        var psi=UpdateService.HelperStartInfo(Application.ExecutablePath,updateService.InstallDir,staged,Process.GetCurrentProcess().Id,backup,log,true,false);
        Process.Start(psi);
        return true;
    }
    bool ConfirmInstallDialog(UpdateRelease r) {
        using(var dlg=new Form {
            Text="Pasang pembaruan AB Track",
            StartPosition=FormStartPosition.CenterParent,
            Size=new Size(520,360),
            MinimumSize=new Size(470,330),
            BackColor=Paper,ForeColor=Ink,Font=Font,
            MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,Icon=Icon
        }) {
            var heading=Caption("confirmTitle","Pasang AB Track "+r.VersionText+"?",12,true);
            heading.SetBounds(22,18,460,34);
            string notes=r.Notes??"";
            if(notes.Length>420)notes=notes.Substring(0,420)+"…";
            string bodyText="Versi terpasang: "+AppInfo.Version+"\r\nVersi tersedia: "+r.VersionText+
                "\r\nSHA-256 terverifikasi: "+r.Sha256.Substring(0,16)+"…"+
                "\r\n\r\nAB Track akan ditutup lalu dibuka kembali. Jangan pasang saat siaran live atau tracking aktif.";
            if(notes.Length>0)bodyText+="\r\n\r\nCatatan rilis:\r\n"+notes;
            var body=Caption("confirmBody",bodyText,9.2f,false);
            body.TextAlign=ContentAlignment.TopLeft;
            body.SetBounds(22,58,460,196);
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=64,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(18,10,18,10),BackColor=Paper};
            var confirm=ButtonFor("installConfirm","Pasang & mulai ulang",null,true,"");
            confirm.Size=new Size(178,40);
            confirm.DialogResult=DialogResult.OK;
            var cancel=ButtonFor("installCancel","Batal",null,false,"");
            cancel.Size=new Size(92,40);
            cancel.DialogResult=DialogResult.Cancel;
            buttons.Controls.Add(confirm);
            buttons.Controls.Add(cancel);
            dlg.AcceptButton=confirm;
            dlg.CancelButton=cancel;
            dlg.Controls.Add(body);
            dlg.Controls.Add(heading);
            dlg.Controls.Add(buttons);
            return dlg.ShowDialog(this)==DialogResult.OK;
        }
    }
}
}
