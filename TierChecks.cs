using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using CunTrack;
using J=System.Collections.Generic.Dictionary<string,object>;

class TierChecks {
    static int pass,fail;
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
    static void Check(bool ok,string label){
        if(ok)pass++;else fail++;
        Console.WriteLine((ok?"PASS ":"FAIL ")+label);
    }
    static void Section(string name){Console.WriteLine("--- "+name+" ---");}
    static Control Find(Control root,string name){
        var items=root.Controls.Find(name,true);
        if(items.Length!=1)throw new Exception("Missing control "+name+" ("+items.Length+")");
        return items[0];
    }
    static object Field(AppForm f,string name){
        var fi=typeof(AppForm).GetField(name,Private);
        if(fi==null)throw new Exception("Missing field "+name);
        return fi.GetValue(f);
    }
    static void SetField(AppForm f,string name,object value){
        var fi=typeof(AppForm).GetField(name,Private);
        if(fi==null)throw new Exception("Missing field "+name);
        fi.SetValue(f,value);
    }
    static object Call(AppForm f,string name,params object[] args){
        var m=typeof(AppForm).GetMethod(name,Private);
        if(m==null)throw new Exception("Missing method "+name);
        return m.Invoke(f,args);
    }
    static void Click(Control root,string name){
        ((Button)Find(root,name)).PerformClick();
        Application.DoEvents();
    }
    static void Pump(int ms){
        var sw=System.Diagnostics.Stopwatch.StartNew();
        do{Application.DoEvents();System.Threading.Thread.Sleep(10);}while(sw.ElapsedMilliseconds<ms);
    }
    static string TierName(string tier){return tier=="advanced"?"Lanjutan":tier=="expert"?"Ahli":"Dasar";}
    static void Switch(AppForm f,string tier){
        Click(f,tier=="advanced"?"tierAdvanced":tier=="expert"?"tierExpert":"tierBasic");
        Pump(30);
        Check(Field(f,"currentTier").ToString()==tier&&((StudioButton)Find(f,tier=="advanced"?"tierAdvanced":tier=="expert"?"tierExpert":"tierBasic")).Selected,"Mode "+TierName(tier)+" aktif");
    }
    static void StopTimers(AppForm f){
        ((System.Windows.Forms.Timer)Field(f,"timer")).Stop();
        var auto=typeof(AppForm).GetField("autoCheckTimer",Private);
        if(auto!=null){var t=auto.GetValue(f) as System.Windows.Forms.Timer;if(t!=null)t.Stop();}
    }
    static void LockDemo(AppForm f){
        var pane=(Preview)Field(f,"pane");
        SetField(f,"tick",59);
        SetField(f,"last",0d);SetField(f,"nextDetect",0d);
        ((Task)Call(f,"UpdateFrame")).GetAwaiter().GetResult();
        pane.Selection=new Rectangle(222,67,25,39);
        SetField(f,"selecting",true);
        Call(f,"Lock");
        Application.DoEvents();
    }
    static void Refresh(AppForm f){Call(f,"RefreshUI");Application.DoEvents();}
    sealed class CountingObs:IObs {
        public readonly Fake Inner=new Fake();
        public int Calls;
        public int Writes{get{return Inner.Writes;}}
        public Task<J> Call(string op,J args){Calls++;return Inner.Call(op,args);}
        public void Dispose(){Inner.Dispose();}
    }
    static bool Shown(Control c){
        for(Control p=c;p!=null;p=p.Parent)if(!p.Visible)return false;
        return true;
    }
    static Rectangle Rect(Form f,Control c){
        return f.RectangleToClient(c.Parent.RectangleToScreen(c.Bounds));
    }
    static bool Inside(Rectangle outer,Rectangle inner){
        return inner.Left>=outer.Left-1&&inner.Top>=outer.Top-1&&inner.Right<=outer.Right+1&&inner.Bottom<=outer.Bottom+1;
    }
    static bool Interactive(Control c){
        return c is Button||c is TextBox||c is ComboBox||c is TrackBar||c is NumericUpDown;
    }
    static void CheckTabStops(AppForm f,string context){
        bool ok=true;string bad="";
        var all=new List<Control>();
        Collect(f,all);
        foreach(var c in all){
            if(!Interactive(c)||c.Parent is NumericUpDown)continue;
            if(!Shown(c)&&c.TabStop){ok=false;bad+=c.Name+":"+c.GetType().Name+" ";}
        }
        Check(ok,"Kontrol tersembunyi tidak masuk tab order ("+context+")"+(bad==""?"":" "+bad));
    }
    static void Collect(Control root,List<Control> all){
        foreach(Control c in root.Controls){all.Add(c);Collect(c,all);}
    }
    static int TextWidth(string text,Font font){
        return TextRenderer.MeasureText(text,font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;
    }
    static void CheckTextFit(Form f,Control c){
        if(!Shown(c))return;
        if(c is Label||c is Button){
            if(c is StudioButton){
                var b=(StudioButton)c;
                if(b.ToggleStyle)return;
                if(b.PillStyle)return;
                if(String.IsNullOrEmpty(b.Text))return;
                int need=TextWidth(b.Text,b.Font);
                if(!String.IsNullOrEmpty(b.Glyph))need+=b.GlyphPx+6;
                Check(need<=b.Width+1,"Teks "+c.Name+" muat ("+need+"/"+c.Width+"): "+c.Text);
                return;
            }
            if(c.Text==null||c.Text.Length==0)return;
            if(c.Name=="netNote"||c.Name=="updateStatus"){
                foreach(string line in c.Text.Split('\n')){
                    int w=TextWidth(line.TrimEnd('\r'),c.Font);
                    Check(w<=c.Width+1,"Teks "+c.Name+" muat: "+line+" ("+w+"/"+c.Width+")");
                }
                return;
            }
            int width=TextWidth(c.Text,c.Font);
            Check(width<=c.Width+1,"Teks "+c.Name+" muat ("+width+"/"+c.Width+"): "+c.Text);
        } else if(c is ComboBox){
            var combo=(ComboBox)c;
            int width=TextWidth(combo.Text,combo.Font);
            Check(width+26<=combo.Width+1,"Teks "+c.Name+" muat di combo ("+width+"/"+c.Width+"): "+combo.Text);
        }
    }
    static void CheckLayout(AppForm f,string tier,string tag,bool expanded){
        f.Controls[0].PerformLayout();
        Application.DoEvents();
        var shell=(Control)f.Controls[0];
        var formRect=new Rectangle(0,0,f.ClientSize.Width,f.ClientSize.Height);
        Check(Inside(formRect,Rect(f,shell)),"Shell di dalam jendela "+tag+" "+tier);
        var leaves=new List<Control>();
        CollectLeaves(shell,leaves);
        bool inside=true;string outOf="";
        foreach(Control c in leaves){
            if(!Shown(c))continue;
            Rectangle r=Rect(f,c);
            if(r.Width<1||r.Height<1||!Inside(formRect,r)){inside=false;outOf+=c.Name+"="+r+" ";}
        }
        Check(inside,"Semua kontrol terlihat di dalam jendela "+tag+" "+tier+(outOf==""?"":" "+outOf));
        bool overlap=true;string hit="";
        for(int i=0;i<leaves.Count;i++){
            Control a=leaves[i];
            if(!Shown(a))continue;
            Rectangle ra=Rect(f,a);
            for(int j=i+1;j<leaves.Count;j++){
                Control b=leaves[j];
                if(!Shown(b))continue;
                Rectangle rb=Rect(f,b);
                if(ra.IntersectsWith(rb)){overlap=false;hit+=a.Name+" x "+b.Name+" ";}
            }
        }
        Check(overlap,"Tidak ada kontrol tumpang tindih "+tag+" "+tier+(hit==""?"":" "+hit));
        var preview=Find(f,"preview");
        Check(preview.Width>=260&&preview.Height>=120,"Preview tetap jelas "+tag+" "+tier+" "+preview.Size);
        var tracking=Find(f,"tracking");
        Check(Inside(formRect,Rect(f,preview)),"Preview di dalam jendela "+tag+" "+tier);
        if(tier=="basic"){
            Check(!Find(f,"tierPanel").Visible,"Panel tambahan tersembunyi di Dasar "+tag);
            Check(!tracking.Visible,"Baris status lanjutan tersembunyi di Dasar "+tag);
            Check(Find(f,"keepSize").Visible&&Find(f,"keepSize").Parent.Name=="dock","Ukuran subjek di dock Dasar "+tag);
        } else {
            Check(tracking.Visible&&Rect(f,preview).Bottom<=Rect(f,tracking).Top+1,"Baris status di bawah preview "+tag+" "+tier);
            var panel=Find(f,"tierPanel");
            Check(panel.Visible,"Panel "+TierName(tier)+" terlihat "+tag);
            var pr=Rect(f,panel);
            Check(Inside(formRect,pr)&&pr.Left>=Rect(f,preview).Right-1,"Panel di kanan preview "+tag+" "+tier);
            var kids=new List<Control>();
            foreach(Control c in panel.Controls)if(Shown(c))kids.Add(c);
            bool kidsInside=true,kidsOverlap=true;string detail="";
            for(int i=0;i<kids.Count;i++){
                Rectangle r=Rect(f,kids[i]);
                if(!Inside(pr,r)){kidsInside=false;detail+="out:"+kids[i].Name+"="+r+" ";}
                for(int j=i+1;j<kids.Count;j++){
                    if(r.IntersectsWith(Rect(f,kids[j]))){kidsOverlap=false;detail+="hit:"+kids[i].Name+" x "+kids[j].Name+" ";}
                }
            }
            Check(kidsInside&&kidsOverlap,"Isi panel rapi tanpa keluar/tumpang tindih "+tag+" "+tier+(detail==""?"":" "+detail));
            if(tier=="advanced"){
                foreach(string id in new[]{"sensitivity","motion","autoZoom150","autoZoom175","autoZoom200","sceneTitle","sceneSub","keepSize"})Check(Find(f,id).Visible,"Lanjutan menampilkan "+id+" "+tag);
                Check(!Find(f,"restore").Visible&&!Find(f,"debugLog").Visible&&!Find(f,"diagState").Visible&&!Find(f,"detail").Visible,"Diagnosa dan detail drawer tersembunyi di Lanjutan "+tag);
                Check(Find(f,"keepSize").Parent.Name=="tierPanel","Ukuran subjek di panel Lanjutan "+tag);
            } else {
                foreach(string id in new[]{"diagState","diagView","debugLog","restore","expertExpand"})Check(Find(f,id).Visible,"Ahli menampilkan "+id+" "+tag);
                Check(!Find(f,"sensitivity").Visible&&!Find(f,"autoZoom200").Visible&&!Find(f,"sceneTitle").Visible,"Tuning Lanjutan tidak muncul di Ahli "+tag);
                if(expanded){
                    Check(Find(f,"detail").Visible&&Find(f,"keepSize").Visible&&Find(f,"keepSize").Parent.Name=="tierPanel"&&pr.Height>=500,"Rincian lanjutan terbuka rapi "+tag);
                } else {
                    Check(!Find(f,"detail").Visible&&!Find(f,"keepSize").Visible,"Rincian lanjutan terlipat "+tag);
                }
            }
        }
        Check(Find(f,"tierBasic").Visible&&Find(f,"tierAdvanced").Visible&&Find(f,"tierExpert").Visible,"Selector mode selalu terlihat "+tag+" "+tier);
        var zoomLabel=Find(f,"zoomLabel");var zoom=Find(f,"zoom");var zoomText=Find(f,"zoomText");
        var dock=Find(f,"dock");
        Check(Inside(Rect(f,dock),Rect(f,zoomLabel))&&Inside(Rect(f,dock),Rect(f,zoom))&&Inside(Rect(f,dock),Rect(f,zoomText)),"Baris Zoom di dalam dock "+tag+" "+tier);
        Check(Rect(f,zoom).Width>=40&&Rect(f,zoomLabel).Right<=Rect(f,zoom).Left+1&&Rect(f,zoom).Right<=Rect(f,zoomText).Left+1,"Baris Zoom rapi "+tag+" "+tier);
        var start=Find(f,"lock");var pause=Find(f,"pause");var wide=Find(f,"wide");
        Check(Rect(f,start).Right<=Rect(f,pause).Left+1&&Rect(f,pause).Right<=Rect(f,wide).Left+1,"Tombol operator rapi "+tag+" "+tier);
        Check(Find(f,"lock").Visible&&Find(f,"pause").Visible&&Find(f,"wide").Visible&&Find(f,"zoom").Visible,"Kontrol vital tetap terlihat "+tag+" "+tier);
        if(tier=="basic"||tier=="advanced"||expanded)Check(Find(f,"keepSize").Visible,"Toggle ukuran tersedia "+tag+" "+tier);
        if(tier=="expert")Check(Find(f,"expertExpand").Visible,"Rincian lanjutan dapat diakses "+tag);
        CheckTabStops(f,tag+" "+tier);
        foreach(Control c in leaves){
            if(!Shown(c))continue;
            if(c is Label||c is Button||c is ComboBox)CheckTextFit(f,c);
        }
        CheckTextFit(f,tracking);
        var sceneRow=Find(f,"sceneRow");
        if(Shown(sceneRow))CheckTextFit(f,sceneRow);
    }
    static void CollectLeaves(Control root,List<Control> leaves){
        foreach(Control c in root.Controls){
            if(c is Panel && !(c is Preview))CollectLeaves(c,leaves);
            else leaves.Add(c);
        }
    }
    static void CheckDrawer(AppForm f,string panelName,string tag){
        var panel=Find(f,panelName);
        Check(panel.Visible,"Panel "+panelName+" terbuka di "+tag);
        var formRect=new Rectangle(0,0,f.ClientSize.Width,f.ClientSize.Height);
        var pr=Rect(f,panel);
        Check(Inside(formRect,pr),"Panel "+panelName+" di dalam jendela "+tag);
        var kids=new List<Control>();
        foreach(Control c in panel.Controls)if(Shown(c))kids.Add(c);
        bool inside=true,overlap=true,textOk=true;string detail="";
        for(int i=0;i<kids.Count;i++){
            var r=Rect(f,kids[i]);
            if(!Inside(pr,r)||!Inside(formRect,r)){inside=false;detail+="out:"+kids[i].Name+"="+r+" ";}
            for(int j=i+1;j<kids.Count;j++)if(r.IntersectsWith(Rect(f,kids[j]))){overlap=false;detail+="hit:"+kids[i].Name+" x "+kids[j].Name+" ";}
            if(kids[i] is Label||kids[i] is Button||kids[i] is ComboBox){
                int need=0;
                if(kids[i] is StudioButton){
                    var b=(StudioButton)kids[i];
                    if(!b.ToggleStyle&&!b.PillStyle&&!String.IsNullOrEmpty(b.Text))need=TextWidth(b.Text,b.Font)+(!String.IsNullOrEmpty(b.Glyph)?b.GlyphPx+6:0);
                } else if(kids[i] is ComboBox){
                    var combo=(ComboBox)kids[i];need=TextWidth(combo.Text,combo.Font)+26;
                } else if(kids[i] is Label&&kids[i].Name!="netNote"&&kids[i].Name!="updateStatus"&&kids[i].Text!=null&&kids[i].Text.Length>0){
                    need=TextWidth(kids[i].Text,kids[i].Font);
                }
                if(need>kids[i].Width+1){textOk=false;detail+="text:"+kids[i].Name+"="+need+"/"+kids[i].Width+" ";}
            }
        }
        Check(inside,"Kontrol "+panelName+" rapi di dalam panel "+tag+(detail==""?"":" "+detail));
        Check(overlap,"Kontrol "+panelName+" tidak tumpang tindih "+tag+(detail==""?"":" "+detail));
        Check(textOk,"Teks kontrol "+panelName+" muat "+tag+(detail==""?"":" "+detail));
        Check(Find(f,"lock").Visible&&Find(f,"pause").Visible&&Find(f,"wide").Visible&&Find(f,"zoom").Visible,"Kontrol inti tetap tersedia saat "+panelName+" terbuka "+tag);
        CheckTabStops(f,panelName+" "+tag);
    }
    static void TestSettingsMigration(string dir){
        Section("Preferensi uiTier: normalisasi, simpan, migrasi, fallback");
        string path=Path.Combine(dir,"settings-migration.json");
        AppSettings.OverridePath=path;
        if(File.Exists(path))File.Delete(path);
        Check(AppSettings.NormalizeTier("basic")=="basic"&&AppSettings.NormalizeTier("Dasar")=="basic"&&AppSettings.NormalizeTier(" advanced ")=="advanced"&&AppSettings.NormalizeTier("LANJUTAN")=="advanced"&&AppSettings.NormalizeTier("expert")=="expert"&&AppSettings.NormalizeTier("ahli")=="expert","Normalisasi nama mode");
        Check(AppSettings.NormalizeTier(null)=="basic"&&AppSettings.NormalizeTier("")=="basic"&&AppSettings.NormalizeTier("turbo")=="basic"&&AppSettings.NormalizeTier("  ")=="basic","Nilai kosong/asing jatuh ke Dasar");
        var fresh=AppSettings.Load();
        Check(!fresh.AutoUpdate&&fresh.KeepSubjectSize&&fresh.UiTier=="basic","Default pengguna baru: Dasar, auto-update mati, pertahankan ukuran aktif");
        var saved=new AppSettings{AutoUpdate=true,KeepSubjectSize=false,UiTier=" AHLI "};
        string err;Check(saved.TrySave(out err)&&saved.UiTier=="expert","Simpan menormalkan uiTier");
        string text=File.ReadAllText(path);
        Check(text.Contains("\"uiTier\":\"expert\"")&&text.Contains("\"autoUpdate\":true")&&text.Contains("\"keepSubjectSize\":false"),"File setelan memuat uiTier dan preferensi lain");
        var loaded=AppSettings.Load();
        Check(loaded.UiTier=="expert"&&loaded.AutoUpdate&&!loaded.KeepSubjectSize,"Muat ulang mempertahankan uiTier dan preferensi");
        File.WriteAllText(path,"{\"autoUpdate\":true,\"keepSubjectSize\":false}");
        var migrated=AppSettings.Load();
        Check(migrated.UiTier=="basic"&&migrated.AutoUpdate&&!migrated.KeepSubjectSize,"Migrasi file v0.8.4 tanpa uiTier mempertahankan setelan dan memakai Dasar");
        File.WriteAllText(path,"{\"tier\":\"lanjutan\",\"autoUpdate\":false,\"keepSubjectSize\":true}");
        var legacy=AppSettings.Load();
        Check(legacy.UiTier=="advanced","Kunci lama tier tetap dibaca sebagai fallback");
        File.WriteAllText(path,"{\"uiTier\":\"turbo\",\"autoUpdate\":true,\"keepSubjectSize\":true}");
        var invalid=AppSettings.Load();
        Check(invalid.UiTier=="basic"&&invalid.AutoUpdate,"uiTier tidak valid jatuh ke Dasar tanpa membuang setelan lain");
        File.WriteAllText(path,"bukan json");
        var broken=AppSettings.Load();
        Check(broken.UiTier=="basic"&&!broken.AutoUpdate&&broken.KeepSubjectSize,"Setelan rusak jatuh ke bawaan aman");
        File.Delete(path);
    }
    static void TestStartupPersistence(string dir){
        Section("Preferensi pengguna saat aplikasi mulai");
        string path=Path.Combine(dir,"settings-startup.json");
        AppSettings.OverridePath=path;
        File.WriteAllText(path,"{\"autoUpdate\":false,\"keepSubjectSize\":true,\"uiTier\":\"advanced\"}");
        using(var f=new AppForm()){
            StopTimers(f);f.Show();Pump(80);
            Check(Field(f,"currentTier").ToString()=="advanced"&&((StudioButton)Find(f,"tierAdvanced")).Selected&&Find(f,"tierPanel").Visible&&Find(f,"sensitivity").Visible,"Mulai dengan preferensi Lanjutan");
            Check(Find(f,"sceneTitle").Visible&&Find(f,"sceneTitle").Text.Contains("CunTrack - Frame tetap")&&Find(f,"sceneSub").Text.Contains("Tanpa pindah scene"),"Info perilaku scene tampil nyata");
            f.Close();
        }
        File.WriteAllText(path,"{\"autoUpdate\":false,\"keepSubjectSize\":true,\"uiTier\":\"basic\"}");
        using(var f=new AppForm()){
            StopTimers(f);f.Show();Pump(60);
            Click(f,"tierExpert");
            Check(Field(f,"currentTier").ToString()=="expert"&&AppSettings.Load().UiTier=="expert","Pilihan Ahli tersimpan ke setelan");
            f.Close();
        }
        using(var f=new AppForm()){
            StopTimers(f);f.Show();Pump(60);
            Check(Field(f,"currentTier").ToString()=="expert"&&((StudioButton)Find(f,"tierExpert")).Selected&&Find(f,"debugLog").Visible&&Find(f,"restore").Visible,"Preferensi Ahli dipulihkan saat mulai berikutnya");
            f.Close();
        }
        File.WriteAllText(path,"{\"uiTier\":\"bogus\",\"autoUpdate\":false,\"keepSubjectSize\":true}");
        using(var f=new AppForm()){
            StopTimers(f);f.Show();Pump(60);
            Check(Field(f,"currentTier").ToString()=="basic"&&((StudioButton)Find(f,"tierBasic")).Selected&&!Find(f,"tierPanel").Visible,"Preferensi tidak valid jatuh ke Dasar saat mulai");
            f.Close();
        }
        File.WriteAllText(path,"{\"autoUpdate\":true,\"keepSubjectSize\":false}");
        using(var f=new AppForm()){
            StopTimers(f);f.Show();Pump(60);
            var tr=(Controller)Field(f,"tr");
            Check(Field(f,"currentTier").ToString()=="basic"&&!Find(f,"tierPanel").Visible&&((StudioButton)Find(f,"autoUpdate")).Checked&&!((StudioButton)Find(f,"keepSize")).Checked&&!tr.KeepSubjectSize,"Migrasi file v0.8.4 saat mulai: Dasar + autoUpdate + ukuran mati");
            f.Close();
        }
        File.Delete(path);
    }
    static void TestModesAndContinuity(string dir){
        Section("Tiga mode nyata, kontinuitas target, tanpa menyentuh OBS");
        string path=Path.Combine(dir,"settings-modes.json");
        AppSettings.OverridePath=path;
        if(File.Exists(path))File.Delete(path);
        AutoStart.OverrideKeyPath="Software\\AB-Track-QA\\tier-"+System.Diagnostics.Process.GetCurrentProcess().Id;
        try {
            using(var f=new AppForm()){
                StopTimers(f);f.Show();Pump(100);
                Check(Field(f,"currentTier").ToString()=="basic"&&((StudioButton)Find(f,"tierBasic")).Selected&&!Find(f,"tierPanel").Visible,"Dasar adalah mode awal");
                Check(Find(f,"preview").Height>=245&&Find(f,"keepSize").Visible&&Find(f,"tierBasic").Visible&&Find(f,"tierAdvanced").Visible&&Find(f,"tierExpert").Visible,"Layar Dasar: preview besar, toggle ukuran, selector terlihat");
                LockDemo(f);
                var tr=(Controller)Field(f,"tr");
                var pane=(Preview)Field(f,"pane");
                Check(tr.State=="TRACKING"&&Find(f,"tracking").Text.Contains("TRACKING")&&Find(f,"debugLog")!=null,"Target Demo terkunci di TRACKING");
                Check(Find(f,"debugLog").Text.Contains("Kunci pilihan diterapkan."),"Log diagnostik mencatat kunci nyata");
                var zoom=(TrackBar)Find(f,"zoom");zoom.Value=170;Application.DoEvents();
                Switch(f,"advanced");
                Check(Find(f,"sensitivityValue").Text=="Seimbang 55+"&&Find(f,"motionValue").Text=="30 Hz"&&Find(f,"detail").Text=="320 standar"&&((StudioButton)Find(f,"autoZoom200")).Selected,"Kontrol Lanjutan berisi nilai nyata");
                ((ZoomBar)Find(f,"sensitivity")).Value=2;
                ((ZoomBar)Find(f,"motion")).Value=1;
                ((ComboBox)Find(f,"detail")).SelectedIndex=1;
                Click(f,"autoZoom175");
                Application.DoEvents();
                Check(tr.Sensitivity==2&&f.MotionRate==24&&tr.KeepSizeMaxZoom==1.75,"Tuning Lanjutan terhubung ke tracker");
                Check(Find(f,"sceneTitle").Text.Contains("CunTrack - Frame tetap")&&Find(f,"sceneSub").Text.Contains("Tanpa pindah scene")&&Find(f,"sceneRow").Text.Contains("Scene CunTrack - Frame")&&Find(f,"sceneRow").Text.Contains("Demo offline"),"Info perilaku scene Demo nyata");
                Click(f,"settings");
                ((NumericUpDown)Find(f,"hold")).Value=1.5m;
                Check(tr.HoldSeconds==1.5,"Tahan di Setelan terhubung ke tracker");
                Click(f,"settings");
                var keep=(StudioButton)Find(f,"keepSize");
                Click(f,"keepSize");
                Check(!keep.Checked&&!tr.KeepSubjectSize,"Toggle ukuran mati di workspace");
                Click(f,"keepSize");
                Check(keep.Checked&&tr.KeepSubjectSize,"Toggle ukuran aktif kembali");
                Window view=tr.View,goal=tr.Goal;Rectangle box=tr.Box;string state=tr.State;
                double zoomVal=tr.Zoom,holdVal=tr.HoldSeconds,cap=tr.KeepSizeMaxZoom;int sens=tr.Sensitivity;
                Rectangle paneTrack=pane.Tracking;Bitmap pic=pane.Pic;Window paneView=pane.View;
                Check(zoom.Value==170&&Find(f,"zoomText").Text=="1.70×"&&tr.Zoom==1.7,"Zoom operator 1.70 sebelum pindah mode");
                foreach(string tier in new[]{"basic","expert","advanced","expert","basic","advanced"}){
                    Switch(f,tier);
                    Check(tr.View.X==view.X&&tr.View.Y==view.Y&&tr.View.Z==view.Z&&tr.Goal.X==goal.X&&tr.Goal.Y==goal.Y&&tr.Goal.Z==goal.Z&&tr.Box==box&&tr.State==state,"Pindah ke "+TierName(tier)+" tidak mengubah target/framing");
                    Check(tr.Zoom==zoomVal&&tr.HoldSeconds==holdVal&&tr.KeepSizeMaxZoom==cap&&tr.Sensitivity==sens&&tr.KeepSubjectSize&&zoom.Value==170&&Find(f,"zoomText").Text=="1.70×"&&((NumericUpDown)Find(f,"hold")).Value==1.5m,"Pindah ke "+TierName(tier)+" tidak mereset zoom/tahan/setelan");
                    Check(ReferenceEquals(pic,pane.Pic)&&pane.Tracking==paneTrack&&pane.View.X==paneView.X&&pane.View.Z==paneView.Z,"Preview dan target sama di "+TierName(tier));
                    Check(((ZoomBar)Find(f,"sensitivity")).Value==2&&((ZoomBar)Find(f,"motion")).Value==1&&((ComboBox)Find(f,"detail")).SelectedIndex==1&&((StudioButton)Find(f,"autoZoom175")).Selected,"Nilai kontrol Lanjutan tidak berubah di "+TierName(tier));
                    Check(Find(f,"lock").Visible&&Find(f,"pause").Visible&&Find(f,"wide").Visible&&Find(f,"zoom").Visible,"Kontrol vital terlihat di "+TierName(tier));
                    if(tier=="expert"){
                        var log=(TextBox)Find(f,"debugLog");
                        Check(log.ReadOnly&&log.Multiline&&log.ScrollBars==ScrollBars.Vertical,"Log diagnostik read-only dan bisa digulir");
                        Check(log.Text.Contains("Mode tampilan: Ahli")&&log.Text.Contains("TRACKING"),"Log berisi aktivitas nyata");
                        Check(Find(f,"diagLive").Text=="TRACKING"&&Find(f,"diagState").Text=="TRACKING"&&Find(f,"diagCocok").Text.Contains("%")&&Find(f,"diagAlt").Text.Contains("%")&&Find(f,"diagBagian").Text.Contains("/ 3")&&Find(f,"diagBox").Text.Contains("×")&&Find(f,"diagView").Text.Contains("×")&&Find(f,"diagGoal").Text.Contains("×"),"Diagnosa Ahli menampilkan state, skor, box, view, goal");
                        Click(f,"expertExpand");
                        Check(Find(f,"detail").Visible&&Find(f,"detail").Parent.Name=="tierPanel"&&Find(f,"keepSize").Visible&&Find(f,"keepSize").Parent.Name=="tierPanel"&&Find(f,"tierPanel").Height>=500,"Rincian Ahli terbuka berisi detail dan ukuran");
                        Check(Find(f,"detail").Text=="480 detail"&&((StudioButton)Find(f,"keepSize")).Checked,"Rincian Ahli mempertahankan nilai nyata");
                        Click(f,"expertExpand");
                        Check(!Find(f,"detail").Visible&&!Find(f,"keepSize").Visible,"Rincian Ahli terlipat kembali");
                    } else {
                        Check(!Find(f,"restore").Visible&&!Find(f,"debugLog").Visible&&!Find(f,"diagState").Visible,"Diagnosa tidak memenuhi layar di "+TierName(tier));
                    }
                    if(tier=="advanced"){
                        Check(Find(f,"sensitivity").Visible&&Find(f,"motion").Visible&&Find(f,"autoZoom150").Visible&&Find(f,"autoZoom175").Visible&&Find(f,"autoZoom200").Visible&&Find(f,"sceneTitle").Visible&&Find(f,"keepSize").Visible,"Panel Lanjutan tampil di workspace");
                        Check(!Find(f,"restore").Visible&&!Find(f,"debugLog").Visible,"Diagnosa ahli tersembunyi di Lanjutan");
                    } else if(tier=="basic"){
                        Check(!Find(f,"tierPanel").Visible&&!Find(f,"sensitivity").Visible&&!Find(f,"autoZoom200").Visible,"Dasar tanpa panel tambahan");
                    }
                }
                var obs=new CountingObs();
                var binding=new CunTrack.Binding(obs,"Synthetic");
                binding.Attach().GetAwaiter().GetResult();
                SetField(f,"bind",binding);SetField(f,"demoMode",false);
                SetField(f,"external","Uji mode: OBS tidak boleh disentuh.");
                Refresh(f);
                obs.Calls=0;
                Check(((StudioButton)Find(f,"obs")).PillTitle=="OBS Terhubung"&&CunTrack.Binding.Scene=="CunTrack - Frame","Konteks OBS lokal dan scene target nyata");
                foreach(string tier in new[]{"basic","advanced","expert","basic","expert","advanced"}){
                    Switch(f,tier);
                    Check(obs.Calls==0&&obs.Writes==0,"Ganti ke "+TierName(tier)+" tidak memanggil/menulis OBS");
                    Check(ReferenceEquals(binding,Field(f,"bind"))&&CunTrack.Binding.Scene=="CunTrack - Frame","Scene dan binding tetap sama di "+TierName(tier));
                    Check(tr.View.X==view.X&&tr.View.Z==view.Z&&tr.Box==box&&ReferenceEquals(pic,pane.Pic),"Target dan preview tetap sama di "+TierName(tier)+" dengan OBS");
                    if(tier=="advanced")Check(Find(f,"sceneRow").Text.Contains("CunTrack - Frame")&&Find(f,"sceneTitle").Text.Contains("CunTrack - Frame tetap"),"Info scene OBS nyata di Lanjutan");
                }
                using(var hidden=Demo.Frame(195,65,false,195)){
                    tr.Tick(new Pixels(hidden),.125);
                    Refresh(f);
                    Check(tr.State=="HOLD"&&Find(f,"tracking").Text.Contains("HOLD"),"Target tertutup masuk HOLD");
                    Window holdView=tr.View;Rectangle holdBox=tr.Box;
                    foreach(string tier in new[]{"expert","basic","advanced"}){
                        Switch(f,tier);
                        Check(tr.State=="HOLD"&&tr.View.X==holdView.X&&tr.View.Z==holdView.Z&&tr.Box==holdBox&&(tier=="basic"||Find(f,"tracking").Visible)&&Find(f,"tracking").Text.Contains("HOLD")&&pane.StatusNote.Length>0,"HOLD tetap utuh setelah pindah ke "+TierName(tier));
                        Check(obs.Calls==0&&obs.Writes==0,"HOLD + pindah "+TierName(tier)+" tidak menyentuh OBS");
                    }
                    for(int i=0;i<20;i++)tr.Tick(new Pixels(hidden),.125);
                    Refresh(f);
                    Check(tr.State=="LOST"&&Find(f,"tracking").Text.Contains("LOST")&&pane.StatusNote.Contains("Kunci pilihan"),"Target hilang masuk LOST dengan petunjuk aman");
                    foreach(string tier in new[]{"basic","expert","advanced"}){
                        Switch(f,tier);
                        Check(tr.State=="LOST"&&Find(f,"tracking").Text.Contains("LOST")&&(tier=="basic"||Find(f,"tracking").Visible)&&pane.StatusNote.Contains("Kunci pilihan"),"LOST dan peringatan tetap terlihat di "+TierName(tier));
                        Check(obs.Calls==0&&obs.Writes==0,"LOST + pindah "+TierName(tier)+" tidak menyentuh OBS");
                    }
                }
                using(var back=Demo.Frame(195,65,true,190)){
                    tr.Tick(new Pixels(back),.125);tr.Tick(new Pixels(back),.125);Refresh(f);
                    Check(tr.State=="TRACKING"&&Find(f,"tracking").Text.Contains("TRACKING"),"Target muncul kembali terkunci ulang");
                    foreach(string tier in new[]{"expert","advanced","basic"}){
                        Switch(f,tier);
                        Check(tr.State=="TRACKING"&&Find(f,"tracking").Text.Contains("TRACKING")&&ReferenceEquals(binding,Field(f,"bind")),"TRACKING tetap utuh setelah pindah ke "+TierName(tier));
                        Check(obs.Calls==0&&obs.Writes==0,"TRACKING + pindah "+TierName(tier)+" tidak menyentuh OBS");
                    }
                }
                Switch(f,"basic");
                zoom.Value=165;Application.DoEvents();
                Click(f,"settings");
                Check(Find(f,"options").Visible&&!Find(f,"tierPanel").Visible,"Setelan terbuka menyembunyikan panel mode sementara");
                ((NumericUpDown)Find(f,"hold")).Value=1.25m;
                Click(f,"tierAdvanced");
                Check(Field(f,"currentTier").ToString()=="advanced"&&Find(f,"options").Visible&&!Find(f,"tierPanel").Visible&&AppSettings.Load().UiTier=="advanced","Ganti mode saat Setelan terbuka tetap aman dan tersimpan");
                Check(obs.Calls==0&&obs.Writes==0,"Ganti mode saat Setelan terbuka tidak menyentuh OBS");
                Click(f,"settings");
                Check(!Find(f,"options").Visible&&Find(f,"tierPanel").Visible&&Find(f,"sensitivity").Visible,"Tutup Setelan menampilkan panel Lanjutan");
                Check(tr.HoldSeconds==1.25&&tr.Zoom==1.65&&((NumericUpDown)Find(f,"hold")).Value==1.25m,"Setelan dan zoom tidak reset setelah drawer ditutup");
                Click(f,"obs");
                Check(Find(f,"network").Visible&&!Find(f,"tierPanel").Visible,"Koneksi OBS terbuka");
                Click(f,"tierExpert");
                Check(Field(f,"currentTier").ToString()=="expert"&&Find(f,"network").Visible&&!Find(f,"tierPanel").Visible,"Ganti ke Ahli saat panel OBS terbuka");
                Click(f,"obs");
                Check(!Find(f,"network").Visible&&Find(f,"tierPanel").Visible&&Find(f,"debugLog").Visible,"Tutup panel OBS menampilkan panel Ahli");
                Check(obs.Calls==0&&obs.Writes==0,"Buka/tutup drawer dan ganti mode tidak menyentuh OBS");
                Switch(f,"advanced");
                Click(f,"autoZoom150");
                Check(tr.KeepSizeMaxZoom==1.5&&obs.Calls==0&&obs.Writes==0,"Batas zoom otomatis 1,50× terhubung ke tracker tanpa OBS");
                Call(f,"Wipe");
                var wiped=(Controller)Field(f,"tr");
                Check(wiped.KeepSizeMaxZoom==1.5&&wiped.Zoom==1.65&&wiped.HoldSeconds==1.25,"Wipe mempertahankan batas zoom dan setelan operator");
                Check(obs.Calls==0&&obs.Writes==0,"Wipe lokal tidak menulis OBS");
                f.Close();
            }
        } finally {
            try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree("Software\\AB-Track-QA\\tier-"+System.Diagnostics.Process.GetCurrentProcess().Id,false);}catch{}
        }
        File.Delete(path);
    }
    static void TestSettingsDrawer(string dir){
        Section("Setelan dan kontrol vital per mode");
        string path=Path.Combine(dir,"settings-drawer.json");
        AppSettings.OverridePath=path;
        if(File.Exists(path))File.Delete(path);
        using(var f=new AppForm()){
            StopTimers(f);f.Show();Pump(80);
            Click(f,"settings");
            Check(Find(f,"options").Visible&&Find(f,"tierBasic").Visible&&Find(f,"tierAdvanced").Visible&&Find(f,"tierExpert").Visible,"Selector tetap terlihat saat Setelan terbuka");
            foreach(string id in new[]{"hold","holdSlider","autoStart","autoUpdate","checkUpdate","updateStatus","detail","about"})Check(Find(f,id).Visible,"Setelan berisi "+id);
            foreach(string id in new[]{"sensitivity","motion","autoZoom150","autoZoom175","autoZoom200","restore","debugLog","diagState","expertExpand","sceneTitle"})Check(!Find(f,id).Visible,"Panel teknis tersembunyi di Setelan: "+id);
            Check(!Find(f,"tierPanel").Visible&&Find(f,"keepSize").Visible,"Panel mode tersembunyi sementara, toggle ukuran tetap di workspace");
            Check(Find(f,"updateStatus").Text.Contains("Terpasang AB Track "+AppInfo.Version),"Status versi terpasang tampil");
            CheckTabStops(f,"Setelan terbuka");
            Check(((StudioButton)Find(f,"autoStart")).TabStop&&((StudioButton)Find(f,"autoUpdate")).TabStop&&((NumericUpDown)Find(f,"hold")).TabStop&&((TrackBar)Find(f,"holdSlider")).TabStop&&((Button)Find(f,"checkUpdate")).TabStop&&((Button)Find(f,"about")).TabStop,"Kontrol Setelan terlihat masuk tab order");
            Click(f,"settings");
            Check(!Find(f,"options").Visible,"Setelan tertutup kembali");
            CheckTabStops(f,"Setelan tertutup");
            Check(!Find(f,"hold").TabStop&&!Find(f,"holdSlider").TabStop&&!Find(f,"autoStart").TabStop&&!Find(f,"autoUpdate").TabStop&&!Find(f,"checkUpdate").TabStop&&!Find(f,"detail").TabStop,"Kontrol Setelan tersembunyi keluar dari tab order");
            Click(f,"obs");
            Check(Find(f,"network").Visible&&!Find(f,"tierPanel").Visible,"Panel OBS terbuka");
            CheckTabStops(f,"OBS terbuka");
            Check(((NumericUpDown)Find(f,"port")).TabStop&&((TextBox)Find(f,"password")).TabStop&&((Button)Find(f,"connect")).TabStop&&((Button)Find(f,"demo")).TabStop,"Kontrol OBS terlihat masuk tab order");
            Click(f,"obs");
            Check(!Find(f,"network").Visible,"Panel OBS tertutup");
            CheckTabStops(f,"OBS tertutup");
            Check(!Find(f,"port").TabStop&&!Find(f,"password").TabStop&&!Find(f,"connect").TabStop&&!Find(f,"demo").TabStop&&!Find(f,"disconnect").TabStop,"Kontrol OBS tersembunyi keluar dari tab order");
            Click(f,"tierAdvanced");
            Check(Find(f,"sensitivity").TabStop&&Find(f,"motion").TabStop&&Find(f,"autoZoom150").TabStop&&Find(f,"autoZoom200").TabStop&&Find(f,"keepSize").TabStop&&!Find(f,"restore").TabStop&&!Find(f,"debugLog").TabStop&&!Find(f,"detail").TabStop,"Tab order Lanjutan hanya kontrol terlihat");
            Click(f,"tierExpert");
            Check(Find(f,"restore").TabStop&&Find(f,"debugLog").TabStop&&Find(f,"expertExpand").TabStop&&!Find(f,"sensitivity").TabStop&&!Find(f,"motion").TabStop&&!Find(f,"detail").TabStop&&!Find(f,"autoZoom200").TabStop&&!Find(f,"keepSize").TabStop,"Tab order Ahli hanya kontrol terlihat");
            Click(f,"expertExpand");
            Check(Find(f,"detail").TabStop&&Find(f,"keepSize").TabStop,"Rincian Ahli membuka tab detail dan ukuran");
            Click(f,"expertExpand");
            Check(!Find(f,"detail").TabStop&&!Find(f,"keepSize").TabStop,"Rincian Ahli menutup tab detail dan ukuran");
            Click(f,"tierBasic");
            Check(!Find(f,"sensitivity").TabStop&&!Find(f,"restore").TabStop&&!Find(f,"debugLog").TabStop&&Find(f,"keepSize").TabStop,"Tab order Dasar hanya kontrol terlihat");
            f.Close();
        }
        File.Delete(path);
    }
    static void TestKeyboard(string dir){
        Section("Keyboard: panah, Spasi, Enter, fokus, dan Tab");
        string path=Path.Combine(dir,"settings-keyboard.json");
        AppSettings.OverridePath=path;
        if(File.Exists(path))File.Delete(path);
        using(var f=new AppForm()){
            StopTimers(f);f.Show();Pump(80);
            var key=typeof(Form).GetMethod("OnKeyDown",Private);
            var tr=(Controller)Field(f,"tr");
            var basic=(StudioButton)Find(f,"tierBasic");
            var adv=(StudioButton)Find(f,"tierAdvanced");
            var exp=(StudioButton)Find(f,"tierExpert");
            basic.Focus();Application.DoEvents();
            if(f.ActiveControl!=basic)f.ActiveControl=basic;
            Check(f.ActiveControl==basic,"Fokus awal pada tombol Dasar");
            var e=new KeyEventArgs(Keys.Right);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Field(f,"currentTier").ToString()=="advanced"&&f.ActiveControl==adv&&adv.Selected,"Panah kanan dari Dasar ke Lanjutan dan fokus pindah");
            e=new KeyEventArgs(Keys.Right);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Field(f,"currentTier").ToString()=="expert"&&f.ActiveControl==exp&&exp.Selected,"Panah kanan dari Lanjutan ke Ahli dan fokus pindah");
            e=new KeyEventArgs(Keys.Right);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Field(f,"currentTier").ToString()=="basic"&&f.ActiveControl==basic&&basic.Selected,"Panah kanan dari Ahli kembali ke Dasar");
            e=new KeyEventArgs(Keys.Left);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Field(f,"currentTier").ToString()=="expert"&&f.ActiveControl==exp&&exp.Selected,"Panah kiri dari Dasar ke Ahli");
            e=new KeyEventArgs(Keys.Left);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Field(f,"currentTier").ToString()=="advanced"&&f.ActiveControl==adv&&adv.Selected,"Panah kiri dari Ahli ke Lanjutan");
            e=new KeyEventArgs(Keys.Left);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Field(f,"currentTier").ToString()=="basic"&&f.ActiveControl==basic&&basic.Selected,"Panah kiri dari Lanjutan ke Dasar");
            tr.State="TRACKING";
            adv.Focus();Application.DoEvents();if(f.ActiveControl!=adv)f.ActiveControl=adv;
            SendMessage(adv.Handle,0x100,new IntPtr((int)Keys.Space),IntPtr.Zero);
            SendMessage(adv.Handle,0x101,new IntPtr((int)Keys.Space),IntPtr.Zero);
            Application.DoEvents();
            Check(Field(f,"currentTier").ToString()=="advanced"&&adv.Selected,"Spasi pada tombol mode mengklik tombol, bukan Pause");
            Check(tr.State=="TRACKING","Spasi pada tombol mode tidak menahan frame");
            exp.Focus();Application.DoEvents();if(f.ActiveControl!=exp)f.ActiveControl=exp;
            e=new KeyEventArgs(Keys.Enter);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Field(f,"currentTier").ToString()=="expert"&&tr.State=="TRACKING","Enter pada tombol mode mengaktifkan tombol tanpa Pause");
            var pause=(StudioButton)Find(f,"pause");pause.Focus();Application.DoEvents();if(f.ActiveControl!=pause)f.ActiveControl=pause;
            e=new KeyEventArgs(Keys.Enter);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Find(f,"tracking").Text.Contains("PAUSED"),"Enter pada tombol Tahan menghentikan frame");
            tr.State="TRACKING";Refresh(f);
            var preview=(Preview)Find(f,"preview");preview.Focus();Application.DoEvents();if(f.ActiveControl!=preview)f.ActiveControl=preview;
            e=new KeyEventArgs(Keys.Space);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Find(f,"tracking").Text.Contains("PAUSED"),"Spasi di luar tombol tetap Pause");
            tr.State="TRACKING";Refresh(f);
            e=new KeyEventArgs(Keys.Escape);key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress&&Find(f,"tracking").Text.Contains("PAUSED"),"Esc tetap Pause");
            Click(f,"tierBasic");
            Check(Find(f,"debugLog").Text.Contains("Mode tampilan: Dasar"),"Log mencatat perubahan mode");
            Check(Regex.IsMatch(Find(f,"debugLog").Text,"\\d{2}:\\d{2}:\\d{2}\\.\\d{3}"),"Log memakai cap waktu nyata");
            f.Close();
        }
        File.Delete(path);
    }
    static void TestLayout(string dir){
        Section("Layout responsif 500x580 sampai 1366x768 di tiga mode");
        string path=Path.Combine(dir,"settings-layout.json");
        AppSettings.OverridePath=path;
        if(File.Exists(path))File.Delete(path);
        foreach(var size in new[]{new Size(500,580),new Size(520,600),new Size(720,580),new Size(830,924),new Size(900,650),new Size(1366,768)}){
            using(var f=new AppForm()){
                StopTimers(f);f.Show();Pump(60);
                f.Size=size;Application.DoEvents();Pump(30);
                string tag=size.Width+"x"+size.Height;
                Check(f.ClientSize.Width==size.Width&&f.ClientSize.Height==size.Height,"Ukuran jendela "+tag+" tercapai");
                foreach(string tier in new[]{"basic","advanced","expert"}){
                    Click(f,tier=="advanced"?"tierAdvanced":tier=="expert"?"tierExpert":"tierBasic");
                    Pump(30);
                    CheckLayout(f,tier,tag,false);
                    if(tier=="expert"){
                        Click(f,"expertExpand");
                        CheckLayout(f,tier,tag+" rincian",true);
                        Click(f,"expertExpand");
                    }
                }
                Click(f,"tierBasic");
                Click(f,"settings");
                CheckDrawer(f,"options",tag);
                Click(f,"settings");
                Click(f,"obs");
                CheckDrawer(f,"network",tag);
                Click(f,"obs");
                f.Close();
            }
        }
        using(var f=new AppForm()){
            StopTimers(f);f.Show();Pump(60);
            f.Size=new Size(720,560);Application.DoEvents();
            Check(f.ClientSize.Width==720&&f.ClientSize.Height==580,"Ukuran 720x560 dijepit ke minimum 720x580");
            f.Close();
        }
        File.Delete(path);
    }
    [STAThread] static int Main(){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string dir=Path.Combine(Path.GetTempPath(),"AB-Track-QA-Tier-"+System.Diagnostics.Process.GetCurrentProcess().Id);
        try {
            if(Directory.Exists(dir))Directory.Delete(dir,true);
            Directory.CreateDirectory(dir);
            TestSettingsMigration(dir);
            TestStartupPersistence(dir);
            TestModesAndContinuity(dir);
            TestSettingsDrawer(dir);
            TestKeyboard(dir);
            TestLayout(dir);
            Console.WriteLine(pass+" PASS, "+fail+" FAIL");
            return fail==0?0:1;
        } catch(Exception ex){
            Console.WriteLine("ERROR "+ex);
            return 2;
        } finally {
            try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree("Software\\AB-Track-QA\\tier-"+System.Diagnostics.Process.GetCurrentProcess().Id,false);}catch{}
            try{if(Directory.Exists(dir))Directory.Delete(dir,true);}catch{}
            try{AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null;}catch{}
        }
    }
}
