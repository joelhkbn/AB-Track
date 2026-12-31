using System;
using System.Drawing;
using System.Windows.Forms;
using CunTrack;

class UiChecks {
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
    static Control Find(Control root, string name) {
        var items = root.Controls.Find(name, true);
        if (items.Length != 1) throw new Exception("Missing " + name);
        return items[0];
    }
    static void Check(bool pass, string label) {
        if (!pass) throw new Exception(label);
        Console.WriteLine("PASS " + label);
    }
    static void Toggle(Form f,string name) {
        ((Button)Find(f,name)).PerformClick();
        Application.DoEvents();
        BoundsCheck(f);
    }
    static void Capture(Form f, string name) {
        using(var b=new Bitmap(f.ClientSize.Width,f.ClientSize.Height)) {
            f.Controls[0].DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
            b.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));
        }
    }
    [STAThread] public static int Main() {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string qaDir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"AB-Track-QA-Ui-"+System.Diagnostics.Process.GetCurrentProcess().Id);
        System.IO.Directory.CreateDirectory(qaDir);
        AppSettings.OverridePath=System.IO.Path.Combine(qaDir,"settings.json");
        AutoStart.OverrideKeyPath="Software\\AB-Track-QA\\ui-"+System.Diagnostics.Process.GetCurrentProcess().Id;
        try {
            using (var f = new AppForm()) {
                f.Show(); Application.DoEvents(); Navigation(f); ReferenceCheck(f);
                Check(Find(f,"connection").Text.Contains("DEMO") && Find(f,"tracking").Text.Contains("PAUSED"),"Status awal");
                Check(((TrackBar)Find(f,"zoom")).Value==150,"Zoom 1.50");
                foreach(var s in new[]{new Size(520,600),new Size(920,700),new Size(720,560),new Size(830,924)}) {
                    f.Size=s; Application.DoEvents();
                    BoundsCheck(f);
                    var preview=Find(f,"preview");
                    Check(preview.Width>=430 && preview.Height>=245,"Preview "+preview.Size);
                    Capture(f,"Home"+s.Width);
                    Toggle(f,"settings");
                    Check(Find(f,"options").Visible && Find(f,"keepSize").Visible && Find(f,"autoStart").Visible && Find(f,"autoUpdate").Visible && Find(f,"checkUpdate").Visible && !Find(f,"motion").Visible && !Find(f,"sensitivity").Visible && !Find(f,"detail").Visible && !Find(f,"autoZoomMax").Visible && ((NumericUpDown)Find(f,"hold")).Value==2.4m,"Setelan");
                    Capture(f,"Options"+s.Width);
                    Toggle(f,"settings");
                    Toggle(f,"tierAdvanced");
                    Check(Find(f,"tierPanel").Visible && Find(f,"motion").Visible && Find(f,"motion").Text=="30 Hz" && Find(f,"sensitivity").Text=="Seimbang 55+" && Find(f,"detail").Text=="320 standar" && Find(f,"autoZoomMax").Visible && Find(f,"sceneInfo").Visible && !Find(f,"restore").Visible,"Lanjutan");
                    Capture(f,"Advanced"+s.Width);
                    Toggle(f,"tierExpert");
                    Check(Find(f,"tierPanel").Visible && Find(f,"restore").Visible && Find(f,"debugLog").Visible && Find(f,"diagState").Visible && Find(f,"diagConfig").Visible && !Find(f,"motion").Visible,"Ahli");
                    Capture(f,"Expert"+s.Width);
                    Toggle(f,"tierBasic");
                    Check(!Find(f,"tierPanel").Visible,"Dasar kembali tanpa panel tambahan");
                    Toggle(f,"obs");
                    Check(!Find(f,"options").Visible && Find(f,"password").Visible
                        && ((TextBox)Find(f,"password")).UseSystemPasswordChar
                        && ((NumericUpDown)Find(f,"port")).Value==4455 && !Find(f,"detail").Visible,"Koneksi OBS");
                    Capture(f,"Connect"+s.Width);
                    Toggle(f,"obs");
                    Check(!Find(f,"password").Visible,"Tutup koneksi");
                }
                f.Size=new Size(500,580); States(f);
                using(var logo=f.Icon.ToBitmap()) {
                    Color ink=logo.GetPixel(logo.Width/2,logo.Height/6);
                    Check(f.ShowIcon && ink.B>122 && ink.B>ink.R+55 && ink.R>ink.G,"Ikon AB Track");
                }
                ChooseCheck(f,true);
                ChooseCheck(f,false);
                f.Size=new Size(520,600);
                var slider=(TrackBar)Find(f,"zoom");
                slider.Focus();
                SendMessage(slider.Handle,0x100,new IntPtr(39),IntPtr.Zero);
                SendMessage(slider.Handle,0x101,new IntPtr(39),IntPtr.Zero);
                Application.DoEvents();
                Check(slider.Value==151 && Find(f,"zoomText").Text==1.51.ToString("0.00")+"×","Zoom dengan tombol panah");
                var middle=new IntPtr(slider.Width-4+(slider.Height/2<<16));
                SendMessage(slider.Handle,0x201,new IntPtr(1),middle);
                SendMessage(slider.Handle,0x202,IntPtr.Zero,middle);
                Check(slider.Value==200 && Find(f,"zoomText").Text==2.00.ToString("0.00")+"×","Klik ujung slider Zoom");
                slider.Value=150;
                ((Button)Find(f,"minimize")).PerformClick(); Application.DoEvents();
                Check(f.WindowState==FormWindowState.Minimized,"Minimalkan");
                f.WindowState=FormWindowState.Normal; Application.DoEvents();
                Check(f.Width==520 && f.Height==600 && !f.IsDisposed,"Pulihkan jendela");
                ((Button)Find(f,"close")).PerformClick(); Application.DoEvents();
                Check(f.IsDisposed,"Tutup dari bilah judul");
            }
            try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree("Software\\AB-Track-QA\\ui-"+System.Diagnostics.Process.GetCurrentProcess().Id,false);}catch{}
            try{System.IO.Directory.Delete(qaDir,true);}catch{}
            AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null;
            return 0;
        } catch(Exception e) { Console.WriteLine("FAIL "+e); try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree("Software\\AB-Track-QA\\ui-"+System.Diagnostics.Process.GetCurrentProcess().Id,false);}catch{} AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null; return 1; }
    }
    static void Navigation(Form f) {
        Check(f.ClientSize.Width==520 && f.ClientSize.Height==600,"Ukuran awal 520 x 600");
        Check(Find(f,"hero").Text=="Tracking Kamera","Tracking Kamera");
        Check(Find(f,"sideAbout").Text=="Tentang" && Find(f,"minimize").Visible && Find(f,"close").Visible,"Navigasi dan kontrol jendela");
        Check(f.FormBorderStyle==FormBorderStyle.None,"Bilah judul terintegrasi");
        Toggle(f,"sideSettings");
        Check(Find(f,"options").Visible && !Find(f,"network").Visible,"Setting");
        Toggle(f,"sideObs");
        Check(Find(f,"network").Visible,"OBS");
        Toggle(f,"sideHome");
        Check(!Find(f,"options").Visible && !Find(f,"network").Visible,"Tracking memperbesar preview");
        Toggle(f,"sideObs");
        Check(Find(f,"network").Visible && Find(f,"connection").Text.Contains("DEMO"),"Navigasi tidak menyambungkan OBS");
    }

    static void ReferenceCheck(AppForm f) {
        if(Find(f,"network").Visible) Toggle(f,"obs");
        if(Find(f,"options").Visible) Toggle(f,"settings");
        Check(!Find(f,"network").Visible && !Find(f,"options").Visible && Find(f,"preview").Height>=245,"Layar operator tampil saat mulai");
        bool running=System.Diagnostics.Process.GetProcessesByName("obs64").Length+System.Diagnostics.Process.GetProcessesByName("obs32").Length>0;
        Check(Find(f,"detection").Text==(running?"OBS Terdeteksi":"OBS tidak aktif"),"Indikator OBS lokal sesuai proses");
        Check(Find(f,"subtitle").Text=="Camera Tracking untuk OBS","Subjudul sesuai referensi");
        var indicator=Find(f,"detection");
        var render=typeof(AppForm).GetMethod("RenderPresence",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        Check(render!=null,"Uji indikator tanpa membuka OBS");
        render.Invoke(f,new object[]{true});
        Check(indicator.Text=="OBS Terdeteksi" && indicator.ForeColor.G>indicator.ForeColor.R && Find(f,"connection").Text.Contains("DEMO"),"OBS berjalan tanpa menyambung");
        Check(TextRenderer.MeasureText(indicator.Text,indicator.Font).Width+indicator.Padding.Horizontal<=indicator.Width,"Teks hijau utuh");
        render.Invoke(f,new object[]{running});
        var sub=Find(f,"subtitle");
        Check(TextRenderer.MeasureText(sub.Text,sub.Font).Width<=sub.Width,"Subjudul utuh");
        Check(Find(f,"obs").Text=="Koneksi OBS","Koneksi OBS");
        Check(Find(f,"tierBasic").Visible && Find(f,"tierAdvanced").Visible && Find(f,"tierExpert").Visible,"Tiga mode tampilan tersedia");
        Check(((StudioButton)Find(f,"tierBasic")).Selected && !Find(f,"tierPanel").Visible,"Mode Dasar default");
        Toggle(f,"tierAdvanced");
        Check(Find(f,"detailLabel").Text=="Detail tracking" && Find(f,"detail").Visible && Find(f,"autoZoomMax").Visible && Find(f,"sceneInfo").Visible,"Tuning Lanjutan di workspace");
        Toggle(f,"tierExpert");
        Check(Find(f,"diagState").Visible && Find(f,"debugLog").Visible && Find(f,"restore").Visible,"Diagnosa Ahli di workspace");
        Toggle(f,"tierBasic");
        Check(!Find(f,"tierPanel").Visible && Find(f,"keepSize").Visible && !Find(f,"options").Visible,"Kembali ke Dasar");
        Check(Find(f,"analysis").Text.Contains("8 Hz"),"Batas analisis di baris status");
        if(!Find(f,"network").Visible) Toggle(f,"obs");
        Check(Find(f,"preview").Height>=124 && Find(f,"preview").Width>=430,"Preview pada panel terbuka");
        var zoomLabel=Find(f,"zoomLabel");
        Check(zoomLabel.Width>=TextRenderer.MeasureText(zoomLabel.Text,zoomLabel.Font).Width,"Zoom tampil lengkap");
        Check(Find(f,"network").Height>=102,"Ruang panel koneksi");
        foreach(string id in new[]{"port","password","demo","disconnect","connect","source","sourceLabel"}) {
            var c=Find(f,id);
            Check(c.Visible && c.Parent.ClientRectangle.Contains(c.Bounds),"Kontrol "+id);
        }
        Toggle(f,"obs");
    }

    static void ChooseCheck(AppForm f, bool accept) {
        var sources=new System.Collections.Generic.List<Candidate>{
            new Candidate{Name="Kamera utama",Id=1,Kind="dshow_input"},
            new Candidate{Name="Kamera samping "+new string('A',80),Id=2,Kind="dshow_input"}
        };
        Exception error=null;
        f.BeginInvoke(new Action(delegate {
            Form dialog=Application.OpenForms[Application.OpenForms.Count-1];
            try {
                var confirm=(Button)Find(dialog,"choose");
                ListBox list=null;
                foreach(Control child in dialog.Controls) if(child is ListBox) list=(ListBox)child;
                Check(!confirm.Enabled && list!=null && list.SelectedIndex==-1,"Tidak memilih kamera otomatis");
                Check(dialog.Width<=520 && list.Left>=12 && list.Height>120,"Dialog ringkas dan daftar terbaca");
                Check(list.HorizontalExtent>list.Width,"Nama panjang dapat digulir");
                list.SelectedIndex=1;
                Check(confirm.Enabled,"Konfirmasi aktif sesudah memilih");
                using(var b=new Bitmap(dialog.Width,dialog.Height)) {
                    dialog.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
                    b.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Camera.png"));
                }
                ((Button)Find(dialog,accept?"choose":"cancel")).PerformClick();
            } catch(Exception ex) { error=ex; if(dialog!=f)dialog.Close(); }
        }));
        var result=typeof(AppForm).GetMethod("Choose",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(f,new object[]{sources});
        if(error!=null)throw error;
        Check(accept ? result==sources[1]:result==null,accept?"Pilih sumber":"Batal");
    }
    static void States(AppForm f) {
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var controller=(Controller)typeof(AppForm).GetField("tr",flags).GetValue(f);
        var refresh=typeof(AppForm).GetMethod("RefreshUI",flags);
        var key=typeof(Form).GetMethod("OnKeyDown",flags);
        var state=Find(f,"tracking");
        var match=Find(f,"match");
        var preview=(Preview)Find(f,"preview");
        foreach(var s in new[]{"TRACKING","DEGRADED","HOLD","LOST","PAUSED"}) {
            controller.State=s;
            controller.Score=1;
            controller.PartsAgreed=2;
            refresh.Invoke(f,null);
            Check(state.Text.Contains(s) && state.Text.Contains(" · "),state.Text);
            Check(TextRenderer.MeasureText(state.Text,state.Font).Width<=state.Width &&
                  TextRenderer.MeasureText(match.Text,match.Font).Width<=match.Width,"Label utuh "+s);
            if(s=="LOST") Check(Find(f,"message").Text.Contains("Kunci pilihan"),"Petunjuk LOST");
            if(s=="DEGRADED") Check(match.Text.Contains("2/3"),"Bagian cocok");
        }
        foreach(Keys k in new[]{Keys.Space,Keys.Escape}) {
            controller.State="TRACKING";
            Find(f,"wide").Focus();
            var e=new KeyEventArgs(k);
            key.Invoke(f,new object[]{e});
            Check(e.SuppressKeyPress && state.Text.Contains("PAUSED"),"Tahan "+k);
        }
        var slider=(TrackBar)Find(f,"zoom");
        slider.Value=170;
        Check(controller.Zoom==1.7 && Find(f,"zoomText").Text==1.7.ToString("0.00")+"×","Zoom 1.70");
        slider.Value=150;
        Toggle(f,"tierAdvanced");
        ((ComboBox)Find(f,"motion")).SelectedIndex=1;
        ((ComboBox)Find(f,"sensitivity")).SelectedIndex=2;
        Check(controller.Sensitivity==2 && f.MotionRate==24,"Tuning Lanjutan mengubah parameter");
        Toggle(f,"sideSettings");
        ((NumericUpDown)Find(f,"hold")).Value=2;
        Check(controller.HoldSeconds==2,"Tahan di Setelan mengubah parameter");
        Toggle(f,"settings");
        Toggle(f,"tierBasic");
        ((Button)Find(f,"obs")).PerformClick();
        Toggle(f,"settings");
        ((Button)Find(f,"obs")).PerformClick();
        Check(!Find(f,"disconnect").Enabled && !Find(f,"restore").Enabled,"Putus dan Transform awal nonaktif saat demo");
        ((Button)Find(f,"demo")).PerformClick();
        Check(Find(f,"connection").Text.Contains("DEMO") && !Find(f,"network").Visible,"Demo kembali ke preview");
    }
    static void BoundsCheck(Form f) {
        var rects = new System.Collections.Generic.List<Rectangle>();
        foreach(string id in new[]{"preview","lock","pause","wide","zoom","zoomText","keepSize","tierBasic","tierAdvanced","tierExpert","settings","obs","connection","tracking"}) {
            Control c=Find(f,id);
            Rectangle r=f.RectangleToClient(c.Parent.RectangleToScreen(c.Bounds));
            if (!c.Visible || r.Width<1 || r.Height<1 || !f.ClientRectangle.Contains(r))
                throw new Exception("Outside "+id+" "+r);
            foreach (Rectangle old in rects)
                if (r.IntersectsWith(old)) throw new Exception("Overlap "+id+" "+r+" "+old);
            rects.Add(r);
        }
    }
}










