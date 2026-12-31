# Lanjut AB Track 0.8.5

Repo aktif di `D:\Codex\Projects\AB-Track`. Basis lokal `ef52404` (kandidat UI 3 mode) di atas rilis v0.8.4 (`f1c4799`). Branch kerja `v0.8.5-tier-modes`. Baca `ubiquitous_language.md`, `README.md`, dan `Baca-Dulu.txt`.

## Perubahan v0.8.5 (lokal)

- **UI native 3 mode** sesuai mockup 900 × 650 yang disetujui: header tetap dengan logo, **Dasar / Lanjutan / Ahli**, pil status koneksi, roda gigi Setelan, minimize/maximize/tutup; tanpa sidebar dan tanpa gambar/HTML di aplikasi.
- **Dasar**: preview 16:9 besar, pil status kaca gelap, dock Kunci pilihan / Tahan / Lebar / Zoom / toggle Pertahankan ukuran subjek.
- **Lanjutan**: preview + dock ringkas, baris status, inspector Tuning Kamera (Kepekaan, Frame / gerak, Batas autozoom 1,50×/1,75×/2,00×, toggle ukuran, perilaku scene).
- **Ahli**: inspector Diagnostik (badge status, Cocok/Alternatif/State/Bagian/Box/View/Goal, Log diagnostik read-only, Transform awal, Rincian lanjutan berisi Detail tracking + toggle ukuran).
- **Responsif minimum 500 × 580**: header ringkas di bawah 900 px, dock dua baris, drawer Setelan/Koneksi OBS setinggi tersedia, inspector rapi tanpa teks terpotong/tumpang tindih pada 500×580, 520×600, 720×580, 830×924, 900×650, 1366×768. 720×560 dijepit ke 720×580.
- **Keyboard**: Tab, panah kiri/kanan pada selector mode, Spasi/Enter mengaktifkan tombol yang fokus, Esc menahan frame, Spasi di luar tombol/input menahan frame; kontrol tersembunyi tidak masuk tab order.
- **Dipertahankan**: tracking/OBS/lock/zoom, Pertahankan ukuran subjek + batas autozoom, updater/startup opt-in, diagnostik/log nyata, Transform awal, pemulihan. Mode hanya mengubah tampilan; tidak memanggil/menulis OBS.
- **Tidak ada tray**: tidak ada ikon tray, minimize-to-tray, atau hotkey tray. Minimize hanya ke taskbar. Semua ide tray dibatalkan.
- **v0.8.5 lokal saja**: belum di-push, belum diberi tag, belum dibuat GitHub Release. v0.8.4 dan v0.8.3 tidak diubah.

## Hasil QA (kandidat 0.8.5)

- Full gate `Build.cmd test`: **EXIT 0, 181 detik** (bash 182,1 detik), log `D:\Codex\Outputs\OBS-CunTrack\0.8.5\QA\logs\full-gate.log`.
- Total **1970 PASS, 0 FAIL**: UiChecks 157, DemoChecks 10, WorshipChecks 79, RecoveryChecks 29, UpdateChecks 154, SizeChecks 32, TierChecks 1458, self-test 51.
- `--quality`: **13 skenario sintetis, wrong=0** (motion, scale_light, cross, occlude03, occlude10, occlude30, exit, replace_similar, partial_body, partial_head, partial_long, partial_replace, partial_body_tolerant).
- Paket lokal: `D:\Codex\Outputs\OBS-CunTrack\0.8.5\AB-Track-0.8.5-Windows.zip` (flat: `AB-Track-0.8.5.exe`, `Mulai-AB-Track.cmd`, `Baca-Dulu.txt`). SHA-256: `c0d11b4208560497a372ed8378831488af9d37d98958000be751555a74272f0a`. Validator paket: **VALID 3 files**.
- Screenshot aktual (Demo sintetis, native WinForms, bukan mockup): `D:\Codex\Outputs\OBS-CunTrack\0.8.5\QA\screenshots\01-dasar-900x650.png` sampai `08-koneksi-obs-900x650.png`; salinan docs `docs/dasar.png`, `docs/lanjutan.png`, `docs/ahli.png`, `docs/setelan.png`, `docs/koneksi.png`.
- Log QA lengkap: `D:\Codex\Outputs\OBS-CunTrack\0.8.5\QA\logs\`.

## Batas yang jujur

- Belum diuji dengan kamera OBS asli, siaran live, atau laptop pengguna nyata. Auto-update diuji dengan fixture + server HTTP loopback; pemasangan diuji di folder sementara; auto-start diuji pada key registry uji `HKCU\Software\AB-Track-QA` (Run asli tidak disentuh). OBS live dan instalasi pengguna tidak disentuh.
- `ScreenChecks`/`SwitchChecks` desktop interaktif tidak dijalankan pada sesi ini; layout dan visual diuji lewat screenshot DrawToBitmap, UiChecks, TierChecks, dan DemoChecks.
- Uji gladi dengan singer berseragam dan pencahayaan asli tetap perlu. Tampilan identik tunggal masih bisa tertukar; siapkan Wide Manual.

## Berikutnya

Rilis v0.8.5 menunggu izin eksplisit: push branch/commit, tag `v0.8.5`, dan publish GitHub Release dengan aset ZIP Windows + SHA-256. Jangan mengubah v0.8.4/v0.8.3, jangan force push, jangan menambah tray/close-to-tray/hotkey tray.
