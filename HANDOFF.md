# Lanjut AB Track 0.8.3

Repo aktif di D:\Codex\Projects\AB-Track. Basis 9fb1d0e. Perbaikan WL, RecoveryChecks.cs dan docs/setelan.png disertakan bersama catatan ini di main. Baca ubiquitous_language.md. Pertahankan versi 0.8.3 dan semua tes. Minta izin untuk commit dan push berikutnya.

## Hasil yang sudah aman

- Paket Windows dan source ada di D:\Codex\Outputs\OBS-CunTrack\0.8.3-WL. Log di subfolder QA dan D:\Codex\Work\OBS-CunTrack\wl083.
- Build.cmd test exit 0, 215 PASS, 0 FAIL. UI 81, demo 10, WorshipChecks 48 (44 lama dan 4 HiddenAtCrossing), RecoveryChecks 25, self-test 51. Quality 13 skenario wrong=0.
- Tracking.cs memakai pencarian global tunggal saat HOLD/LOST. Tidak boleh jatuh ke pencarian lokal setelah kandidat ditolak. Dua gambar berurutan wajib cocok. Jika ambigu, tunggu Kunci pilihan manual. ProfileReplaced menahan saat siluet sempit tiba-tiba digantikan singer lebar. Uji kecepatan 3–6 mengikuti 25/25 sebelum hilang, wrong=0. WL diam saat singer lewat 46/46.
- RecoveryChecks menguji EXE asli dengan interval simulasi 125 ms. Tick 235 HOLD, tick 250 Q 0,978 kandidat 1/2, tick 251 TRACKING dan Goal aktif. Tahan 1,5 melalui LOST, 2,1 dan 2,4 melalui HOLD. DemoPulpit 284/285, sisi lain 11/12.
- Form.cs menggambar mimbar di depan. Studio.cs menghubungkan slider dan input presisi 0,75–10 detik. README dan gambar diperbarui.

## Yang perlu dilanjutkan

ScreenChecks lulus 100% dan 125%. SwitchChecks pada 520x600 lulus sendiri, p95 30,9 ms. Pada 830x924 p95 52,8–65,8 ms, batas 60 ms, tanpa kilatan. Saat CPU sibuk uji paralel kedua ukuran melampaui batas. Jalankan sendiri di desktop interaktif. Kompilasi ScreenChecks.cs dan SwitchChecks.cs secara terpisah dengan csc .NET Framework dan referensi ke EXE hasil build, taruh di folder yang sama. Jalankan SwitchChecks.exe dan SwitchChecks.exe large. Periksa Studio.cs ToggleDrawer, PaintStudio dan Blit. Pertahankan proteksi kedipan. Kalau mengubah kode jalankan ulang seluruh suite dan kemas ulang ZIP.

Belum diuji kamera OBS asli. Uji gladi dengan singer berseragam dan pencahayaan asli. Tampilan identik tunggal masih bisa tertukar. Siapkan Wide Manual.

Percobaan menggambar hanya area klip di Blit tersimpan sementara di folder kerja Trial.cs. Jangan pakai kandidat itu. SwitchChecks tidak mendapat sampel layar (0/0) dan ScreenChecks melaporkan Test window obstructed LiveStart. Build lulus tetap utuh. Ulangi pada desktop yang terlihat sebelum memutuskan optimasi.
