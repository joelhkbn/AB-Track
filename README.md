# AB Track 0.8.3

Kalau WL jalan dari ujung ke ujung panggung, kamu bisa pilih orangnya sekali dan biarkan AB Track menggeser bingkai di OBS. Kamu tetap pegang kendali atas pergantian scene.

| WL terkunci di Demo offline | Setelan di jendela 520 × 600 |
| --- | --- |
| ![Figur hijau di belakang mimbar dan batas bingkai tayang](docs/demo.png) | ![Slider durasi dan angka yang bisa diketik di Setelan](docs/setelan.png) |

## Coba dulu tanpa OBS

1. Ekstrak paket portabel dan buka **AB-Track-0.8.3.exe**. Aplikasi langsung masuk **Demo offline**.
2. Tunggu figur hijau agak jauh dari figur ungu. Tarik kotak rapat dari kepala sampai dada, termasuk selempangnya. Klik **Kunci pilihan**.
3. Perhatikan garis putih putus-putus. Itu batas gambar yang akan tayang. Geser **Zoom** kalau badan terlalu banyak terpotong. Coba 1,30× kalau mau mimbar ikut masuk.
4. Biarkan figur hijau lewat di belakang mimbar. Saat dia hilang, lihat status di atas Preview. Ketika dia kembali, angka **1/2** berarti aplikasi sudah melihat satu kandidat dan menunggu satu gambar lagi sebelum mengikuti.

**Mau ambil alih?** Klik **Tahan** atau tekan **Spasi** saat AB Track aktif. **Lebar** mengembalikan gambar penuh. Untuk mulai lagi, pilih orangnya lalu klik **Kunci pilihan**.

## Kalau panggung ramai

| Status | Yang terjadi |
| --- | --- |
| Mengikuti · TRACKING | Bingkai mengikuti WL. Saat WL berputar, lebar kotak bisa ikut menyempit. |
| Sinyal lemah · DEGRADED | Sebagian pola masih cocok. Gerakan lebih hati-hati. |
| Menunggu · HOLD | Bingkai berhenti di posisi terakhir. Pelacak mencari pola awal di seluruh gambar. |
| Target hilang · LOST | Bingkai kembali lebar. Pelacak tetap bisa menemukan WL di sisi lain panggung. |
| Dua target mirip | Kunci ulang otomatis diblokir. Tunggu sampai WL terlihat jelas, lalu pilih ulang secara manual. |

Klik roda gigi untuk membuka **Setelan**. Geser **Tahan (dtk)** dari **0,75 sampai 10 detik**, atau ketik angka persis di sebelahnya. Bawaan **2,40 detik**. Kalau disetel 6 detik, bingkai masih menunggu di detik keempat dan mulai kembali lebar di detik keenam.

AB Track mencocokkan warna, bentuk, dan pola pakaian. Dua orang yang tampak identik bisa tertukar, terutama kalau cuma satu yang terlihat. Pantau Preview dan siapkan scene **Wide Manual**. Kalau ragu, tekan **Tahan**.

## Pas gladi dengan OBS

- Pakai satu aplikasi pengontrol kamera saja. Pertahankan nama scene `CunTrack - Frame` dan sumber kamera yang sudah berfungsi.
- Aktifkan WebSocket lokal di OBS. Klik **Koneksi OBS**, masukkan port dan password WebSocket, lalu klik **Hubungkan**. Pilih kamera asli kalau diminta. **OBS Terdeteksi** hanya menandakan OBS sedang berjalan.
- Mulai dengan **320 standar** untuk Preview sampai 960 piksel. Coba **480 detail** untuk Preview sampai 1280 piksel kalau komputer kuat. Resolusi siaran OBS tetap.
- Minta WL menoleh, jalan melewati singer, lalu keluar dan masuk dari sisi lain. Cek siapa yang diikuti dan coba ambil alih sebelum siaran.

Panduan lengkap ada di [Baca-Dulu.txt](Baca-Dulu.txt). Lihat juga [istilah proyek](ubiquitous_language.md).

## Build dan tes

Di Windows dengan .NET Framework 4.x, jalankan dari folder source. Tidak perlu NuGet.

```bat
Build.cmd
Build.cmd test
```

Tutup dulu EXE hasil build sebelum kompilasi ulang. Lokasi keluarannya tercetak di terminal, biasanya `bin` atau `D:\Codex\Build\OBS-CunTrack\0.8.3\Release\AnyCPU`. Paket portabel berisi EXE, `Mulai-AB-Track.cmd` dan `Baca-Dulu.txt`.

Tes memakai gambar sintetis dan WebSocket simulasi. `RecoveryChecks` menjalankan loop Demo dari EXE pada interval simulasi 125 ms. Di tick 235 WL hilang. Di tick 250 pola awal cocok lagi. Di tick 251 aplikasi kembali mengikuti. Status sebelum konfirmasi tergantung lama kehilangan dan nilai Tahan.

Untuk kunci ulang, ambang Q dan A minimal 0,86, C minimal 0,84 dan TopTwo minimal 0,88. Ketiga bagian harus kuat, dengan pengecualian sempit untuk bagian bawah yang tertutup mimbar saat kepala dan baju atas masih sangat cocok. Baju polos tanpa tekstur dinilai dari warna. Kandidat lain baru dianggap kembar kalau selisih Q paling banyak 0,028, A paling banyak 0,045, Q di atas 0,69, dan tubuhnya juga cocok; kalau begitu operator harus memilih ulang. Semua tes ini tetap perlu dilengkapi gladi kamera asli.

### Jalanin tes WL doang

`Build.cmd test` sudah jalanin `WorshipChecks`. Kalau mau suite WL aja, dari Command Prompt di akar repo:

```bat
if not exist bin mkdir bin
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 /target:exe /main:WorshipChecks /out:bin\WorshipChecks.exe /win32icon:AB-Track.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll Form.cs Tracking.cs Obs.cs Studio.cs Tests.cs QualityTests.cs WorshipChecks.cs
bin\WorshipChecks.exe
```

Ganti `Framework64` jadi `Framework` kalau Windows-nya 32-bit.

## Isi folder

| Berkas | Ngapain |
| --- | --- |
| `Tracking.cs` | Pencocokan, prediksi gerak, keputusan HOLD/LOST, posisi bingkai |
| `Obs.cs` | WebSocket lokal, ambil gambar, validasi transform |
| `Form.cs` | Preview, mapping koordinat, loop analisis, update gerak |
| `Studio.cs` | UI, navigasi, Zoom, gambar panel |
| `Tests.cs`, `QualityTests.cs` | Entry point aplikasi, tes offline, skenario sintetis |
| `UiChecks.cs`, `DemoChecks.cs` | Kontrol, pintasan, interaksi demo |
| `RecoveryChecks.cs` | Menguji EXE hasil build, slider, mimbar, dan konfirmasi dua gambar |
| `WorshipChecks.cs` | Gerak, putar badan, WL di panggung ramai, kualitas Preview |
| `ScreenChecks.cs`, `SwitchChecks.cs` | Cek artefak visual dan kedipan pas pindah panel |

Buat dua tes layar (`ScreenChecks`, `SwitchChecks`), kompilasi masing-masing jadi EXE terpisah dengan referensi ke EXE aplikasi, taruh di folder yang sama. Butuh desktop interaktif. `ScreenChecks` nyimpen tangkapan jendela dan nerima argumen `scaled` buat monitor kedua; `SwitchChecks` nerima `large` buat ukuran 830 × 924. Jangan commit tangkapan layar tes atau data kamera asli.
