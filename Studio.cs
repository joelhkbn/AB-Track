using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace CunTrack {
public sealed partial class AppForm {
    static readonly Color Ink = Color.FromArgb(33, 24, 53);
    static readonly Color Slate = Color.FromArgb(72, 69, 103);
    static readonly Color Paper = Color.FromArgb(246, 248, 252);
    static readonly Color Blue = Color.FromArgb(80, 37, 165);
    readonly Panel shell = new StudioSurface();
    readonly TrackBar holdSlider=new ZoomBar {
        Name="holdSlider", AccessibleName="Tahan (dtk)", AutoSize=false, TickStyle=TickStyle.None,
        Minimum=75, Maximum=1000, Value=240, SmallChange=5, LargeChange=100, BackColor=Color.White
    };
    readonly Panel options = new Panel();
    readonly Panel network = new Panel();
    readonly ToolTip tips = new ToolTip { AutoPopDelay=15000, InitialDelay=350, ReshowDelay=150 };
    Label connection, tracking, match, footer, title, credit, zoomLabel;
    StudioButton obs, settings;
    Panel drawer;
    string lastNote;
    string currentTier="basic";
    StudioButton keepSize, autoStart, autoUpdate, checkUpdate, updateAction, cancelUpdate;
    Label updateStatus;
    readonly Panel tierPanel=new Panel();
    StudioButton tierBasic, tierAdvanced, tierExpert;
    ComboBox autoZoomMax=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Width=112};
    Label diagLabel, diagConfig, sceneLabel, sceneInfo;
    TextBox debugLog=new TextBox();
    Font logFont;
    readonly System.Collections.Generic.List<string> debugLines=new System.Collections.Generic.List<string>();
    string lastLoggedState="";


    static Label Caption(string name, string text, float size, bool strong) {
        return new Label {
            Name=name, Text=text, AutoSize=false, TextAlign=ContentAlignment.MiddleLeft,
            Font=new Font(strong?"Segoe UI Semibold":"Segoe UI",size),
            ForeColor=strong?Ink:Slate, AutoEllipsis=true, UseMnemonic=false
        };
    }

    static StudioButton ButtonFor(string name, string text, Action action, bool primary, string glyph) {
        var button=new StudioButton { Name=name, Text=text, Primary=primary, Glyph=glyph };
        if(name=="lock" || name=="pause" || name=="wide") button.Font=new Font("Segoe UI Semibold",10);
        else button.Font=new Font("Segoe UI Semibold",8.8f);
        if (action!=null) button.Click+=(s,e)=>action();
        return button;
    }

    // Let Windows present the panel and its child controls in one pass.
    sealed class StudioSurface : Panel {
        public StudioSurface(){SetStyle(ControlStyles.Opaque|ControlStyles.AllPaintingInWmPaint,true);}
        protected override CreateParams CreateParams {
            get {
                const int WS_EX_COMPOSITED=0x02000000;
                var p=base.CreateParams;
                p.ExStyle|=WS_EX_COMPOSITED;
                return p;
            }
        }
    }

    void ToggleDrawer(Panel target) {
        Panel next=drawer==target?null:target;
        if(next==drawer)return;
        shell.SuspendLayout();
        try {
            if(drawer!=null)drawer.Visible=false;
            drawer=next;
            ArrangePreview(false);
            if(drawer!=null)drawer.Visible=true;
            SyncTabStops();
        } finally {shell.ResumeLayout(false);}
        home.Invalidate();
        sideSettings.Invalidate();
        shell.Invalidate(Rectangle.FromLTRB(pane.Left,U(198),pane.Right,pane.Bottom),false);
        pane.Invalidate();
    }

    string TierTitle(string tier) {
        return tier=="advanced"?"Lanjutan":tier=="expert"?"Ahli":"Dasar";
    }
    void SelectTier(string tier) {
        string norm=AppSettings.NormalizeTier(tier);
        bool changed=norm!=currentTier;
        currentTier=norm;
        appSettings.UiTier=norm;
        string err;
        appSettings.TrySave(out err);
        ApplyTier(changed);
    }
    void ApplyTier(bool fromUser) {
        currentTier=AppSettings.NormalizeTier(currentTier);
        if(tierBasic!=null) {
            tierBasic.Selected=currentTier=="basic";
            tierAdvanced.Selected=currentTier=="advanced";
            tierExpert.Selected=currentTier=="expert";
            tierBasic.Invalidate();tierAdvanced.Invalidate();tierExpert.Invalidate();
        }
        if(intro!=null)intro.Text=currentTier=="basic"?"Mode Dasar: fokus preview dan kontrol utama.":
            currentTier=="advanced"?"Mode Lanjutan: tuning praktis dan perilaku kamera.":"Mode Ahli: diagnosa, log, dan pemulihan.";
        UpdateTierControlAvailability();
        ArrangeStudio();
        if(fromUser) {
            AddDebugLog("Mode tampilan: "+TierTitle(currentTier));
            if(ActiveControl!=null&&!ActiveControl.Visible) {
                if(start!=null&&start.Enabled)start.Focus();else if(pane!=null)pane.Focus();
            }
        }
        RefreshDiagnostics();
        SyncTabStops();
    }
    void UpdateTierControlAvailability() {
        if(tierPanel==null||sensitivity==null)return;
        bool panelOn=drawer==null&&currentTier!="basic";
        bool adv=panelOn&&currentTier=="advanced";
        bool exp=panelOn&&currentTier=="expert";
        foreach(var c in new Control[]{sensitivity,motionRate,detail,autoZoomMax}) {
            c.Visible=adv;
            var lab=tierPanel.Controls[c.Name+"Label"];
            if(lab!=null)lab.Visible=adv;
        }
        if(sceneLabel!=null)sceneLabel.Visible=adv;
        if(sceneInfo!=null)sceneInfo.Visible=adv;
        foreach(var c in new Control[]{diagLabel,diagConfig,debugLog,restore}) if(c!=null)c.Visible=exp;
        SyncTabStops();
    }
    void SetTab(Control c,bool on) {
        if(c==null)return;
        if(c is Button||c is TextBox||c is ComboBox||c is TrackBar||c is NumericUpDown)c.TabStop=on;
    }
    void SyncTabStops() {
        if(hold==null||tierBasic==null||options==null||network==null)return;
        bool opts=options.Visible,net=network.Visible;
        SetTab(hold,opts);SetTab(holdSlider,opts);SetTab(autoStart,opts);SetTab(autoUpdate,opts);
        SetTab(checkUpdate,opts&&checkUpdate.Visible&&checkUpdate.Enabled);
        SetTab(updateAction,opts&&updateAction.Visible&&updateAction.Enabled);
        SetTab(cancelUpdate,opts&&cancelUpdate.Visible&&cancelUpdate.Enabled);
        SetTab(port,net);SetTab(pwd,net);SetTab(demo,net);SetTab(disconnect,net);SetTab(connect,net&&connect.Enabled);
        bool panelOn=drawer==null&&currentTier!="basic";
        bool adv=panelOn&&currentTier=="advanced";
        SetTab(sensitivity,adv);SetTab(motionRate,adv);SetTab(detail,adv);SetTab(autoZoomMax,adv);
        bool exp=panelOn&&currentTier=="expert";
        SetTab(restore,exp);SetTab(debugLog,exp);
    }

    void ArrangePreview(bool resize) {
        int m=U(164),r=shell.Width-U(35),span=r-m;
        int y=drawer==network?U(551):drawer==options?U(592):U(228);
        int bottom=shell.Height-U(403);
        home.Selected=drawer!=options;
        sideSettings.Selected=drawer==options;
        intro.Visible=true;
        bool panelOn=drawer==null&&currentTier!="basic";
        if(tierPanel!=null)tierPanel.Visible=panelOn;
        UpdateTierControlAvailability();
        if(resize) {
            Place(connection,m+U(18),y+U(10),Math.Max(U(190),91),U(38),19,2);
            Place(tracking,connection.Right+U(43),y+U(5),span-connection.Width-U(324),U(48),20,0);
            Place(analysis,r-U(218),y+U(6),U(201),U(46),19,0);
            Place(match,r-U(252),y+U(6),U(235),U(46),19,1);
        } else {
            connection.Top=y+U(10);
            tracking.Top=y+U(5);
            analysis.Top=match.Top=y+U(6);
        }
        int top=y+U(80);
        if(panelOn)top=U(296)+U(224)+U(14);
        pane.SetBounds(m,top,span,bottom-top);
        ClipCorners(pane,U(16));
    }

    static readonly Color Card=Color.FromArgb(245,245,255);
    static readonly Color Strip=Color.FromArgb(233,239,250);
    static readonly Color Stroke=Color.FromArgb(211,220,238);
    Label subtitle, analysis, sourceLabel, noteRate, detection;
    readonly Timer presenceTimer=new Timer { Interval=3000 };

    static void Field(Panel panel,Control field,string id,string text,int x,int width) {
        var label=Caption(id+"Label",text,8.6f,true);
        label.SetBounds(x,29,width,19);
        field.Name=id;
        field.AccessibleName=text;
        field.Font=new Font("Segoe UI",9.8f);
        field.ForeColor=Ink;
        field.BackColor=Color.White;
        field.SetBounds(x,51,width,25);
        panel.Controls.Add(label);
        panel.Controls.Add(field);
    }

    void BuildStudio() {
        Text="AB Track "+AppInfo.Version+" | Kamera ibadah";
        Font=new Font("Segoe UI",10);
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ForeColor=Ink;
        BackColor=Paper;
        KeyPreview=true;
        AutoScaleMode=AutoScaleMode.None;
        MinimumSize=new Size(500,580);
        Size=new Size(520,600);
        shell.Dock=DockStyle.Fill;
        Controls.Add(shell);
        title=Caption("title","AB Track",13.5f,true);
        title.Font=new Font("Segoe UI",14f,FontStyle.Bold);
        subtitle=Caption("subtitle","Camera Tracking untuk OBS",7.45f,false);
        credit=Caption("credit","Dibuat oleh Joel Hukubun",8.0f,false);
        credit.TextAlign=ContentAlignment.MiddleRight;
        obs=ButtonFor("obs","Koneksi OBS",()=>ToggleDrawer(network),false,"plug");
        settings=ButtonFor("settings","Setelan",()=>ToggleDrawer(options),false,"settings");
        detection=Caption("detection","",7.85f,true);
        detection.TextAlign=ContentAlignment.MiddleCenter;
        detection.Padding=new Padding(14,0,0,0);
        detection.Paint+=PaintPresence;
        connection=Caption("connection","",8.55f,true);
        connection.TextAlign=ContentAlignment.MiddleCenter;
        tracking=Caption("tracking","",8.65f,true);
        tracking.BackColor=Strip;
        match=Caption("match","",8.2f,true);
        analysis=Caption("analysis","Analisis maks. 8 Hz",8.15f,false);
        match.BackColor=analysis.BackColor=Strip;
        match.TextAlign=analysis.TextAlign=ContentAlignment.MiddleRight;
        match.ForeColor=Slate;
        pane.Name="preview";
        pane.Dock=DockStyle.None;
        pane.AccessibleName="Preview kamera pembicara";
        status=Caption("message","",8.8f,false);
        status.BackColor=Strip;
        start=ButtonFor("lock","Kunci pilihan",Lock,true,"lock");
        pause=ButtonFor("pause","Tahan (Spasi)",Pause,false,"pause");
        wide=ButtonFor("wide","Lebar",()=>Manual(false),false,"wide");
        restore=ButtonFor("restore","Transform awal",()=>Manual(true),false,"reset");
        keepSize=ButtonFor("keepSize","Pertahankan ukuran subjek",null,false,"");
        autoStart=ButtonFor("autoStart","Mulai otomatis",null,false,"");
        autoUpdate=ButtonFor("autoUpdate","Pembaruan otomatis",null,false,"");
        checkUpdate=ButtonFor("checkUpdate","Cek pembaruan",()=>StartUpdateCheck(true),false,"reset");
        updateAction=ButtonFor("updateAction","Unduh pembaruan",()=>OnUpdateAction(),false,"");
        cancelUpdate=ButtonFor("cancelUpdate","Batal",()=>CancelUpdateDownload(),false,"");
        tierBasic=ButtonFor("tierBasic","Dasar",()=>SelectTier("basic"),false,"");
        tierAdvanced=ButtonFor("tierAdvanced","Lanjutan",()=>SelectTier("advanced"),false,"");
        tierExpert=ButtonFor("tierExpert","Ahli",()=>SelectTier("expert"),false,"");
        foreach(var t in new[]{keepSize,autoStart,autoUpdate}) { t.ToggleStyle=true; t.Click+=(s,e)=>OnToggleChanged((StudioButton)s); }
        foreach(var t in new[]{tierBasic,tierAdvanced,tierExpert}) t.TierStyle=true;
        tierBasic.AccessibleName="Mode Dasar";tierAdvanced.AccessibleName="Mode Lanjutan";tierExpert.AccessibleName="Mode Ahli";
        tips.SetToolTip(tierBasic,"Mode Dasar: preview dan kontrol utama.");
        tips.SetToolTip(tierAdvanced,"Mode Lanjutan: kepekaan, gerak, detail, batas zoom otomatis.");
        tips.SetToolTip(tierExpert,"Mode Ahli: diagnosa, log, dan Transform awal.");
        keepSize.AccessibleName="Pertahankan ukuran subjek";
        autoStart.AccessibleName="Mulai otomatis saat login Windows";
        autoUpdate.AccessibleName="Pembaruan otomatis";
        updateStatus=Caption("updateStatus","",8.0f,false);
        updateAction.Visible=false;
        cancelUpdate.Visible=false;
        tierPanel.Name="tierPanel";tierPanel.BackColor=Card;tierPanel.Visible=false;
        diagLabel=Caption("diagState","",8.4f,false);
        diagConfig=Caption("diagConfig","",8.2f,false);diagConfig.AutoEllipsis=false;
        sceneLabel=Caption("sceneLabel","Perilaku scene",8.6f,true);
        sceneInfo=Caption("sceneInfo","Scene CunTrack - Frame tetap · tidak memindah scene",8.2f,false);
        debugLog.Name="debugLog";debugLog.AccessibleName="Log diagnostik";debugLog.Multiline=true;debugLog.ReadOnly=true;
        debugLog.ScrollBars=ScrollBars.Vertical;debugLog.WordWrap=true;debugLog.BorderStyle=BorderStyle.FixedSingle;
        debugLog.BackColor=Color.White;debugLog.ForeColor=Ink;debugLog.TabStop=false;
        logFont=new Font("Consolas",10.2f,GraphicsUnit.Pixel);debugLog.Font=logFont;

        tips.SetToolTip(restore,"Pulihkan transform saat terhubung. Gunakan sebelum Putus.");
        tips.SetToolTip(pause,"Hentikan gerak di posisi ini dengan Spasi atau Esc.");
        tips.SetToolTip(start,"Tarik kotak di kepala dan dada pembicara, lalu kunci.");
        tips.SetToolTip(wide,"Matikan tracking dan kembalikan bingkai penuh.");
        zoomLabel=Caption("zoomLabel","Zoom",10,true);
        zoom.Name="zoom";
        zoom.AccessibleName="Zoom";
        zoom.TickStyle=TickStyle.None;
        zoom.BackColor=Color.FromArgb(247,247,255);
        zoomText=Caption("zoomText","1.50×",10,true);
        zoomText.TextAlign=ContentAlignment.MiddleCenter;
        zoomText.ForeColor=Blue;
        zoomText.BackColor=Color.FromArgb(237,229,255);
        footer=Caption("footer","",8.15f,false);
        noteRate=Caption("rate","Analisis maks. 8 Hz",8.15f,false);

        options.Name="options";
        network.Name="network";
        options.Visible=network.Visible=false;
        options.BackColor=network.BackColor=Card;
        Field(tierPanel,sensitivity,"sensitivity","Kepekaan",30,170);
        Field(options,hold,"hold","Tahan (dtk)",30,170);
        options.Controls.Add(holdSlider);
        holdSlider.ValueChanged+=(o,e)=>hold.Value=holdSlider.Value/100m;
        hold.ValueChanged+=(o,e)=>{
            tr.HoldSeconds=(double)hold.Value;
            holdSlider.Value=(int)(hold.Value*100);
        };
        tips.SetToolTip(holdSlider,"Geser atau ketik durasi menunggu target, dari 0,75 sampai 10 detik.");
        Field(tierPanel,motionRate,"motion","Gerak",339,100);
        Field(network,port,"port","Port lokal",30,94);
        Field(network,pwd,"password","Password WebSocket",139,169);
        Field(tierPanel,detail,"detail","Detail tracking",322,133);
        Field(tierPanel,autoZoomMax,"autoZoomMax","Batas zoom otomatis",322,133);

        pwd.UseSystemPasswordChar=true;
        pwd.BorderStyle=BorderStyle.None;
        port.BorderStyle=BorderStyle.None;
        pwd.HandleCreated+=(s,e)=>SetCue(pwd.Handle,0x1501,new IntPtr(1),"Masukkan password...");
        camera.Name="source";
        camera.AccessibleName="Sumber OBS";
        camera.BorderStyle=BorderStyle.None;
        camera.BackColor=Card;
        camera.ForeColor=Slate;
        camera.Font=new Font("Segoe UI",8.6f);
        camera.TabStop=false;
        demo=ButtonFor("demo","Demo",()=>{Detach(true);ToggleDrawer(null);},false,"play");
        disconnect=ButtonFor("disconnect","Putus",()=>Detach(false),false,"pause");
        connect=ButtonFor("connect","Hubungkan",ConnectNow,true,"link");
        sourceLabel=Caption("sourceLabel","Sumber OBS",8.6f,true);
        network.Controls.AddRange(new Control[]{sourceLabel,camera,demo,disconnect,connect});
        tierPanel.Controls.AddRange(new Control[]{restore,diagLabel,diagConfig,sceneLabel,sceneInfo,debugLog});
        options.Controls.AddRange(new Control[]{autoStart,autoUpdate,checkUpdate,updateAction,cancelUpdate,updateStatus});
        shell.Controls.AddRange(new Control[]{title,subtitle,detection,obs,settings,network,options,tierPanel,connection,tracking,match,
            analysis,pane,status,start,pause,wide,zoomLabel,zoom,zoomText,keepSize,tierBasic,tierAdvanced,tierExpert,footer,noteRate,credit});
        network.Paint+=PaintCard;
        options.Paint+=PaintCard;
        tierPanel.Paint+=PaintCard;

        InstallChrome();
        shell.Paint+=PaintStudio;
        shell.Resize+=(s,e)=>ArrangeStudio();
        ArrangeStudio();
        ConfigurePresence();
        Disposed+=(s,e)=>{tips.Dispose();presenceTimer.Dispose();};
    }

    [System.Runtime.InteropServices.DllImport("user32.dll",EntryPoint="SendMessageW",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr SetCue(IntPtr handle,int message,IntPtr showOnFocus,string text);

    static void ClipCorners(Control c,int radius) {
        if(c.Width<=radius*2 || c.Height<=radius*2)return;
        using(var path=StudioButton.Round(c.ClientRectangle,radius)) {
            var old=c.Region;
            c.Region=new Region(path);
            if(old!=null)old.Dispose();
        }
    }

    Label hero, intro;
    StudioButton home, sideObs, sideSettings, about, minimize, closeButton;
    float scale;
    Bitmap surface;
    readonly System.Collections.Generic.Dictionary<string,Font> typefaces=new System.Collections.Generic.Dictionary<string,Font>();

    void InstallChrome() {
        FormBorderStyle=FormBorderStyle.None;
        MaximizeBox=true;
        Size=new Size(520,600);
        MinimumSize=new Size(500,580);
        hero=Caption("hero","Tracking Kamera",12,true);
        intro=Caption("intro","Atur koneksi, pilih sumber, dan mulai tracking.",9,false);
        home=ButtonFor("sideHome","Tracking",()=>ToggleDrawer(null),false,"home");
        sideObs=ButtonFor("sideObs","OBS",()=>{if(drawer!=network)ToggleDrawer(network);},false,"monitor");
        sideSettings=ButtonFor("sideSettings","Setting",()=>{if(drawer!=options)ToggleDrawer(options);},false,"sliders");
        about=ButtonFor("sideAbout","Tentang",About,false,"info");
        minimize=ButtonFor("minimize","",()=>WindowState=FormWindowState.Minimized,false,"min");
        closeButton=ButtonFor("close","",Close,false,"close");
        settings.Text="";
        settings.AccessibleName="Setelan";
        minimize.AccessibleName="Minimalkan";
        closeButton.AccessibleName="Tutup";
        tips.SetToolTip(settings,"Setelan");
        tips.SetToolTip(minimize,"Minimalkan");
        tips.SetToolTip(closeButton,"Tutup AB Track");
        tips.SetToolTip(home,"Tutup panel untuk memperbesar preview");
        shell.Controls.AddRange(new Control[]{hero,intro,home,sideObs,sideSettings,about,minimize,closeButton});
        foreach(Control parent in new Control[]{shell,network,options,tierPanel})foreach(Control c in parent.Controls) {
            if(c is Label && c!=detection && c!=connection && c!=zoomText)c.BackColor=Color.Transparent;
        }
        foreach(Control c in new Control[]{shell,title,subtitle,intro,hero}) {
            c.MouseDown+=DragWindow;
            c.DoubleClick+=(o,e)=>{if(o!=shell || shell.PointToClient(Cursor.Position).Y<U(122)) MaximizeOrRestore();};
        }
        StyleCombo(detail);StyleCombo(motionRate);StyleCombo(sensitivity);StyleCombo(autoZoomMax);
        hold.BorderStyle=BorderStyle.None;
        camera.BackColor=Card;
        obs.Glyph="link";
        foreach(var badge in new Label[]{detection,connection,zoomText}) badge.Paint+=(o,e)=>{
            var label=(Label)o;
            using(var corners=new GraphicsPath(FillMode.Alternate))
            using(var rounded=StudioButton.Round(label.ClientRectangle,Math.Max(3,label.Height/(label==detection?2:3))))
            using(var outside=new SolidBrush(label==connection?Color.FromArgb(236,231,254):label==detection?Color.FromArgb(236,233,255):Color.FromArgb(247,247,255))) {
                corners.AddRectangle(label.ClientRectangle);
                corners.AddPath(rounded,false);
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                e.Graphics.FillPath(outside,corners);
            }
        };
        shell.MouseMove+=(o,e)=>{int hit=Edge(e.Location);shell.Cursor=hit==0?Cursors.Default:
            hit==10||hit==11?Cursors.SizeWE:hit==12||hit==15?Cursors.SizeNS:hit==13||hit==17?Cursors.SizeNWSE:Cursors.SizeNESW;};

        Disposed+=(o,e)=>{if(networkSkin!=null)networkSkin.Dispose();if(optionsSkin!=null)optionsSkin.Dispose();if(tierSkin!=null)tierSkin.Dispose();if(surface!=null)surface.Dispose();if(logFont!=null)logFont.Dispose();foreach(var face in typefaces.Values)face.Dispose();};
    }

    void About() {
        MessageBox.Show(this,"AB Track "+AppInfo.Version+"\r\nCamera Tracking untuk OBS\r\nDibuat oleh Joel Hukubun\r\n\r\nSpasi atau Esc menahan bingkai saat jendela aktif.\r\nMode Dasar, Lanjutan, dan Ahli dipilih di bagian atas workspace.\r\nGunakan Transform awal sebelum Putus untuk memulihkan posisi kamera.",
            "Tentang AB Track",MessageBoxButtons.OK,MessageBoxIcon.Information);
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
    int Edge(Point p) {
        if(WindowState!=FormWindowState.Normal)return 0;
        int n=Math.Max(5,U(8));
        bool l=p.X<n,r=p.X>=shell.Width-n;
        if(p.Y<n)return l?13:r?14:12;
        if(p.Y>=shell.Height-n)return l?16:r?17:15;
        return l?10:r?11:0;
    }
    void DragWindow(object sender,MouseEventArgs e) {
        if(e.Button!=MouseButtons.Left)return;
        var point=shell.PointToClient(((Control)sender).PointToScreen(e.Location));
        int hit=Edge(point);
        if(hit==0 && point.Y>U(122) && sender==shell)return;
        if(e.Clicks>1)return;
        ReleaseCapture();
        SendMessage(Handle,0xA1,new IntPtr(hit==0?2:hit),IntPtr.Zero);
    }

    void StyleCombo(ComboBox combo) {
        combo.FlatStyle=FlatStyle.Flat;
        combo.DrawMode=DrawMode.OwnerDrawFixed;
        combo.DrawItem+=(o,e)=>{
            if(e.Index<0)return;
            bool hot=(e.State&DrawItemState.Selected)!=0 && (e.State&DrawItemState.ComboBoxEdit)==0;
            e.Graphics.FillRectangle(hot?Brushes.Lavender:Brushes.White,e.Bounds);
            TextRenderer.DrawText(e.Graphics,combo.Items[e.Index].ToString(),combo.Font,e.Bounds,Ink,
                TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.NoPadding);
        };
    }

    int U(float value) {return (int)Math.Round(value*scale);}
    Font Face(int px,int weight) {
        px=Math.Max(9,px);
        string key=px+"/"+weight;
        Font f;
        if(!typefaces.TryGetValue(key,out f)) {
            f=new Font(weight==1?"Segoe UI Semibold":"Segoe UI",px,weight==2?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            typefaces.Add(key,f);
        }
        return f;
    }
    void Place(Control c,int x,int y,int w,int h,int font,int weight) {
        int px=U(font);
        if(c is Label || c is Button) {
            if(c==title || c==hero)px=Math.Max(17,px);
            else if(font>=20)px=Math.Max(10,px);
            string probe=c.Text;
            if(c==tracking)probe="Sinyal lemah · DEGRADED";
            if(c==match)probe="Cocok 100/100 · 3/3";
            if(c==detection)probe="OBS Terdeteksi";
            if(c==connection)probe="TIDAK TERHUBUNG";
            if(c==footer)probe="Gerak: 30 Hz";
            int room=w-(c==detection?U(34):0);
            if(c is StudioButton && ((StudioButton)c).ToggleStyle)room=Math.Max(30,w-Math.Max(26,c.Height*3/2));
            if(c is Label && c!=status && c!=zoomText && probe.Length>0) {
                while(px>9 && TextRenderer.MeasureText(probe,Face(px,weight)).Width>room)px--;
            }
        }
        c.Font=Face(px,weight);
        if(c is ComboBox)((ComboBox)c).ItemHeight=Math.Max(c.Font.Height,h-6);
        c.SetBounds(x,y,w,h);
    }

    void ArrangeStudio() {
        int w=shell.ClientSize.Width,h=shell.ClientSize.Height;
        if(w<460 || h<480 || hero==null)return;
        scale=Math.Min(w/1190f,h/1324f);
        int m=U(164),r=w-U(35),span=r-m;
        int bottom=h-U(403);
        shell.SuspendLayout();
        network.SuspendLayout();options.SuspendLayout();tierPanel.SuspendLayout();
        Place(title,U(132),U(15),U(340),U(50),39,2);
        Place(subtitle,U(133),U(66),Math.Max(127,U(321)),U(34),20,0);
        detection.Padding=new Padding(U(28),0,0,0);
        int detectW=Math.Max(94,U(200));
        Place(detection,w-U(487)-detectW,U(35),detectW,U(52),20,0);
        Place(obs,w-U(471),U(33),U(228),U(57),21,1);
        Place(settings,w-U(231),U(33),U(72),U(57),20,1);
        Place(minimize,w-U(137),U(30),U(56),U(60),21,0);
        Place(closeButton,w-U(78),U(30),U(60),U(60),21,0);
        Place(home,U(7),U(152),U(118),U(104),19,1);
        Place(sideObs,U(7),U(267),U(118),U(104),19,0);
        Place(sideSettings,U(7),U(380),U(118),U(104),19,0);
        Place(about,U(7),U(547),U(118),U(104),19,0);
        int selW=U(508),selX=m+span-selW,seg=(selW-U(10))/3;
        Place(hero,m-U(4),U(136),span-U(530),U(50),38,2);
        Place(tierBasic,selX,U(141),seg,U(46),20,1);
        Place(tierAdvanced,selX+seg+U(5),U(141),seg,U(46),20,1);
        Place(tierExpert,selX+2*(seg+U(5)),U(141),seg,U(46),20,1);
        Place(intro,m-U(3),U(194),span,U(30),20,0);
        ArrangePreview(true);
        network.SetBounds(m,U(287),span,U(240));
        options.SetBounds(m,U(287),span,U(272));
        tierPanel.SetBounds(m,U(296),span,U(224));
        int ox=U(43);
        int portW=U(340),pwdX=ox+portW+U(24),pwdW=span-ox-portW-U(24)-U(30);
        PutField(network,port,ox,portW);
        PutField(network,pwd,pwdX,pwdW);
        PutField(options,hold,ox,U(360));
        autoStart.SetBounds(ox+U(384),U(54),span-U(384)-U(43)-U(38),U(48));
        autoUpdate.SetBounds(ox,U(112),U(465),U(48));
        checkUpdate.SetBounds(ox+U(487),U(112),span-U(487)-U(43)-U(38),U(48));
        Place(updateStatus,ox,U(168),span-U(80),U(34),19,0);
        updateAction.SetBounds(ox,U(208),U(320),U(46));
        cancelUpdate.SetBounds(ox+U(334),U(208),U(150),U(46));
        int right=hold.Right;
        hold.Width=Math.Max(49,U(108));
        hold.Left=right-hold.Width;
        holdSlider.SetBounds(ox+U(9),U(63),hold.Left-ox-U(17),U(42));
        int tx=U(50),inner=span-U(100);
        int part=(inner-U(44))/3;
        int ax1=tx,ax2=tx+part+U(22),ax3=tx+2*(part+U(22));
        PutField(tierPanel,sensitivity,ax1,part);
        PutField(tierPanel,motionRate,ax2,part);
        PutField(tierPanel,detail,ax3,part);
        PutFieldAt(tierPanel,autoZoomMax,tx,U(235),U(114),U(158));
        Place(sceneLabel,tx+U(248),U(114),inner-U(248),U(36),20,1);
        Place(sceneInfo,tx+U(252),U(160),inner-U(256),U(40),19,0);
        Place(diagLabel,tx,U(10),inner,U(30),19,0);
        Place(diagConfig,tx,U(40),inner,U(56),19,0);
        debugLog.SetBounds(tx,U(100),Math.Max(U(200),inner-U(220)),U(108));
        restore.SetBounds(tx+inner-U(210),U(100),U(210),U(100));
        int block=span-U(618);
        Place(sourceLabel,U(87),U(149),block-U(92),U(33),21,1);
        Place(camera,U(89),U(183),block-U(96),U(34),20,0);
        Place(demo,block,U(152),U(172),U(60),21,1);
        Place(disconnect,block+U(184),U(152),U(161),U(60),21,1);
        Place(connect,block+U(357),U(150),U(240),U(64),21,1);
        Place(status,m+U(85),bottom+U(26),span-U(103),U(62),20,0);
        int a=(span-U(30))/3;
        Place(start,m-U(2),bottom+U(111),a+U(18),U(72),22,1);
        Place(pause,m+a+U(29),bottom+U(111),a+U(4),U(72),22,1);
        Place(wide,m+2*a+U(45),bottom+U(111),span-2*a-U(43),U(72),22,1);
        Place(zoomLabel,m-U(4),bottom+U(209),U(82),U(58),22,1);
        int keepW=U(390);
        int zoomW=span-U(86)-U(105)-keepW-U(30);
        zoom.SetBounds(m+U(86),bottom+U(211),zoomW,U(62));
        Place(zoomText,m+U(86)+zoomW+U(8),bottom+U(218),U(105),U(50),22,1);
        Place(keepSize,r-keepW,bottom+U(207),keepW,U(54),19,1);
        Place(footer,m+U(48),h-U(86),U(136),U(43),18,0);
        Place(noteRate,m+U(255),h-U(86),U(256),U(43),18,0);
        Place(credit,r-U(286),h-U(86),U(285),U(43),18,0);
        ClipCorners(connection,U(12));ClipCorners(detection,U(23));
        ClipCorners(zoomText,U(12));ClipCorners(network,U(20));ClipCorners(options,U(20));ClipCorners(tierPanel,U(20));
        tierPanel.Visible=drawer==null&&currentTier!="basic";
        UpdateTierControlAvailability();
        network.ResumeLayout();options.ResumeLayout();tierPanel.ResumeLayout();
        shell.ResumeLayout();
        if(surface!=null){surface.Dispose();surface=null;}
        shell.Invalidate(true);
    }
    void PutField(Panel owner,Control field,int x,int width) {
        int inset=U(field is ComboBox?11:15);
        var label=owner.Controls[field.Name+"Label"];
        Place(label,x-U(4),U(17),width+U(6),U(36),20,1);
        int h=U(48), top=U(60);
        Place(field,x+inset,top,width-2*inset,h-U(6),21,0);
        field.Top=top+(h-field.Height)/2;
    }
    void PutFieldAt(Panel owner,Control field,int x,int width,int labelY,int fieldTop) {
        int inset=U(field is ComboBox?11:15);
        var label=owner.Controls[field.Name+"Label"];
        Place(label,x-U(4),labelY,width+U(6),U(36),20,1);
        int h=U(48);
        Place(field,x+inset,fieldTop,width-2*inset,h-U(6),21,0);
        field.Top=fieldTop+(h-field.Height)/2;
    }
    static void Tint(Graphics g,Rectangle rect,int radius,Color top,Color end,Color border) {
        using(var path=StudioButton.Round(rect,Math.Max(1,radius)))
        using(var b=new LinearGradientBrush(rect,top,end,34f))
        using(var p=new Pen(border)) {
            g.FillPath(b,path);g.DrawPath(p,path);
        }
    }
    static void Halo(Graphics g,int x,int y,int rx,int ry,Color color) {
        using(var shape=new GraphicsPath()) {
            shape.AddEllipse(x-rx,y-ry,rx*2,ry*2);
            using(var glow=new PathGradientBrush(shape)) {
                glow.CenterColor=color;
                glow.SurroundColors=new[]{Color.FromArgb(0,color)};
                g.FillPath(glow,shape);
            }
        }
    }
    void Symbol(Graphics g,string name,int x,int y,int size,Color ink){
        StudioButton.DrawGlyph(g,name,x,y,U(size),ink);
    }
    void PaintStudio(object sender,PaintEventArgs e) {
        if(shell.Width<450 || shell.Height<450 || scale<=0)return;
        if(surface==null || surface.Size!=shell.ClientSize) {
            if(surface!=null)surface.Dispose();
            surface=new Bitmap(shell.Width,shell.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var canvas=Graphics.FromImage(surface))PaintSurface(canvas);
        }
        var g=e.Graphics;
        Rectangle area=Rectangle.Intersect(shell.ClientRectangle,e.ClipRectangle);
        if(area.Width<=0 || area.Height<=0)return;
        area=Blit(g,surface);
        if(area.Bottom<U(232) || area.Top>pane.Top || area.Right<=U(160))return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int m=U(164),span=shell.Width-m-U(35);
        if(drawer!=null)Tint(g,new Rectangle(m,U(248),U(53),U(4)),U(2),Blue,Color.MediumPurple,Color.Transparent);
        int y=connection.Top-U(10);
        Tint(g,new Rectangle(m,y,span,U(58)),U(16),Color.FromArgb(237,231,255),Color.FromArgb(231,235,251),Color.White);
        using(var p=new Pen(Color.FromArgb(203,202,226)))
            g.DrawLine(p,connection.Right+U(21),y+U(18),connection.Right+U(21),y+U(40));
        if(analysis.Visible)Symbol(e.Graphics,"pulse",shell.Width-U(262),connection.Top+U(5),30,Slate);
    }
    void PaintSurface(Graphics g) {
        int w=shell.Width,h=shell.Height,m=U(164),span=w-m-U(35);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        g.Clear(Color.FromArgb(244,244,255));
        Halo(g,w-U(286),-U(45),U(565),U(292),Color.FromArgb(150,158,122,255));
        Halo(g,0,h,U(450),U(440),Color.FromArgb(105,223,195,255));
        using(var brush=new SolidBrush(Color.FromArgb(49,164,127,255)))g.FillEllipse(brush,w-U(395),-U(155),U(160),U(186));
        using(var path=new GraphicsPath()) {
            path.AddArc(U(125),U(124),U(50),U(50),180,90);
            path.AddLine(U(150),U(124),w-U(210),U(124));
            path.AddBezier(w-U(210),U(124),w-U(106),U(124),w-U(108),U(190),w,U(227));
            path.AddLine(w,U(227),w,h);path.AddLine(w,h,U(125),h);path.CloseFigure();
            using(var bg=new LinearGradientBrush(shell.ClientRectangle,Color.FromArgb(252,251,255),Color.FromArgb(243,245,255),55f))g.FillPath(bg,path);
            var save=g.Save();g.SetClip(path);
            Halo(g,w-U(158),U(108),U(470),U(330),Color.FromArgb(120,173,145,255));
            Halo(g,w,U(701),U(580),U(570),Color.FromArgb(75,219,224,255));
            g.Restore(save);
            g.DrawPath(Pens.White,path);
        }
        Tint(g,new Rectangle(U(40),U(28),U(67),U(67)),U(16),Color.FromArgb(137,83,240),Color.FromArgb(61,29,142),Color.White);
        using(var p=new Pen(Color.White,Math.Max(1.55f,3.1f*scale))) {
            p.LineJoin=LineJoin.Round;
            for(int i=0;i<4;i++){
                int dx=i%2==0?1:-1,dy=i<2?1:-1;
                int x=U(74-16*dx),cy=U(62-16*dy);
                g.DrawLines(p,new[]{new Point(x+U(10)*dx,cy),new Point(x,cy),new Point(x,cy+U(10)*dy)});
            }
        }
        g.FillEllipse(Brushes.White,U(68),U(56),U(12),U(12));
        int bottom=pane.Bottom;
        Tint(g,new Rectangle(m,bottom+U(25),span,U(63)),U(16),Color.FromArgb(237,231,255),Color.FromArgb(234,236,250),Color.White);
        Tint(g,new Rectangle(m,bottom+U(28),U(7),U(57)),U(3),Color.MediumPurple,Color.FromArgb(155,103,255),Color.Transparent);
        Symbol(g,"info",m+U(37),bottom+U(40),30,Blue);
        Symbol(g,"pulse",m+U(4),h-U(76),26,Slate);
        Symbol(g,"meter",m+U(215),h-U(76),26,Slate);
        Symbol(g,"pen",w-U(328),h-U(76),24,Slate);
        using(var p=new Pen(Color.FromArgb(203,202,226))) {
            g.DrawLine(p,U(30),U(519),U(100),U(519));
            g.DrawLine(p,w-U(141),U(42),w-U(141),U(80));
            g.DrawLine(p,m,h-U(100),w-U(34),h-U(100));
            g.DrawLine(p,m+U(188),h-U(74),m+U(188),h-U(52));
        }
    }
    // Child labels and buttons request the same panel background. Rasterize it once per size.
    Bitmap networkSkin,optionsSkin,tierSkin;
    void PaintCard(object sender, PaintEventArgs e) {
        Panel panel=(Panel)sender;
        bool isNetwork=panel==network;
        Bitmap skin=isNetwork?networkSkin:panel==options?optionsSkin:tierSkin;
        if(skin==null || skin.Size!=panel.ClientSize) {
            if(skin!=null)skin.Dispose();
            skin=new Bitmap(panel.Width,panel.Height,System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using(var canvas=Graphics.FromImage(skin)){
                canvas.Clear(Card);
                DrawCard(panel,canvas);
            }
            if(isNetwork)networkSkin=skin;else if(panel==options)optionsSkin=skin;else tierSkin=skin;
        }
        Blit(e.Graphics,skin);
    }
    static Rectangle Blit(Graphics g,Bitmap image) {
        Rectangle bounds=Rectangle.Intersect(new Rectangle(Point.Empty,image.Size),Rectangle.Ceiling(g.VisibleClipBounds));
        if(bounds.Width>0 && bounds.Height>0) {
            var mode=g.CompositingMode;
            g.CompositingMode=CompositingMode.SourceCopy;
            g.DrawImageUnscaled(image,0,0);
            g.CompositingMode=mode;
        }
        return bounds;
    }
    void DrawCard(Panel panel,Graphics g) { // painter
        g.SmoothingMode=SmoothingMode.AntiAlias;
        Tint(g,new Rectangle(0,0,panel.Width-1,panel.Height-1),U(19),Color.FromArgb(250,249,255),Color.FromArgb(237,239,255),Stroke);
        if(panel==network) {
            using(var p=new Pen(Stroke))g.DrawLine(p,U(34),U(131),panel.Width-U(30),U(131));
            Symbol(g,"camera",U(34),U(160),35,Ink);
        }
        if(panel==tierPanel&&sceneInfo!=null&&sceneInfo.Visible) {
            var sr=new Rectangle(sceneInfo.Left-U(4),sceneInfo.Top-U(2),sceneInfo.Width+U(8),sceneInfo.Height+U(4));
            Tint(g,sr,U(10),Color.FromArgb(247,247,255),Color.White,Color.FromArgb(214,212,235));
        }
        DrawFields(panel,g,panel==network?new Control[]{port,pwd}:panel==options?new Control[]{hold}:new Control[]{sensitivity,motionRate,detail,autoZoomMax});
    }
    void DrawFields(Panel panel,Graphics g,Control[] fields) {
        foreach(Control f in fields) {
            if(!f.Visible)continue;
            var lab=panel.Controls[f.Name+"Label"];
            if(lab==null||!lab.Visible)continue;
            var rect=new Rectangle(lab.Left+U(4),lab.Top+U(42),lab.Width-U(6),U(50));
            Tint(g,rect,U(10),Color.White,Color.FromArgb(251,250,255),(f.Focused || f==hold && holdSlider.Focused)?Blue:Color.FromArgb(197,194,220));
            Symbol(g,f==port?"link":f==pwd?"lock":f==detail?"layers":f==autoZoomMax?"meter":"sliders",lab.Left-U(36),lab.Top+U(7),23,Slate);
        }
    }
    void PaintPresence(object sender,PaintEventArgs e) {
        e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
        using(var brush=new SolidBrush(detection.ForeColor))e.Graphics.FillEllipse(brush,U(16),U(20),U(12),U(12));
    }

    void ConfigurePresence() {
        tips.SetToolTip(detection,"Keberadaan aplikasi OBS di Windows. Status koneksi kamera ada di atas preview.");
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
        }
        catch(System.ComponentModel.Win32Exception){RenderPresence(false); detection.Text="OBS belum dicek";}
        catch(InvalidOperationException){RenderPresence(false); detection.Text="OBS belum dicek";}
    }
    void RenderPresence(bool running) {
        detection.Text=running?"OBS Terdeteksi":"OBS tidak aktif";
        detection.ForeColor=running?Color.FromArgb(0,109,67):Slate;
        detection.BackColor=running?Color.FromArgb(215,244,233):Color.FromArgb(227,234,246);
    }


    static void DrawCamera(object sender,DrawItemEventArgs e) {
        var list=(ListBox)sender;
        if(e.Index<0 || e.Index>=list.Items.Count)return;
        bool active=(e.State&DrawItemState.Selected)!=0;
        using(var bg=new SolidBrush(active?Blue:Color.White)) e.Graphics.FillRectangle(bg,e.Bounds);
        var bounds=Rectangle.Inflate(e.Bounds,-10,0);
        TextRenderer.DrawText(e.Graphics,list.Items[e.Index].ToString(),list.Font,bounds,active?Color.White:Ink,
            TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine);
        e.DrawFocusRectangle();
    }
    void ShowStatus() {
        bool linked=bind!=null;
        if(linked && drawer==network && connection.Text!="OBS LOKAL") ToggleDrawer(null);
        connection.Text=demoMode?"DEMO OFFLINE":linked?"OBS LOKAL":socket!=null?"MENGHUBUNGKAN":"TIDAK TERHUBUNG";
        connection.ForeColor=linked?Color.FromArgb(0,109,79):demoMode?Blue:Slate;
        connection.BackColor=linked?Color.FromArgb(213,245,233):demoMode?Color.FromArgb(226,211,255):Color.FromArgb(230,234,241);
        obs.Text="Koneksi OBS";
        string state=tr.State;
        string label="Dijeda";
        Color color=Slate;
        switch(state) {
            case "TRACKING": label="Mengikuti"; color=Color.FromArgb(0,116,80); break;
            case "DEGRADED": label="Sinyal lemah"; color=Color.FromArgb(151,83,2); break;
            case "HOLD": label="Menunggu"; color=Color.FromArgb(151,83,2); break;
            case "LOST": label="Target hilang"; color=Color.FromArgb(186,38,56); break;
        }
        tracking.ForeColor=color;
        tracking.Text=label+" · "+state;
        match.Text=state=="TRACKING"||state=="DEGRADED"||state=="HOLD"||tr.Confirming?
            "Cocok "+Math.Round(tr.Score*100)+"/100"+(state=="DEGRADED"?" · "+tr.PartsAgreed+"/3":""):"";
        bool hasScore=match.Text.Length>0;
        if(analysis.Visible==hasScore && shell.Visible) shell.Invalidate(new Rectangle(0,connection.Top-4,shell.Width,64));
        analysis.Visible=!hasScore;
        match.Visible=hasScore;
        string note=external!=""?external:tr.Info;
        if(state=="LOST" || state=="HOLD") {
            if(tr.RequiresSelection)note="Ada dua target mirip. Pilih ulang lewat Kunci pilihan.";
            else if(tr.Confirming)note=tr.Info;
            else if(state=="LOST")note="Mencari target yang sama. Pilih manual lewat Kunci pilihan.";
        }
        else if(selecting && external.StartsWith("Gambar dijeda")) note="Klik Kunci pilihan untuk mengikuti atau Tahan untuk membatalkan.";
        else if(demoMode && (external.StartsWith("Simulasi") || (external=="" && state=="PAUSED")))
            note="Tarik kotak di kepala dan dada figur hijau, lalu klik Kunci pilihan.";
        else if(state=="TRACKING" && (note=="Mengikuti target pilihan." || note=="Target terkunci." || note.StartsWith("Contoh sintetis")))
            note=tr.View.Z>1.001?"Garis putih putus-putus menandai bingkai tayang.":"Mengikuti target pilihan.";
        if(note!=lastNote) {
            lastNote=note;
            status.Text=note;
            tips.SetToolTip(status,note);
        }
        status.ForeColor=state=="LOST"?color:Slate;
        footer.Text="Gerak: "+MotionRate+" Hz";
    }
}
internal sealed class StudioButton : Button {
    internal bool Primary;
    internal bool ToggleStyle, Checked, TierStyle;
    internal string Glyph;
    bool hot, down;
    public StudioButton() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        FlatStyle=FlatStyle.Flat;
        SetStyle(ControlStyles.SupportsTransparentBackColor,true);
        BackColor=Color.Transparent;
        FlatAppearance.BorderSize=0;
        // Let WinForms repaint the parent under rounded corners and icon-only buttons.
        SetStyle(ControlStyles.Opaque,false);
        Font=new Font("Segoe UI Semibold",9.7f);
        Cursor=Cursors.Hand;
    }
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hot=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hot=down=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=e.Button==MouseButtons.Left;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){down=false;base.OnMouseUp(e);Invalidate();}
    protected override void OnClick(EventArgs e){if(ToggleStyle&&Enabled){Checked=!Checked;Invalidate();}base.OnClick(e);}

    internal static GraphicsPath Round(Rectangle r,int radius) {
        var path=new GraphicsPath();
        int d=radius*2;
        path.AddArc(r.Left,r.Top,d,d,180,90);
        path.AddArc(r.Right-d,r.Top,d,d,270,90);
        path.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);
        path.AddArc(r.Left,r.Bottom-d,d,d,90,90);
        path.CloseFigure();
        return path;
    }

    internal static void IconAt(Graphics g,string glyph,int x,int y,Color ink) {
        using(var p=new Pen(ink,1.55f)) {
            p.LineJoin=LineJoin.Round;
            p.StartCap=p.EndCap=LineCap.Round;
            var state=g.Save();
            g.TranslateTransform(x,y);
            switch(glyph) {
                case "sliders":
                    g.DrawLine(p,1,5,5,5);g.DrawEllipse(p,5,3,4,4);g.DrawLine(p,9,5,15,5);
                    g.DrawLine(p,1,11,9,11);g.DrawEllipse(p,9,9,4,4);g.DrawLine(p,13,11,15,11);break;
                case "home":
                    g.DrawPolygon(p,new[]{new Point(1,7),new Point(8,1),new Point(15,7),new Point(15,15),new Point(1,15)});break;
                case "monitor":
                    g.DrawRectangle(p,1,2,14,10);g.DrawLine(p,8,12,8,15);g.DrawLine(p,5,15,11,15);break;
                case "min":g.DrawLine(p,3,8,13,8);break;
                case "close":g.DrawLine(p,4,4,12,12);g.DrawLine(p,4,12,12,4);break;
                case "layers":
                    g.DrawPolygon(p,new[]{new Point(1,5),new Point(8,1),new Point(15,5),new Point(8,9)});
                    for(int i=8;i<=11;i+=3)g.DrawLines(p,new[]{new Point(1,i),new Point(8,i+4),new Point(15,i)});break;
                case "pen":
                    g.DrawLine(p,2,14,13,3);g.DrawLine(p,7,12,14,4);g.DrawLine(p,9,13,14,11);break;

                case "pause": p.Width=2.6f;g.DrawLine(p,5,3,5,13);g.DrawLine(p,11,3,11,13);break;
                case "lock":
                    g.DrawArc(p,4,1,8,9,180,180);
                    g.DrawLine(p,4,5,4,7);g.DrawLine(p,12,5,12,7);
                    g.DrawRectangle(p,2,7,12,8);g.DrawLine(p,8,10,8,12);break;
                case "wide":
                    g.DrawRectangle(p,1,3,14,10);
                    g.DrawLines(p,new[]{new Point(8,6),new Point(6,8),new Point(10,8),new Point(8,10)});break;
                case "plug":
                    g.DrawLine(p,5,1,5,5);g.DrawLine(p,11,1,11,5);
                    g.DrawLine(p,2,5,14,5);g.DrawArc(p,3,1,10,11,0,180);
                    g.DrawLine(p,8,12,8,15);break;
                case "settings":
                    g.DrawEllipse(p,6,6,4,4);
                    var points=new PointF[32];
                    for(int i=0;i<32;i++){
                        double angle=Math.PI*2*i/32,r=(i%4==0||i%4==1)?7.1:5.4;
                        points[i]=new PointF(8+(float)(r*Math.Cos(angle)),8+(float)(r*Math.Sin(angle)));
                    }
                    g.DrawPolygon(p,points);break;
                case "play":g.DrawPolygon(p,new[]{new Point(4,2),new Point(14,8),new Point(4,14)});break;
                case "link":
                    g.TranslateTransform(8,8);g.RotateTransform(-45);
                    g.DrawArc(p,-8,-3,6,6,90,180);g.DrawArc(p,2,-3,6,6,-90,180);
                    foreach(int a in new[]{-3,3}){g.DrawLine(p,-5,a,-2,a);g.DrawLine(p,2,a,5,a);}
                    g.DrawLine(p,-3,0,3,0);break;
                case "camera":
                    g.DrawRectangle(p,1,4,9,8);
                    g.DrawPolygon(p,new[]{new Point(10,7),new Point(15,4),new Point(15,12),new Point(10,9)});break;
                case "reset":
                    g.DrawArc(p,2,2,12,12,45,270);
                    g.DrawLines(p,new[]{new Point(13,1),new Point(13,5),new Point(9,5)});break;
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

    void PaintToggle(Graphics g) {
        bool on=Checked;
        Color ink=Enabled?(on?Color.FromArgb(54,29,120):Color.FromArgb(43,36,74)):Color.FromArgb(100,96,133);
        int z=Math.Max(1,Height/32);
        var r=new Rectangle(z,z,Width-2*z-1,Height-2*z-1);
        Color top=on?Color.FromArgb(238,231,255):Color.White,end=on?Color.FromArgb(222,210,252):Color.FromArgb(241,240,252);
        if(hot&&Enabled)end=on?Color.FromArgb(210,196,250):Color.FromArgb(227,216,255);
        if(down)top=end;
        using(var path=Round(r,Math.Max(4,Height/4)))
        using(var fill=new LinearGradientBrush(r,top,end,42f))
        using(var pen=new Pen(on?Color.FromArgb(139,96,235):Color.FromArgb(202,198,225))){g.FillPath(fill,path);g.DrawPath(pen,path);}
        int sw=Math.Max(24,Height*52/100),sh=Math.Max(12,Height*44/100),sx=Width-sw-z-Math.Max(4,Height/8),sy=(Height-sh)/2;
        using(var track=Round(new Rectangle(sx,sy,sw,sh),sh/2))
        using(var tb=new SolidBrush(on?Color.FromArgb(122,72,230):Color.FromArgb(196,194,216)))g.FillPath(tb,track);
        int knob=Math.Max(8,sh-4),kx=on?sx+sw-knob-2:sx+2;
        using(var kb=new SolidBrush(Color.White))g.FillEllipse(kb,kx,sy+2,knob,knob);
        int tw=Math.Max(20,sx-z-Math.Max(5,Height/8));
        TextRenderer.DrawText(g,Text,Font,new Rectangle(z+Math.Max(4,Height/8),0,tw,Height),ink,
            TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(4,4,Width-8,Height-8),ink,BackColor);
    }
    internal bool Selected;
    void PaintTier(Graphics g) {
        bool on=Selected;
        Color ink=Enabled?(on?Color.White:Color.FromArgb(52,36,92)):Color.FromArgb(130,126,150);
        int z=Math.Max(1,Height/24);
        var r=new Rectangle(z,z,Width-2*z-1,Height-2*z-1);
        Color top=on?Color.FromArgb(122,72,230):Color.White,end=on?Color.FromArgb(74,38,166):Color.FromArgb(241,240,252);
        if(hot&&Enabled&&!on)end=Color.FromArgb(229,220,255);
        if(down)top=end;
        using(var path=Round(r,Math.Max(4,Height/2)))
        using(var fill=new LinearGradientBrush(r,top,end,42f))
        using(var pen=new Pen(on?Color.FromArgb(120,82,225):Color.FromArgb(202,198,225))){g.FillPath(fill,path);g.DrawPath(pen,path);}
        TextRenderer.DrawText(g,Text,Font,r,ink,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(2,2,Width-4,Height-4),ink,Color.Transparent);
    }
    internal static void DrawGlyph(Graphics g,string name,int x,int y,int size,Color color) {
        var save=g.Save();g.TranslateTransform(x,y);g.ScaleTransform(size/16f,size/16f);
        IconAt(g,name,0,0,color);
        g.Restore(save);
    }
    protected override void OnPaint(PaintEventArgs e) {
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        if(ToggleStyle){PaintToggle(g);return;}
        if(TierStyle){PaintTier(g);return;}
        bool side=Name.StartsWith("side");
        bool bare=Name=="close"||Name=="minimize";
        bool vivid=Primary && !side && Name!="obs" && Name!="settings";
        Color ink=Color.FromArgb(35,26,57);
        if(side)ink=Selected?Color.FromArgb(64,28,149):Color.FromArgb(73,72,102);
        if(vivid)ink=Color.White;
        if(!Enabled && !vivid)ink=Color.FromArgb(100,96,133);
        if(Name=="obs")ink=Color.FromArgb(62,24,126);
        if((side && (Selected || hot)) || (bare && hot)) {
            using(var path=Round(new Rectangle(0,0,Width-1,Height-1),Math.Max(4,Height/10)))
            using(var b=new SolidBrush(Name=="close"?Color.MistyRose:Color.FromArgb(230,221,255)))g.FillPath(b,path);
            if(Selected)using(var b=new SolidBrush(Color.FromArgb(119,63,219)))g.FillRectangle(b,0,Height/12,Math.Max(3,Width/20),Height*5/6);
        } else if(!side && !bare) {
            Color top=Color.White,end=Enabled?Color.FromArgb(241,240,252):Color.FromArgb(224,225,242);
            if(vivid) {
                top=Enabled?Color.FromArgb(126,72,230):Color.FromArgb(170,135,248);
                end=Enabled?Color.FromArgb(65,32,145):Color.FromArgb(103,58,189);
            }
            if(hot && Enabled)end=vivid?Color.FromArgb(82,34,187):Color.FromArgb(227,216,255);
            if(down)top=end;
            int z=Math.Max(1,Height/32);
            var r=new Rectangle(z,z,Width-2*z-1,Height-2*z-1);
            using(var path=Round(r,Math.Max(4,Height/4)))
            using(var fill=new LinearGradientBrush(r,top,end,42f))
            using(var pen=new Pen(vivid?Color.FromArgb(133,99,234):Color.FromArgb(202,198,225))) {
                g.FillPath(fill,path);g.DrawPath(pen,path);
            }
        }
        int size=side?Height*31/100:Math.Max(12,Height*43/100);
        var flags=TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter;
        if(side) {
            DrawGlyph(g,Glyph,(Width-size)/2,Height/6,size,ink);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(0,Height/2,Width,Height*2/5),ink,flags|TextFormatFlags.HorizontalCenter);
        } else {
            int tw=TextRenderer.MeasureText(g,Text,Font,Size.Empty,flags).Width;
            int gap=Text.Length==0?0:Math.Max(3,Height/5);
            int pad=String.IsNullOrEmpty(Glyph)?0:size+gap;
            if(pad>0 && tw+pad>Width-5){gap=2;size=Math.Max(9,Width-7-tw);pad=size+gap;}
            int left=(Width-tw-pad)/2;
            if(pad>0)DrawGlyph(g,Glyph,left,(Height-size)/2,size,ink);
            if(Text.Length>0)TextRenderer.DrawText(g,Text,Font,new Rectangle(left+pad,0,tw+2,Height),ink,flags);
        }
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,new Rectangle(4,4,Width-8,Height-8),ink,BackColor);
    }
}

internal sealed class ZoomBar:TrackBar {
    internal ZoomBar() {
        SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw,true);
        ValueChanged+=(s,e)=>Invalidate();
        Cursor=Cursors.Hand;
    }
    void Slide(int x) {
        int left=Math.Max(6,Height/4)+2;
        double fraction=(double)(x-left)/Math.Max(1,Width-2*left);
        Value=Minimum+(int)Math.Round(Math.Max(0,Math.Min(1,fraction))*(Maximum-Minimum));
    }
    protected override void WndProc(ref Message m) {
        if(Enabled) {
            if(m.Msg==0x201 || m.Msg==0x203) {
                Focus();Capture=true;Slide((short)m.LParam.ToInt32());return;
            }
            if(m.Msg==0x200 && Capture && (m.WParam.ToInt32()&1)!=0) {
                Slide((short)m.LParam.ToInt32());return;
            }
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
        var g=e.Graphics;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        int rad=Math.Max(6,Height/4), y=Height/2, left=rad+2, right=Width-left;
        int x=left+(right-left)*(Value-Minimum)/(Maximum-Minimum);
        using(var bar=new Pen(Color.FromArgb(210,210,232),Math.Max(3,Height/9)))
        using(var purple=new Pen(Color.FromArgb(145,92,251),bar.Width)) {
            bar.StartCap=bar.EndCap=purple.StartCap=purple.EndCap=LineCap.Round;
            g.DrawLine(bar,left,y,right,y);g.DrawLine(purple,left,y,x,y);
        }
        using(var b=new SolidBrush(Color.FromArgb(130,77,235)))g.FillEllipse(b,x-rad,y-rad,2*rad,2*rad);
        g.DrawEllipse(Pens.White,x-rad,y-rad,2*rad,2*rad);
        if(Focused && ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);
    }
}
}


