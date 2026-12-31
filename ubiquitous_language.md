# AB Track 0.8.10

Istilah tampilan dan panduan operator di bawah ini berlaku untuk jendela utama dan dialog Pilih sumber kamera.

## Header dan tiga mode

- **Header** tetap tampil di semua mode: logo dan **AB Track / Studio Kamera**, selector **Dasar / Lanjutan / Ahli**, pil status koneksi (**Demo offline**, **OBS Terhubung**, **Menghubungkan…**, atau **Tidak terhubung**), tombol roda gigi **Setelan**, serta kontrol jendela minimize, maximize, dan tutup.
- **Mode Dasar** menampilkan preview 16:9 besar dengan pil status di kiri atas dan dock **Kunci pilihan**, **Tahan**, **Lebar**, **Zoom**, serta toggle **Pertahankan ukuran subjek**.
- **Mode Lanjutan** menampilkan preview dan dock ringkas di kiri, baris status di bawah preview, dan inspector **Tuning Kamera** di kanan: **Kepekaan**, **Frame / gerak**, **Batas autozoom** (1,50× / 1,75× / 2,00×), toggle **Pertahankan ukuran subjek**, dan info perilaku scene.
- **Mode Ahli** menampilkan inspector **Diagnostik**: badge status langsung, baris **Cocok / Alternatif / State / Bagian / Box / View / Goal**, **Log diagnostik** read-only, tombol **Transform awal**, dan **Rincian lanjutan** yang dapat dibuka untuk **Detail tracking** dan toggle **Pertahankan ukuran subjek**.
- Berpindah mode hanya mengubah tampilan kontrol. Target, framing, zoom, setelan, dan koneksi OBS tidak berubah. Mode dipilih lewat klik, Tab, panah kiri/kanan pada selector, lalu Spasi/Enter.
- **Tidak ada tray**: tidak ada ikon tray, minimize-to-tray, atau hotkey tray. **Minimalkan** hanya meminimalkan jendela ke taskbar Windows.

## Koneksi OBS

- **Demo offline** memakai gambar simulasi tanpa mengendalikan OBS. **OBS Terhubung** berarti WebSocket lokal sudah tersambung dan sumber kamera ditemukan. **Tidak terhubung** berarti AB Track tidak mengendalikan OBS. Status ini tidak menunjukkan apakah siaran sedang berlangsung.
- **Sumber OBS** adalah kamera asli pembicara dalam scene `CunTrack - Frame`. **Detail tracking** menentukan lebar gambar untuk analisis. **Hubungkan** memakai port lokal dan password WebSocket. **Putus** memutus koneksi tanpa mengembalikan transform.
- **Transform awal** memulihkan transform saat terhubung. Gunakan sebelum Putus. Tombol ini ada di mode **Ahli**.
- Drawer **Koneksi OBS** dibuka lewat pil status koneksi. Isinya Port lokal, Password WebSocket, Sumber OBS, Demo, Putus, dan Hubungkan.

## Preview dan kontrol

- **Preview** menampilkan gambar sumber atau simulasi. **Bingkai tayang** adalah garis putih putus-putus yang menandai area hasil potong.
- **Outline target aktual** adalah garis putus-putus berwarna di Preview yang mengelilingi kotak target pelacak: hijau untuk **LOCK/TRACKING**, kuning untuk **DEGRADED**, kuning pada kotak terakhir yang andal saat **HOLD**, dan tersembunyi saat **LOST**. Gaya, warna, dan pola putusnya berbeda dari **Bingkai tayang** putih; outline ini hanya digambar di Preview dan tidak pernah masuk output OBS.
- **Mode gelap** adalah tema tampilan opsional di drawer **Setelan** (toggle **Mode gelap**), default **Light** dan tersimpan sebagai `uiTheme` untuk pengguna ini. Tema charcoal/purple kontras tinggi berlaku di semua mode, drawer, dialog, field, slider, badge, dan log; toggle bisa dijangkau Tab. Mengganti tema hanya mengubah tampilan, tidak mengubah target, tracking, framing, OBS, atau startup.
- **Kunci pilihan** mulai mengikuti pembicara dalam kotak yang ditarik operator.
- **Tahan** menghentikan gerakan di posisi terakhir. **Esc** berlaku saat jendela aktif; **Spasi** juga menahan saat fokus di luar tombol/input. **Lebar** mengembalikan bingkai penuh.
- **Zoom** mengatur pembesaran digital. Drawer **Setelan** (tombol roda gigi) memuat **Tahan (dtk)** (slider atau angka 0,75–10 detik, bawaan 2,40), **Detail tracking**, toggle **Mulai otomatis**, toggle **Pembaruan otomatis**, **Cek pembaruan**, status pembaruan, dan **Tentang**.
- **Pertahankan ukuran subjek** menjadikan ukuran kepala+dada saat Kunci pilihan sebagai acuan: subjek mengecil membuat zoom in, membesar membuat zoom out, dengan deadzone, batas kecepatan, clamp 1,10×–2,00×, dan batas frame. Ukuran ditahan saat DEGRADED/HOLD/LOST/ambigu; Tahan, Lebar, Transform awal, dan Zoom operator selalu menang. Batas autozoom ada di mode Lanjutan.

## Status tracking

- **Dijeda · PAUSED** berarti gerakan otomatis berhenti, termasuk saat memilih target.
- **Mengikuti target · TRACKING** berarti pelacak mengikuti target.
- **Sinyal lemah · DEGRADED** berarti bukti visual melemah dan gerakan lebih hati-hati.
- **Menunggu · HOLD** berarti pelacak menahan bingkai sementara untuk mencari target yang sama; outline kuning menandai kotak terakhir yang andal.
- **Target hilang · LOST** berarti waktu menunggu habis; outline target disembunyikan. Saat tersambung, bingkai kembali lebar.
- **Cocok** mengukur kecocokan visual dari 0 hingga 100. Skor ini tidak memastikan identitas.

## Panel dan diagnostik

- Di mode **Dasar**, status ringkas tampil sebagai pil di kiri atas Preview. Di mode **Lanjutan** dan **Ahli**, baris status tampil di bawah Preview; peringatan HOLD, LOST, dan pilih ulang tetap terlihat.
- **Analisis** adalah pembacaan gambar untuk mencari target, maksimal 8 Hz; keterangannya ada di drawer Setelan.
- **Panduan** di Preview atau pesan drawer menunjukkan tindakan berikutnya atau pesan dari pelacak dan koneksi.
- **Log diagnostik** di mode Ahli bersifat read-only, ber-cap waktu, dan bisa digulir. **Rincian lanjutan** membuka Detail tracking dan toggle ukuran subjek di panel Ahli.

## Aplikasi

- **Mulai otomatis** adalah opsi opt-in per pengguna Windows (HKCU Run, tanpa admin) yang hanya membuka aplikasi saat login, tidak menyambung OBS otomatis. **Pembaruan otomatis** adalah opsi opt-in untuk memeriksa rilis stabil resmi GitHub; **Cek pembaruan** selalu tersedia manual. Pemasangan butuh konfirmasi dan ditolak saat tracking/OBS aktif.
- **Minimalkan** mempertahankan aplikasi berjalan di taskbar. **Tutup** memakai alur penutupan yang sudah ada.

## Pembicara berjalan dan berputar

- **Bingkai tayang** turun 5% dari tinggi hasil potong dibandingkan 0.8.2 untuk memberi ruang lebih banyak pada badan. Seluruh bingkai tetap di dalam gambar sumber.
- **Putar badan** mengubah lebar tampilan pembicara saat ia beralih dari menghadap depan ke samping. Pelacak memeriksa arah gerak dan pola visual di sekitar target terkunci; konsensus patch terlihat dan mask foreground/torso-core menjaga identitas saat dada/muka atau badan tertutup mimbar, tanpa menjadikan mimbar/latar sebagai bukti lock. Jika dua orang sama-sama cocok, HOLD tetap berlaku. Jika identitas ambigu, gunakan Kunci pilihan lagi.
- **Detail tracking** menentukan lebar gambar analisis. Pada sumber yang cukup besar, 320 standar memakai Preview selebar 960 piksel dan 480 detail memakai Preview selebar 1280 piksel. Preview dan analisis berasal dari satu gambar pada waktu yang sama. Resolusi keluaran OBS tidak diubah.
- **WL** adalah pemimpin pujian yang dipilih operator dengan Kunci pilihan. Target tetap WL selama gerak, posisi dan tampilan masih mendukung. Seragam orang lain saja tidak cukup untuk memindahkan kunci. Jika bukti tidak cukup saat berpapasan, tahan bingkai dan minta kunci ulang jika target hilang.
- **Pola awal** (anchor) adalah contoh warna, bentuk dan pakaian dari Kunci pilihan. Pola ini tetap selama kunci aktif.
- **Kunci ulang otomatis** mencari kecocokan dengan pola awal di seluruh gambar saat HOLD atau LOST. Kandidat pertama perlu dikonfirmasi di gambar berikutnya sebelum bingkai mengikutinya. Bagian bawah yang sedikit tertutup mimbar boleh didukung oleh kecocokan kuat kepala dan dada. Jalur visible-part v0.8.9 hanya menerima kandidat dengan konsensus bagian terlihat kuat, tanpa rival mirip, dan dua frame konsisten; raw score tinggi saja tidak cukup untuk mengunci rival.
- **Identitas ambigu** berarti dua kandidat berbeda sama-sama meyakinkan. Pelacak menahan gerakan mengikuti target dan menunggu Kunci pilihan manual, termasuk setelah LOST.
