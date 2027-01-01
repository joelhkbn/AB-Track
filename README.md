# AB Track

AB Track adalah aplikasi Windows yang membuat kamera di OBS Studio mengikuti pembicara atau WL (pemimpin pujian). Kamu pilih orangnya sekali, lalu bingkai kamera bergerak mengikutinya saat ia berjalan di panggung.

Untuk siapa: operator kamera dan operator OBS di ibadah atau acara. AB Track hanya menggeser bingkai kamera. Aplikasi ini tidak memindah scene, tidak menyentuh teks ayat, mixer, atau audio.

**Unduh:** [GitHub Releases resmi](https://github.com/joelhkbn/AB-Track/releases/latest) — versi terbaru **0.8.12**, paket portabel `AB-Track-0.8.12-Windows.zip` (beserta file `.sha256`).

![Mode Dasar AB Track](docs/dasar.png)

## Cara pakai singkat

1. Unduh ZIP dari GitHub Releases, lalu ekstrak ke satu folder. Buka `AB-Track-0.8.12.exe` atau `Mulai-AB-Track.cmd`.
2. Saat pertama dibuka, aplikasi masuk **Demo offline**. Coba dulu di sini: tarik kotak rapat dari kepala sampai dada figur hijau, lalu klik **Kunci pilihan**.
3. Untuk OBS: buka **OBS → Tools → WebSocket Server Settings**, aktifkan server WebSocket lokal. Di AB Track, klik pil status koneksi, isi port dan password WebSocket (bukan stream key), lalu klik **Hubungkan**.
4. Pilih kamera asli pembicara kalau diminta, tarik kotak rapat mengelilingi kepala dan dada, lalu klik **Kunci pilihan**.
5. Uji di gladi: minta pembicara berjalan ke kiri/kanan, menjauh, mendekat, lalu pindah manual antara scene Kamera dan Pembacaan Firman. Tekan **Tahan** atau `Spasi` kapan saja untuk mengambil alih.

## Yang perlu disiapkan di OBS

- Pakai satu aplikasi pengontrol kamera saja. Pertahankan nama scene `CunTrack - Frame` dan sumber kamera yang sudah berfungsi.
- Scene `CunTrack - Frame` berisi kamera langsung dengan ikon mata aktif dan **Fit to Screen**. Jangan beri filter crop pada kamera mentah; taruh ayat dan overlay di scene luar.
- Di scene **Kamera**, tambahkan scene `CunTrack - Frame` sebagai sumber. Di scene **Pembacaan Firman**, tambahkan scene yang sama di atas sumber ayat, lalu atur ukurannya sebagai PiP.
- Jangan membuka perangkat kamera yang sama sebagai dua sumber terpisah atau menggandakan audio.
- Jangan mengatur transform di OBS saat tracking aktif. Klik **Tahan** dulu. **Putus** atau menutup aplikasi tidak memulihkan crop otomatis; klik **Transform awal** sebelum **Putus** kalau ingin kembali ke transform lama.
- Koneksi OBS hanya lokal (`127.0.0.1`). Jangan membuka port router dan jangan mengirim password WebSocket ke siapa pun.

## Tampilan dan kontrol

- **Tiga mode tampilan:** **Dasar**, **Lanjutan**, dan **Ahli**. Mode hanya mengubah tampilan kontrol; target, framing, zoom, setelan, dan koneksi OBS tidak berubah.
- **Kunci pilihan** memulai tracking pada kotak yang kamu tarik. **Tahan** menghentikan bingkai di posisi sekarang. **Lebar** mengembalikan gambar penuh. **Zoom** mengatur potongan gambar; `1,30×` memberi ruang tambahan.
- **Pertahankan ukuran subjek** (aktif secara bawaan) menjaga ukuran kepala dan dada saat kamu mengunci pilihan. Subjek menjauh membuat zoom in bertahap; subjek mendekat membuat zoom out bertahap. Batas zoom `1,10×–2,00×`.
- **Mode Khotbah** (bawaan) untuk satu pembicara. **Mode WL / grup** (opsional di **Setelan**) untuk WL yang dikunci manual di panggung ramai.
- **Mode gelap** opsional di **Setelan**.
- **Mulai otomatis** dan **Pembaruan otomatis** bersifat opsional (bawaan mati). Pembaruan memeriksa rilis stabil resmi `joelhkbn/AB-Track` dan memverifikasi SHA-256 sebelum memasang.

## Arti status

| Status | Artinya |
| --- | --- |
| Mengikuti · TRACKING | Bingkai mengikuti target. |
| Sinyal lemah · DEGRADED | Sebagian pola masih cocok; gerakan lebih hati-hati dan ukuran subjek ditahan. |
| Menunggu · HOLD | Bingkai berhenti di posisi terakhir; outline kuning menandai kotak terakhir yang andal. |
| Target hilang · LOST | Bingkai kembali lebar; pelacak tetap mencari di seluruh gambar. |
| Dua target mirip | Kunci ulang otomatis diblokir. Tunggu sampai target terlihat jelas, lalu pilih ulang manual. |

## Batas dan keamanan

- AB Track mencocokkan warna, bentuk, dan pola pakaian. **Dua orang yang tampak identik bisa tertukar**, terutama kalau hanya satu yang terlihat. Pantau Preview, siapkan scene **Wide Manual** untuk cadangan, dan tekan **Tahan** kalau ragu.
- Semua bukti QA 0.8.12 memakai stimulus **sintetis dan Demo offline**, bukan footage asli. Kamera OBS asli, siaran live, dan laptop pengguna nyata **belum diuji**. Uji gladi dengan singer berseragam dan pencahayaan asli tetap perlu.
- Analisis dibatasi maksimal **15 Hz** dan label aktual Hz adalah hasil terukur, bukan FPS OBS. Opsi 24/30 Hz untuk analisis ditunda.
- Aplikasi berjalan di Windows dengan **.NET Framework 4.x**.
- Panduan lengkap: [Baca-Dulu.txt](Baca-Dulu.txt). Istilah proyek: [ubiquitous_language.md](ubiquitous_language.md).

<details>
<summary>Detail teknis, QA 0.8.12, build, dan tes</summary>

### Perubahan 0.8.12

Hotfix publik 0.8.12 menaikkan batas analisis/capture dari 8 Hz ke 15 Hz (adaptif terhadap beban, tanpa antrean frame basi). Gate temporal tracking memakai `dt` waktu nyata sehingga semantik 8 Hz lama dipertahankan pada 15 Hz. Kontrol framing 15/24/30 Hz, mode Khotbah/WL, tema, dan layout tidak diubah; opsi analisis 24/30 Hz ditunda.

### QA terakhir (0.8.12)

- `Build.cmd test` pada EXE final: **1970 PASS, 0 FAIL**.
- `--self-test` / `--quality`: 51 checks; 13 skenario sintetis **wrong=0**.
- Smoke cadence 15 Hz (Demo offline sintetis 3,2 dtk): cap 15,0 Hz; aktual capture/analysis 15,05 Hz; 48 frame berbeda.
- Smoke gate temporal 15 Hz: HOLD→LOST 2,40 dtk; konfirmasi relock pada sampel ke-3 (~0,125 dtk).
- Paritas Khotbah 8 Hz v1/v2b: 367/455 baris, 0 diff pada 30 kolom inti.
- Belum dijalankan ulang pada 0.8.12: matriks WL lengkap V3/V3b/V4/zigzag dan pengukuran kamera OBS asli/live. Jalur screenshot OBS pada 15 Hz belum diukur live; label aktual Hz menunjukkan angka lebih rendah bila RPC/mesin tidak sanggup.
- Auto-update diuji dengan fixture dan loopback, bukan mengunduh rilis produksi sungguhan; pemasangan diuji di folder sementara.

### Mode tampilan dan setelan

- **Dasar:** preview 16:9 besar, pil status, dock Kunci pilihan, Tahan, Lebar, Zoom, toggle Pertahankan ukuran subjek.
- **Lanjutan:** preview + baris status, inspector Tuning Kamera (Kepekaan, Frame / gerak 30/24/15 Hz, Batas autozoom 1,50× / 1,75× / 2,00×).
- **Ahli:** inspector Diagnostik, Log diagnostik read-only, tombol Transform awal, Rincian lanjutan.
- **Setelan:** Mode gelap, Mode WL / grup, Tahan (0,75–10 dtk, bawaan 2,40), Detail tracking 320/480, Mulai otomatis, Pembaruan otomatis, Cek pembaruan, Tentang.
- **Koneksi OBS:** Port lokal, Password WebSocket, Sumber OBS, Demo, Putus, Hubungkan.
- Pilihan disimpan di `%APPDATA%\AB-Track\settings.json`. Mulai otomatis menulis nilai `AB-Track` di `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` (tanpa admin) dan hanya membuka aplikasi saat login; tidak otomatis menyambung OBS.

### Build dan tes

Di Windows dengan .NET Framework 4.x, jalankan dari folder source. Tidak perlu NuGet.

```bat
Build.cmd
Build.cmd test
```

Tutup dulu EXE hasil build sebelum kompilasi ulang. Paket portabel berisi EXE, `Mulai-AB-Track.cmd`, dan `Baca-Dulu.txt`. Tes memakai gambar sintetis, WebSocket simulasi, server HTTP loopback, dan registry uji di bawah `HKCU\Software\AB-Track-QA` (tidak menyentuh startup asli).

</details>
