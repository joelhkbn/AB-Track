# Lanjut AB Track 0.8.4

Repo aktif di D:\Codex\Projects\AB-Track. Basis rilis sebelumnya c32e204 (v0.8.3). Branch kerja `v0.8.4-autoupdate-ui`. Baca `ubiquitous_language.md`, `README.md`, dan `Baca-Dulu.txt`.

## Perubahan v0.8.4

- **Pertahankan ukuran subjek** (toggle di Setelan, bawaan aktif, disimpan di `%APPDATA%\AB-Track\settings.json`): tinggi kotak kepala+dada saat Kunci jadi acuan; subjek mengecil → zoom in, membesar → zoom out; EMA + deadzone 7% + batas laju 0,60/s; clamp 1,10×–2,00×; clamp frame tetap di `AdvanceMotion`/`FrameTarget`. Ukuran ditahan saat DEGRADED, HOLD, LOST (LOST tetap lebar seperti v0.8.3), ambigu, dan saat manual Tahan/Lebar/Transform awal/Zoom operator. Tracking inti v0.8.3 tidak diubah.
- **UI disederhanakan**: mulai di layar utama operator (Preview besar, status, Kunci pilihan, Tahan, Lebar, Zoom). Setelan sederhana: Tahan (dtk), toggle Pertahankan ukuran subjek, Mulai otomatis, Pembaruan otomatis, Cek pembaruan, status versi, Lanjutan. Setelan > Lanjutan: Kepekaan, Gerak, Detail tracking, Transform awal. Panel Koneksi OBS hanya Port lokal, Password WebSocket, Sumber OBS, Demo, Putus, Hubungkan.
- **Auto-start opt-in**: HKCU `Software\Microsoft\Windows\CurrentVersion\Run` nilai `AB-Track` = `"<exe>" --autostart`, per pengguna tanpa admin; bisa dimatikan; tidak menyambung OBS otomatis. Saat update sukses, entri diarahkan ke versi baru; rollback tidak mengubah entri.
- **Auto-update opt-in + Cek pembaruan manual**: rilis stabil resmi `joelhkbn/AB-Track`; tag `vX.Y.Z`; draft/prerelease/suffix diabaikan; aset `AB-Track-<ver>-Windows.zip` (atau varian `-WL-Windows.zip`); wajib `sha256:<64 hex>` dari GitHub; URL aset harus prefix rilis resmi; ukuran & SHA-256 diverifikasi; ZIP diekstrak aman (whitelist 3 berkas + README opsional, tanpa path traversal/symlink/folder/entri berlebih, batas ukuran, versi EXE + ProductName cocok, cmd tanpa perintah jaringan); konfirmasi pengguna sebelum pasang; ditolak saat tracking/OBS tersambung; pemasang salinan EXE sendiri dengan backup + rollback; tidak menjalankan perintah dari jaringan. UI nonblocking; cek saat tracking tidak mengubah framing/instalasi/aplikasi.

## Hasil QA (kandidat 0.8.4)

- `Build.cmd test` EXIT 0 (148,6 detik): UiChecks 84, DemoChecks 10, WorshipChecks 79, RecoveryChecks 29, UpdateChecks 139, SizeChecks 29, self-test 51 → **421 PASS, 0 FAIL**; `--quality` 13 skenario sintetis **wrong=0**.
- Paket lokal: `D:\Codex\Outputs\OBS-CunTrack\0.8.4\AB-Track-0.8.4-Windows.zip` (EXE, Mulai-AB-Track.cmd, Baca-Dulu.txt). SHA-256 lokal `7500c9ef6625776e7593505a639ddcbd851b2836456c04efcb8bf95a67b4da5b`. Validator paket: VALID.
- Screenshot aman (Demo sintetis, tanpa data pribadi): `D:\Codex\Outputs\OBS-CunTrack\0.8.4\QA\screenshots\01-layar-utama-demo.png`, `02-setelan.png`, `03-setelan-lanjutan.png`; salinan docs `docs/demo.png`, `docs/setelan.png`, `docs/lanjutan.png`.
- Log QA lengkap: `D:\Codex\Outputs\OBS-CunTrack\0.8.4\QA\`.

## Batas yang jujur

- Belum diuji dengan kamera OBS asli, siaran live, atau laptop pengguna nyata. Auto-update diuji dengan fixture + server HTTP loopback; pemasangan diuji di folder sementara; auto-start diuji pada key registry uji `HKCU\Software\AB-Track-QA` (Run asli tidak disentuh).
- Uji gladi dengan singer berseragam dan pencahayaan asli tetap perlu. Tampilan identik tunggal masih bisa tertukar; siapkan Wide Manual.
- `ScreenChecks`/`SwitchChecks` desktop interaktif tidak dijalankan ulang pada sesi ini; layout diuji lewat DrawToBitmap pada beberapa ukuran dan UiChecks.

## Berikutnya

Rilis v0.8.4: commit, tag `v0.8.4`, push ke `joelhkbn/AB-Track`, publish GitHub Release dengan aset ZIP Windows dan SHA-256 sesuai paket lokal. Jangan ubah v0.8.3. Jangan force push.
