using System;
using System.Drawing;
using System.Windows.Forms;
using CunTrack;

class UiChecks {
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
    static Control Find(Control root,string name){
        var items=root.Controls.Find(name,true);
        if(items.Length!=1)throw new Exception("Missing "+name+" ("+items.Length+")");
        return items[0];
    }
    static void Check(bool pass,string label){
        if(!pass)throw new Exception(label);
        Console.WriteLine("PASS "+label);
    }
    static void Click(Form f,string name){
        ((Button)Find(f,name)).PerformClick();Application.DoEvents();
    }
    static void Capture(Form f,string name){
        using(var b=new Bitmap(f.ClientSize.Width,f.ClientSize.Height)){
            f.Controls[0].DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
            b.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,name+".png"));
        }
    }
    [STAThread] public static int Main(){
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string qaDir=System.IO.Path.Combine(System.IO.Path.GetTempPath(),"AB-Track-QA-Ui-"+System.Diagnostics.Process.GetCurrentProcess().Id);
        System.IO.Directory.CreateDirectory(qaDir);
        AppSettings.OverridePath=System.IO.Path.Combine(qaDir,"settings.json");
        AutoStart.OverrideKeyPath="Software\\AB-Track-QA\\ui-"+System.Diagnostics.Process.GetCurrentProcess().Id;
        try {
            using(var f=new AppForm()){
                f.Show();Application.DoEvents();
                Navigation(f);ReferenceCheck(f);
                Check(((StudioButton)Find(f,"obs")).PillTitle.Contains("Demo")&&Find(f,"tracking").Text.Contains("PAUSED"),"Status awal");
                Check(((TrackBar)Find(f,"zoom")).Value==150&&Find(f,"zoomText").Text=="1.50×","Zoom 1.50");
                Check(Find(f,"preview").Width==820&&Find(f,"preview").Height==461,"Preview 16:9 820 x 461 pada 900 x 650");
                foreach(var s in new[]{new Size(500,580),new Size(520,600),new Size(720,580),new Size(830,924),new Size(900,650),new Size(1366,768)}) {
                    f.Size=s;Application.DoEvents();BoundsCheck(f);
                    var preview=Find(f,"preview");
                    Check(preview.Width>=280&&preview.Height>=150,"Preview responsif "+preview.Size);
                    foreach(var tier in new[]{"tierAdvanced","tierExpert","tierBasic"}) {
                        Click(f,tier);BoundsCheck(f);
                        Check(Find(f,"tierPanel").Visible==(tier!="tierBasic"),"Panel mode "+tier+" di "+s);
                        Check(Find(f,"lock").Visible&&Find(f,"pause").Visible&&Find(f,"wide").Visible&&Find(f,"zoom").Visible&&(tier=="tierExpert"?Find(f,"expertExpand").Visible:Find(f,"keepSize").Visible),"Kontrol vital "+tier+" di "+s);
                    }
                    Click(f,"settings");
                    Check(Find(f,"options").Visible&&Find(f,"hold").Visible&&Find(f,"holdSlider").Visible&&Find(f,"autoStart").Visible&&Find(f,"autoUpdate").Visible&&Find(f,"checkUpdate").Visible&&Find(f,"updateStatus").Visible&&Find(f,"about").Visible&&Find(f,"detail").Visible,"Setelan "+s);
                    Check(Find(f,"lock").Visible&&Find(f,"pause").Visible&&Find(f,"wide").Visible&&Find(f,"zoom").Visible,"Kontrol inti saat Setelan "+s);
                    BoundsCheck(f);Capture(f,"Options"+s.Width);
                    Click(f,"settings");
                    Click(f,"obs");
                    Check(Find(f,"network").Visible&&Find(f,"password").Visible&&((TextBox)Find(f,"password")).UseSystemPasswordChar&&((NumericUpDown)Find(f,"port")).Value==4455&&Find(f,"source").Visible&&Find(f,"connect").Visible&&Find(f,"demo").Visible&&Find(f,"disconnect").Visible,"Koneksi OBS "+s);
                    Check(Find(f,"lock").Visible&&Find(f,"pause").Visible&&Find(f,"wide").Visible&&Find(f,"zoom").Visible,"Kontrol inti saat Koneksi "+s);
                    BoundsCheck(f);Capture(f,"Connect"+s.Width);
                    Click(f,"obs");
                    Check(!Find(f,"network").Visible&&!Find(f,"options").Visible,"Tutup panel "+s);
                }
                f.Size=new Size(500,580);Application.DoEvents();States(f);
                using(var logo=f.Icon.ToBitmap()){
                    Color ink=logo.GetPixel(logo.Width/2,logo.Height/6);
                    Check(f.ShowIcon&&ink.B>122&&ink.B>ink.R+55&&ink.R>ink.G,"Ikon AB Track");
                }
                ChooseCheck(f,true);ChooseCheck(f,false);
                f.Size=new Size(900,650);Application.DoEvents();
                var slider=(TrackBar)Find(f,"zoom");slider.Focus();
                SendMessage(slider.Handle,0x100,new IntPtr(39),IntPtr.Zero);
                SendMessage(slider.Handle,0x101,new IntPtr(39),IntPtr.Zero);
                Application.DoEvents();
                Check(slider.Value==151&&Find(f,"zoomText").Text==1.51.ToString("0.00")+"×","Zoom dengan tombol panah");
                var middle=new IntPtr(slider.Width-4+(slider.Height/2<<16));
                SendMessage(slider.Handle,0x201,new IntPtr(1),middle);
                SendMessage(slider.Handle,0x202,IntPtr.Zero,middle);
                Check(slider.Value==200&&Find(f,"zoomText").Text==2.00.ToString("0.00")+"×","Klik ujung slider Zoom");
                slider.Value=150;
                Click(f,"minimize");
                Check(f.WindowState==FormWindowState.Minimized,"Minimalkan ke taskbar");
                f.WindowState=FormWindowState.Normal;Application.DoEvents();
                Check(!f.IsDisposed&&f.Width>=500&&f.Height>=580,"Pulihkan jendela");
                Click(f,"maximize");
                Check(f.WindowState==FormWindowState.Maximized,"Maksimalkan jendela");
                Click(f,"maximize");Application.DoEvents();
                Check(f.WindowState==FormWindowState.Normal,"Pulihkan dari maksimal");
                Click(f,"close");
                Check(f.IsDisposed,"Tutup dari bilah judul");
            }
            try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree("Software\\AB-Track-QA\\ui-"+System.Diagnostics.Process.GetCurrentProcess().Id,false);}catch{}
            try{System.IO.Directory.Delete(qaDir,true);}catch{}
            AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null;
            return 0;
        } catch(Exception e){
            Console.WriteLine("FAIL "+e);
            try{Microsoft.Win32.Registry.CurrentUser.DeleteSubKeyTree("Software\\AB-Track-QA\\ui-"+System.Diagnostics.Process.GetCurrentProcess().Id,false);}catch{}
            AppSettings.OverridePath=null;AutoStart.OverrideKeyPath=null;
            return 1;
        }
    }
    static void Navigation(Form f){
        Check(f.ClientSize.Width==900&&f.ClientSize.Height==650,"Ukuran awal 900 x 650");
        Check(f.MinimumSize.Width==500&&f.MinimumSize.Height==580,"Ukuran minimum 500 x 580");
        Check(Find(f,"title").Text=="AB Track"&&Find(f,"subtitle").Text=="Studio Kamera","Merek Studio Kamera");
        Check(f.FormBorderStyle==FormBorderStyle.None,"Bilah judul terintegrasi");
        Check(Find(f,"tierBasic").Visible&&Find(f,"tierAdvanced").Visible&&Find(f,"tierExpert").Visible,"Tiga mode tampilan tersedia");
        Check(((StudioButton)Find(f,"tierBasic")).Selected&&!Find(f,"tierPanel").Visible,"Mode Dasar default");
        Check(Find(f,"keepSize").Visible&&Find(f,"keepSize").Parent.Name=="dock","Toggle ukuran di dock Dasar");
        Check(Find(f,"minimize").Visible&&Find(f,"maximize").Visible&&Find(f,"close").Visible,"Kontrol jendela");
        Check(f.Controls.Find("tray",true).Length==0&&f.Controls.Find("trayIcon",true).Length==0,"Tanpa ikon tray");
        Click(f,"settings");
        Check(Find(f,"options").Visible&&!Find(f,"network").Visible,"Setelan terbuka");
        Check(Find(f,"detail").Visible&&Find(f,"hold").Visible&&Find(f,"about").Visible&&Find(f,"optInfo").Text.Contains("15 Hz"),"Isi Setelan");
        Check(!Find(f,"sensitivity").Visible&&!Find(f,"motion").Visible&&!Find(f,"tierPanel").Visible,"Tuning tersembunyi di Setelan");
        Check(Find(f,"keepSize").Visible,"Ukuran tetap tersedia saat Setelan terbuka");
        Click(f,"settings");
        Check(!Find(f,"options").Visible,"Setelan tertutup");
        Click(f,"obs");
        Check(Find(f,"network").Visible&&!Find(f,"options").Visible,"Koneksi OBS terbuka");
        Check(Find(f,"preview").Visible&&Find(f,"preview").Width>=400,"Preview tetap terlihat di samping Koneksi");
        Click(f,"obs");
        Check(!Find(f,"network").Visible,"Koneksi OBS tertutup");
    }
    static void ReferenceCheck(AppForm f){
        Check(!Find(f,"network").Visible&&!Find(f,"options").Visible,"Layar operator tampil saat mulai");
        bool running=System.Diagnostics.Process.GetProcessesByName("obs64").Length+System.Diagnostics.Process.GetProcessesByName("obs32").Length>0;
        var render=typeof(AppForm).GetMethod("RenderPresence",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        Check(render!=null,"Uji indikator tanpa membuka OBS");
        render.Invoke(f,new object[]{true});
        Check(((StudioButton)Find(f,"obs")).PillTitle.Contains("Demo"),"OBS berjalan tanpa menyambung");
        render.Invoke(f,new object[]{running});
        Check(TextRenderer.MeasureText(Find(f,"subtitle").Text,Find(f,"subtitle").Font).Width<=Find(f,"subtitle").Width,"Subjudul utuh");
        Click(f,"tierAdvanced");
        Check(Find(f,"tierPanel").Visible&&Find(f,"sensitivity").Visible&&Find(f,"motion").Visible&&Find(f,"autoZoom150").Visible&&Find(f,"autoZoom175").Visible&&Find(f,"autoZoom200").Visible&&Find(f,"sceneTitle").Visible&&Find(f,"sceneSub").Visible,"Tuning Lanjutan di workspace");
        Check(Find(f,"keepSize").Parent.Name=="tierPanel"&&Find(f,"keepSize").Visible,"Ukuran subjek di panel Lanjutan");
        Check(!Find(f,"detail").Visible&&!Find(f,"restore").Visible&&!Find(f,"debugLog").Visible,"Kontrol mode lain tersembunyi di Lanjutan");
        Check(Find(f,"tracking").Visible&&Find(f,"sceneRow").Visible&&((Preview)Find(f,"preview")).StatusText=="","Baris status Lanjutan");
        Check(((ZoomBar)Find(f,"sensitivity")).Value==1&&Find(f,"sensitivityValue").Text=="Seimbang 55+"&&((ZoomBar)Find(f,"motion")).Value==2&&Find(f,"motionValue").Text=="30 Hz","Nilai tuning Lanjutan");
        Click(f,"autoZoom150");
        Check(((StudioButton)Find(f,"autoZoom150")).Selected&&f.AutoZoomMaxValue==1.5,"Autozoom 1,50x");
        Click(f,"autoZoom175");
        Check(((StudioButton)Find(f,"autoZoom175")).Selected&&f.AutoZoomMaxValue==1.75,"Autozoom 1,75x");
        Click(f,"autoZoom200");
        Check(((StudioButton)Find(f,"autoZoom200")).Selected&&f.AutoZoomMaxValue==2.0,"Autozoom 2,00x");
        Click(f,"tierExpert");
        Check(Find(f,"tierPanel").Visible&&Find(f,"diagState").Visible&&Find(f,"diagView").Visible&&Find(f,"debugLog").Visible&&Find(f,"restore").Visible&&Find(f,"expertExpand").Visible,"Diagnosa Ahli di workspace");
        Check(!Find(f,"sensitivity").Visible&&!Find(f,"autoZoom200").Visible&&!Find(f,"keepSize").Visible,"Rincian lanjutan terlipat");
        Click(f,"expertExpand");
        Check(Find(f,"detail").Visible&&Find(f,"detail").Parent.Name=="tierPanel"&&Find(f,"keepSize").Visible&&Find(f,"keepSize").Parent.Name=="tierPanel"&&Find(f,"tierPanel").Height>=500,"Rincian lanjutan terbuka");
        Click(f,"expertExpand");
        Check(!Find(f,"detail").Visible&&!Find(f,"keepSize").Visible&&Find(f,"tierPanel").Height>=470,"Rincian lanjutan terlipat kembali");
        Click(f,"tierBasic");
        Check(!Find(f,"tierPanel").Visible&&Find(f,"keepSize").Visible&&Find(f,"keepSize").Parent.Name=="dock","Kembali ke Dasar");
        Click(f,"settings");
        Check(Find(f,"optInfo").Text.Contains("15 Hz")&&Find(f,"options").Visible,"Batas analisis 8 Hz di Setelan");
        var zoomLabel=Find(f,"zoomLabel");
        Check(zoomLabel.Width>=TextRenderer.MeasureText(zoomLabel.Text,zoomLabel.Font).Width,"Zoom tampil lengkap");
        Click(f,"settings");
        Click(f,"obs");
        Check(Find(f,"network").Height>=300&&Find(f,"network").Width>=300,"Ruang panel koneksi");
        foreach(string id in new[]{"port","password","demo","disconnect","connect","source","sourceLabel"}) {
            var c=Find(f,id);
            Check(c.Visible&&c.Parent.ClientRectangle.Contains(c.Bounds),"Kontrol "+id);
        }
        Click(f,"obs");
    }
    static void ChooseCheck(AppForm f,bool accept){
        var sources=new System.Collections.Generic.List<Candidate>{
            new Candidate{Name="Kamera utama",Id=1,Kind="dshow_input"},
            new Candidate{Name="Kamera samping "+new string('A',80),Id=2,Kind="dshow_input"}
        };
        Exception error=null;
        f.BeginInvoke(new Action(delegate{
            Form dialog=Application.OpenForms[Application.OpenForms.Count-1];
            try {
                var confirm=(Button)Find(dialog,"choose");
                ListBox list=null;
                foreach(Control child in dialog.Controls)if(child is ListBox)list=(ListBox)child;
                Check(!confirm.Enabled&&list!=null&&list.SelectedIndex==-1,"Tidak memilih kamera otomatis");
                Check(dialog.Width<=520&&list.Left>=12&&list.Height>120,"Dialog ringkas dan daftar terbaca");
                Check(list.HorizontalExtent>list.Width,"Nama panjang dapat digulir");
                list.SelectedIndex=1;
                Check(confirm.Enabled,"Konfirmasi aktif sesudah memilih");
                using(var b=new Bitmap(dialog.Width,dialog.Height)){
                    dialog.DrawToBitmap(b,new Rectangle(Point.Empty,b.Size));
                    b.Save(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Camera.png"));
                }
                ((Button)Find(dialog,accept?"choose":"cancel")).PerformClick();
            } catch(Exception ex){error=ex;if(dialog!=f)dialog.Close();}
        }));
        var result=typeof(AppForm).GetMethod("Choose",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).Invoke(f,new object[]{sources});
        if(error!=null)throw error;
        Check(accept?result==sources[1]:result==null,accept?"Pilih sumber":"Batal");
    }
    static void States(AppForm f){
        const System.Reflection.BindingFlags flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
        var controller=(Controller)typeof(AppForm).GetField("tr",flags).GetValue(f);
        var refresh=typeof(AppForm).GetMethod("RefreshUI",flags);
        var key=typeof(Form).GetMethod("OnKeyDown",flags);
        var state=Find(f,"tracking");
        var preview=(Preview)Find(f,"preview");
        foreach(var s in new[]{"TRACKING","DEGRADED","HOLD","LOST","PAUSED"}) {
            controller.State=s;controller.Score=1;controller.PartsAgreed=2;
            refresh.Invoke(f,null);
            Check(state.Text.Contains(s)&&state.Text.Contains(" · "),state.Text);
            Check(TextRenderer.MeasureText(state.Text,state.Font).Width<=state.Width,"Label status utuh "+s);
            if(s=="LOST")Check(preview.StatusNote.Contains("Kunci pilihan"),"Petunjuk LOST");
            if(s=="DEGRADED")Check(Find(f,"diagBagian").Text.Contains("2 / 3"),"Bagian cocok");
        }
        controller.State="TRACKING";preview.Focus();
        var space=new KeyEventArgs(Keys.Space);key.Invoke(f,new object[]{space});
        Check(space.SuppressKeyPress&&state.Text.Contains("PAUSED"),"Spasi di luar tombol menahan");
        controller.State="TRACKING";Find(f,"wide").Focus();
        var esc=new KeyEventArgs(Keys.Escape);key.Invoke(f,new object[]{esc});
        Check(esc.SuppressKeyPress&&state.Text.Contains("PAUSED"),"Esc menahan");
        Click(f,"tierAdvanced");
        ((ZoomBar)Find(f,"sensitivity")).Value=2;((ZoomBar)Find(f,"motion")).Value=1;
        Check(controller.Sensitivity==2&&f.MotionRate==24&&Find(f,"sensitivityValue").Text=="Toleran 50+"&&Find(f,"motionValue").Text=="24 Hz","Tuning Lanjutan mengubah parameter");
        Click(f,"settings");
        ((NumericUpDown)Find(f,"hold")).Value=2;
        Check(controller.HoldSeconds==2,"Tahan di Setelan mengubah parameter");
        ((TrackBar)Find(f,"holdSlider")).Value=750;
        Check(((NumericUpDown)Find(f,"hold")).Value==7.5m&&Math.Abs(controller.HoldSeconds-7.5)<.001,"Slider Tahan sinkron dengan nilai");
        ((NumericUpDown)Find(f,"hold")).Value=2.4m;
        Click(f,"tierBasic");
        var keep=(StudioButton)Find(f,"keepSize");
        bool before=keep.Checked;
        Click(f,"keepSize");
        Check(keep.Checked!=before&&controller.KeepSubjectSize==keep.Checked,"Toggle ukuran di Setelan terhubung");
        Click(f,"keepSize");
        Click(f,"settings");
        Click(f,"tierBasic");
        Click(f,"obs");
        Check(!Find(f,"disconnect").Enabled&&!Find(f,"restore").Enabled,"Putus dan Transform awal nonaktif saat demo");
        Click(f,"demo");
        Check(((StudioButton)Find(f,"obs")).PillTitle.Contains("Demo")&&!Find(f,"network").Visible,"Demo kembali ke preview");
    }
    static void BoundsCheck(Form f){
        var shell=f.Controls[0];
        var rect=new Rectangle(Point.Empty,shell.ClientSize);
        var all=new System.Collections.Generic.List<Control>();
        Collect(shell,all);
        foreach(var c in all) {
            if(!c.Visible)continue;
            var r=shell.RectangleToClient(c.Parent.RectangleToScreen(c.Bounds));
            if(r.Width<1||r.Height<1||!rect.Contains(r))throw new Exception("Di luar jendela: "+c.Name+" "+r+" form "+rect);
        }
        foreach(Control parent in new Control[]{shell,Find(f,"dock"),Find(f,"tierPanel"),Find(f,"options"),Find(f,"network")}) {
            if(!parent.Visible)continue;
            var kids=new System.Collections.Generic.List<Control>();
            foreach(Control c in parent.Controls)if(c.Visible&&c.Width>0&&c.Height>0)kids.Add(c);
            for(int i=0;i<kids.Count;i++)for(int j=i+1;j<kids.Count;j++) {
                var a=kids[i].Bounds;var b=kids[j].Bounds;
                if(a.IntersectsWith(b)&&Rectangle.Intersect(a,b).Width>0&&Rectangle.Intersect(a,b).Height>0)
                    throw new Exception("Tumpang tindih "+kids[i].Name+" & "+kids[j].Name+" di "+parent.Name+" "+Rectangle.Intersect(a,b));
            }
        }
        foreach(var c in all) {
            if(!c.Visible||!(c is Label)||c is BadgeLabel)continue;
            var text=((Label)c).Text;
            if(String.IsNullOrEmpty(text)||text.Contains("\n"))continue;
            int need=TextRenderer.MeasureText(text,c.Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width;
            if(need>c.Width+1)throw new Exception("Teks terpotong: "+c.Name+" perlu "+need+" lebar "+c.Width+" ["+text+"]");
        }
    }
    static void Collect(Control root,System.Collections.Generic.List<Control> all){
        foreach(Control c in root.Controls){all.Add(c);Collect(c,all);}
    }
}
