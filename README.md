# AB Track 0.8.3

AB Track itu aplikasi Windows buat ngikutin pembicara atau WL (pemimpin pujian) lewat gambar kamera yang diambil dari OBS Studio. Operator pilih orangnya di Preview, terus aplikasi yang jaga framing kamera. Pindah scene tetap di tangan operator.

![Tampilan AB Track mode Demo offline](docs/demo.png)

Baru pertama kali? Baca [Baca-Dulu.txt](Baca-Dulu.txt) dulu. Istilah-istilah proyek ada di [ubiquitous_language.md](ubiquitous_language.md).

## Jalankan di Windows

Nggak perlu install apa-apa selain .NET Framework 4.x yang sudah ada di Windows. Nggak ada NuGet.

1. Jalankan `Build.cmd` dari Command Prompt di folder repo. Nanti muncul lokasi EXE-nya: `bin\` atau `D:\Codex\Build\OBS-CunTrack\0.8.3\Release\AnyCPU\` kalau folder `D:\Codex` ada.
2. Buka `AB-Track-0.8.3.exe`. Aplikasi langsung masuk mode Demo offline, jadi bisa dicoba tanpa OBS. Buat paket portabel, taruh EXE, `Mulai-AB-Track.cmd`, dan `Baca-Dulu.txt` dalam satu folder.
3. Mau tes? Jalankan `Build.cmd test` di desktop Windows (tutup dulu EXE-nya). Ini ngejalanin tes UI, demo, WebSocket simulasi, tes WL, dan tes kualitas tracking.

OBS cuma dipakai pas gladi. Nama scene-nya harus `CunTrack - Frame`. Jangan buka dua versi aplikasi buat kamera yang sama.

## Tampilan

| Demo offline | Lagi nyambung OBS |
| --- | --- |
| ![Demo offline](docs/demo.png) | ![Live OBS](docs/live-obs.png) |

## Status: kunci WL

Yang dulu belum selesai: waktu WL muter badan atau lewat di depan singer lain yang bajunya sama, kotak pelacak lepas atau pindah orang. Sekarang sudah diperbaiki di `Tracking.cs`:

- `FollowTurn` nyari semua lebar dari 50% lebar depan sampai lebar kotak sekarang (bisa sampai 135% kalau siluetnya menyempit), lalu milih kandidat pakai skor gabungan kualitas + bagian tubuh.
- Kandidat yang gerak searah lintasan (`alongPath`) diterima kalau warna dan minimal 2 dari 3 bagian tubuh masih cocok; ada cek rival juga.
- `Tick` nerima kandidat `consistentWalk` dan pakai ambang `good` khusus `localMatch`.

Hasil di simulasi: WL diikuti 46/46 frame ke kiri dan kanan di kecepatan 3, 4, 5, dan 6 piksel/frame, termasuk pas muter badan dan lewat singer berseragam. `WorshipChecks.cs` sekarang pakai ambang yang sama buat semua variasi (`tracked >= 43/46`, `wrong == 0`, `end == TRACKING`), plus 11 tes tambahan: WL diam muter badan, singer mirip lewat, nyilang, dan jalan 34-40 px di depan WL. `Build.cmd test` juga sudah ikut jalanin `WorshipChecks`.

Kalau target hilang (HOLD/LOST), pelacak tetap nyimpen data penampilan target dari template `anchor` (warna, baju, bentuk tubuh). Waktu orang yang sama muncul lagi — dari sisi mana pun — pelacak nyari ulang di seluruh frame pakai ambang ketat (Q/A/C tinggi, 3 bagian tubuh cocok, nggak ambigu), lalu ngunci ulang orang itu setelah 2 frame. Orang lain yang mirip (beda baju/warna) nggak dikunci ulang; kalau ada kandidat mirip yang bikin ragu, pelacak tetap HOLD dan nggak re-identify. Di quality suite, `occlude30` dan `exit` sekarang pulih ke orang yang sama, sedangkan `replace_similar` dan `partial_replace` tetap nggak salah target.

Demo offline sekarang nunjukin WL jalan ke belakang mimbar dan kepotong (mimbar digambar di depan figur), terus menghilang sekitar 2 detik dan muncul lagi. `WorshipChecks.cs` nambah uji `DemoPulpit`: WL tetap diikuti 284/285 frame, `wrong=0`, dan terkunci lagi setelah muncul. Ada juga `ReappearOtherSide`: WL yang muncul lagi dari sisi lain frame langsung dikunci ulang.

Setelan **Tahan (dtk)** sekarang bisa diatur 0,75-10 detik (sebelumnya mentok 3 detik di UI dan di clamp tracker). Uji `LongHold`: dengan Tahan 6 detik, target yang hilang 4 detik masih HOLD dan pulih, sedangkan yang hilang 7 detik tetap LOST.

Yang masih perlu dicek: gladi pakai kamera ibadah asli. Uji simulasi itu siluetnya menyempit horizontal (termasuk kepala), sedangkan putaran badan asli nggak mengecilkan kepala. Jadi hasil gladi tetap acuan utama.

Batasan yang diketahui: kalau WL ketutup pas banget ada singer lain yang nyaris identik berdiri di posisi prediksi (misalnya singer diam di sebelah WL pas WL lewat), pelacak masih bisa pindah ke singer itu sebelum sempat LOST. Ini perilaku lama, bukan regresi dari perbaikan ini; tes `hidden WL + decoy` kecepatan 3 masih salah target, sedangkan kecepatan 4-6 sudah benar LOST. Karena re-identifikasi sekarang jalan di seluruh frame, orang lain yang tampilannya identik juga bisa dikunci ulang setelah konfirmasi 2 frame (uji Safety: HOLD dulu di tick pertama, lalu dikunci ulang). Jangan diakalin dengan nurunin ambang; butuh model penampilan yang lebih kuat (wajah/badge) atau riwayat gerak.

Trade-off perbaikan: gate `alongPath` nerima kandidat dengan kualitas lebih rendah (Q>=.60, A>=.58) pas siluet menyempit dan gerak searah lintasan, dan `abrupt` ditekan pas `localMatch && consistentWalk`. Mitigasinya: cek rival, `C>=.70` di `good`, dan `C>=.74` di `FollowTurn`. Pencarian ulang di LOST (scan seluruh frame) nambah sekitar 6-8 ms per tick selama LOST, masih jauh di bawah periode 125 ms.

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
| `WorshipChecks.cs` | Gerak, putar badan, WL di panggung ramai, kualitas Preview |
| `ScreenChecks.cs`, `SwitchChecks.cs` | Cek artefak visual dan kedipan pas pindah panel |

Buat dua tes layar (`ScreenChecks`, `SwitchChecks`), kompilasi masing-masing jadi EXE terpisah dengan referensi ke EXE aplikasi, taruh di folder yang sama. Butuh desktop interaktif. `ScreenChecks` nyimpen tangkapan jendela dan nerima argumen `scaled` buat monitor kedua; `SwitchChecks` nerima `large` buat ukuran 830 × 924. Jangan commit tangkapan layar tes atau data kamera asli.

## Yang jangan diubah

- Preview sampai 960 atau 1280 piksel, gambar analisis 320 atau 480 piksel dari pengambilan yang sama. Resolusi siaran OBS tetap.
- Bingkai turun sekitar 5% dari tinggi potongan dibanding 0.8.2, dalam batas sumber.
- Cek jendela Windows langsung di skala 100% dan 125%. Ekspor gambar doang pernah kelewatan teks numpuk dan kedipan pas pindah panel.
- Password WebSocket jangan masuk repo. Kredensial di `Tests.cs` cuma data simulasi.
