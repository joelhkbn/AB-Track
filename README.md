# AB Track 0.8.11

> **Rilis publik 0.8.11.** Pembaruan ini menambahkan pilihan mode tracking **Khotbah** (bawaan, perilaku satu pembicara yang dipertahankan) dan **WL / grup** (opsional, khusus mengikuti WL yang dikunci manual), di atas mode gelap opsional 0.8.10. Seluruh QA yang tercantum di bawah lulus pada EXE final yang sama dengan SHA-256 `29a188c6068e29936950bec1dc1446ef492bada9719b18ad970c395fe41ae51f`. Pengujian memakai stimulus sintetis dan harness offline; **kamera OBS asli, footage jemaat asli, dan siaran live belum diuji**. Uji di gladi sebelum ibadah, cadangkan setelan, dan siapkan scene Wide Manual.

Perubahan utama 0.8.11:
- **Mode Khotbah (bawaan) dipertahankan.** Toggle **Mode WL / grup** di drawer **Setelan** mati secara bawaan; saat mati, aplikasi memakai perilaku satu pembicara seperti 0.8.10. Paritas baseline diverifikasi: trace v1 367 baris dan v2b 455 baris sama pada 30 kolom inti (0 diff), dan hitungan V3/V3b mode Khotbah sama dengan baseline 0.8.10 (155/384 dan 155/440 live).
- **Mode WL / grup opsional.** Aktifkan toggle **Mode WL / grup** di **Setelan** untuk mengikuti WL yang dikunci manual. Pilihan disimpan sebagai `trackingMode` di setelan pengguna. Mengganti mode saat tracking aktif menaikkan epoch, membersihkan pilihan manual, menghentikan gerak, dan kembali ke PAUSED; tidak pernah menyambung OBS, mengunci otomatis, berpindah scene, atau memulai otomatis saat aplikasi dibuka.
- **Pengaman identitas dan oklusi parsial bersama.** Konsensus bagian terlihat, mask foreground/torso-core, pemeriksaan kandidat kembar/rival, gerbang gerak adaptif, pencarian kontinuitas terbatas, dan penolakan kandidat pengganti/penyusup (pola warna/bagian tubuh tidak cocok) dipakai untuk mencegah salah orang saat baju mirip, tinggi mirip, persilangan, atau badan tertutup sebagian. Kandidat di luar batas plausibel ditolak; saat target tertutup hampir total, HOLD/LOST dan bingkai lebar diizinkan lalu pulih cepat ke WL yang sama setelah terlihat kembali. Tidak ada pembelajaran template saat bukti lemah/tertutup.
- **Mode gelap opsional** (dari 0.8.10) tetap di drawer **Setelan** (toggle **Mode gelap**), default **Light**, disimpan sebagai `uiTheme`. Tema charcoal/purple kontras tinggi mencakup mode Dasar/Lanjutan/Ahli, dock, inspector, drawer Setelan/Koneksi OBS, dialog, field, slider, badge, dan log. Mengganti tema tidak menyentuh target, tracking, framing, OBS, atau startup.
- **Outline target aktual putus-putus** di Preview: hijau LOCK/TRACKING, kuning DEGRADED, kuning kotak terakhir andal HOLD, tersembunyi LOST; berbeda dari bingkai tayang putih dan tidak pernah masuk output OBS.
- **Label drawer Setelan** diringkas menjadi **Aplikasi & update**; seluruh kontrol operator tetap tersedia di tiga mode tampilan.

Ringkasan QA final 0.8.11 (satu EXE final, SHA-256 `29a188c6068e29936950bec1dc1446ef492bada9719b18ad970c395fe41ae51f`):

| Pemeriksaan | Hasil |
|---|---|
| `Build.cmd test` (UiChecks 157, DemoChecks 10, WorshipChecks 79, RecoveryChecks 29, UpdateChecks 154, SizeChecks 32, TierChecks 1458) | **1970 PASS, 0 FAIL** |
| `--self-test` / `--quality` | 51 checks; 13 skenario sintetis **wrong=0** |
| Negative/safety harness (16 skenario per mode, termasuk replace_similar, partial_replace, custom_negative_rival) | **PASS 16/16** Khotbah dan WL/grup |
| V3 continuous WL/grup | **378/384 live**, 0 wrong closer/person, 0 premature visible down, 3 frame oklusi total dengan pemulihan 0,125 dtk |
| V3b continuous WL/grup | **433/440 live**, 0 wrong, 0 premature visible down, 7 frame oklusi total dengan pemulihan 0,125 dtk |
| Independent fresh-lock zigzag V3b A408 / B984 / V3 A408 | **56/56 live** masing-masing, 0 wrong |
| V4 lighting/outdoor/indoor (6 scene, 18 skenario) | **480/480 live**, 0 wrong, 480/480 kotak di dalam crop putus-putus, 4/4 blok oklusi pulih, zigzag 152/152 live |
| v1 / v2b mode Khotbah vs baseline 0.8.10 | 367 / 455 baris, **0 diff** pada 30 kolom inti |
| UI feature checks (toggle tema/mode, persistensi, pause manual, outline putus-putus terang/gelap, 3 tier, tanpa OBS/auto-lock) | **55 PASS, 0 FAIL** |

Detail trace, CSV, ringkasan, laporan, dan video overlay ada di `D:\Codex\Outputs\OBS-CunTrack\0.8.11\`. Laporan gabungan: `0.8.11-REPORT.md` (overall **PASS** untuk mode utama WL/grup, negative/safety PASS, paritas Khotbah PASS). Mode Khotbah pada skenario WL tetap menunjukkan gate WL FAIL seperti perilaku baseline 0.8.10; itu memang perilaku lama yang sengaja dipertahankan, bukan regresi. Semua hasil ini sintetis dan bukan bukti performa kamera asli.

Kalau WL jalan dari ujung ke ujung panggung, aktifkan **Mode WL / grup**, pilih orangnya sekali, lalu biarkan AB Track menggeser bingkai di OBS. Kamu tetap pegang kendali atas pergantian scene.

| Mode Dasar 900 × 650 | Mode Lanjutan 900 × 650 | Mode Ahli 900 × 650 |
| --- | --- | --- |
| ![Preview 16:9, pil status, dock Kunci pilihan, Tahan, Lebar, Zoom, Pertahankan ukuran subjek](docs/dasar.png) | ![Inspector Tuning Kamera: Kepekaan, Frame / gerak, Batas autozoom, toggle ukuran subjek, perilaku scene](docs/lanjutan.png) | ![Inspector Diagnostik: status langsung, baris nilai, log read-only, Transform awal, Rincian lanjutan](docs/ahli.png) |

## Coba dulu tanpa OBS

1. Ekstrak paket portabel dan buka **AB-Track-0.8.11.exe**. Aplikasi langsung masuk **Demo offline** di layar utama operator. Buka **Setelan** untuk mencoba toggle **Mode gelap** (default Light) dan **Mode WL / grup** (default Khotbah).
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

Tombol roda gigi membuka drawer **Setelan** (Mode gelap, Mode WL / grup, Tahan, Detail tracking, Mulai otomatis, Pembaruan otomatis, Cek pembaruan, Tentang). Pil status koneksi membuka drawer **Koneksi OBS**. Tidak ada ikon tray, minimize-to-tray, atau hotkey tray; tombol minimize hanya meminimalkan ke taskbar seperti biasa.

## Mode Khotbah dan mode WL / grup

- **Khotbah (bawaan)** — perilaku satu pembicara yang dipertahankan dari 0.8.10. Pilihan ini cocok untuk pembicara tunggal dan menjadi default saat setelan belum pernah diubah.
- **WL / grup** — khusus untuk WL yang dikunci manual di tengah panggung ramai. Hanya WL yang dikunci yang diikuti; aplikasi tidak mencari orang baru secara otomatis, tidak berpindah scene, dan tidak mulai otomatis saat startup. Saat mode diganti, tracking aktif dijeda dan pilihan manual dibersihkan sehingga operator perlu mengunci ulang.
- **Pengaman identitas** — kandidat pengganti/penyusup dengan pola baju atau bagian tubuh yang tidak cocok ditolak; kandidat rival yang mirip memicu HOLD/ambigu dan tidak dikunci; bukti bagian terlihat dipakai saat badan tertutup sebagian; template tidak dipelajari saat bukti lemah atau target tertutup.
- **Oklusi hampir total** — HOLD/LOST dan bingkai lebar boleh terjadi saat target tertutup hampir total; setelah WL yang sama terlihat lagi, aplikasi pulih cepat ke TRACKING. Pada uji sintetis V3/V3b tidak ada HOLD/LOST dini pada frame yang masih terlihat, dan tidak ada salah orang.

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

Drawer **Setelan** berisi **Mode gelap**, **Mode WL / grup**, **Tahan (dtk)** (0,75–10 detik, bawaan 2,40), **Detail tracking**, toggle **Mulai otomatis**, **Pembaruan otomatis**, **Cek pembaruan**, status pembaruan, dan **Tentang**. **Kepekaan**, **Frame / gerak**, dan **Batas autozoom** ada di mode **Lanjutan**; **Log diagnostik**, **Transform awal**, dan **Rincian lanjutan** ada di mode **Ahli**.

AB Track mencocokkan warna, bentuk, dan pola pakaian. Dua orang yang tampak identik bisa tertukar, terutama kalau cuma satu yang terlihat. Pantau Preview dan siapkan scene **Wide Manual**. Kalau ragu, tekan **Tahan**.

## Pas gladi dengan OBS

- Pakai satu aplikasi pengontrol kamera saja. Pertahankan nama scene `CunTrack - Frame` dan sumber kamera yang sudah berfungsi.
- Aktifkan WebSocket lokal di OBS. Klik **Koneksi OBS**, masukkan port dan password WebSocket, lalu klik **Hubungkan**. Pilih kamera asli kalau diminta. **OBS Terdeteksi** hanya menandakan OBS sedang berjalan.
- Mulai dengan **320 standar** untuk Preview sampai 960 piksel. Coba **480 detail** untuk Preview sampai 1280 piksel kalau komputer kuat. Resolusi siaran OBS tetap. Pilihan ini ada di **Setelan**.
- Minta WL menoleh, jalan melewati singer, lalu keluar dan masuk dari sisi lain. Cek siapa yang diikuti dan coba ambil alih sebelum siaran. Untuk panggung ramai, aktifkan **Mode WL / grup** dan kunci WL secara manual.

Panduan lengkap ada di [Baca-Dulu.txt](Baca-Dulu.txt). Lihat juga [istilah proyek](ubiquitous_language.md).

## Build dan tes

Di Windows dengan .NET Framework 4.x, jalankan dari folder source. Tidak perlu NuGet.

```bat
Build.cmd
Build.cmd test
```

Tutup dulu EXE hasil build sebelum kompilasi ulang. Lokasi keluarannya tercetak di terminal, biasanya `bin` atau `D:\Codex\Build\OBS-CunTrack\0.8.11\Release\AnyCPU`. Paket portabel berisi EXE, `Mulai-AB-Track.cmd` dan `Baca-Dulu.txt`.

Tes memakai gambar sintetis, WebSocket simulasi, server HTTP loopback, dan registry uji di bawah `HKCU\Software\AB-Track-QA` (tidak menyentuh startup asli). `RecoveryChecks` menjalankan loop Demo dari EXE pada interval simulasi 125 ms. Di tick 235 WL hilang. Di tick 250 pola awal cocok lagi. Di tick 251 aplikasi kembali mengikuti. Status sebelum konfirmasi tergantung lama kehilangan dan nilai Tahan.

Suite final 0.8.11 pada EXE final: `UiChecks` 157, `DemoChecks` 10, `WorshipChecks` 79, `RecoveryChecks` 29, `UpdateChecks` 154, `SizeChecks` 32, `TierChecks` 1458, self-test 51 — total **1970 PASS, 0 FAIL**; `--quality` 13 skenario sintetis **wrong=0**. `TierChecks` mencakup 3 mode, persistensi/migrasi `uiTier`, keyboard, tab order, reparenting toggle ukuran, Rincian lanjutan, kontinuitas target/OBS, dan layout 500×580 sampai 1366×768. `UpdateChecks` mencakup auto-start uji, parsing rilis/digest, unduhan SHA-256, cancel/offline, ZIP berbahaya (path traversal, entri tambahan, symlink, versi salah, perintah jaringan), pemasang sukses/rollback, transport HTTP loopback, alur UI manual/otomatis, konfirmasi, dan blokir saat tracking. `SizeChecks` mencakup menjauh/mendekat, jitter, clamp zoom/batas frame, HOLD/LOST, ambigu, override manual, dan konsistensi transform.

QA tambahan 0.8.11 di luar `Build.cmd`: negative/safety harness 16/16 PASS untuk kedua mode; V3 378/384 live, V3b 433/440 live, fresh-lock zigzag 56/56 live, V4 480/480 live (0 wrong, 480/480 di dalam crop, 4/4 oklusi pulih), v1/v2b paritas 0 diff, dan UI feature checks 55 PASS. Detail trace/CSV/laporan/overlay ada di `D:\Codex\Outputs\OBS-CunTrack\0.8.11\`.

Batas pengujian: semua bukti 0.8.11 memakai stimulus prosedural sintetis 320×180@8 fps offline, bukan footage asli atau kamera OBS live; belum diuji dengan kamera OBS asli, siaran live, atau laptop pengguna nyata. Auto-update diuji dengan fixture dan loopback (bukan mengunduh rilis produksi sungguhan), serta pemasangan diuji di folder sementara. Uji gladi dengan singer berseragam dan pencahayaan asli tetap perlu. Tampilan identik tunggal masih bisa tertukar. Siapkan Wide Manual.

Untuk kunci ulang, jalur kuat biasa memakai ambang Q dan A minimal 0,86, C minimal 0,84 dan TopTwo minimal 0,88. Ketiga bagian harus kuat, dengan pengecualian sempit untuk bagian bawah yang tertutup mimbar saat kepala dan baju atas masih sangat cocok. Jalur visible-part hanya dipakai bila konsensus bagian terlihat kuat, tidak ada rival mirip, dan dua frame berikutnya konsisten. Baju polos tanpa tekstur dinilai dari warna. Kandidat lain baru dianggap kembar kalau selisih Q paling banyak 0,028, A paling banyak 0,045, Q di atas 0,69, dan tubuhnya juga cocok; kalau begitu operator harus memilih ulang. Semua tes ini tetap perlu dilengkapi gladi kamera asli.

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
| `Tracking.cs` | Pencocokan, prediksi gerak, keputusan HOLD/LOST, posisi bingkai, Pertahankan ukuran subjek, mode Khotbah / WL-grup dan pengaman identitas |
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
