# AB Track 0.8.4

Kalau WL jalan dari ujung ke ujung panggung, kamu bisa pilih orangnya sekali dan biarkan AB Track menggeser bingkai di OBS. Kamu tetap pegang kendali atas pergantian scene.

| Layar utama operator (Demo offline) | Setelan sederhana 520 × 600 | Setelan > Lanjutan |
| --- | --- | --- |
| ![Figur hijau di belakang mimbar dan batas bingkai tayang](docs/demo.png) | ![Tahan, Pertahankan ukuran subjek, mulai otomatis, pembaruan otomatis, Cek pembaruan](docs/setelan.png) | ![Kepekaan, Gerak, Detail tracking, Transform awal](docs/lanjutan.png) |

## Coba dulu tanpa OBS

1. Ekstrak paket portabel dan buka **AB-Track-0.8.4.exe**. Aplikasi langsung masuk **Demo offline** di layar utama operator.
2. Tunggu figur hijau agak jauh dari figur ungu. Tarik kotak rapat dari kepala sampai dada, termasuk selempangnya. Klik **Kunci pilihan**.
3. Perhatikan garis putih putus-putus. Itu batas gambar yang akan tayang. Geser **Zoom** kalau badan terlalu banyak terpotong. Coba 1,30× kalau mau mimbar ikut masuk.
4. Biarkan figur hijau lewat di belakang mimbar. Saat dia hilang, lihat status di atas Preview. Ketika dia kembali, angka **1/2** berarti aplikasi sudah melihat satu kandidat dan menunggu satu gambar lagi sebelum mengikuti.

**Mau ambil alih?** Klik **Tahan** atau tekan **Spasi** saat AB Track aktif. **Lebar** mengembalikan gambar penuh. Untuk mulai lagi, pilih orangnya lalu klik **Kunci pilihan**.

## Pertahankan ukuran subjek

Di **Setelan**, toggle **Pertahankan ukuran subjek** aktif secara bawaan. Ukuran kepala dan dada saat **Kunci pilihan** menjadi acuan:

- Subjek menjauh (tampak mengecil) → zoom in bertahap.
- Subjek mendekat (tampak membesar) → zoom out bertahap.
- Deadzone/histeresis menahan jitter kecil; kecepatan zoom dibatasi; zoom dibatasi **1,10×–2,00×** dan bingkai selalu di dalam batas frame.
- Saat tracking lemah, target tertutup/HOLD, hilang/LOST, atau ada dua orang mirip, ukuran tidak dikejar. LOST tetap memakai perilaku lebar v0.8.3.
- **Tahan**, **Lebar**, **Transform awal**, perubahan **Zoom** operator, dan transform OBS manual selalu menang.
- Satu hasil bingkai dipakai untuk Kamera Penuh dan PiP karena keduanya memakai scene/sumber yang sama; AB Track tidak menyentuh scene lain.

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
| Menunggu · HOLD | Bingkai berhenti di posisi terakhir. Pelacak mencari pola awal di seluruh gambar. |
| Target hilang · LOST | Bingkai kembali lebar. Pelacak tetap bisa menemukan WL di sisi lain panggung. |
| Dua target mirip | Kunci ulang otomatis diblokir. Tunggu sampai WL terlihat jelas, lalu pilih ulang secara manual. |

**Setelan** berisi kontrol utama **Tahan (dtk)** (0,75–10 detik, bawaan 2,40) dan toggle **Pertahankan ukuran subjek**, **Mulai otomatis**, **Pembaruan otomatis**, serta **Cek pembaruan**. Kontrol lanjutan disembunyikan di **Setelan > Lanjutan**: **Kepekaan**, **Gerak**, **Detail tracking**, dan **Transform awal**. Layar utama hanya memuat Preview, status, **Kunci pilihan**, **Tahan (Spasi)**, **Lebar**, dan **Zoom**.

AB Track mencocokkan warna, bentuk, dan pola pakaian. Dua orang yang tampak identik bisa tertukar, terutama kalau cuma satu yang terlihat. Pantau Preview dan siapkan scene **Wide Manual**. Kalau ragu, tekan **Tahan**.

## Pas gladi dengan OBS

- Pakai satu aplikasi pengontrol kamera saja. Pertahankan nama scene `CunTrack - Frame` dan sumber kamera yang sudah berfungsi.
- Aktifkan WebSocket lokal di OBS. Klik **Koneksi OBS**, masukkan port dan password WebSocket, lalu klik **Hubungkan**. Pilih kamera asli kalau diminta. **OBS Terdeteksi** hanya menandakan OBS sedang berjalan.
- Mulai dengan **320 standar** untuk Preview sampai 960 piksel. Coba **480 detail** untuk Preview sampai 1280 piksel kalau komputer kuat. Resolusi siaran OBS tetap. Pilihan ini ada di **Setelan > Lanjutan**.
- Minta WL menoleh, jalan melewati singer, lalu keluar dan masuk dari sisi lain. Cek siapa yang diikuti dan coba ambil alih sebelum siaran.

Panduan lengkap ada di [Baca-Dulu.txt](Baca-Dulu.txt). Lihat juga [istilah proyek](ubiquitous_language.md).

## Build dan tes

Di Windows dengan .NET Framework 4.x, jalankan dari folder source. Tidak perlu NuGet.

```bat
Build.cmd
Build.cmd test
```

Tutup dulu EXE hasil build sebelum kompilasi ulang. Lokasi keluarannya tercetak di terminal, biasanya `bin` atau `D:\Codex\Build\OBS-CunTrack\0.8.4\Release\AnyCPU`. Paket portabel berisi EXE, `Mulai-AB-Track.cmd` dan `Baca-Dulu.txt`.

Tes memakai gambar sintetis, WebSocket simulasi, server HTTP loopback, dan registry uji di bawah `HKCU\Software\AB-Track-QA` (tidak menyentuh startup asli). `RecoveryChecks` menjalankan loop Demo dari EXE pada interval simulasi 125 ms. Di tick 235 WL hilang. Di tick 250 pola awal cocok lagi. Di tick 251 aplikasi kembali mengikuti. Status sebelum konfirmasi tergantung lama kehilangan dan nilai Tahan.

Suite v0.8.4: `UiChecks` 84, `DemoChecks` 10, `WorshipChecks` 79, `RecoveryChecks` 29, `UpdateChecks` 139, `SizeChecks` 29, self-test 51 — total 421 PASS, 0 FAIL; `--quality` 13 skenario sintetis wrong=0. `UpdateChecks` mencakup auto-start uji, parsing rilis/digest, unduhan SHA-256, cancel/offline, ZIP berbahaya (path traversal, entri tambahan, symlink, versi salah, perintah jaringan), pemasang sukses/rollback, transport HTTP loopback, alur UI manual/otomatis, konfirmasi, dan blokir saat tracking. `SizeChecks` mencakup menjauh/mendekat, jitter, clamp zoom/batas frame, HOLD/LOST, ambigu, override manual, dan konsistensi transform.

Batas pengujian: belum diuji dengan kamera OBS asli, siaran live, atau laptop pengguna nyata; auto-update diuji dengan fixture dan loopback (bukan mengunduh rilis produksi sungguhan), serta pemasangan diuji di folder sementara. Uji gladi dengan singer berseragam dan pencahayaan asli tetap perlu. Tampilan identik tunggal masih bisa tertukar. Siapkan Wide Manual.

Untuk kunci ulang, ambang Q dan A minimal 0,86, C minimal 0,84 dan TopTwo minimal 0,88. Ketiga bagian harus kuat, dengan pengecualian sempit untuk bagian bawah yang tertutup mimbar saat kepala dan baju atas masih sangat cocok. Baju polos tanpa tekstur dinilai dari warna. Kandidat lain baru dianggap kembar kalau selisih Q paling banyak 0,028, A paling banyak 0,045, Q di atas 0,69, dan tubuhnya juga cocok; kalau begitu operator harus memilih ulang. Semua tes ini tetap perlu dilengkapi gladi kamera asli.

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
| `Studio.cs` | UI, navigasi, Zoom, gambar panel |
| `AppServices.cs` | Setelan, auto-start HKCU, cek/unduh/verifikasi ZIP, pemasang + rollback |
| `AppUpdateUi.cs` | Alur UI Cek pembaruan, konfirmasi, auto-start/update |
| `Tests.cs`, `QualityTests.cs` | Entry point aplikasi, tes offline, skenario sintetis |
| `UiChecks.cs`, `DemoChecks.cs` | Kontrol, pintasan, interaksi demo |
| `UpdateChecks.cs` | Auto-start, auto-update manual/otomatis, keamanan ZIP, pemasang/rollback |
| `SizeChecks.cs` | QA terisolasi Pertahankan ukuran subjek |
| `RecoveryChecks.cs` | Menguji EXE hasil build, slider, mimbar, dan konfirmasi dua gambar |
| `WorshipChecks.cs` | Gerak, putar badan, WL di panggung ramai, kualitas Preview |
| `ScreenChecks.cs`, `SwitchChecks.cs` | Cek artefak visual dan kedipan pas pindah panel |
| `QaShots.cs` | Menghasilkan screenshot Demo aman tanpa data pribadi |

Buat dua tes layar (`ScreenChecks`, `SwitchChecks`), kompilasi masing-masing jadi EXE terpisah dengan referensi ke EXE aplikasi, taruh di folder yang sama. Butuh desktop interaktif. `ScreenChecks` nyimpen tangkapan jendela dan nerima argumen `scaled` buat monitor kedua; `SwitchChecks` nerima `large` buat ukuran 830 × 924. Jangan commit tangkapan layar tes atau data kamera asli.
