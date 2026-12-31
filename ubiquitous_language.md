# AB Track 0.8.4

Istilah tampilan dan panduan operator di bawah ini berlaku untuk jendela utama dan dialog Pilih sumber kamera.

## Koneksi OBS

- **Demo offline** memakai gambar simulasi tanpa mengendalikan OBS. **OBS lokal** berarti sumber kamera sudah terhubung ke OBS di komputer ini. **Tidak terhubung** berarti AB Track tidak mengendalikan OBS. Ketiganya tidak menunjukkan apakah siaran sedang berlangsung.
- **Sumber OBS** adalah kamera asli pembicara dalam scene `CunTrack - Frame`. **Detail tracking** menentukan lebar gambar untuk analisis. **Hubungkan** memakai port lokal dan password WebSocket. **Putus** memutus koneksi tanpa mengembalikan transform.
- **Transform awal** memulihkan transform saat terhubung. Gunakan sebelum Putus.

## Preview dan kontrol

- **Preview** menampilkan gambar sumber atau simulasi. **Bingkai tayang** adalah garis putih putus-putus yang menandai area hasil potong.
- **Kunci pilihan** mulai mengikuti pembicara dalam kotak yang ditarik operator.
- **Tahan** menghentikan gerakan di posisi terakhir. Spasi atau Esc berlaku saat jendela aktif sesuai aturan input versi 0.7. **Lebar** mengembalikan bingkai penuh.
- **Zoom** mengatur pembesaran digital. **Setelan** sederhana memuat **Tahan (dtk)** (slider atau angka 0,75–10 detik, bawaan 2,40), **Pertahankan ukuran subjek**, **Mulai otomatis**, **Pembaruan otomatis**, dan **Cek pembaruan**. **Setelan > Lanjutan** memuat **Kepekaan** pencocokan, **Gerak** untuk target pembaruan gerakan dalam Hz, **Detail tracking**, dan **Transform awal**. FPS siaran diatur di OBS.
- **Pertahankan ukuran subjek** menjadikan ukuran kepala+dada saat Kunci pilihan sebagai acuan: subjek mengecil membuat zoom in, membesar membuat zoom out, dengan deadzone, batas kecepatan, clamp 1,10×–2,00×, dan batas frame. Ukuran ditahan saat DEGRADED/HOLD/LOST/ambigu; Tahan, Lebar, Transform awal, dan Zoom operator selalu menang.

## Status tracking

- **Dijeda · PAUSED** berarti gerakan otomatis berhenti, termasuk saat memilih target.
- **Mengikuti · TRACKING** berarti pelacak mengikuti target.
- **Sinyal lemah · DEGRADED** berarti bukti visual melemah dan gerakan lebih hati-hati.
- **Menunggu · HOLD** berarti pelacak menahan bingkai sementara untuk mencari target yang sama.
- **Target hilang · LOST** berarti waktu menunggu habis. Saat tersambung, bingkai kembali lebar.
- **Cocok** mengukur kecocokan visual dari 0 hingga 100. Skor ini tidak memastikan identitas.

## Panel pada jendela utama

- **Koneksi WebSocket** adalah panel yang dibuka dari tombol **Koneksi OBS**. Panel memuat Port lokal, Password WebSocket, Sumber OBS, Demo, Putus, dan Hubungkan. Detail tracking ada di Setelan > Lanjutan.
- **Analisis** adalah pembacaan gambar untuk mencari target, maksimal 8 Hz. Indikator ini menampilkan batas laju pembacaan.
- **Panduan** di bawah Preview menunjukkan tindakan berikutnya atau pesan dari pelacak dan koneksi.
- **OBS Terdeteksi** berarti proses OBS Studio berjalan di Windows. **OBS tidak aktif** berarti proses tersebut tidak terdeteksi. Indikator ini terpisah dari status koneksi dan siaran.

## Tracking Kamera

- **Tracking Kamera** adalah tampilan utama. **Tracking** di navigasi kiri menutup panel dan memperbesar Preview tanpa memulai atau menghentikan tracking.
- **OBS** membuka panel Koneksi WebSocket. Tombol **Koneksi OBS** membuka atau menutup panel yang sama. Hanya **Hubungkan** yang memulai koneksi.
- **Setting** dan tombol roda gigi mengakses panel Setelan. **Tentang** menampilkan versi, pembuat aplikasi, dan pintasan.
- **Mulai otomatis** adalah opsi opt-in per pengguna Windows (HKCU Run, tanpa admin) yang hanya membuka aplikasi saat login, tidak menyambung OBS otomatis. **Pembaruan otomatis** adalah opsi opt-in untuk memeriksa rilis stabil resmi GitHub; **Cek pembaruan** selalu tersedia manual. Pemasangan butuh konfirmasi dan ditolak saat tracking/OBS aktif.
- **Minimalkan** mempertahankan aplikasi berjalan. **Tutup** memakai alur penutupan yang sudah ada.


## Pembicara berjalan dan berputar

- **Bingkai tayang** turun 5% dari tinggi hasil potong dibandingkan 0.8.2 untuk memberi ruang lebih banyak pada badan. Seluruh bingkai tetap di dalam gambar sumber.
- **Putar badan** mengubah lebar tampilan pembicara saat ia beralih dari menghadap depan ke samping. Pelacak memeriksa arah gerak dan pola visual di sekitar target terkunci. Jika dua orang sama-sama cocok, HOLD tetap berlaku. Jika identitas ambigu, gunakan Kunci pilihan lagi.
- **Detail tracking** menentukan lebar gambar analisis. Pada sumber yang cukup besar, 320 standar memakai Preview selebar 960 piksel dan 480 detail memakai Preview selebar 1280 piksel. Preview dan analisis berasal dari satu gambar pada waktu yang sama. Resolusi keluaran OBS tidak diubah.
- **WL** adalah pemimpin pujian yang dipilih operator dengan Kunci pilihan. Target tetap WL selama gerak, posisi dan tampilan masih mendukung. Seragam orang lain saja tidak cukup untuk memindahkan kunci. Jika bukti tidak cukup saat berpapasan, tahan bingkai dan minta kunci ulang jika target hilang.
- **Pola awal** (anchor) adalah contoh warna, bentuk dan pakaian dari Kunci pilihan. Pola ini tetap selama kunci aktif.
- **Kunci ulang otomatis** mencari kecocokan dengan pola awal di seluruh gambar saat HOLD atau LOST. Kandidat pertama perlu dikonfirmasi di gambar berikutnya sebelum bingkai mengikutinya. Bagian bawah yang sedikit tertutup mimbar boleh didukung oleh kecocokan kuat kepala dan dada.
- **Identitas ambigu** berarti dua kandidat berbeda sama-sama meyakinkan. Pelacak menahan gerakan mengikuti target dan menunggu Kunci pilihan manual, termasuk setelah LOST.
