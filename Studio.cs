using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CunTrack {
public sealed partial class AppForm {
    static Color Ink{get{return Theme.Ink;}}
    static Color Slate{get{return Theme.Slate;}}
    static Color Muted{get{return Theme.Muted;}}
    static Color Paper{get{return Theme.Paper;}}
    static Color Purple{get{return Theme.Purple;}}
    static Color PurpleDeep{get{return Theme.PurpleDeep;}}
    static Color PurpleSoft{get{return Theme.PurpleSoft;}}
    static Color Line{get{return Theme.Line;}}
    static Color Card{get{return Theme.Card;}}
    static Color Green{get{return Theme.Green;}}
    static Color GreenSoft{get{return Theme.GreenSoft;}}
    static Color Amber{get{return Theme.Amber;}}
    static Color Danger{get{return Theme.Danger;}}
    static Color AmberSoft{get{return Theme.AmberSoft;}}
    static Color DangerSoft{get{return Theme.DangerSoft;}}
    static Color NeutralSoft{get{return Theme.NeutralSoft;}}
    readonly Panel shell=new StudioSurface();
    readonly Panel dockPanel=new Panel();
    readonly Panel tierPanel=new Panel();
    readonly Panel options=new Panel();
    readonly Panel network=new Panel();
    readonly ToolTip tips=new ToolTip { AutoPopDelay=15000, InitialDelay=350, ReshowDelay=150 };
    readonly Timer presenceTimer=new Timer { Interval=3000 };
    readonly Dictionary<string,Font> typefaces=new Dictionary<string,Font>();
    readonly List<string> debugLines=new List<string>();
    Panel drawer;
    string currentTier="basic";
    bool expertExpanded=false;
    double autoZoomValue=2.0;
    string lastNote="",lastLoggedState="";
    Label title,subtitle;
    StudioButton tierBasic,tierAdvanced,tierExpert,obs,settings,about,minimize,maximize,closeButton;
    StudioButton start,pause,wide,keepSize;
    Label zoomLabel;
    BadgeLabel zoomText;
    Label advTitle,advSub,advGroupTracking,advGroupAuto,advGroupScene,advFoot;
    Label sensitivityLabel,motionLabel,autoZoomLabel,sceneTitle,sceneSub;
    BadgeLabel sensitivityValue,motionValue;
    StudioButton autoZoom150,autoZoom175,autoZoom200;
    Label expTitle,expSub;
    BadgeLabel diagLive;
    Label diagCocokCap,diagAltCap,diagStateCap,diagBagianCap,diagBoxCap,diagViewCap,diagGoalCap;
    Label diagCocok,diagAlt,diagState,diagBagian,diagBox,diagView,diagGoal;
    Label logHead,logReadOnly,expDetailLabel;
    TextBox debugLog=new TextBox();
    StudioButton restore,expertExpand;
    Font logFont;
    Label optTitle,optSub,holdLabel,detailLabel,optInfo;
    Label netTitle,netSub,portLabel,pwdLabel,sourceLabel,netNote;
    Label tracking,sceneRow,updateStatus;
    StudioButton autoStart,autoUpdate,checkUpdate,updateAction,cancelUpdate,themeToggle,trackingModeToggle,demo,disconnect,connect;
    readonly TrackBar holdSlider=new ZoomBar { Name="holdSlider", AccessibleName="Tahan (dtk)", AutoSize=false, TickStyle=TickStyle.None, Minimum=75, Maximum=1000, Value=240, SmallChange=5, LargeChange=100, BackColor=Color.White };
    Rectangle headerRect,previewRect,dockRect,panelRect,optionsRect,networkRect,statusRowRect;
    Rectangle logoRect,segContainerRect,tierIconRect,sceneIconRect,segTrackRect,logRect,optIconRect,netIconRect,dockDividerRect;
    readonly List<Rectangle> tierRules=new List<Rectangle>();
    readonly List<Rectangle> drawerRules=new List<Rectangle>();
    readonly List<Rectangle> drawerFields=new List<Rectangle>();
    Bitmap surface,dockSkin,tierSkin,optionsSkin,networkSkin;
    bool narrowLayout=false;

    static Label Caption(string name,string text,float size,bool strong) {
        return new Label {
            Name=name, Text=text, AutoSize=false, TextAlign=ContentAlignment.MiddleLeft, Tag=strong?"strong":"muted",
            Font=new Font(strong?"Segoe UI Semibold":"Segoe UI",size),
            ForeColor=strong?Ink:Slate, AutoEllipsis=true, UseMnemonic=false, BackColor=Color.Transparent
        };
    }
    static StudioButton ButtonFor(string name,string text,Action action,bool primary,string glyph) {
        var button=new StudioButton { Name=name, Text=text, Primary=primary, Glyph=glyph };
        button.Font=new Font("Segoe UI Semibold",name=="lock"||name=="pause"||name=="wide"?10f:9f);
        if(action!=null)button.Click+=(s,e)=>action();
        return button;
    }
    Font Face(float px,int weight) {
        if(px<9f)px=9f;
        string key=px.ToString("0.##",Inv)+"/"+weight;
        Font f;
        if(!typefaces.TryGetValue(key,out f)) {
            f=new Font(weight==1?"Segoe UI Semibold":"Segoe UI",px,weight==2?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            typefaces.Add(key,f);
        }
        return f;
    }
    void SetFont(Control c,float px,int weight) {if(c!=null)c.Font=Face(px,weight);}
    static GraphicsPath RoundRect(Rectangle r,int radius) {return StudioButton.Round(r,Math.Max(1,radius));}
    sealed class StudioSurface : Panel {
        public StudioSurface(){SetStyle(ControlStyles.Opaque|ControlStyles.AllPaintingInWmPaint,true);}
        protected override CreateParams CreateParams {
            get { const int WS_EX_COMPOSITED=0x02000000;var p=base.CreateParams;p.ExStyle|=WS_EX_COMPOSITED;return p; }
        }
    }
    static void ClipCorners(Control c,int radius) {
        if(c.Width<=radius*2||c.Height<=radius*2)return;
        using(var path=StudioButton.Round(c.ClientRectangle,radius)) {
            var old=c.Region;c.Region=new Region(path);if(old!=null)old.Dispose();
        }
    }
    void ToggleDrawer(Panel target) {
        Panel next=drawer==target?null:target;
        if(next==drawer)return;
        drawer=next;
        options.Visible=drawer==options;
        network.Visible=drawer==network;
        settings.Selected=drawer==options;
        obs.Active=drawer==network;
        ArrangeStudio();
        if(drawer==network&&port!=null)port.Focus();
        else if(drawer==options&&holdSlider!=null)holdSlider.Focus();
    }
    void ToggleExpertExpand() {
        if(currentTier!="expert")return;
        expertExpanded=!expertExpanded;
        UpdateTierControlAvailability();
        ArrangeStudio();
        RefreshDiagnostics();
        SyncTabStops();
    }
    void SetAutoZoom(double value) {
        autoZoomValue=value;
        tr.KeepSizeMaxZoom=value;
        SyncAutoZoomButtons();
        RefreshDiagnostics();
        if(tierPanel!=null)tierPanel.Invalidate();
    }
    void SyncAutoZoomButtons() {
        if(autoZoom150==null)return;
        autoZoom150.Selected=Math.Abs(autoZoomValue-1.5)<.001;
        autoZoom175.Selected=Math.Abs(autoZoomValue-1.75)<.001;
        autoZoom200.Selected=Math.Abs(autoZoomValue-2.0)<.001;
        autoZoom150.Invalidate();autoZoom175.Invalidate();autoZoom200.Invalidate();
    }
    string TierTitle(string tier) {return tier=="advanced"?"Lanjutan":tier=="expert"?"Ahli":"Dasar";}
    void SelectTier(string tier) {
        string norm=AppSettings.NormalizeTier(tier);
        bool changed=norm!=currentTier;
        currentTier=norm;appSettings.UiTier=norm;
        string err;appSettings.TrySave(out err);
        if(currentTier!="expert")expertExpanded=false;
        ApplyTier(changed);
    }
    void SetTheme(bool dark) {
        Theme.Dark=dark;
        appSettings.UiTheme=dark?"dark":"light";
        string err;
        if(!appSettings.TrySave(out err)&&updateStatus!=null)SetUpdateStatus("Gagal menyimpan setelan: "+err);
        if(themeToggle!=null)themeToggle.Checked=dark;
        ApplyTheme();
    }
    void SetTrackingMode(bool worship) {
        string mode=worship?"worship":"sermon";
        appSettings.TrackingMode=mode;
        if(tr!=null)tr.TrackingMode=mode;
        string err;
        bool saved=appSettings.TrySave(out err);
        bool active=tr!=null&&(tr.Armed||selecting);
        if(active) {
            epoch++;
            selecting=false;
            pane.Selection=Rectangle.Empty;
            tr.Pause();
            external=worship?"Mode WL / grup aktif. Pilih dan kunci WL secara manual.":"Mode Khotbah aktif. Pilih dan kunci pembicara secara manual.";
            AddDebugLog("Mode tracking: "+(worship?"WL / grup":"Khotbah")+". Perlu kunci manual.");
        }
        if(trackingModeToggle!=null)trackingModeToggle.Checked=worship;
        if(!saved)SetUpdateStatus("Gagal menyimpan setelan: "+err);
        else SetUpdateStatus(worship?"Mode WL / grup aktif: hanya WL yang dikunci manual yang diikuti.":"Mode Khotbah aktif: perilaku satu pembicara seperti 0.8.10.");
        RefreshUI();
    }
    void ApplyTheme() {
        BackColor=Paper;ForeColor=Ink;
        if(shell!=null)shell.BackColor=Paper;
        foreach(Control p in new Control[]{dockPanel,tierPanel,options,network})if(p!=null)p.BackColor=Card;
        if(debugLog!=null){debugLog.BackColor=Theme.Field;debugLog.ForeColor=Theme.Ink;}
        if(detail!=null){detail.BackColor=Theme.Field;detail.ForeColor=Theme.Ink;}
        if(camera!=null){camera.BackColor=Theme.Field;camera.ForeColor=Theme.Slate;}
        if(pwd!=null){pwd.BackColor=Theme.Field;pwd.ForeColor=Theme.Ink;}
        if(port!=null){port.BackColor=Theme.Field;port.ForeColor=Theme.Ink;}
        if(hold!=null){hold.BackColor=Theme.Field;hold.ForeColor=Theme.Ink;}
        foreach(Control s in new Control[]{zoom,sensitivity,motionRate,holdSlider})if(s!=null)s.BackColor=Theme.Card;
        if(zoomText!=null){zoomText.BadgeBack=Theme.PurpleSoft;zoomText.BadgeFore=Theme.PurpleDeep;}
        if(sensitivityValue!=null){sensitivityValue.BadgeBack=Theme.PurpleSoft;sensitivityValue.BadgeFore=Theme.PurpleDeep;}
        if(motionValue!=null){motionValue.BadgeBack=Theme.PurpleSoft;motionValue.BadgeFore=Theme.PurpleDeep;}
        if(themeToggle!=null)themeToggle.Checked=Theme.Dark;
        if(trackingModeToggle!=null)trackingModeToggle.Checked=appSettings!=null&&AppSettings.NormalizeTrackingMode(appSettings.TrackingMode)=="worship";
        ApplyLabelColors(this);
        RefreshDiagnostics();
        ShowStatus();
        InvalidateSkins();
        if(surface!=null){surface.Dispose();surface=null;}
        if(shell!=null)shell.Invalidate(true);
        if(pane!=null)pane.Invalidate();
        foreach(Control c in new Control[]{dockPanel,tierPanel,options,network,zoom,sensitivity,motionRate,holdSlider,themeToggle,trackingModeToggle})if(c!=null)c.Invalidate(true);
    }
    void ApplyLabelColors(Control root) {
        foreach(Control c in root.Controls) {
            if(c is BadgeLabel)continue;
            if(c is Label)c.ForeColor=(c.Tag as string)=="strong"?Ink:Slate;
            if(c.HasChildren)ApplyLabelColors(c);
        }
    }
    void ApplyTier(bool fromUser) {
        currentTier=AppSettings.NormalizeTier(currentTier);
        if(tr!=null&&appSettings!=null)tr.TrackingMode=appSettings.TrackingMode;
        if(tierBasic!=null) {
            tierBasic.Selected=currentTier=="basic";
            tierAdvanced.Selected=currentTier=="advanced";
            tierExpert.Selected=currentTier=="expert";
            tierBasic.Invalidate();tierAdvanced.Invalidate();tierExpert.Invalidate();
        }
        UpdateTierControlAvailability();
        ArrangeStudio();
        ShowStatus();
        if(fromUser) {
            AddDebugLog("Mode tampilan: "+TierTitle(currentTier));
            if(ActiveControl!=null&&!ActiveControl.Visible) {
                if(start!=null&&start.Enabled)start.Focus();else pane.Focus();
            }
        }
        RefreshDiagnostics();
        SyncTabStops();
    }
    void ShowGroup(Control[] controls,bool on) {foreach(var c in controls)if(c!=null)c.Visible=on;}
    void UpdateTierControlAvailability() {
        if(tierPanel==null||sensitivity==null||dockPanel==null)return;
        bool panelOn=drawer==null&&currentTier!="basic";
        bool adv=panelOn&&currentTier=="advanced";
        bool exp=panelOn&&currentTier=="expert";
        options.Visible=drawer==options;
        network.Visible=drawer==network;
        tierPanel.Visible=panelOn;
        ShowGroup(new Control[]{advTitle,advSub,advGroupTracking,advGroupAuto,advGroupScene,advFoot,sensitivityLabel,motionLabel,autoZoomLabel,sceneTitle,sceneSub,sensitivityValue,motionValue,autoZoom150,autoZoom175,autoZoom200,sensitivity,motionRate},adv);
        ShowGroup(new Control[]{expTitle,expSub,diagLive,diagCocokCap,diagAltCap,diagStateCap,diagBagianCap,diagBoxCap,diagViewCap,diagGoalCap,diagCocok,diagAlt,diagState,diagBagian,diagBox,diagView,diagGoal,logHead,logReadOnly,debugLog,restore,expertExpand},exp);
        expDetailLabel.Visible=exp&&expertExpanded;
        bool showKeep=currentTier=="basic"||adv||(exp&&expertExpanded);
        keepSize.Visible=showKeep;
        if(currentTier=="basic") {if(keepSize.Parent!=dockPanel)dockPanel.Controls.Add(keepSize);}
        else {if(keepSize.Parent!=tierPanel)tierPanel.Controls.Add(keepSize);}
        bool detailInPanel=exp&&expertExpanded&&drawer==null;
        if(detailInPanel) {if(detail.Parent!=tierPanel)tierPanel.Controls.Add(detail);}
        else {if(detail.Parent!=options)options.Controls.Add(detail);}
        detail.Visible=detailInPanel||drawer==options;
        detailLabel.Visible=drawer==options;
        SyncTabStops();
    }
    void SetTab(Control c,bool on) {
        if(c==null)return;
        if(c is Button||c is TextBox||c is ComboBox||c is TrackBar||c is NumericUpDown)c.TabStop=on;
    }
    void SyncTabStops() {
        if(hold==null||tierBasic==null||options==null||network==null)return;
        bool opt=options.Visible,net=network.Visible;
        bool basic=currentTier=="basic";
        bool adv=tierPanel.Visible&&currentTier=="advanced";
        bool exp=tierPanel.Visible&&currentTier=="expert";
        foreach(Control c in new Control[]{tierBasic,tierAdvanced,tierExpert,obs,settings,minimize,maximize,closeButton})SetTab(c,true);
        foreach(Control c in new Control[]{start,pause,wide,zoom})SetTab(c,c.Enabled&&c.Visible);
        SetTab(keepSize,basic||adv||(exp&&expertExpanded));
        SetTab(sensitivity,adv);SetTab(motionRate,adv);
        foreach(Control c in new Control[]{autoZoom150,autoZoom175,autoZoom200})SetTab(c,adv);
        SetTab(restore,exp);SetTab(debugLog,exp);SetTab(expertExpand,exp);
        SetTab(detail,opt||(exp&&expertExpanded));
        SetTab(holdSlider,opt);SetTab(hold,opt);
        SetTab(autoStart,opt);SetTab(autoUpdate,opt);SetTab(themeToggle,opt);SetTab(trackingModeToggle,opt);
        SetTab(checkUpdate,opt&&checkUpdate.Visible&&checkUpdate.Enabled);
        SetTab(updateAction,opt&&updateAction.Visible&&updateAction.Enabled);
        SetTab(cancelUpdate,opt&&cancelUpdate.Visible&&cancelUpdate.Enabled);
        SetTab(about,opt);
        SetTab(port,net);SetTab(pwd,net);SetTab(demo,net);SetTab(disconnect,net);SetTab(connect,net&&connect.Enabled);
    }

    void BuildStudio() {
        Text="AB Track "+AppInfo.Version+" | Kamera ibadah";
        Font=Face(12,0);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ForeColor=Ink;BackColor=Paper;KeyPreview=true;AutoScaleMode=AutoScaleMode.None;
        MinimumSize=new Size(500,580);Size=new Size(900,650);
        shell.Dock=DockStyle.Fill;Controls.Add(shell);
        pane.Name="preview";pane.AccessibleName="Preview kamera";pane.Dock=DockStyle.None;
        title=Caption("title","AB Track",15,true);
        subtitle=Caption("subtitle","Studio Kamera",10,false);
        tierBasic=ButtonFor("tierBasic","Dasar",()=>SelectTier("basic"),false,"layout");
        tierAdvanced=ButtonFor("tierAdvanced","Lanjutan",()=>SelectTier("advanced"),false,"sliders");
        tierExpert=ButtonFor("tierExpert","Ahli",()=>SelectTier("expert"),false,"pulse");
        foreach(var t in new[]{tierBasic,tierAdvanced,tierExpert}){t.TierStyle=true;t.Selected=false;t.UseMnemonic=false;}
        tierBasic.Selected=true;
        tierBasic.AccessibleName="Mode Dasar";tierAdvanced.AccessibleName="Mode Lanjutan";tierExpert.AccessibleName="Mode Ahli";
        obs=ButtonFor("obs","",()=>ToggleDrawer(network),false,"");
        obs.PillStyle=true;obs.PillTitle="Demo offline";obs.PillShort="Demo";obs.PillSub=Binding.Scene;obs.PillTone="purple";obs.AccessibleName="Koneksi OBS";
        settings=ButtonFor("settings","",()=>ToggleDrawer(options),false,"settings");
        settings.IconOnly=true;settings.AccessibleName="Setelan";
        about=ButtonFor("about","Tentang AB Track",About,false,"info");
        minimize=ButtonFor("minimize","",()=>WindowState=FormWindowState.Minimized,false,"min");
        minimize.IconOnly=true;minimize.AccessibleName="Minimalkan";
        maximize=ButtonFor("maximize","",MaximizeOrRestore,false,"max");
        maximize.IconOnly=true;maximize.AccessibleName="Maksimalkan";
        closeButton=ButtonFor("close","",Close,false,"close");
        closeButton.IconOnly=true;closeButton.AccessibleName="Tutup";
        tips.SetToolTip(tierBasic,"Mode Dasar: preview dan kontrol utama.");
        tips.SetToolTip(tierAdvanced,"Mode Lanjutan: kepekaan, frame/gerak, autozoom.");
        tips.SetToolTip(tierExpert,"Mode Ahli: diagnosa, log, dan pemulihan.");
        tips.SetToolTip(obs,"Buka atau tutup koneksi OBS.");
        tips.SetToolTip(settings,"Setelan aplikasi dan pembaruan.");
        tips.SetToolTip(minimize,"Minimalkan ke taskbar.");
        tips.SetToolTip(maximize,"Maksimalkan atau pulihkan jendela.");
        tips.SetToolTip(closeButton,"Tutup AB Track");
        // Dock
        start=ButtonFor("lock","Kunci pilihan",Lock,true,"target");
        pause=ButtonFor("pause","Tahan",Pause,false,"pause");
        wide=ButtonFor("wide","Lebar",()=>Manual(false),false,"wide");
        keepSize=ButtonFor("keepSize","Pertahankan ukuran subjek",null,false,"");
        keepSize.ToggleStyle=true;keepSize.AccessibleName="Pertahankan ukuran subjek";
        tips.SetToolTip(pause,"Hentikan gerak di posisi ini. Spasi atau Esc saat fokus di luar tombol.");
        tips.SetToolTip(start,"Tarik kotak di kepala dan dada pembicara, lalu kunci.");
        tips.SetToolTip(wide,"Matikan tracking dan kembalikan bingkai penuh.");
        tips.SetToolTip(keepSize,"Ukuran kepala dan dada saat Kunci jadi acuan. Subjek menjauh: zoom in. Mendekat: zoom out.");
        zoomLabel=Caption("zoomLabel","Zoom",12,true);
        zoomText=new BadgeLabel { Name="zoomText",Text="1.50×",AccessibleName="Nilai zoom" };
        zoomText.BadgeBack=Color.FromArgb(240,236,255);zoomText.BadgeFore=PurpleDeep;
        zoom.Name="zoom";zoom.AccessibleName="Zoom";zoom.Minimum=110;zoom.Maximum=200;zoom.Value=150;
        zoom.TickStyle=TickStyle.None;zoom.AutoSize=false;zoom.BackColor=Color.White;zoom.TabStop=true;
        dockPanel.Name="dock";dockPanel.BackColor=Card;
        dockPanel.Controls.AddRange(new Control[]{start,pause,wide,zoomLabel,zoom,zoomText,keepSize});
        // Advanced inspector
        advTitle=Caption("advTitle","Tuning Kamera",16,true);
        advSub=Caption("advSub","Penyesuaian praktis",11,false);
        advGroupTracking=Caption("advGroupTracking","TRACKING",11,true);
        advGroupAuto=Caption("advGroupAuto","AUTOZOOM",11,true);
        advGroupScene=Caption("advGroupScene","PERILAKU SCENE",11,true);
        advFoot=Caption("advFoot","Perubahan langsung berlaku.",11,false);
        sensitivityLabel=Caption("sensitivityLabel","Kepekaan",12,true);
        sensitivityValue=new BadgeLabel { Name="sensitivityValue",Text="Seimbang 55+",AccessibleName="Nilai kepekaan" };
        sensitivityValue.BadgeBack=PurpleSoft;sensitivityValue.BadgeFore=PurpleDeep;
        motionLabel=Caption("motionLabel","Frame / gerak",12,true);
        motionValue=new BadgeLabel { Name="motionValue",Text="30 Hz",AccessibleName="Nilai frame dan gerak" };
        motionValue.BadgeBack=PurpleSoft;motionValue.BadgeFore=PurpleDeep;
        autoZoomLabel=Caption("autoZoomLabel","Batas autozoom",12,true);
        autoZoom150=ButtonFor("autoZoom150","1,50×",()=>SetAutoZoom(1.5),false,"");
        autoZoom175=ButtonFor("autoZoom175","1,75×",()=>SetAutoZoom(1.75),false,"");
        autoZoom200=ButtonFor("autoZoom200","2,00×",()=>SetAutoZoom(2.0),false,"");
        foreach(var b in new[]{autoZoom150,autoZoom175,autoZoom200}){b.SegmentStyle=true;b.AccessibleName="Batas autozoom "+b.Text;}
        autoZoom200.Selected=true;
        sceneTitle=Caption("sceneTitle","CunTrack - Frame tetap",12,true);
        sceneSub=Caption("sceneSub","Tanpa pindah scene",11,false);
        sensitivity.Name="sensitivity";sensitivity.AccessibleName="Kepekaan";
        sensitivity.TickStyle=TickStyle.None;sensitivity.AutoSize=false;sensitivity.BackColor=Color.White;
        motionRate.Name="motion";motionRate.AccessibleName="Frame / gerak";
        motionRate.TickStyle=TickStyle.None;motionRate.AutoSize=false;motionRate.BackColor=Color.White;
        // Expert inspector
        expTitle=Caption("expTitle","Diagnostik",16,true);
        expSub=Caption("expSub","Status langsung",11,false);
        diagLive=new BadgeLabel { Name="diagLive",Text="PAUSED",AccessibleName="Status tracking" };
        diagLive.BadgeBack=GreenSoft;diagLive.BadgeFore=Green;diagLive.BadgeDot=true;diagLive.BadgeDotColor=Color.FromArgb(31,167,116);
        diagCocokCap=Caption("diagCocokCap","Cocok",11,false);diagAltCap=Caption("diagAltCap","Alternatif",11,false);
        diagStateCap=Caption("diagStateCap","State",11,false);diagBagianCap=Caption("diagBagianCap","Bagian",11,false);
        diagBoxCap=Caption("diagBoxCap","Box",11,false);diagViewCap=Caption("diagViewCap","View",11,false);diagGoalCap=Caption("diagGoalCap","Goal",11,false);
        diagCocok=Caption("diagCocok","0%",12,true);diagAlt=Caption("diagAlt","0%",12,true);
        diagState=Caption("diagState","PAUSED",12,true);diagBagian=Caption("diagBagian","0 / 3",12,true);
        diagBox=Caption("diagBox","-",12,true);diagView=Caption("diagView","-",12,true);diagGoal=Caption("diagGoal","-",12,true);
        foreach(var v in new[]{diagCocok,diagAlt,diagState,diagBagian,diagBox,diagView,diagGoal})v.TextAlign=ContentAlignment.MiddleRight;
        logHead=Caption("logHead","LOG DIAGNOSTIK",11,true);
        logReadOnly=Caption("logReadOnly","read-only",10,false);logReadOnly.TextAlign=ContentAlignment.MiddleRight;
        debugLog.Name="debugLog";debugLog.AccessibleName="Log diagnostik";debugLog.Multiline=true;debugLog.ReadOnly=true;
        debugLog.ScrollBars=ScrollBars.Vertical;debugLog.WordWrap=true;debugLog.BorderStyle=BorderStyle.None;
        debugLog.BackColor=Color.FromArgb(246,245,250);debugLog.ForeColor=Color.FromArgb(43,40,64);debugLog.TabStop=false;
        logFont=new Font("Consolas",10.5f,GraphicsUnit.Pixel);debugLog.Font=logFont;
        restore=ButtonFor("restore","Transform awal",()=>Manual(true),false,"reset");
        tips.SetToolTip(restore,"Pulihkan transform saat terhubung. Gunakan sebelum Putus.");
        expertExpand=ButtonFor("expertExpand","Rincian lanjutan",null,false,"");
        expertExpand.DisclosureStyle=true;expertExpand.AccessibleName="Rincian lanjutan";
        expDetailLabel=Caption("expDetailLabel","Detail tracking",11,true);
        tips.SetToolTip(expertExpand,"Tampilkan atau sembunyikan rincian lanjutan.");
        tierPanel.Name="tierPanel";tierPanel.BackColor=Card;
        tierPanel.Controls.AddRange(new Control[]{advTitle,advSub,advGroupTracking,advGroupAuto,advGroupScene,advFoot,
            sensitivityLabel,sensitivityValue,sensitivity,motionLabel,motionValue,motionRate,autoZoomLabel,
            autoZoom150,autoZoom175,autoZoom200,sceneTitle,sceneSub,expTitle,expSub,diagLive,
            diagCocokCap,diagAltCap,diagStateCap,diagBagianCap,diagBoxCap,diagViewCap,diagGoalCap,
            diagCocok,diagAlt,diagState,diagBagian,diagBox,diagView,diagGoal,logHead,logReadOnly,debugLog,
            restore,expertExpand,expDetailLabel});
        // Options drawer
        optTitle=Caption("optTitle","Setelan",16,true);
        optSub=Caption("optSub","Aplikasi & pembaruan",11,false);
        holdLabel=Caption("holdLabel","Tahan (dtk)",12,true);
        detailLabel=Caption("detailLabel","Detail tracking",12,true);
        optInfo=Caption("optInfo","Analisis maks. 8 Hz · frame tetap",10,false);
        autoStart=ButtonFor("autoStart","Mulai otomatis",null,false,"");
        autoUpdate=ButtonFor("autoUpdate","Pembaruan otomatis",null,false,"");
        themeToggle=ButtonFor("themeToggle","Mode gelap",null,false,"");
        themeToggle.ToggleStyle=true;themeToggle.AccessibleName="Mode gelap";
        trackingModeToggle=ButtonFor("trackingModeToggle","Mode WL / grup",null,false,"");
        trackingModeToggle.ToggleStyle=true;trackingModeToggle.AccessibleName="Mode WL / grup";
        checkUpdate=ButtonFor("checkUpdate","Cek pembaruan",()=>StartUpdateCheck(true),false,"reset");
        updateAction=ButtonFor("updateAction","Unduh pembaruan",()=>OnUpdateAction(),true,"");
        cancelUpdate=ButtonFor("cancelUpdate","Batal",()=>CancelUpdateDownload(),false,"");
        updateStatus=Caption("updateStatus","",11,false);
        autoStart.ToggleStyle=true;autoUpdate.ToggleStyle=true;
        autoStart.AccessibleName="Mulai otomatis saat login Windows";
        autoUpdate.AccessibleName="Pembaruan otomatis";
        tips.SetToolTip(holdSlider,"Geser atau ketik durasi menunggu target, dari 0,75 sampai 10 detik.");
        tips.SetToolTip(autoStart,"Jalankan AB Track saat login Windows untuk pengguna ini. Tidak menyambung ke OBS otomatis.");
        tips.SetToolTip(autoUpdate,"Periksa rilis stabil resmi di GitHub. Pemasangan selalu meminta konfirmasi.");
        tips.SetToolTip(themeToggle,"Ganti tampilan terang atau gelap. Pilihan disimpan untuk pengguna ini.");
        tips.SetToolTip(trackingModeToggle,"Bawaan Khotbah: perilaku 0.8.10 untuk satu pembicara. Aktif WL / grup: hanya mengikuti WL yang dikunci manual; tanpa kunci otomatis, pindah scene, atau mulai otomatis.");
        tips.SetToolTip(checkUpdate,"Cek rilis stabil resmi di GitHub sekarang, tanpa mengubah framing atau menutup aplikasi.");
        options.Name="options";options.BackColor=Card;
        options.Controls.AddRange(new Control[]{optTitle,optSub,themeToggle,holdLabel,holdSlider,hold,detailLabel,detail,
            autoStart,autoUpdate,trackingModeToggle,checkUpdate,updateAction,cancelUpdate,updateStatus,about,optInfo});
        // Network drawer
        netTitle=Caption("netTitle","Koneksi OBS",16,true);
        netSub=Caption("netSub","WebSocket lokal di komputer ini",11,false);
        portLabel=Caption("portLabel","Port lokal",12,true);
        pwdLabel=Caption("pwdLabel","Password WebSocket",12,true);
        sourceLabel=Caption("sourceLabel","Sumber OBS",12,true);
        netNote=Caption("netNote","",10,false);netNote.AutoEllipsis=false;
        hold.Name="hold";port.Name="port";pwd.Name="password";detail.Name="detail";
        camera.Name="source";camera.AccessibleName="Sumber OBS";camera.BorderStyle=BorderStyle.None;
        camera.BackColor=Color.White;camera.ForeColor=Slate;camera.TabStop=false;
        pwd.BorderStyle=BorderStyle.None;pwd.BackColor=Color.White;pwd.UseSystemPasswordChar=true;
        port.BorderStyle=BorderStyle.None;port.BackColor=Color.White;
        pwd.HandleCreated+=(s,e)=>SetCue(pwd.Handle,0x1501,new IntPtr(1),"Masukkan password...");
        demo=ButtonFor("demo","Demo",()=>{Detach(true);ToggleDrawer(null);},false,"play");
        disconnect=ButtonFor("disconnect","Putus",()=>Detach(false),false,"pause");
        connect=ButtonFor("connect","Hubungkan",ConnectNow,true,"link");
        network.Name="network";network.BackColor=Card;
        network.Controls.AddRange(new Control[]{netTitle,netSub,portLabel,port,pwdLabel,pwd,sourceLabel,camera,demo,disconnect,connect,netNote});
        tracking=Caption("tracking","Dijeda · PAUSED",12.5f,true);
        sceneRow=Caption("sceneRow","Scene CunTrack - Frame · Demo offline",11.5f,false);sceneRow.TextAlign=ContentAlignment.MiddleRight;
        shell.Controls.AddRange(new Control[]{title,subtitle,tierBasic,tierAdvanced,tierExpert,obs,settings,minimize,maximize,closeButton,
            pane,dockPanel,tierPanel,options,network,tracking,sceneRow});
        dockPanel.Paint+=PaintCard;tierPanel.Paint+=PaintCard;options.Paint+=PaintCard;network.Paint+=PaintCard;
        options.Visible=network.Visible=false;
        foreach(var t in new[]{keepSize,autoStart,autoUpdate,themeToggle,trackingModeToggle}){t.Click+=(s,e)=>OnToggleChanged((StudioButton)s);}
        expertExpand.Click+=(s,e)=>ToggleExpertExpand();
        holdSlider.ValueChanged+=(o,e)=>hold.Value=holdSlider.Value/100m;
        hold.ValueChanged+=(o,e)=>{tr.HoldSeconds=(double)hold.Value;holdSlider.Value=(int)(hold.Value*100);};
        shell.Paint+=PaintStudio;shell.Resize+=(s,e)=>ArrangeStudio();
        StyleCombo(detail);
        InstallChrome();
        ArrangeStudio();
        ConfigurePresence();
        ApplyTheme();
        Disposed+=(s,e)=>{tips.Dispose();presenceTimer.Dispose();};
    }

    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr SetCue(IntPtr handle,int message,IntPtr showOnFocus,string text);
    void InstallChrome() {
        FormBorderStyle=FormBorderStyle.None;
        MaximizeBox=true;
        shell.MouseDown+=DragWindow;
        shell.DoubleClick+=(s,e)=>{if(shell.PointToClient(Cursor.Position).Y<56)MaximizeOrRestore();};
        foreach(Control c in new Control[]{title,subtitle}) {
            c.MouseDown+=DragWindow;
            c.DoubleClick+=(s,e)=>MaximizeOrRestore();
        }
        shell.MouseMove+=(o,e)=>{shell.Cursor=Cursors.Default;};
        Disposed+=(o,e)=>{
            if(dockSkin!=null)dockSkin.Dispose();if(tierSkin!=null)tierSkin.Dispose();
            if(optionsSkin!=null)optionsSkin.Dispose();if(networkSkin!=null)networkSkin.Dispose();
            if(surface!=null)surface.Dispose();if(logFont!=null)logFont.Dispose();
            foreach(var face in typefaces.Values)face.Dispose();
        };
    }
    void StyleCombo(ComboBox combo) {
        combo.FlatStyle=FlatStyle.Flat;
        combo.DrawMode=DrawMode.OwnerDrawFixed;
        combo.BackColor=Theme.Field;combo.ForeColor=Ink;
        combo.DrawItem+=(o,e)=>{
            if(e.Index<0)return;
            bool hot=(e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0;
            using(var b=new SolidBrush(hot?Theme.PurpleSoft:Theme.Field))e.Graphics.FillRectangle(b,e.Bounds);
            TextRenderer.DrawText(e.Graphics,combo.Items[e.Index].ToString(),combo.Font,e.Bounds,Ink,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis);
        };
    }
    void ShowNotice(string title,string text) {
        using(var dlg=new Form {
            Text=title,StartPosition=FormStartPosition.CenterParent,Size=new Size(520,320),MinimumSize=new Size(460,280),
            BackColor=Paper,ForeColor=Ink,Font=Font,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,Icon=Icon
        }) {
            var body=Caption("noticeBody",text??"",10f,false);
            body.TextAlign=ContentAlignment.TopLeft;body.SetBounds(22,20,476,206);
            var ok=ButtonFor("noticeOk","Tutup",null,true,"");ok.Size=new Size(104,38);ok.DialogResult=DialogResult.OK;
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=60,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(18,10,18,10),BackColor=Theme.Paper};
            buttons.Controls.Add(ok);
            dlg.Controls.Add(body);dlg.Controls.Add(buttons);dlg.AcceptButton=ok;dlg.CancelButton=ok;
            dlg.ShowDialog(this);
        }
    }
    void About() {
        using(var dlg=new Form {
            Text="Tentang AB Track",StartPosition=FormStartPosition.CenterParent,Size=new Size(500,340),MinimumSize=new Size(460,320),
            BackColor=Paper,ForeColor=Ink,Font=Font,MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,Icon=Icon
        }) {
            var body=Caption("aboutBody","AB Track "+AppInfo.Version+"\r\nCamera Tracking untuk OBS\r\nDibuat oleh Joel Hukubun\r\n\r\nMode Dasar, Lanjutan, dan Ahli mengubah tampilan kontrol, bukan target atau OBS.\r\nMode gelap hanya mengubah tema tampilan dan disimpan untuk pengguna ini.\r\nSpasi atau Esc menahan bingkai saat fokus di luar tombol.\r\nGunakan Transform awal sebelum Putus untuk memulihkan posisi kamera.",10f,false);
            body.TextAlign=ContentAlignment.TopLeft;body.SetBounds(22,20,456,230);
            var ok=ButtonFor("aboutOk","Tutup",null,true,"");ok.Size=new Size(104,38);ok.DialogResult=DialogResult.OK;
            var buttons=new FlowLayoutPanel{Dock=DockStyle.Bottom,Height=60,FlowDirection=FlowDirection.RightToLeft,Padding=new Padding(18,10,18,10),BackColor=Theme.Paper};
            buttons.Controls.Add(ok);
            dlg.Controls.Add(body);dlg.Controls.Add(buttons);dlg.AcceptButton=ok;dlg.CancelButton=ok;
            dlg.ShowDialog(this);
        }
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool ReleaseCapture();
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam);
    void MaximizeOrRestore() {
        var monitor=Screen.FromControl(this);
        var bounds=monitor.WorkingArea;
        bounds.Offset(-monitor.Bounds.Left,-monitor.Bounds.Top);
        MaximizedBounds=bounds;
        WindowState=WindowState==FormWindowState.Maximized?FormWindowState.Normal:FormWindowState.Maximized;
    }
    void DragWindow(object sender,MouseEventArgs e) {
        if(e.Button!=MouseButtons.Left)return;
        var point=shell.PointToClient(((Control)sender).PointToScreen(e.Location));
        if(point.Y>56)return;
        if(e.Clicks>1)return;
        ReleaseCapture();
        SendMessage(Handle,0xA1,new IntPtr(2),IntPtr.Zero);
    }
    int Measure(string text,Font font) {return TextRenderer.MeasureText(text,font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;}
    int ButtonWidth(StudioButton b,float px,int glyph,int padX) {
        SetFont(b,px,1);
        int tw=Measure(b.Text,b.Font);
        int iw=b.IconOnly?0:(glyph+6);
        return tw+iw+padX*2;
    }
    void SetButton(StudioButton b,int x,int y,int w,int h,float px,int glyphPx,int padX,bool primary) {
        b.Primary=primary;b.GlyphPx=glyphPx;SetFont(b,px,1);b.SetBounds(x,y,w,h);
    }
    void ConfigurePresence() {
        tips.SetToolTip(obs,"Status koneksi OBS. Klik untuk membuka pengaturan koneksi.");
        UpdatePresence();
        presenceTimer.Tick+=(s,e)=>UpdatePresence();
        presenceTimer.Start();
        ToggleDrawer(null);
    }
    void UpdatePresence() {
        bool running=false;
        try {
            foreach(string name in new[]{"obs64","obs32"}) {
                var instances=System.Diagnostics.Process.GetProcessesByName(name);
                running=instances.Length>0;
                foreach(var instance in instances)instance.Dispose();
                if(running)break;
            }
            RenderPresence(running);
        } catch(System.ComponentModel.Win32Exception){RenderPresence(false);}
        catch(InvalidOperationException){RenderPresence(false);}
    }
    void RenderPresence(bool running) {
        if(obs!=null)obs.Invalidate();
    }
    static void DrawCamera(object sender,DrawItemEventArgs e) {
        var list=(ListBox)sender;
        if(e.Index<0 || e.Index>=list.Items.Count)return;
        bool active=(e.State&DrawItemState.Selected)!=0;
        using(var bg=new SolidBrush(active?Theme.Purple:Theme.Field))e.Graphics.FillRectangle(bg,e.Bounds);
        var bounds=Rectangle.Inflate(e.Bounds,-10,0);
        TextRenderer.DrawText(e.Graphics,list.Items[e.Index].ToString(),list.Font,bounds,active?Color.White:Theme.Ink,
            TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
        e.DrawFocusRectangle();
    }
    void ShowStatus() {
        bool linked=bind!=null;
        string state=tr.State;
        string label="Dijeda";Color color=Slate;
        switch(state) {
            case "TRACKING": label="Mengikuti target"; color=Green; break;
            case "DEGRADED": label="Sinyal lemah"; color=Amber; break;
            case "HOLD": label="Menunggu"; color=Amber; break;
            case "LOST": label="Target hilang"; color=Danger; break;
        }
        string newTrack=label+" · "+state;
        bool trackChanged=tracking.Text!=newTrack||tracking.ForeColor!=color;
        tracking.ForeColor=color;
        tracking.Text=newTrack;
        if(demoMode) {
            obs.PillTitle="Demo offline";obs.PillShort="Demo";obs.PillSub=Binding.Scene;obs.PillTone="purple";
        } else if(linked) {
            obs.PillTitle="OBS Terhubung";obs.PillShort="OBS";obs.PillSub=Binding.Scene;obs.PillTone="green";
        } else if(socket!=null) {
            obs.PillTitle="Menghubungkan…";obs.PillShort="…";obs.PillSub=Binding.Scene;obs.PillTone="gray";
        } else {
            obs.PillTitle="Tidak terhubung";obs.PillShort="Off";obs.PillSub=Binding.Scene;obs.PillTone="gray";
        }
        obs.AccessibleName="Koneksi OBS: "+obs.PillTitle;
        obs.Invalidate();
        sceneRow.Text=linked?("Scene "+Binding.Scene+" · "+(camera.Text=="Otomatis"?"Kamera Utama":camera.Text)):"Scene CunTrack - Frame · Demo offline";
        string note=external!=""?external:tr.Info;
        if(state=="LOST"||state=="HOLD") {
            if(tr.RequiresSelection)note="Ada dua target mirip. Pilih ulang lewat Kunci pilihan.";
            else if(tr.Confirming)note=tr.Info;
            else if(state=="LOST")note="Mencari target yang sama. Pilih manual lewat Kunci pilihan.";
        } else if(selecting && external.StartsWith("Gambar dijeda")) note="Klik Kunci pilihan untuk mengikuti atau Tahan untuk membatalkan.";
        else if(demoMode && (external.StartsWith("Simulasi") || (external=="" && state=="PAUSED")))
            note="Tarik kotak di kepala dan dada figur hijau, lalu klik Kunci pilihan.";
        else if(state=="TRACKING" && (note=="Mengikuti target pilihan." || note=="Target terkunci." || note.StartsWith("Contoh sintetis")))
            note=tr.View.Z>1.001?"Garis putih putus-putus menandai bingkai tayang.":"Mengikuti target pilihan.";
        if(note!=lastNote) {
            lastNote=note;
            if(selecting||state=="HOLD"||state=="LOST"||state=="DEGRADED"||external!=""||(demoMode&&state=="PAUSED"))
                pane.StatusNote=note;
            else
                pane.StatusNote="";
            pane.AccessibleDescription=note;
            pane.Invalidate();
        }
        if(demoMode) {
            pane.StatusText=currentTier=="basic"?(state=="PAUSED"?"Siap memilih target":label):"";
            pane.StatusDotColor=state=="PAUSED"?Theme.Muted:color;
        } else {
            pane.StatusText=currentTier=="basic"?label:"";
            pane.StatusDotColor=color;
        }
        netNote.Text=external!=""?external:tr.Info;
        if(trackChanged) {
            if(statusRowRect.Width>0)shell.Invalidate(new Rectangle(statusRowRect.Left-2,statusRowRect.Top-2,statusRowRect.Width+4,statusRowRect.Height+4));
            pane.Invalidate();
        }
    }

    void LayoutHeader(int w,bool narrow) {
        bool compact=w<900;
        headerRect=new Rectangle(0,0,w,56);
        logoRect=compact?new Rectangle(10,14,28,28):new Rectangle(16,12,32,32);
        SetFont(title,compact?14f:15f,2);SetFont(subtitle,10.5f,0);
        title.SetBounds(compact?44:58,compact?15:8,compact?76:150,compact?22:20);
        subtitle.Visible=!compact;subtitle.SetBounds(58,28,170,16);
        float segFont=compact?10f:12f;
        int icon=compact?10:14,padX=compact?4:11,gap=compact?2:6;
        SetFont(tierBasic,segFont,1);SetFont(tierAdvanced,segFont,1);SetFont(tierExpert,segFont,1);
        int w1=Measure("Dasar",tierBasic.Font)+icon+gap+padX*2;
        int w2=Measure("Lanjutan",tierAdvanced.Font)+icon+gap+padX*2;
        int w3=Measure("Ahli",tierExpert.Font)+icon+gap+padX*2;
        int segPad=3,segGap=compact?1:2;
        int segW=w1+w2+w3+segGap*2+segPad*2;
        int bh=compact?26:28;
        int segH=bh+segPad*2;
        SetFont(obs,11.5f,1);
        int pillW=compact?68:224,pillH=compact?28:32,gearW=compact?28:32,winW=compact?24:28,winH=compact?24:28;
        int padR=compact?10:16,gapR=compact?4:6;
        int closeX=w-padR-winW,maxX=closeX-1-winW,minX=maxX-1-winW;
        int gearX=minX-4-gearW,pillX=gearX-gapR-pillW;
        int middleStart=(compact?44:58)+(compact?76:150)+(compact?10:16);
        int segX=middleStart+Math.Max(0,(pillX-middleStart-segW)/2);
        if(segX<middleStart)segX=middleStart;
        if(segX+segW>pillX-2)segX=Math.Max(middleStart,pillX-2-segW);
        segContainerRect=new Rectangle(segX,(56-segH)/2,segW,segH);
        int sx=segX+segPad,sy=segContainerRect.Y+segPad;
        tierBasic.GlyphPx=icon;tierAdvanced.GlyphPx=icon;tierExpert.GlyphPx=icon;
        tierBasic.SetBounds(sx,sy,w1,bh);
        tierAdvanced.SetBounds(sx+w1+segGap,sy,w2,bh);
        tierExpert.SetBounds(sx+w1+segGap+w2+segGap,sy,w3,bh);
        obs.SetBounds(pillX,(56-pillH)/2,pillW,pillH);
        settings.IconOnly=true;settings.GlyphPx=compact?16:17;SetFont(settings,12,1);
        settings.SetBounds(gearX,(56-gearW)/2,gearW,gearW);
        minimize.IconOnly=true;minimize.GlyphPx=14;SetFont(minimize,12,1);
        minimize.SetBounds(minX,(56-winH)/2,winW,winH);
        maximize.IconOnly=true;maximize.GlyphPx=14;SetFont(maximize,12,1);
        maximize.SetBounds(maxX,(56-winH)/2,winW,winH);
        closeButton.IconOnly=true;closeButton.GlyphPx=14;SetFont(closeButton,12,1);
        closeButton.SetBounds(closeX,(56-winH)/2,winW,winH);
    }
    void LayoutBasicDock(Rectangle r,bool narrow) {
        dockPanel.Bounds=r;
        int padL=narrow?12:14,padR=narrow?12:14;
        bool single=r.Width>=700;
        float btnPx=single?(narrow?12.5f:13.5f):(narrow?11.5f:12.5f);
        int glyph=single?17:16,bh=single?46:42;
        int row1Y=single?(r.Height-bh)/2:10;
        int padPrimary=single?18:12,padSec=single?14:10;
        int wStart=ButtonWidth(start,btnPx,glyph,padPrimary);
        int wPause=ButtonWidth(pause,btnPx,glyph,padSec);
        int wWide=ButtonWidth(wide,btnPx,glyph,padSec);
        int gap=single?8:6,x=padL;
        SetButton(start,x,row1Y,wStart,bh,btnPx,glyph,padPrimary,true);x+=wStart+gap;
        SetButton(pause,x,row1Y,wPause,bh,btnPx,glyph,padSec,false);x+=wPause+gap;
        SetButton(wide,x,row1Y,wWide,bh,btnPx,glyph,padSec,false);x+=wWide+gap;
        float keepPx=narrow?11.5f:12.5f;
        SetFont(keepSize,keepPx,1);
        int keepW=36+8+Measure(keepSize.Text,keepSize.Font)+6;
        int keepH=single?36:32;
        int keepY=single?(r.Height-keepH)/2:r.Height-keepH-10;
        keepSize.SetBounds(r.Width-padR-keepW,keepY,keepW,keepH);
        if(single) {
            int zoomGroupX=x+8;
            SetFont(zoomLabel,12f,1);
            int zlW=Measure(zoomLabel.Text,zoomLabel.Font)+2;
            SetFont(zoomText,12f,2);
            int zvW=Math.Max(44,Measure(zoomText.Text,zoomText.Font)+16);
            int zoomH=26,zoomY=(r.Height-zoomH)/2;
            int groupRight=keepSize.Left-12;
            int sliderW=groupRight-zoomGroupX-zlW-8-zvW-8;
            if(sliderW<34)sliderW=34;
            zoomLabel.SetBounds(zoomGroupX,row1Y+(bh-18)/2,zlW,18);
            zoom.SetBounds(zoomLabel.Right+8,row1Y+(bh-22)/2,sliderW,22);
            zoomText.SetBounds(zoom.Right+8,zoomY,zvW,zoomH);
            dockDividerRect=new Rectangle(zoomGroupX-8,row1Y+6,1,bh-12);
        } else {
            int row2Y=62,row2H=32;
            SetFont(zoomLabel,11.5f,1);
            int zlW=Measure(zoomLabel.Text,zoomLabel.Font)+2;
            SetFont(zoomText,11.5f,2);
            int zvW=Math.Max(44,Measure(zoomText.Text,zoomText.Font)+16);
            int zoomTextX=keepSize.Left-12-zvW;
            zoomLabel.SetBounds(padL,row2Y+(row2H-18)/2,zlW,18);
            int sliderX=zoomLabel.Right+6;
            int sliderW=zoomTextX-6-sliderX;
            if(sliderW<40)sliderW=40;
            zoom.SetBounds(sliderX,row2Y+(row2H-22)/2,sliderW,22);
            zoomText.SetBounds(zoomTextX,row2Y+(row2H-24)/2,zvW,24);
            dockDividerRect=Rectangle.Empty;
        }
    }
    void LayoutCompactDock(Rectangle r,bool single,bool narrow) {
        dockPanel.Bounds=r;
        int padL=narrow?10:12,padR=narrow?10:12;
        float btnPx=single?12.5f:11.5f;
        int glyph=single?15:14,bh=single?42:36;
        int padPrimary=single?14:11,padSec=single?10:9;
        int wStart=ButtonWidth(start,btnPx,glyph,padPrimary);
        int wPause=ButtonWidth(pause,btnPx,glyph,padSec);
        int wWide=ButtonWidth(wide,btnPx,glyph,padSec);
        int gap=single?8:6,row1Y=single?(r.Height-bh)/2:8,x=padL;
        SetButton(start,x,row1Y,wStart,bh,btnPx,glyph,padPrimary,true);x+=wStart+gap;
        SetButton(pause,x,row1Y,wPause,bh,btnPx,glyph,padSec,false);x+=wPause+gap;
        SetButton(wide,x,row1Y,wWide,bh,btnPx,glyph,padSec,false);x+=wWide+gap;
        SetFont(zoomLabel,single?11.5f:11f,1);
        int zlW=Measure(zoomLabel.Text,zoomLabel.Font)+2;
        SetFont(zoomText,single?11.5f:11f,2);
        int zvW=Math.Max(42,Measure(zoomText.Text,zoomText.Font)+14);
        int zoomH=single?24:22;
        int zx,zy,sliderW,right=r.Width-padR;
        if(single) {
            zx=x+2;zy=row1Y+(bh-zoomH)/2;
            sliderW=right-zx-zlW-6-zvW-6;
            if(sliderW>140)sliderW=140;
            if(sliderW<36)sliderW=36;
        } else {
            zx=padL;zy=r.Height-zoomH-8;
            sliderW=right-zx-zlW-6-zvW-6;
            if(sliderW>190)sliderW=190;
            if(sliderW<36)sliderW=36;
        }
        zoomLabel.SetBounds(zx,zy+(zoomH-18)/2,zlW,18);
        zoom.SetBounds(zoomLabel.Right+6,zy+(zoomH-22)/2,sliderW,22);
        zoomText.SetBounds(zoom.Right+6,zy,zvW,zoomH);
        dockDividerRect=Rectangle.Empty;
    }
    void LayoutStatusRow(Rectangle r,bool narrow) {
        statusRowRect=r;
        SetFont(tracking,narrow?11.5f:12.5f,1);
        tracking.SetBounds(r.Left+16,r.Top+(r.Height-20)/2,Math.Min(Measure("Mengikuti target · TRACKING",tracking.Font)+8,r.Width-24),20);
        SetFont(sceneRow,narrow?11f:11.5f,0);
        if(sceneRow.Visible) {
            int sw=Math.Min(Measure("Scene CunTrack - Frame · Kamera Utama",sceneRow.Font)+4,r.Width-tracking.Width-30);
            if(sw<0)sw=0;
            sceneRow.SetBounds(r.Right-sw-4,r.Top+(r.Height-18)/2,sw,18);
        }
    }

    Font MonoFont(float px) {
        if(px<9f)px=9f;
        string key="mono/"+px.ToString("0.##",Inv);
        Font f;
        if(!typefaces.TryGetValue(key,out f)){f=new Font("Consolas",px,GraphicsUnit.Pixel);typefaces.Add(key,f);}
        return f;
    }
    void LayoutTierPanel(Rectangle r,bool narrow) {
        tierPanel.Bounds=r;
        int pad=narrow?12:15;
        int innerW=r.Width-2*pad;
        tierRules.Clear();
        tierIconRect=Rectangle.Empty;sceneIconRect=Rectangle.Empty;segTrackRect=Rectangle.Empty;logRect=Rectangle.Empty;
        if(currentTier=="advanced") {
            SetFont(advTitle,narrow?12.5f:16f,2);SetFont(advSub,narrow?9.5f:11.5f,0);
            advTitle.SetBounds(pad,12,innerW-36,22);
            advSub.SetBounds(pad,34,innerW-36,16);
            tierIconRect=new Rectangle(r.Width-pad-30,12,30,30);
            tierRules.Add(new Rectangle(pad,60,innerW,1));
            SetFont(advGroupTracking,10.5f,2);SetFont(advGroupAuto,10.5f,2);SetFont(advGroupScene,10.5f,2);
            advGroupTracking.SetBounds(pad,72,innerW,16);
            SetFont(sensitivityLabel,narrow?10f:12f,1);
            SetFont(sensitivityValue,narrow?10f:10.5f,2);
            int svW=Math.Min(innerW-62,Math.Max(68,Measure(sensitivityValue.Text,sensitivityValue.Font)+(narrow?10:12)));
            sensitivityLabel.SetBounds(pad,94,innerW-svW-4,18);
            sensitivityValue.SetBounds(pad+innerW-svW,91,svW,24);
            sensitivity.SetBounds(pad,116,innerW,22);
            SetFont(motionLabel,narrow?10f:12.5f,1);
            SetFont(motionValue,narrow?10f:11.5f,2);
            int mvW=Math.Max(46,Measure(motionValue.Text,motionValue.Font)+16);
            motionLabel.SetBounds(pad,148,innerW-mvW-4,18);
            motionValue.SetBounds(pad+innerW-mvW,145,mvW,24);
            motionRate.SetBounds(pad,170,innerW,22);
            tierRules.Add(new Rectangle(pad,204,innerW,1));
            advGroupAuto.SetBounds(pad,216,innerW,16);
            SetFont(autoZoomLabel,narrow?11f:12.5f,1);
            autoZoomLabel.SetBounds(pad,238,innerW,18);
            segTrackRect=new Rectangle(pad,262,innerW,34);
            int segPad=3,segGap=2;
            int bw=(innerW-segPad*2-segGap*2)/3;
            SetFont(autoZoom150,narrow?10.5f:11.5f,1);SetFont(autoZoom175,narrow?10.5f:11.5f,1);SetFont(autoZoom200,narrow?10.5f:11.5f,1);
            autoZoom150.SetBounds(pad+segPad,265,bw,28);
            autoZoom175.SetBounds(autoZoom150.Right+segGap,265,bw,28);
            autoZoom200.SetBounds(autoZoom175.Right+segGap,265,innerW-segPad*2-segGap*2-bw*2,28);
            SetFont(keepSize,narrow?11f:12.5f,1);
            keepSize.SetBounds(pad,302,innerW,narrow?40:38);
            tierRules.Add(new Rectangle(pad,352,innerW,1));
            advGroupScene.SetBounds(pad,364,innerW,16);
            SetFont(sceneTitle,11f,1);SetFont(sceneSub,narrow?10.5f:11f,0);
            if(narrow) {
                sceneTitle.SetBounds(pad,386,innerW,18);
                sceneSub.SetBounds(pad,406,innerW,28);
            } else {
                sceneIconRect=new Rectangle(pad,388,26,26);
                sceneTitle.SetBounds(pad+34,386,innerW-34,18);
                sceneSub.SetBounds(pad+34,404,innerW-34,20);
            }
            SetFont(advFoot,narrow?10f:11f,0);
            advFoot.SetBounds(pad,r.Height-26,innerW,16);
            SyncAutoZoomButtons();
        } else {
            bool tight=narrow||innerW<175;
            if(tight) {
                SetFont(expTitle,13f,2);SetFont(diagLive,9f,2);expSub.Visible=false;
                expTitle.SetBounds(pad,12,innerW,20);
                diagLive.SetBounds(r.Width-pad-74,34,74,24);
            } else {
                SetFont(expTitle,15f,2);SetFont(expSub,11.5f,0);SetFont(diagLive,10.5f,2);expSub.Visible=true;
                diagLive.SetBounds(r.Width-pad-84,10,84,24);
                expTitle.SetBounds(pad,12,innerW-84-6,22);
                expSub.SetBounds(pad,34,innerW,16);
            }
            tierRules.Add(new Rectangle(pad,60,innerW,1));
            int kvTop=tight?68:72,rowH=tight?18:19,capW=tight?52:62;
            int valW=innerW-capW-4;
            Label[] caps={diagCocokCap,diagAltCap,diagStateCap,diagBagianCap,diagBoxCap,diagViewCap,diagGoalCap};
            Label[] vals={diagCocok,diagAlt,diagState,diagBagian,diagBox,diagView,diagGoal};
            for(int i=0;i<caps.Length;i++) {
                SetFont(caps[i],tight?10f:12f,0);
                SetFont(vals[i],tight?10f:12f,1);
                if(vals[i]==diagBox||vals[i]==diagView||vals[i]==diagGoal)vals[i].Font=MonoFont(tight?9.2f:11f);
                caps[i].SetBounds(pad,kvTop+i*rowH,capW,rowH);
                vals[i].SetBounds(pad+capW+4,kvTop+i*rowH,valW,rowH);
            }
            int kvBottom=kvTop+caps.Length*rowH;
            int rule2=kvBottom+6;
            tierRules.Add(new Rectangle(pad,rule2,innerW,1));
            int logHeadY=rule2+8;
            SetFont(logHead,tight?9.5f:10.5f,2);SetFont(logReadOnly,tight?9f:10f,0);
            int roW=tight?44:58;
            logHead.SetBounds(pad,logHeadY,innerW-roW,16);
            logReadOnly.SetBounds(pad+innerW-roW,logHeadY,roW,16);
            int logY=logHeadY+20;
            int logH=expertExpanded?46:112;
            logRect=new Rectangle(pad,logY,innerW,logH);
            debugLog.SetBounds(pad+7,logY+6,Math.Max(20,innerW-14),logH-12);
            int restoreY;
            if(expertExpanded) {
                int y=logY+logH+8;
                SetFont(expDetailLabel,tight?10.5f:12f,1);
                expDetailLabel.SetBounds(pad,y,innerW,16);
                SetFont(detail,tight?10.5f:11.5f,0);
                detail.SetBounds(pad,y+18,innerW,26);
                SetFont(keepSize,tight?11f:12f,1);
                keepSize.SetBounds(pad,y+50,innerW,tight?38:36);
                restoreY=keepSize.Bottom+8;
            } else {
                restoreY=logY+logH+10;
            }
            SetFont(restore,tight?11.5f:12.5f,1);
            restore.SetBounds(pad,restoreY,innerW,38);
            int expandY=restoreY+38+10;
            SetFont(expertExpand,tight?11f:12f,1);
            expertExpand.SetBounds(pad,expandY,innerW,30);
            expertExpand.Expanded=expertExpanded;
            tierRules.Add(new Rectangle(pad,expandY-4,innerW,1));
        }
    }

    void LayoutDrawer(Rectangle r,bool narrow) {
        Panel panel=drawer;
        if(panel==null)return;
        panel.Bounds=r;
        if(panel==options)optionsRect=r;else networkRect=r;
        int pad=narrow?12:16;
        int W=r.Width,H=r.Height,innerW=W-2*pad;
        bool compact=H<430;
        drawerRules.Clear();drawerFields.Clear();
        if(panel==options) {
            optIconRect=new Rectangle(W-pad-30,12,30,30);
            int themeW=Math.Min(132,Math.Max(124,innerW/3));
            themeToggle.SetBounds(optIconRect.Left-8-themeW,12,themeW,30);
            int titleW=Math.Max(40,themeToggle.Left-pad-8);
            SetFont(optTitle,narrow?15f:16f,2);SetFont(optSub,11f,0);
            optTitle.SetBounds(pad,12,titleW,22);
            optSub.Visible=!narrow;
            if(!narrow)optSub.SetBounds(pad,34,titleW,16);
            int y=narrow?40:56;
            drawerRules.Add(new Rectangle(pad,y,innerW,1));
            y+=compact?6:8;
            SetFont(holdLabel,12.5f,1);
            holdLabel.SetBounds(pad,y,innerW,18);
            int fieldY=y+20,numW=72,numH=compact?28:30,holdFieldW=numW+16;
            int sliderW=innerW-holdFieldW-8;
            holdSlider.SetBounds(pad,fieldY+(compact?1:0),sliderW,compact?24:26);
            drawerFields.Add(new Rectangle(pad+sliderW+8,fieldY,holdFieldW,numH));
            hold.SetBounds(pad+sliderW+16,fieldY+(compact?4:5),numW,numH-(compact?8:10));
            SetFont(hold,12,0);
            y+=compact?50:52;
            SetFont(detailLabel,12.5f,1);
            detailLabel.SetBounds(pad,y,innerW,18);
            int detailY=y+20;
            drawerFields.Add(new Rectangle(pad,detailY,innerW,compact?30:34));
            detail.SetBounds(pad+8,detailY+(compact?4:7),innerW-16,22);
            SetFont(detail,12,0);
            y+=compact?52:56;
            int toggleH=compact?28:36;
            SetFont(autoStart,compact?11.5f:12.5f,1);SetFont(autoUpdate,compact?11.5f:12.5f,1);SetFont(trackingModeToggle,compact?11.5f:12.5f,1);SetFont(themeToggle,compact?11f:12f,1);
            autoStart.SetBounds(pad,y,innerW,toggleH);y+=toggleH+(compact?1:2);
            autoUpdate.SetBounds(pad,y,innerW,toggleH);y+=toggleH+(compact?1:2);
            trackingModeToggle.SetBounds(pad,y,innerW,toggleH);y+=toggleH+(compact?3:4);
            int btnH=compact?30:38;
            SetFont(checkUpdate,compact?11.5f:12.5f,1);
            checkUpdate.SetBounds(pad,y,innerW,btnH);y+=btnH+(compact?3:4);
            SetFont(updateStatus,compact?10.5f:11.5f,0);
            updateStatus.SetBounds(pad,y,innerW,compact?22:28);y+=compact?24:30;
            SetFont(updateAction,compact?11.5f:12.5f,1);SetFont(cancelUpdate,compact?11.5f:12.5f,1);
            int actW=Math.Max(110,innerW-90);
            updateAction.SetBounds(pad,y,actW,btnH);
            cancelUpdate.SetBounds(pad+actW+8,y,Math.Max(60,innerW-actW-8),btnH);
            y+=btnH+(compact?3:4);
            SetFont(about,compact?11.5f:12.5f,1);
            about.SetBounds(pad,y,innerW,compact?28:34);
            SetFont(optInfo,10f,0);
            optInfo.SetBounds(pad,H-24,innerW,16);
        } else {
            netIconRect=new Rectangle(W-pad-30,12,30,30);
            SetFont(netTitle,narrow?15f:16f,2);SetFont(netSub,11f,0);
            netTitle.SetBounds(pad,12,innerW-36,22);
            netSub.Visible=!narrow;
            if(!narrow)netSub.SetBounds(pad,34,innerW-36,16);
            int y=narrow?40:56;
            drawerRules.Add(new Rectangle(pad,y,innerW,1));
            y+=compact?8:12;
            SetFont(portLabel,12.5f,1);SetFont(pwdLabel,12.5f,1);SetFont(sourceLabel,12.5f,1);
            portLabel.SetBounds(pad,y,innerW,18);
            int fy=y+20;
            drawerFields.Add(new Rectangle(pad,fy,innerW,34));
            port.SetBounds(pad+8,fy+6,innerW-16,22);SetFont(port,12,0);
            y+=compact?56:58;
            pwdLabel.SetBounds(pad,y,innerW,18);
            fy=y+20;
            drawerFields.Add(new Rectangle(pad,fy,innerW,34));
            pwd.SetBounds(pad+8,fy+7,innerW-16,22);SetFont(pwd,12,0);
            y+=compact?56:58;
            sourceLabel.SetBounds(pad,y,innerW,18);
            fy=y+20;
            drawerFields.Add(new Rectangle(pad,fy,innerW,32));
            camera.SetBounds(pad+8,fy+6,innerW-16,22);SetFont(camera,12,0);
            y+=compact?56:58;
            int btnH=compact?34:38;
            SetFont(demo,compact?11.5f:12.5f,1);SetFont(disconnect,compact?11.5f:12.5f,1);SetFont(connect,compact?11.5f:12.5f,1);
            int dw=ButtonWidth(demo,compact?11.5f:12.5f,14,8);
            int pw=ButtonWidth(disconnect,compact?11.5f:12.5f,14,8);
            int needConnect=ButtonWidth(connect,compact?11.5f:12.5f,14,10);
            int cw=Math.Max(needConnect,innerW-dw-pw-16);
            demo.SetBounds(pad,y,dw,btnH);
            disconnect.SetBounds(demo.Right+8,y,pw,btnH);
            connect.SetBounds(disconnect.Right+8,y,cw,btnH);
            y+=btnH+8;
            SetFont(netNote,compact?10.5f:11.5f,0);
            netNote.SetBounds(pad,y,innerW,Math.Max(30,H-y-pad));
        }
    }
    void LayoutBasic(int w,int h,bool narrow) {
        int pad=w>=860?40:12;
        int availW=w-pad*2,maxW=Math.Min(availW,1100),bodyH=h-56;
        bool single=maxW>=700;
        int dockH=single?78:108;
        int vMargin=w>=860?40:24;
        int maxPreviewH=bodyH-vMargin-12-dockH;
        if(maxPreviewH<120)maxPreviewH=Math.Max(120,bodyH-12-dockH-8);
        int previewW=Math.Min(maxW,(int)Math.Floor(maxPreviewH*16.0/9.0));
        if(previewW<220)previewW=220;
        int previewH=(int)Math.Round(previewW*9.0/16.0);
        if(previewH>maxPreviewH)previewH=maxPreviewH;
        int totalH=previewH+12+dockH;
        int top=56+Math.Max(0,(bodyH-totalH)/2);
        int left=(w-previewW)/2;
        previewRect=new Rectangle(left,top,previewW,previewH);
        dockRect=new Rectangle(left,top+previewH+12,previewW,dockH);
        pane.Bounds=previewRect;ClipCorners(pane,previewW>=700?22:16);
        pane.Visible=true;dockPanel.Visible=true;tierPanel.Visible=false;
        options.Visible=false;network.Visible=false;
        tracking.Visible=false;sceneRow.Visible=false;statusRowRect=Rectangle.Empty;
        LayoutBasicDock(dockRect,narrow);
    }
    void LayoutInspector(int w,int h,bool narrow) {
        int pad=w>=860?20:12;
        int gap=w>=860?16:(w>=760?12:10);
        int availW=w-pad*2;
        int panelW=Math.Max(168,Math.Min(212,(int)Math.Round(w*0.235)));
        if(availW-panelW-gap<260)panelW=Math.Max(150,availW-gap-260);
        int mainW=availW-panelW-gap,bodyH=h-56;
        int gapV=narrow?8:10,statusH=narrow?22:26;
        bool single=mainW>=500;
        int dockH=single?66:90;
        int vMargin=w>=860?40:24;
        int maxPreviewH=bodyH-vMargin-gapV*2-statusH-dockH;
        if(maxPreviewH<100)maxPreviewH=Math.Max(80,bodyH-gapV*2-statusH-dockH-8);
        int previewW=Math.Min(mainW,(int)Math.Floor(maxPreviewH*16.0/9.0));
        if(previewW<180)previewW=Math.Max(120,mainW);
        int previewH=(int)Math.Round(previewW*9.0/16.0);
        if(previewH>maxPreviewH)previewH=maxPreviewH;
        int mainH=previewH+gapV+statusH+gapV+dockH;
        int panelMin=(currentTier=="expert"&&expertExpanded)?500:470;
        int panelH=Math.Max(mainH,panelMin);
        int maxPanelH=bodyH-vMargin;
        if(panelH>maxPanelH)panelH=Math.Max(mainH,maxPanelH);
        int contentH=Math.Max(mainH,panelH);
        int top=56+Math.Max(0,(bodyH-contentH)/2);
        int left=(w-(previewW+gap+panelW))/2;
        previewRect=new Rectangle(left,top,previewW,previewH);
        statusRowRect=new Rectangle(left,top+previewH+gapV,previewW,statusH);
        dockRect=new Rectangle(left,top+previewH+gapV+statusH+gapV,previewW,dockH);
        panelRect=new Rectangle(left+previewW+gap,top,panelW,panelH);
        pane.Bounds=previewRect;ClipCorners(pane,previewW>=500?20:16);
        pane.Visible=true;dockPanel.Visible=true;tierPanel.Visible=true;options.Visible=false;network.Visible=false;
        tracking.Visible=true;sceneRow.Visible=w>=760;
        LayoutStatusRow(statusRowRect,narrow);
        LayoutCompactDock(dockRect,single,narrow);
        LayoutTierPanel(panelRect,narrow);
    }
    void LayoutDrawerMode(int w,int h,bool narrow,bool side) {
        int bodyH=h-56;
        if(side) {
            int pad=w>=860?20:16;
            int gap=w>=860?16:12;
            int availW=w-pad*2;
            int drawerW=Math.Max(300,Math.Min(360,(int)Math.Round(w*0.38)));
            if(availW-drawerW-gap<300)drawerW=Math.Max(280,availW-gap-300);
            int mainW=availW-drawerW-gap;
            int gapV=narrow?8:10,statusH=narrow?22:26;
            bool compactSingle=mainW>=500;
            int dockH=currentTier=="basic"?(mainW>=700?78:108):(compactSingle?66:90);
            int vMargin=w>=860?40:24;
            int extra=currentTier=="basic"?0:gapV*2+statusH;
            int maxPreviewH=bodyH-vMargin-12-dockH-extra;
            if(maxPreviewH<100)maxPreviewH=Math.Max(80,bodyH-12-dockH-extra-8);
            int previewW=Math.Min(mainW,(int)Math.Floor(maxPreviewH*16.0/9.0));
            int previewH=(int)Math.Round(previewW*9.0/16.0);
            if(previewH>maxPreviewH)previewH=maxPreviewH;
            int mainH=previewH+(currentTier=="basic"?12:gapV*2+statusH)+dockH;
            int drawerH=Math.Max(mainH,470);
            int maxH=bodyH-vMargin;
            if(drawerH>maxH)drawerH=Math.Max(mainH,maxH);
            int contentH=Math.Max(mainH,drawerH);
            int top=56+Math.Max(0,(bodyH-contentH)/2);
            int left=(w-(previewW+gap+drawerW))/2;
            previewRect=new Rectangle(left,top,previewW,previewH);
            pane.Bounds=previewRect;ClipCorners(pane,previewW>=500?20:16);
            pane.Visible=true;dockPanel.Visible=true;tierPanel.Visible=false;
            if(currentTier=="basic") {
                statusRowRect=Rectangle.Empty;tracking.Visible=false;sceneRow.Visible=false;
                dockRect=new Rectangle(left,top+previewH+12,previewW,dockH);
                LayoutBasicDock(dockRect,narrow);
            } else {
                statusRowRect=new Rectangle(left,top+previewH+gapV,previewW,statusH);
                tracking.Visible=true;sceneRow.Visible=w>=760;
                LayoutStatusRow(statusRowRect,narrow);
                dockRect=new Rectangle(left,top+previewH+gapV+statusH+gapV,previewW,dockH);
                LayoutCompactDock(dockRect,compactSingle,narrow);
            }
            Rectangle dr=new Rectangle(left+previewW+gap,top,drawerW,drawerH);
            LayoutDrawer(dr,narrow);
        } else {
            int pad=12,availW=w-pad*2;
            int dockH=currentTier=="basic"?108:90;
            int drawerH=bodyH-pad*2-8-dockH;
            if(drawerH<240)drawerH=Math.Max(200,bodyH-pad*2-8-dockH);
            Rectangle dr=new Rectangle(pad,56+pad,availW,drawerH);
            LayoutDrawer(dr,narrow);
            dockRect=new Rectangle(pad,dr.Bottom+8,availW,dockH);
            pane.Visible=false;tierPanel.Visible=false;tracking.Visible=false;sceneRow.Visible=false;statusRowRect=Rectangle.Empty;
            dockPanel.Visible=true;
            if(currentTier=="basic")LayoutBasicDock(dockRect,narrow);
            else LayoutCompactDock(dockRect,false,narrow);
        }
    }
    void ArrangeStudio() {
        int w=shell.ClientSize.Width,h=shell.ClientSize.Height;
        if(w<460||h<480||title==null)return;
        narrowLayout=w<760;
        shell.SuspendLayout();
        try {
            LayoutHeader(w,narrowLayout);
            bool side=w>=760;
            UpdateTierControlAvailability();
            if(drawer==null) {
                if(currentTier=="basic")LayoutBasic(w,h,narrowLayout);
                else LayoutInspector(w,h,narrowLayout);
            } else LayoutDrawerMode(w,h,narrowLayout,side);
            if(!pane.Visible){tracking.Visible=false;sceneRow.Visible=false;}
            SyncTabStops();
            if(surface!=null){surface.Dispose();surface=null;}
            InvalidateSkins();
            shell.Invalidate(true);
            foreach(Control p in new Control[]{dockPanel,tierPanel,options,network})if(p.Visible)p.Invalidate(true);
        } finally {shell.ResumeLayout(false);}
    }
    public void ExportStudioShot(string path,string tier,Size size) {
        timer.Stop();ShowInTaskbar=false;Opacity=0;StartPosition=FormStartPosition.Manual;Location=new Point(-4000,-4000);
        currentTier=AppSettings.NormalizeTier(tier);expertExpanded=false;drawer=null;
        ClientSize=size;Show();Application.DoEvents();
        tr=new Controller{Zoom=zoom.Value/100.0,HoldSeconds=(double)hold.Value,Sensitivity=sensitivity.Value,ExternalMotion=true,KeepSubjectSize=appSettings.KeepSubjectSize,KeepSizeMaxZoom=AutoZoomMaxValue,TrackingMode=appSettings.TrackingMode};
        int x=135,y=61;
        using(var b=Demo.Frame(x,y,true,290)){tr.Lock(new Pixels(b),new Rectangle(x,y,25,39));for(int i=0;i<16;i++){tr.Tick(new Pixels(b),.125);for(int j=0;j<4;j++)tr.AdvanceMotion(.03125);}pane.SetImage(new Bitmap(b));pane.DemoPose(pane.Pic,x,y,true,290);}
        demoMode=true;bind=null;external="";selecting=false;tick=0;
        ApplyTier(false);RefreshUI();ArrangeStudio();ShowStatus();pane.Invalidate();shell.PerformLayout();Application.DoEvents();
        using(var shot=new Bitmap(shell.Width,shell.Height)){shell.DrawToBitmap(shot,new Rectangle(0,0,shot.Width,shot.Height));shot.Save(path,System.Drawing.Imaging.ImageFormat.Png);}
        Hide();
    }
    void InvalidateSkins() {
        if(dockSkin!=null){dockSkin.Dispose();dockSkin=null;}
        if(tierSkin!=null){tierSkin.Dispose();tierSkin=null;}
        if(optionsSkin!=null){optionsSkin.Dispose();optionsSkin=null;}
        if(networkSkin!=null){networkSkin.Dispose();networkSkin=null;}
    }

    static void Tint(Graphics g,Rectangle rect,int radius,Color top,Color end,Color border) {
        if(rect.Width<=0||rect.Height<=0)return;
        using(var path=RoundRect(rect,radius))
        using(var b=new LinearGradientBrush(rect,top,end,90f))
        using(var p=new Pen(border)) {
            g.FillPath(b,path);g.DrawPath(p,path);
        }
    }
    static void Halo(Graphics g,float x,float y,float rx,float ry,Color color) {
        using(var shape=new GraphicsPath()) {
            shape.AddEllipse(x-rx,y-ry,rx*2,ry*2);
            using(var glow=new PathGradientBrush(shape)) {
                glow.CenterColor=color;glow.SurroundColors=new[]{Color.FromArgb(0,color)};
                g.FillPath(glow,shape);
            }
        }
    }
    void Symbol(Graphics g,string name,int x,int y,int size,Color ink){StudioButton.DrawGlyph(g,name,x,y,size,ink);}
    void PaintStudio(object sender,PaintEventArgs e) {
        if(shell.Width<450||shell.Height<450)return;
        if(surface==null||surface.Size!=shell.ClientSize) {
            if(surface!=null)surface.Dispose();
            surface=new Bitmap(shell.Width,shell.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var canvas=Graphics.FromImage(surface))PaintSurface(canvas);
        }
        var g=e.Graphics;
        Rectangle area=Rectangle.Intersect(shell.ClientRectangle,e.ClipRectangle);
        if(area.Width<=0||area.Height<=0)return;
        Blit(g,surface);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        if(tracking.Visible&&statusRowRect.Width>0) {
            using(var b=new SolidBrush(tracking.ForeColor))g.FillEllipse(b,statusRowRect.Left+4,statusRowRect.Top+(statusRowRect.Height-7)/2,7,7);
        }
    }
    void PaintSurface(Graphics g) {
        int w=shell.Width,h=shell.Height;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.Clear(Paper);
        Halo(g,w*0.82f,-h*0.08f,w*0.55f,h*0.42f,Theme.Halo1);
        Halo(g,-w*0.04f,h*1.02f,w*0.50f,h*0.42f,Theme.Halo2);
        using(var hb=new SolidBrush(Theme.Header))g.FillRectangle(hb,headerRect);
        using(var line=new Pen(Theme.Line))g.DrawLine(line,0,55,w,55);
        Tint(g,logoRect,10,Color.FromArgb(124,92,242),Color.FromArgb(84,50,202),Theme.Purple);
        using(var p=new Pen(Color.White,Math.Max(1.5f,2f))) {
            p.LineJoin=LineJoin.Round;
            var r=logoRect;
            float l=r.Left+r.Width*0.26f,rr=r.Right-r.Width*0.26f,t=r.Top+r.Height*0.26f,b=r.Bottom-r.Height*0.26f;
            float c=r.Width*0.12f;
            g.DrawLines(p,new[]{new PointF(l,t+c),new PointF(l,t),new PointF(l+c,t)});
            g.DrawLines(p,new[]{new PointF(rr-c,t),new PointF(rr,t),new PointF(rr,t+c)});
            g.DrawLines(p,new[]{new PointF(rr,b-c),new PointF(rr,b),new PointF(rr-c,b)});
            g.DrawLines(p,new[]{new PointF(l+c,b),new PointF(l,b),new PointF(l,b-c)});
            using(var b2=new SolidBrush(Color.White))g.FillEllipse(b2,r.Left+r.Width*0.38f,r.Top+r.Height*0.38f,r.Width*0.24f,r.Height*0.24f);
        }
        if(segContainerRect.Width>0)Tint(g,segContainerRect,12,Theme.SegBack,Theme.SegBack,Theme.SegBorder);
        Shadow(g,previewRect,22);Shadow(g,dockRect,18);Shadow(g,panelRect,20);
        if(options.Visible)Shadow(g,optionsRect,20);
        if(network.Visible)Shadow(g,networkRect,20);
    }
    static void Shadow(Graphics g,Rectangle r,int radius) {
        if(r.Width<=0||r.Height<=0)return;
        for(int i=5;i>=1;i--) {
            int a=4+(6-i);
            var rr=new Rectangle(r.X-i,r.Y-i+3,r.Width+i*2,r.Height+i*2);
            using(var path=StudioButton.Round(rr,radius+i))
            using(var b=new SolidBrush(Theme.Dark?Color.FromArgb(Math.Min(255,a+8),0,0,0):Color.FromArgb(a,32,24,78)))g.FillPath(b,path);
        }
    }
    static Rectangle Blit(Graphics g,Bitmap image) {
        Rectangle bounds=Rectangle.Intersect(new Rectangle(Point.Empty,image.Size),Rectangle.Ceiling(g.VisibleClipBounds));
        if(bounds.Width>0&&bounds.Height>0) {
            var mode=g.CompositingMode;
            g.CompositingMode=CompositingMode.SourceCopy;
            g.DrawImageUnscaled(image,0,0);
            g.CompositingMode=mode;
        }
        return bounds;
    }
    void PaintCard(object sender,PaintEventArgs e) {
        Panel panel=(Panel)sender;
        Bitmap skin=panel==dockPanel?dockSkin:panel==tierPanel?tierSkin:panel==options?optionsSkin:networkSkin;
        if(skin==null||skin.Size!=panel.ClientSize) {
            if(skin!=null)skin.Dispose();
            skin=new Bitmap(panel.Width,panel.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var canvas=Graphics.FromImage(skin)) {
                canvas.Clear(Card);
                DrawCard(panel,canvas);
            }
            if(panel==dockPanel)dockSkin=skin;else if(panel==tierPanel)tierSkin=skin;else if(panel==options)optionsSkin=skin;else networkSkin=skin;
        }
        Blit(e.Graphics,skin);
    }
    void DrawCard(Panel panel,Graphics g) {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Rectangle full=new Rectangle(0,0,panel.Width-1,panel.Height-1);
        using(var path=RoundRect(full,panel==dockPanel?18:20))
        using(var fill=new SolidBrush(Theme.Card))
        using(var pen=new Pen(Theme.CardBorder)) {
            g.FillPath(fill,path);g.DrawPath(pen,path);
        }
        if(panel==dockPanel) {
            if(dockDividerRect.Width>0) {
                using(var p=new Pen(Theme.Line))g.DrawLine(p,dockDividerRect.Left,dockDividerRect.Top,dockDividerRect.Left,dockDividerRect.Bottom);
            }
        } else if(panel==tierPanel) {
            foreach(var r in tierRules) {
                using(var p=new Pen(Theme.RowLine))g.DrawLine(p,r.Left,r.Top,r.Right,r.Top);
            }
            if(tierIconRect.Width>0) {
                Tint(g,tierIconRect,9,PurpleSoft,PurpleSoft,Color.Transparent);
                Symbol(g,"sliders",tierIconRect.Left+7,tierIconRect.Top+7,16,PurpleDeep);
            }
            if(segTrackRect.Width>0)Tint(g,segTrackRect,10,Theme.SegBack,Theme.SegBack,Theme.SegBorder);
            if(sceneIconRect.Width>0) {
                Tint(g,sceneIconRect,9,PurpleSoft,PurpleSoft,Color.Transparent);
                Symbol(g,"layers",sceneIconRect.Left+7,sceneIconRect.Top+7,16,PurpleDeep);
            }
            if(logRect.Width>0)Tint(g,logRect,10,Theme.Field,Theme.Field,Theme.FieldBorder);
            if(currentTier=="advanced") {
                DrawTicks(g,sensitivity.Bounds,3);
                DrawTicks(g,motionRate.Bounds,3);
            }
        } else if(panel==options||panel==network) {
            foreach(var r in drawerRules) {
                using(var p=new Pen(Theme.RowLine))g.DrawLine(p,r.Left,r.Top,r.Right,r.Top);
            }
            foreach(var f in drawerFields)Tint(g,f,9,Theme.Field,Theme.Field,Theme.FieldBorder);
            Rectangle ic=panel==options?optIconRect:netIconRect;
            if(ic.Width>0) {
                Tint(g,ic,9,PurpleSoft,PurpleSoft,Color.Transparent);
                Symbol(g,panel==options?"settings":"plug",ic.Left+7,ic.Top+7,16,PurpleDeep);
            }
        }
    }
    void DrawTicks(Graphics g,Rectangle slider,int count) {
        int y=slider.Bottom+2;
        for(int i=0;i<count;i++) {
            float x=slider.Left+4+(slider.Width-8)*i/(count-1);
            using(var b=new SolidBrush(Theme.Muted))g.FillEllipse(b,x-2,y,4,4);
        }
    }
}
internal sealed class BadgeLabel : Label {
    internal Color BadgeBack=Color.FromArgb(240,236,255),BadgeFore=Color.FromArgb(90,57,214),BadgeBorder=Color.Transparent,BadgeDotColor=Color.FromArgb(31,167,116);
    internal bool BadgeDot;
    public BadgeLabel() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);
        BackColor=Color.Transparent;AutoSize=false;TextAlign=ContentAlignment.MiddleCenter;UseMnemonic=false;
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        var r=new Rectangle(0,0,Width-1,Height-1);
        using(var path=StudioButton.Round(r,Math.Min(Height/2,8))) {
            using(var b=new SolidBrush(BadgeBack))g.FillPath(b,path);
            if(BadgeBorder.A>0){using(var p=new Pen(BadgeBorder))g.DrawPath(p,path);}
        }
        var flags=TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
        if(BadgeDot) {
            using(var b=new SolidBrush(BadgeDotColor))g.FillEllipse(b,7,(Height-6)/2,6,6);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(16,0,Math.Max(4,Width-20),Height),ForeColor,flags|TextFormatFlags.HorizontalCenter);
        } else TextRenderer.DrawText(g,Text,Font,r,ForeColor,flags|TextFormatFlags.HorizontalCenter);
    }
}
internal sealed class StudioButton : Button {
    internal bool Primary,ToggleStyle,Checked,TierStyle,PillStyle,SegmentStyle,DisclosureStyle,Selected,Expanded,Active,IconOnly;
    internal string Glyph;
    internal int GlyphPx=16;
    internal string PillTitle="",PillShort="",PillSub="",PillTone="gray";
    static Color Ink{get{return Theme.Ink;}}
    static Color PurpleSoft{get{return Theme.PurpleSoft;}}
    static Color PurpleDeep{get{return Theme.PurpleDeep;}}
    static Color Danger{get{return Theme.Danger;}}
    static void Tint(Graphics g,Rectangle rect,int radius,Color top,Color end,Color border){if(rect.Width<=0||rect.Height<=0)return;using(var path=Round(rect,radius))using(var b=new LinearGradientBrush(rect,top,end,90f))using(var p=new Pen(border)){g.FillPath(b,path);g.DrawPath(p,path);}}
    bool hot,down;
    public StudioButton() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.SupportsTransparentBackColor,true);
        FlatStyle=FlatStyle.Flat;BackColor=Color.Transparent;FlatAppearance.BorderSize=0;
        SetStyle(ControlStyles.Opaque,false);
        Font=new Font("Segoe UI Semibold",9.5f,GraphicsUnit.Pixel);
        Cursor=Cursors.Hand;UseMnemonic=false;
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=down=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=e.Button==MouseButtons.Left;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){down=false;base.OnMouseUp(e);Invalidate();}
    protected override void OnClick(EventArgs e){if(ToggleStyle&&Enabled){Checked=!Checked;Invalidate();}base.OnClick(e);}
    internal static GraphicsPath Round(Rectangle r,int radius) {
        var path=new GraphicsPath();
        if(r.Width<=0||r.Height<=0)return path;
        int d=Math.Min(Math.Max(2,radius*2),Math.Min(r.Width,r.Height));
        path.AddArc(r.Left,r.Top,d,d,180,90);
        path.AddArc(r.Right-d,r.Top,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
        path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }
    internal static void IconAt(Graphics g,string glyph,int x,int y,Color ink) {
        using(var p=new Pen(ink,1.55f)) {
            p.LineJoin=LineJoin.Round;p.StartCap=p.EndCap=LineCap.Round;
            var state=g.Save();g.TranslateTransform(x,y);
            switch(glyph) {
                case "target":
                    g.DrawEllipse(p,3,3,10,10);g.DrawEllipse(p,6.5f,6.5f,3,3);
                    g.DrawLine(p,8,0,8,3);g.DrawLine(p,8,13,8,16);g.DrawLine(p,0,8,3,8);g.DrawLine(p,13,8,16,8);break;
                case "layout":
                    g.DrawRectangle(p,1.5f,3,13,10);g.DrawLine(p,1.5f,10.5f,14.5f,10.5f);break;
                case "sliders":
                    g.DrawLine(p,1,5,5,5);g.DrawEllipse(p,5,3,4,4);g.DrawLine(p,9,5,15,5);
                    g.DrawLine(p,1,11,9,11);g.DrawEllipse(p,9,9,4,4);g.DrawLine(p,13,11,15,11);break;
                case "home":
                    g.DrawPolygon(p,new[]{new Point(1,7),new Point(8,1),new Point(15,7),new Point(15,15),new Point(1,15)});break;
                case "monitor":
                    g.DrawRectangle(p,1,2,14,10);g.DrawLine(p,8,12,8,15);g.DrawLine(p,5,15,11,15);break;
                case "min":g.DrawLine(p,3,8,13,8);break;
                case "max":g.DrawRectangle(p,4,4,8,8);break;
                case "close":g.DrawLine(p,4,4,12,12);g.DrawLine(p,4,12,12,4);break;
                case "layers":
                    g.DrawPolygon(p,new[]{new Point(1,5),new Point(8,1),new Point(15,5),new Point(8,9)});
                    for(int i=8;i<=11;i+=3)g.DrawLines(p,new[]{new Point(1,i),new Point(8,i+4),new Point(15,i)});break;
                case "pen":
                    g.DrawLine(p,2,14,13,3);g.DrawLine(p,7,12,14,4);g.DrawLine(p,9,13,14,11);break;
                case "pause":p.Width=2.6f;g.DrawLine(p,5,3,5,13);g.DrawLine(p,11,3,11,13);break;
                case "lock":
                    g.DrawArc(p,4,1,8,9,180,180);g.DrawLine(p,4,5,4,7);g.DrawLine(p,12,5,12,7);
                    g.DrawRectangle(p,2,7,12,8);g.DrawLine(p,8,10,8,12);break;
                case "wide":
                    g.DrawRectangle(p,1,3,14,10);
                    g.DrawLines(p,new[]{new Point(8,6),new Point(6,8),new Point(10,8),new Point(8,10)});break;
                case "plug":
                    g.DrawLine(p,5,1,5,5);g.DrawLine(p,11,1,11,5);g.DrawLine(p,2,5,14,5);
                    g.DrawArc(p,3,1,10,11,0,180);g.DrawLine(p,8,12,8,15);break;
                case "settings":
                    g.DrawEllipse(p,6,6,4,4);
                    var points=new PointF[32];
                    for(int i=0;i<32;i++){double angle=Math.PI*2*i/32,r=(i%4==0||i%4==1)?7.1:5.4;
                        points[i]=new PointF(8+(float)(r*Math.Cos(angle)),8+(float)(r*Math.Sin(angle)));}
                    g.DrawPolygon(p,points);break;
                case "play":g.DrawPolygon(p,new[]{new Point(4,2),new Point(14,8),new Point(4,14)});break;
                case "link":
                    g.TranslateTransform(8,8);g.RotateTransform(-45);
                    g.DrawArc(p,-8,-3,6,6,90,180);g.DrawArc(p,2,-3,6,6,-90,180);
                    foreach(int a in new[]{-3,3}){g.DrawLine(p,-5,a,-2,a);g.DrawLine(p,2,a,5,a);}
                    g.DrawLine(p,-3,0,3,0);break;
                case "camera":
                    g.DrawRectangle(p,1,4,9,8);g.DrawPolygon(p,new[]{new Point(10,7),new Point(15,4),new Point(15,12),new Point(10,9)});break;
                case "reset":
                    g.DrawArc(p,2,2,12,12,45,270);g.DrawLines(p,new[]{new Point(13,1),new Point(13,5),new Point(9,5)});break;
                case "info":
                    g.DrawEllipse(p,2,2,12,12);g.DrawLine(p,8,7,8,11);g.DrawLine(p,8,5,8,5.2f);break;
                case "clock":
                    g.DrawEllipse(p,2,2,12,12);g.DrawLine(p,8,4,8,8);g.DrawLine(p,8,8,11,9);break;
                case "pulse":
                    g.DrawLines(p,new[]{new Point(1,9),new Point(4,9),new Point(6,3),new Point(8,13),new Point(10,6),new Point(12,9),new Point(15,9)});break;
                case "meter":
                    g.DrawArc(p,2,4,12,12,165,210);g.DrawLine(p,8,10,11,7);g.DrawLine(p,5,7,5,7.1f);break;
            }
            g.Restore(state);
        }
    }
    internal static void DrawGlyph(Graphics g,string name,int x,int y,int size,Color color) {
        if(String.IsNullOrEmpty(name))return;
        var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/16f,size/16f);
        IconAt(g,name,0,0,color);
        g.Restore(save);
    }
    void PaintTier(Graphics g) {
        bool on=Selected;
        Color ink=Enabled?(on?Color.White:Theme.Slate):Theme.DisabledText;
        var r=new Rectangle(0,0,Width-1,Height-1);
        if(on) {
            using(var path=Round(r,8))
            using(var fill=new LinearGradientBrush(r,Color.FromArgb(123,91,241),Color.FromArgb(97,65,220),90f))
            using(var pen=new Pen(Theme.Purple)){g.FillPath(fill,path);g.DrawPath(pen,path);}
        } else if(hot&&Enabled) {
            using(var path=Round(r,8))
            using(var b=new SolidBrush(PurpleSoft))g.FillPath(b,path);
        }
        int glyph=GlyphPx;
        int tw=TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;
        int gap=String.IsNullOrEmpty(Glyph)?0:6;
        int total=tw+(String.IsNullOrEmpty(Glyph)?0:glyph+gap);
        int left=Math.Max(2,(Width-total)/2);
        if(!String.IsNullOrEmpty(Glyph))DrawGlyph(g,Glyph,left,(Height-glyph)/2,glyph,ink);
        TextRenderer.DrawText(g,Text,Font,new Rectangle(left+(String.IsNullOrEmpty(Glyph)?0:glyph+gap),0,tw+2,Height),ink,
            TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(3,3,Width-6,Height-6),ink,Color.Transparent);
    }
    void PaintPill(Graphics g) {
        Color back,border,fore,dot;
        if(PillTone=="green"){back=Theme.PillGreenBack;border=Theme.PillGreenBorder;fore=Theme.PillGreenFore;dot=Theme.Dark?Color.FromArgb(84,224,170):Color.FromArgb(31,167,116);}
        else if(PillTone=="purple"){back=Theme.PillPurpleBack;border=Theme.PillPurpleBorder;fore=Theme.PillPurpleFore;dot=Theme.Purple;}
        else {back=Theme.PillGrayBack;border=Theme.PillGrayBorder;fore=Theme.PillGrayFore;dot=Theme.Muted;}
        if(hot||Active)back=Theme.Dark?Color.FromArgb(Math.Min(255,back.R+10),Math.Min(255,back.G+10),Math.Min(255,back.B+10)):Color.FromArgb(Math.Max(0,back.R-4),Math.Max(0,back.G-4),Math.Max(0,back.B-4));
        var r=new Rectangle(0,0,Width-1,Height-1);
        using(var path=Round(r,10))
        using(var b=new SolidBrush(back))
        using(var p=new Pen(border)){g.FillPath(b,path);g.DrawPath(p,path);}
        using(var b=new SolidBrush(dot))g.FillEllipse(b,10,(Height-7)/2,7,7);
        if(Width>=150) {
            int tw=TextRenderer.MeasureText(PillTitle,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;
            int x=24;
            TextRenderer.DrawText(g,PillTitle,Font,new Rectangle(x,0,tw+2,Height),fore,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
            x+=tw+8;
            using(var line=new Pen(border))g.DrawLine(line,x,Height/2-6,x,Height/2+6);
            x+=9;
            int sw=Width-x-10;
            if(sw>10) {
                using(var sub=new Font(Font.FontFamily,Font.Size,FontStyle.Regular,GraphicsUnit.Pixel))
                    TextRenderer.DrawText(g,PillSub,sub,new Rectangle(x,0,sw,Height),Theme.PillSubFore,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
            }
        } else {
            string t=String.IsNullOrEmpty(PillShort)?PillTitle:PillShort;
            TextRenderer.DrawText(g,t,Font,new Rectangle(20,0,Math.Max(4,Width-24),Height),fore,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPadding);
        }
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-4,Height-4),fore,Color.Transparent);
    }
    void PaintSegment(Graphics g) {
        bool on=Selected;
        var r=new Rectangle(0,0,Width-1,Height-1);
        if(on) {
            using(var path=Round(r,7))
            using(var fill=new SolidBrush(Theme.Field))
            using(var p=new Pen(Theme.FieldBorder)){g.FillPath(fill,path);g.DrawPath(p,path);}
        } else if(hot&&Enabled) {
            using(var path=Round(r,7))
            using(var b=new SolidBrush(Theme.Hover))g.FillPath(b,path);
        }
        Color ink=Enabled?(on?Ink:Theme.Slate):Theme.DisabledText2;
        TextRenderer.DrawText(g,Text,Font,r,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-4,Height-4),ink,Color.Transparent);
    }
    void PaintToggle(Graphics g) {
        bool on=Checked;
        if(hot&&Enabled) {
            using(var path=Round(new Rectangle(0,0,Width-1,Height-1),8))
            using(var b=new SolidBrush(Theme.Hover))g.FillPath(b,path);
        }
        int sw=36,sh=21,sx=2,sy=(Height-sh)/2;
        using(var track=Round(new Rectangle(sx,sy,sw,sh),sh/2))
        using(var tb=new SolidBrush(on?Theme.Purple:(Theme.Dark?Color.FromArgb(82,76,110):Color.FromArgb(207,204,224))))g.FillPath(tb,track);
        int knob=sh-5,kx=on?sx+sw-knob-2:sx+2;
        using(var kb=new SolidBrush(Theme.SliderKnob))g.FillEllipse(kb,kx,sy+2,knob,knob);
        Color ink=Enabled?Theme.Ink:Theme.DisabledText;
        var tr=new Rectangle(sx+sw+8,0,Math.Max(10,Width-(sx+sw+8)),Height);
        TextRenderer.DrawText(g,Text,Font,tr,ink,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.WordBreak|TextFormatFlags.Left);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(0,0,Width-1,Height-1),Theme.Purple,Color.Transparent);
    }
    void PaintDisclosure(Graphics g) {
        if(hot&&Enabled) {
            using(var path=Round(new Rectangle(0,0,Width-1,Height-1),8))
            using(var b=new SolidBrush(Theme.Hover))g.FillPath(b,path);
        }
        Color ink=Enabled?Theme.Slate:Theme.DisabledText;
        TextRenderer.DrawText(g,Text,Font,new Rectangle(2,0,Math.Max(10,Width-28),Height),ink,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        using(var p=new Pen(ink,1.6f)) {
            p.StartCap=p.EndCap=LineCap.Round;
            float cx=Width-14,cy=Height/2f;
            if(Expanded)g.DrawLines(p,new[]{new PointF(cx-4,cy+2),new PointF(cx,cy-2),new PointF(cx+4,cy+2)});
            else g.DrawLines(p,new[]{new PointF(cx-4,cy-2),new PointF(cx,cy+2),new PointF(cx+4,cy-2)});
        }
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(0,0,Width-1,Height-1),ink,Color.Transparent);
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        if(ToggleStyle){PaintToggle(g);return;}
        if(TierStyle){PaintTier(g);return;}
        if(PillStyle){PaintPill(g);return;}
        if(SegmentStyle){PaintSegment(g);return;}
        if(DisclosureStyle){PaintDisclosure(g);return;}
        bool bare=IconOnly||String.IsNullOrEmpty(Text);
        Color ink=Enabled?Theme.Ink:Theme.DisabledText;
        if(Primary)ink=Enabled?Color.White:Color.FromArgb(240,236,255);
        var full=new Rectangle(0,0,Width-1,Height-1);
        if(bare) {
            if(Enabled&&(hot||down||Selected||Active)) {
                Color bg=down?Theme.ButtonDown:Selected||Active?PurpleSoft:Theme.Hover;
                using(var path=Round(full,8))
                using(var b=new SolidBrush(bg))g.FillPath(b,path);
            }
            if(Selected||Active)ink=PurpleDeep;
            if(Name=="close"&&hot&&Enabled)ink=Danger;
            int size=GlyphPx;
            if(!String.IsNullOrEmpty(Glyph))DrawGlyph(g,Glyph,(Width-size)/2,(Height-size)/2,size,ink);
            if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-4,Height-4),ink,Color.Transparent);
            return;
        }
        if(Primary) {
            if(!Enabled)Tint(g,full,11,Color.FromArgb(205,190,245),Color.FromArgb(190,172,238),Color.FromArgb(190,172,238));
            else if(down)Tint(g,full,11,Color.FromArgb(84,55,203),Color.FromArgb(72,45,185),Color.FromArgb(84,55,203));
            else Tint(g,full,11,Color.FromArgb(124,92,242),Color.FromArgb(92,58,216),Color.FromArgb(100,68,224));
        } else {
            Color top=Enabled?Theme.ButtonFace:(Theme.Dark?Color.FromArgb(30,28,44):Color.FromArgb(248,247,252)),end=top;
            Color border=Theme.ButtonBorder;
            if(Enabled&&down){top=Theme.ButtonDown;end=top;}
            else if(Enabled&&hot){top=Theme.ButtonHover;end=top;border=Theme.Dark?Color.FromArgb(100,82,150):Color.FromArgb(205,198,236);}
            Tint(g,full,11,top,end,border);
        }
        int glyph=GlyphPx;
        int gap=6;
        int tw=String.IsNullOrEmpty(Text)?0:TextRenderer.MeasureText(Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;
        int total=tw+(!String.IsNullOrEmpty(Glyph)?glyph+gap:0);
        int left=Math.Max(4,(Width-total)/2);
        if(!String.IsNullOrEmpty(Glyph))DrawGlyph(g,Glyph,left,(Height-glyph)/2,glyph,ink);
        if(tw>0) {
            var tr=new Rectangle(left+(!String.IsNullOrEmpty(Glyph)?glyph+gap:0),0,Math.Max(4,Width-(left+(!String.IsNullOrEmpty(Glyph)?glyph+gap:0))-2),Height);
            TextRenderer.DrawText(g,Text,Font,tr,ink,TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        }
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(3,3,Width-6,Height-6),ink,Color.Transparent);
    }
}

internal sealed class ZoomBar : TrackBar {
    internal ZoomBar() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        ValueChanged+=(s,e)=>Invalidate();
        Cursor=Cursors.Hand;TabStop=true;
    }
    void Slide(int x) {
        int left=9;
        double fraction=(double)(x-left)/Math.Max(1,Width-2*left);
        Value=Minimum+(int)Math.Round(Math.Max(0,Math.Min(1,fraction))*(Maximum-Minimum));
    }
    protected override void WndProc(ref Message m) {
        if(Enabled) {
            if(m.Msg==0x201 || m.Msg==0x203) {Focus();Capture=true;Slide((short)m.LParam.ToInt32());return;}
            if(m.Msg==0x200 && Capture && (m.WParam.ToInt32()&1)!=0) {Slide((short)m.LParam.ToInt32());return;}
            if(m.Msg==0x202 && Capture){Capture=false;return;}
            if(m.Msg==0x100) {
                int value=Value;
                switch((Keys)m.WParam.ToInt32()) {
                    case Keys.Left:case Keys.Down:value-=SmallChange;break;
                    case Keys.Right:case Keys.Up:value+=SmallChange;break;
                    case Keys.Home:value=Minimum;break;
                    case Keys.End:value=Maximum;break;
                    case Keys.PageUp:value+=LargeChange;break;
                    case Keys.PageDown:value-=LargeChange;break;
                    default:base.WndProc(ref m);return;
                }
                Value=Math.Max(Minimum,Math.Min(Maximum,value));return;
            }
        }
        base.WndProc(ref m);
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;
        using(var bg=new SolidBrush(BackColor))g.FillRectangle(bg,ClientRectangle);
        int rad=8,y=Height/2,left=9,right=Width-9;
        int span=Math.Max(1,right-left);
        int x=left+(int)Math.Round(span*(Value-Minimum)/(double)Math.Max(1,Maximum-Minimum));
        using(var bar=new Pen(Theme.SliderTrack,5f))
        using(var purple=new Pen(Theme.SliderFill,5f)) {
            bar.StartCap=bar.EndCap=purple.StartCap=purple.EndCap=LineCap.Round;
            g.DrawLine(bar,left,y,right,y);
            if(x>left)g.DrawLine(purple,left,y,x,y);
        }
        using(var shadow=new SolidBrush(Theme.Dark?Color.FromArgb(90,0,0,0):Color.FromArgb(32,50,35,120)))g.FillEllipse(shadow,x-rad,y-rad+1,rad*2,rad*2);
        using(var fill=new SolidBrush(Theme.SliderKnob))g.FillEllipse(fill,x-rad,y-rad,rad*2,rad*2);
        using(var ring=new Pen(Theme.Purple,2f))g.DrawEllipse(ring,x-rad,y-rad,rad*2,rad*2);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle,Theme.Purple,BackColor);
    }
}
}
