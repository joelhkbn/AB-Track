# AB Track 0.8.3

AB Track adalah aplikasi Windows yang mengikuti pembicara atau pemimpin pujian (WL) melalui potongan digital gambar kamera di OBS Studio. Operator memilih target di Preview dan tetap mengendalikan perpindahan scene.

Baca [istilah proyek](ubiquitous_language.md) dan [panduan operator](Baca-Dulu.txt) sebelum mengubah perilaku aplikasi.

## Mulai di Windows

Gunakan Command Prompt dari akar repo dengan .NET Framework 4.x dan compiler C# bawaan Windows. Tidak ada paket NuGet yang harus dipasang.

1. Jalankan `Build.cmd`. Skrip mencetak lokasi EXE. Hasil masuk ke `bin\` atau ke `D:\Codex\Build\OBS-CunTrack\0.8.3\Release\AnyCPU\` jika `D:\Codex` tersedia.
2. Buka `AB-Track-0.8.3.exe` dari direktori hasil build. Aplikasi dimulai dalam Demo offline. Untuk distribusi portabel, letakkan EXE, `Mulai-AB-Track.cmd` dan `Baca-Dulu.txt` berdampingan.
3. Jalankan `Build.cmd test` di sesi desktop Windows untuk menguji UI, demo, WebSocket simulasi dan kualitas tracking. Tutup EXE hasil build terlebih dahulu.

Gunakan OBS lokal hanya saat gladi. Pertahankan nama scene `CunTrack - Frame`. Hindari menjalankan dua versi untuk mengendalikan kamera yang sama.

## Lanjutkan pengembangan di sini

**Kunci WL saat melewati singer berseragam sudah lolos di uji sintetis.** `FollowTurn` kini mencari semua lebar dari 50% lebar depan sampai lebar kotak saat ini (maksimal 135% saat siluet menyempit), memilih kandidat dengan skor gabungan kualitas dan bagian tubuh, lalu menerima kandidat yang bergerak searah lintasan (`alongPath`) bila warna dan sedikitnya dua dari tiga bagian tubuh masih cocok. Pada uji sintetis, WL diikuti 46/46 frame di kedua arah untuk kecepatan 3, 4, 5 dan 6 piksel per frame, termasuk saat berputar badan dan melewati singer berseragam. `WorshipChecks.cs` memakai ambang yang sama untuk semua variasi: `tracked >= 43/46`, `wrong == 0`, `end == TRACKING`. `Build.cmd test` ikut menjalankan suite WL.

Prioritas berikutnya adalah verifikasi di gladi dengan kamera ibadah sebenarnya: gerak kiri dan kanan, perubahan arah badan, orang yang tertutup, serta kandidat yang tampak sama. Pertahankan HOLD saat identitas meragukan dan minta kunci ulang setelah LOST. Jangan mengatasi kegagalan dengan mengendurkan semua ambang pencocokan sekaligus.

Catatan: uji sintetis memakai siluet yang menyempit horizontal (termasuk kepala). Putaran badan nyata tidak mengecilkan kepala, jadi hasil gladi tetap acuan utama. Ide pengembangan berikutnya: bank template multi-pose (depan/samping) dengan verifikasi mundur, part ternormalisasi, dan margin terhadap kandidat rival (`alt`).

`WorshipChecks.cs` juga memuat uji tambahan: WL diam berputar badan, singer mirip lewat di depan WL diam, singer mirip menyilang WL berjalan, dan singer mirip berjalan 34/40 px di depan WL pada kecepatan 3-6. Semua lulus.

Batasan yang diketahui: bila WL tertutup tepat saat ada singer lain yang hampir identik berdiri di posisi prediksi (misalnya singer diam di sebelah WL saat WL lewat), pelacak masih bisa berpindah ke singer itu karena warna dan bagian tubuhnya nyaris sama. Ini perilaku lama, bukan regresi perbaikan ini; uji `hidden WL + decoy` kecepatan 3 masih salah target. Jangan mengatasinya dengan menurunkan ambang; perlu model penampilan yang lebih kuat (wajah/badge) atau riwayat gerak.

Trade-off perbaikan ini: gate `alongPath` menerima kandidat dengan kualitas lebih rendah (Q>=.60, A>=.58) saat siluet menyempit dan bergerak searah lintasan, dan `abrupt` ditekan saat `localMatch && consistentWalk`. Mitigasinya: cek rival, `C>=.70` di `good`, dan `C>=.74` di `FollowTurn`.

### Uji WL terpisah

`Build.cmd test` sudah menjalankan `WorshipChecks`. Untuk menjalankan suite WL saja dari Command Prompt di akar repo, gunakan perintah berikut dengan compiler Framework64. Ganti Framework64 dengan Framework jika memakai Windows 32-bit.

```bat
if not exist bin mkdir bin
"%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /optimize+ /codepage:65001 /target:exe /main:WorshipChecks /out:bin\WorshipChecks.exe /win32icon:AB-Track.ico /r:System.dll /r:System.Core.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Web.Extensions.dll Form.cs Tracking.cs Obs.cs Studio.cs Tests.cs QualityTests.cs WorshipChecks.cs
bin\WorshipChecks.exe
```

## Peta source

| Berkas | Tanggung jawab |
| --- | --- |
| `Tracking.cs` | Pencocokan, prediksi gerak, keputusan HOLD dan LOST, serta posisi bingkai |
| `Obs.cs` | WebSocket lokal, pengambilan gambar dan validasi transform |
| `Form.cs` | Preview, pemetaan koordinat, loop analisis dan pembaruan gerak |
| `Studio.cs` | Antarmuka, navigasi, Zoom dan penggambaran panel |
| `Tests.cs`, `QualityTests.cs` | Titik masuk aplikasi, uji offline dan rangkaian skenario sintetis |
| `UiChecks.cs`, `DemoChecks.cs` | Kontrol, pintasan dan interaksi demo |
| `WorshipChecks.cs` | Gerak, putar badan, WL di panggung ramai dan kualitas Preview |
| `ScreenChecks.cs`, `SwitchChecks.cs` | Pemeriksaan tambahan untuk artefak visual dan kedipan saat pindah panel |

Untuk kedua tes layar, kompilasi masing-masing sebagai EXE terpisah dengan referensi ke EXE aplikasi dan letakkan berdampingan. Tes ini membutuhkan desktop interaktif. `ScreenChecks` menyimpan tangkapan jendela dan menerima argumen `scaled` untuk monitor kedua. `SwitchChecks` menerima `large` untuk ukuran 830 × 924. Jangan commit tangkapan layar atau data kamera.

## Hal yang perlu dipertahankan

- Preview hingga 960 atau 1280 piksel, dengan gambar analisis 320 atau 480 piksel dari pengambilan yang sama. Resolusi siaran OBS tetap.
- Bingkai turun sekitar 5% dari tinggi potongan dibandingkan 0.8.2, dalam batas sumber.
- Periksa jendela Windows langsung pada skala 100% dan 125%. Ekspor gambar saja pernah melewatkan teks yang bertumpuk dan kedipan saat pindah panel.
- Simpan password WebSocket di luar repo. Kredensial tes di `Tests.cs` adalah data simulasi.

