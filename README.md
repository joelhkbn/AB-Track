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

**Prioritas berikutnya adalah menjaga kunci WL saat melewati singer berseragam.** Uji gerak kiri dan kanan, perubahan arah badan, orang yang tertutup, serta kandidat yang tampak sama. Pertahankan HOLD saat identitas meragukan dan minta kunci ulang setelah LOST. Jangan mengatasi kegagalan dengan mengendurkan semua ambang pencocokan sekaligus.

Pada uji sintetis 0.8.3, WL tetap diikuti sepanjang 46 frame di kedua arah saat berputar pada kecepatan 5 piksel per frame. Lima dari enam variasi tambahan pada kecepatan 3, 4 dan 6 berakhir LOST. **PASS pada variasi tambahan hanya memeriksa bahwa tidak ada frame yang tercatat salah target.** Bandingkan juga nilai `tracked`, `wrong` dan `end`. Uji ini belum mewakili kamera ibadah sebenarnya.

Mulai dengan tes regresi di `WorshipChecks.cs` untuk durasi kunci pada variasi tersebut. Buktikan tes gagal sebelum mengubah `Tracking.cs`. Pertahankan pengujian orang serupa dan larangan mengambil target baru setelah LOST. Jangan menurunkan batas kelulusan yang ada.

### Uji WL terpisah

`Build.cmd test` belum menjalankan suite WL. Dari Command Prompt di akar repo, gunakan perintah berikut dengan compiler Framework64. Ganti Framework64 dengan Framework jika memakai Windows 32-bit.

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

