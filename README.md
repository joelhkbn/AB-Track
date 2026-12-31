# AB Track 0.8.10

> **Kandidat lokal 0.8.10 (belum dipublikasikan).** Patch UI saja: mode gelap opsional (default Light, tersimpan), tema charcoal/purple kontras tinggi di semua mode, drawer, dan dialog; outline target aktual putus-putus di Preview operator. Tracking.cs dan hasil v2b v0.8.9 tidak diubah. Full QA dilewati sesuai arahan Joel; verifikasi v0.8.9 memakai uji offline sintetis v2b (bukan footage asli/kamera live). Gunakan setelah ibadah, uji di gladi, dan jangan berpindah scene atau mengubah transform OBS saat tracking aktif. Ini bukan rilis stabil dan tidak dipromosikan sebagai pembaruan otomatis; rilis stabil terakhir tetap v0.8.5.

Perubahan utama 0.8.10:
- **Mode gelap opsional** di drawer **Setelan** (toggle **Mode gelap**), default **Light**, disimpan sebagai `uiTheme` di setelan pengguna. Tema charcoal/purple kontras tinggi mencakup mode Dasar/Lanjutan/Ahli, dock, inspector, drawer Setelan/Koneksi OBS, dialog sumber/pembaruan/Tentang, field, slider, badge, dan log diagnostik. Toggle bisa dijangkau keyboard/Tab; tata letak 900×650 dan 500×580 tetap rapi. Mengganti tema tidak menyentuh target, tracking, framing, OBS, atau startup.
- **Outline target aktual putus-putus** di Preview: hijau LOCK/TRACKING, kuning DEGRADED, kuning kotak terakhir andal HOLD, tersembunyi LOST; berbeda dari bingkai tayang putih dan tidak pernah masuk output OBS.
- Perubahan tracking v0.8.9 tetap: konsensus patch terlihat + mask foreground/torso-core, reidentifikasi visible-part aman dengan cek rival dan dua frame, reentry kembali ke TRACKING.
- Konsensus patch terlihat dan mask foreground/torso-core: bagian tubuh yang masih terlihat memberi bukti identitas saat dada/muka tertutup atau saat mimbar menutupi badan; mimbar/latar tidak boleh menjadi bukti lock.
- Reidentifikasi visible-part saat HOLD/LOST hanya untuk kandidat dengan bukti bagian terlihat kuat, pemeriksaan rival/ambigu, dan konfirmasi dua frame konsisten; kandidat rival tidak dikunci. Reentry kembali ke TRACKING tanpa mengorbankan gate identitas.
- Outline target aktual putus-putus di Preview operator: hijau untuk LOCK/TRACKING, kuning untuk DEGRADED, kuning pada kotak terakhir yang andal saat HOLD, dan tersembunyi saat LOST. Gaya ini berbeda dari bingkai tayang putih putus-putus dan hanya digambar di Preview, tidak pernah masuk output OBS.
- Uji offline sintetis v2b (320×180@8 fps, lock kepala+dada yang sama untuk baseline v0.8.8 dan kandidat v0.8.9): natural_walk 88/88 live (baseline 6/88), zigzag 56/56 live (baseline 1/56), exit_reentry visible HOLD/LOST 5 vs 16 dan pulih ke TRACKING 0,50 dtk (baseline LOST tanpa pulih); wrong absent/other 0. Ini stimulus prosedural sintetis, bukan bukti performa live. Detail di `D:\Codex\Outputs\OBS-CunTrack\0.8.9\StressResults\`.

Kalau WL jalan dari ujung ke ujung panggung, kamu bisa pilih orangnya sekali dan biarkan AB Track menggeser bingkai di OBS. Kamu tetap pegang kendali atas pergantian scene.

| Mode Dasar 900 × 650 | Mode Lanjutan 900 × 650 | Mode Ahli 900 × 650 |
| --- | --- | --- |
| ![Preview 16:9, pil status, dock Kunci pilihan, Tahan, Lebar, Zoom, Pertahankan ukuran subjek](docs/dasar.png) | ![Inspector Tuning Kamera: Kepekaan, Frame / gerak, Batas autozoom, toggle ukuran subjek, perilaku scene](docs/lanjutan.png) | ![Inspector Diagnostik: status langsung, baris nilai, log read-only, Transform awal, Rincian lanjutan](docs/ahli.png) |

## Coba dulu tanpa OBS

1. Ekstrak paket portabel dan buka **AB-Track-0.8.10.exe**. Aplikasi langsung masuk **Demo offline** di layar utama operator. Buka **Setelan** untuk mencoba toggle **Mode gelap** (default Light).
2. Tunggu figur hijau agak jauh dari figur ungu. Tarik kotak rapat dari kepala sampai dada, termasuk selempangnya. Klik **Kunci pilihan**.
3. Perhatikan garis putih putus-putus: itu batas gambar yang akan tayang. Outline target aktual di Preview digambar putus-putus berwarna hijau (LOCK/TRACKING) atau kuning (DEGRADED/HOLD); saat LOST outline disembunyikan. Outline ini hanya penanda Preview, tidak ikut ke output OBS. Geser **Zoom** kalau badan terlalu banyak terpotong. Coba 1,30× kalau mau mimbar ikut masuk.
4. Biarkan figur hijau lewat di belakang mimbar. Saat dia hilang, lihat pil status di Preview (Dasar) atau baris status di bawah Preview (Lanjutan/Ahli). Ketika dia kembali, angka **1/2** berarti aplikasi sudah melihat satu kandidat dan menunggu satu gambar lagi sebelum mengikuti.

**Mau ambil alih?** Klik **Tahan** atau tekan **Spasi** saat AB Track aktif. **Lebar** mengembalikan gambar penuh. Untuk mulai lagi, pilih orangnya lalu klik **Kunci pilihan**.

## Tiga mode tampilan

Header tetap menampilkan merek **AB Track / Studio Kamera**, selector **Dasar / Lanjutan / Ahli**, pil status koneksi (**Demo offline** atau **OBS Terhubung**), tombol setelan (roda gigi), serta kontrol jendela. Semua kontrol native WinForms, bukan gambar.

- **Dasar** — preview 16:9 besar dengan pil status, lalu dock **Kunci pilihan**, **Tahan**, **Lebar**, **Zoom**, dan toggle **Pertahankan ukuran subjek**.
- **Lanjutan** — preview dan dock ringkas di kiri, baris status di bawahnya, inspector **Tuning Kamera** di kanan: **Kepekaan**, **Frame / gerak**, **Batas autozoom** (1,50× / 1,75× / 2,00×), toggle **Pertahankan ukuran subjek**, dan info perilaku scene.
- **Ahli** — inspector **Diagnostik** dengan badge status langsung, baris **Cocok / Alternatif / State / Bagian / Box / View / Goal**, kotak **Log diagnostik** read-only, tombol **Transform awal**, dan **Rincian lanjutan** yang dapat dibuka untuk **Detail tracking** dan toggle ukuran subjek.

Di layar sempit (minimum 500 × 580) header menjadi ringkas, dock menjadi dua baris, dan inspector menyesuaikan tanpa teks terpotong atau tumpang tindih. Mode hanya mengubah tampilan; target, framing, zoom, setelan, dan koneksi OBS tidak berubah saat berpindah mode. Tombol mode bisa dipilih dengan klik, Tab, panah kiri/kanan saat fokus di selector, lalu Spasi/Enter.

Tombol roda gigi membuka drawer **Setelan** (Tahan, Detail tracking, Mulai otomatis, Pembaruan otomatis, Cek pembaruan, Tentang). Pil status koneksi membuka drawer **Koneksi OBS**. Tidak ada ikon tray, minimize-to-tray, atau hotkey tray; tombol minimize hanya meminimalkan ke taskbar seperti biasa.

## Pertahankan ukuran subjek

Toggle **Pertahankan ukuran subjek** tersedia di dock **Dasar**, panel **Lanjutan**, dan **Rincian lanjutan** di **Ahli**, aktif secara bawaan. Ukuran kepala dan dada saat **Kunci pilihan** menjadi acuan:

- Subjek menjauh (tampak mengecil) → zoom in bertahap.
- Subjek mendekat (tampak membesar) → zoom out bertahap.
- Deadzone/histeresis menahan jitter kecil; kecepatan zoom dibatasi; zoom dibatasi **1,10×–2,00×** dan bingkai selalu di dalam batas frame.
- Saat tracking lemah, target tertutup/HOLD, hilang/LOST, atau ada dua orang mirip, ukuran tidak dikejar. LOST tetap memakai perilaku lebar v0.8.3.
- **Tahan**, **Lebar**, **Transform awal**, perubahan **Zoom** operator, dan transform OBS manual selalu menang.
- Satu hasil bingkai dipakai untuk Kamera Penuh dan PiP karena keduanya memakai scene/sumber yang sama; AB Track tidak menyentuh scene lain.
- Batas autozoom dapat dipilih **1,50×**, **1,75×**, atau **2,00×** di panel **Lanjutan**.

Matikan toggle untuk memakai zoom tetap seperti v0.8.3. Pilihan toggle disimpan di `%APPDATA%\AB-Track\settings.json`.

## Auto-start dan pembaruan (opt-in)

Buka **Setelan** (roda gigi) untuk dua toggle aplikasi:

- **Mulai otomatis** — menulis satu nilai `AB-Track` di `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` untuk pengguna Windows ini, tanpa admin. Aplikasi hanya dijalankan saat login dengan `--autostart`; AB Track **tidak** otomatis menyambung ke OBS atau mengambil kendali kamera. Matikan toggle untuk menghapus nilai itu.
- **Pembaruan otomatis** — bawaan nonaktif. Jika diaktifkan, AB Track memeriksa rilis **stabil** resmi `joelhkbn/AB-Track` di GitHub saat mulai dan berkala. Tombol **Cek pembaruan** selalu bisa dipakai manual meski cek otomatis mati.

Alur pembaruan tidak memblokir UI dan tidak mengubah framing saat tracking:

1. Cek menampilkan versi terpasang, versi tersedia, status terbaru/tersedia/offline-gagal.
2. **Unduh pembaruan** mengunduh aset ZIP resmi, memeriksa ukuran, dan memverifikasi **SHA-256** dari digest aset GitHub. Jika digest tidak ada/tidak cocok, pembaruan ditolak dan berkas dihapus. **Batal** menghentikan unduhan dan membersihkan berkas parsial.
3. Isi ZIP divalidasi ketat: hanya nama berkas paket resmi, tanpa path traversal/tautan simbolik/folder/entri berlebih, ukuran dibatasi, versi EXE dan nama produk harus cocok, serta `Mulai-AB-Track.cmd` tidak boleh memuat perintah jaringan.
4. **Pasang pembaruan** meminta konfirmasi pengguna. Pemasangan ditolak selama tracking aktif atau OBS masih tersambung; tekan **Tahan** dan **Putus** dulu. Konfirmasi batal tidak mengubah instalasi.
5. Pemasang adalah salinan EXE AB Track sendiri (bukan perintah dari jaringan): menunggu aplikasi lama berhenti, mencadangkan berkas lama, menyalin berkas baru, dan **rollback** otomatis jika gagal. Setelah sukses, EXE versi lama dihapus, auto-start (jika aktif) diarahkan ke versi baru, dan aplikasi dibuka kembali. Tidak ada perintah dari jaringan yang dijalankan.

## Kalau panggung ramai

| Status | Yang terjadi |
| --- | --- |
| Mengikuti · TRACKING | Bingkai mengikuti WL. Saat WL berputar, lebar kotak bisa ikut menyempit. |
| Sinyal lemah · DEGRADED | Sebagian pola masih cocok. Gerakan lebih hati-hati; ukuran subjek ditahan. |
| Menunggu · HOLD | Bingkai berhenti di posisi terakhir; outline kuning menandai kotak terakhir yang andal. Pelacak mencari pola awal di seluruh gambar. |
| Target hilang · LOST | Bingkai kembali lebar. Pelacak tetap bisa menemukan WL di sisi lain panggung. |
| Dua target mirip | Kunci ulang otomatis diblokir. Tunggu sampai WL terlihat jelas, lalu pilih ulang secara manual. |

Drawer **Setelan** berisi **Tahan (dtk)** (0,75–10 detik, bawaan 2,40), **Detail tracking**, toggle **Mulai otomatis**, **Pembaruan otomatis**, **Cek pembaruan**, status pembaruan, dan **Tentang**. **Kepekaan**, **Frame / gerak**, dan **Batas autozoom** ada di mode **Lanjutan**; **Log diagnostik**, **Transform awal**, dan **Rincian lanjutan** ada di mode **Ahli**.

AB Track mencocokkan warna, bentuk, dan pola pakaian. Dua orang yang tampak identik bisa tertukar, terutama kalau cuma satu yang terlihat. Pantau Preview dan siapkan scene **Wide Manual**. Kalau ragu, tekan **Tahan**.

## Pas gladi dengan OBS

- Pakai satu aplikasi pengontrol kamera saja. Pertahankan nama scene `CunTrack - Frame` dan sumber kamera yang sudah berfungsi.
- Aktifkan WebSocket lokal di OBS. Klik **Koneksi OBS**, masukkan port dan password WebSocket, lalu klik **Hubungkan**. Pilih kamera asli kalau diminta. **OBS Terdeteksi** hanya menandakan OBS sedang berjalan.
- Mulai dengan **320 standar** untuk Preview sampai 960 piksel. Coba **480 detail** untuk Preview sampai 1280 piksel kalau komputer kuat. Resolusi siaran OBS tetap. Pilihan ini ada di **Setelan**.
- Minta WL menoleh, jalan melewati singer, lalu keluar dan masuk dari sisi lain. Cek siapa yang diikuti dan coba ambil alih sebelum siaran.

Panduan lengkap ada di [Baca-Dulu.txt](Baca-Dulu.txt). Lihat juga [istilah proyek](ubiquitous_language.md).

## Build dan tes

Di Windows dengan .NET Framework 4.x, jalankan dari folder source. Tidak perlu NuGet.

```bat
Build.cmd
Build.cmd test
```

Tutup dulu EXE hasil build sebelum kompilasi ulang. Lokasi keluarannya tercetak di terminal, biasanya `bin` atau `D:\Codex\Build\OBS-CunTrack\0.8.10\Release\AnyCPU`. Paket portabel berisi EXE, `Mulai-AB-Track.cmd` dan `Baca-Dulu.txt`.

Tes memakai gambar sintetis, WebSocket simulasi, server HTTP loopback, dan registry uji di bawah `HKCU\Software\AB-Track-QA` (tidak menyentuh startup asli). `RecoveryChecks` menjalankan loop Demo dari EXE pada interval simulasi 125 ms. Di tick 235 WL hilang. Di tick 250 pola awal cocok lagi. Di tick 251 aplikasi kembali mengikuti. Status sebelum konfirmasi tergantung lama kehilangan dan nilai Tahan.

Suite v0.8.5: `UiChecks` 157, `DemoChecks` 10, `WorshipChecks` 79, `RecoveryChecks` 29, `UpdateChecks` 154, `SizeChecks` 32, `TierChecks` 1458, self-test 51 — total 1970 PASS, 0 FAIL; `--quality` 13 skenario sintetis wrong=0. `TierChecks` mencakup 3 mode, persistensi/migrasi `uiTier`, keyboard, tab order, reparenting toggle ukuran, Rincian lanjutan, kontinuitas target/OBS, dan layout 500×580 sampai 1366×768. `UpdateChecks` mencakup auto-start uji, parsing rilis/digest, unduhan SHA-256, cancel/offline, ZIP berbahaya (path traversal, entri tambahan, symlink, versi salah, perintah jaringan), pemasang sukses/rollback, transport HTTP loopback, alur UI manual/otomatis, konfirmasi, dan blokir saat tracking. `SizeChecks` mencakup menjauh/mendekat, jitter, clamp zoom/batas frame, HOLD/LOST, ambigu, override manual, dan konsistensi transform.

Targeted checks v0.8.9 (bukan full QA): `CenterChecks` 21 PASS/0 FAIL, `ReacqChecks` 17 PASS/0 FAIL, `ChestDiag` 55/55 live di semua skenario/kepekaan dengan wrong=0, `MotionDiag` fast/fast_mic/cross/squat 55/55 live dengan wrong=0 dan wrong/vanish aman. Offline v2b stress: baseline v0.8.8 vs kandidat v0.8.9 memakai lock kepala+dada h=65 yang sama (x=140 y=68 w=41 h=65 pada 320×180) dan setelan sama; natural_walk kandidat 88/88 live vs baseline 6/88, zigzag 56/56 live vs 1/56, exit_reentry kandidat 16/32 live (visible HOLD/LOST 5 vs baseline 16), recovery TRACKING 0,50 dtk, final TRACKING, wrong absent=0 dan wrong other=0. Pada zigzag cepat, center error kandidat mean 10,6 px / max 23,5 px karena lag satu frame pada 8 fps; kotak tetap beririsan dengan target dan tidak kehilangan lock. Metrik lengkap, CSV, laporan, dan overlay MP4 ada di `D:\Codex\Outputs\OBS-CunTrack\0.8.9\`.

Batas pengujian: v2b adalah stimulus prosedural sintetis 320×180@8 fps offline, bukan footage asli atau kamera OBS live; belum diuji dengan kamera OBS asli, siaran live, atau laptop pengguna nyata. Auto-update diuji dengan fixture dan loopback (bukan mengunduh rilis produksi sungguhan), serta pemasangan diuji di folder sementara. Uji gladi dengan singer berseragam dan pencahayaan asli tetap perlu. Tampilan identik tunggal masih bisa tertukar. Siapkan Wide Manual.

Untuk kunci ulang, jalur kuat biasa memakai ambang Q dan A minimal 0,86, C minimal 0,84 dan TopTwo minimal 0,88. Ketiga bagian harus kuat, dengan pengecualian sempit untuk bagian bawah yang tertutup mimbar saat kepala dan baju atas masih sangat cocok. Jalur visible-part v0.8.9 hanya dipakai bila konsensus bagian terlihat kuat (vs minimal 1,45, minimal 3 region, Head minimal 0,78, ColorHead minimal 0,88, ColorMiddle minimal 0,42), tidak ada rival mirip, dan dua frame berikutnya konsisten. Baju polos tanpa tekstur dinilai dari warna. Kandidat lain baru dianggap kembar kalau selisih Q paling banyak 0,028, A paling banyak 0,045, Q di atas 0,69, dan tubuhnya juga cocok; kalau begitu operator harus memilih ulang. Semua tes ini tetap perlu dilengkapi gladi kamera asli.

### Jalanin tes WL doang

`Build.cmd test` sudah jalanin `WorshipChecks`. Kalau mau suite WL aja, dari Command Prompt di akar repo:

```bat
if not exist bin mkdir bin
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 /target:exe /main:WorshipChecks /out:bin\WorshipChecks.exe /win32icon:AB-Track.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll Form.cs Tracking.cs Obs.cs Tests.cs QualityTests.cs Studio.cs AppServices.cs AppUpdateUi.cs WorshipChecks.cs
bin\WorshipChecks.exe
```

Ganti `Framework64` jadi `Framework` kalau Windows-nya 32-bit.

## Isi folder

| Berkas | Ngapain |
| --- | --- |
| `Tracking.cs` | Pencocokan, prediksi gerak, keputusan HOLD/LOST, posisi bingkai, Pertahankan ukuran subjek |
| `Obs.cs` | WebSocket lokal, ambil gambar, validasi transform |
| `Form.cs` | Preview, mapping koordinat, loop analisis, update gerak |
| `Studio.cs` | UI native 3 mode (Dasar/Lanjutan/Ahli), header, dock, inspector, drawer, Zoom, gambar panel |
| `AppServices.cs` | Setelan, auto-start HKCU, cek/unduh/verifikasi ZIP, pemasang + rollback |
| `AppUpdateUi.cs` | Alur UI Cek pembaruan, konfirmasi, auto-start/update |
| `Tests.cs`, `QualityTests.cs` | Entry point aplikasi, tes offline, skenario sintetis |
| `UiChecks.cs`, `DemoChecks.cs` | Kontrol, navigasi, responsif, interaksi demo |
| `TierChecks.cs` | Tiga mode, persistensi `uiTier`, keyboard/tab, layout tanpa clipping/overlap, kontinuitas target/OBS |
| `UpdateChecks.cs` | Auto-start, auto-update manual/otomatis, keamanan ZIP, pemasang/rollback |
| `SizeChecks.cs` | QA terisolasi Pertahankan ukuran subjek |
| `RecoveryChecks.cs` | Menguji EXE hasil build, slider, mimbar, dan konfirmasi dua gambar |
| `WorshipChecks.cs` | Gerak, putar badan, WL di panggung ramai, kualitas Preview |
| `ScreenChecks.cs`, `SwitchChecks.cs` | Cek artefak visual dan kedipan pas pindah panel |
| `QaShots.cs` | Menghasilkan screenshot Demo aman tanpa data pribadi |

Buat dua tes layar (`ScreenChecks`, `SwitchChecks`), kompilasi masing-masing jadi EXE terpisah dengan referensi ke EXE aplikasi, taruh di folder yang sama. Butuh desktop interaktif. `ScreenChecks` nyimpen tangkapan jendela dan nerima argumen `scaled` buat monitor kedua; `SwitchChecks` nerima `large` buat ukuran 830 × 924. Jangan commit tangkapan layar tes atau data kamera asli.
