# Kamera Jernih

- **Kamera target** adalah satu perangkat DirectShow dengan jalur USB VID_0C45, PID_6366, MI_00. Nama tampilan tidak menentukan identitas. Nol atau beberapa kecocokan membatalkan operasi.
- **Profil manual** adalah salah satu dari natural, balanced, smooth, clean, maxclean dan default. Pengguna memilihnya secara langsung.
- **Otomatis** adalah mode bawaan instalasi baru. Nilai tersimpan `auto` berarti belum diukur. Nilai `auto:balanced` atau `auto:smooth` menyimpan hasil terakhir. Login dan timer tidak memulai pengukuran.
- **Ukur ulang** meminta satu pengukuran baru, sama seperti memilih Otomatis atau menjalankan `camctl auto`. Hanya permintaan eksplisit ini yang boleh memulai pengukuran.
- **Kecerahan** adalah rata-rata luma 0–255 dari sampel RGB kamera target dalam memori. Ambang awal 125 memilih Smooth (target 30 fps) atau Balanced di bawahnya (target 15 fps). Target bukan jaminan laju aktual.
- **Pemanasan** adalah pembukaan stream singkat agar kontrol UVC baru berlaku pada stream berikutnya.
- **Kamera sibuk** berarti ada indikasi penggunaan kamera oleh aplikasi lain atau akses stream ditolak. Bila terdeteksi sebelum penerapan, batalkan tanpa menulis kontrol.

## V2
- **Kamera Jernih HD** adalah kamera virtual Windows 11 untuk pengguna aktif. Sumber Media Foundation mengirim NV12 1280 × 720 dengan target 30 frame unik per detik.
- **Sesi V2** dimulai lewat Mulai. Hanya satu sesi boleh menguasai kamera target. Stop menutup kamera virtual, melepaskan kamera fisik dan mengembalikan profil manual serta tray V1 jika sebelumnya aktif.
- **Frame terbaru** adalah gambar lengkap yang baru diterima dari kamera. Frame terpotong atau kedaluwarsa tidak boleh ditampilkan sebagai gambar baru.
- **Sumber Media Foundation** adalah komponen Windows yang terdaftar untuk meneruskan gambar dari aplikasi V2 ke klien kamera melalui pipa lokal. Saat aliran putus, gambar menjadi hitam.
- **Profil HD** adalah setelan sementara kamera target untuk Sesi V2 dengan setelan Balanced (exposure manual -4, target 15 fps). Sebelum Mulai, simpan profil manual yang terverifikasi. Bila profil awal tidak dikenal, batalkan agar tidak kehilangan setelan.
- **Pengendali sesi** adalah proses lokal yang mengawasi aliran, menghentikan sesi saat aplikasi ditutup dan memulihkan V1. Aplikasi tidak menyimpan gambar selama penggunaan biasa.
- **Koreksi warna netral** mengurangi semburat warna pada bagian terang berdasarkan sampel yang mendekati abu-abu. Koreksi dibatasi, diperhalus antarframe dan dikurangi di bayangan agar warna kulit tetap alami.
- **Pemulihan warna** adalah bagian dari Koreksi warna netral yang memperkuat warna merah yang lemah dan mengurangi semburat ungu pada tingkat terang menengah. Warna pekat, hitam dan sorotan terang tidak diperkuat.
- **Gambar pembanding** adalah cuplikan kamera lain dalam pencahayaan yang sama untuk menilai warna saat pengujian lokal. Gambar ini tidak diperlukan saat menjalankan Sesi V2.
- **Ketajaman adaptif** adalah pengolahan luma yang mempertegas batas objek dan meredam bintik pada area rata sesuai kontras di sekitarnya. Tahap ini mempertahankan warna hasil Koreksi warna netral dan tidak menambah frame.
- **V2 Natural** adalah jalur default Sesi V2 dengan filter spasial ringan tanpa perataan temporal, Koreksi warna netral, Peredaman noise berbasis gerakan, dan Penyesuaian warna hangat, tanpa Ketajaman adaptif atau AI. Ketajaman adaptif dan AI tetap eksperimental.
- **Peredaman noise berbasis gerakan** memakai riwayat luma dan warna dalam memori Sesi V2 untuk mengurangi grain di area diam. Area yang terdeteksi bergerak mengutamakan frame terbaru. Perubahan warna yang kuat langsung menggantikan warna lama. Tidak ada penambahan frame atau penantian frame berikutnya.
- **Penyesuaian warna hangat** adalah bagian V2 Natural yang menghangatkan warna, menaikkan saturasi ringan, dan menambah kontras agar warna kulit mendekati Max Clean dan gambar tidak berkabut. Tahap ini tidak menambah frame.
- **Peredaman bintik warna** mengurangi variasi warna lokal dalam satu frame sebelum Pemulihan warna. Tahap ini mempertahankan luma dan tidak menggunakan frame sebelumnya.
- **Panel V2** adalah jendela Kamera Jernih HD dengan status Sesi V2, laju frame terukur setelah filter (fps), serta tombol Mulai, Stop, Pasang komponen dan Lepas komponen.
- **V2 Detail** adalah jalur eksperimental dengan Koreksi warna netral dan Ketajaman adaptif di CPU. Tidak dipakai default karena dapat menimbulkan artefak watercolor saat objek bergerak.
- **AI AMD** adalah jalur eksperimental yang menjalankan model terlatih lewat OpenCL pada GPU AMD di atas V2 Detail. Jika jalur ini tidak tersedia atau terlalu lambat, jalur ini kembali ke V2 Detail. Tidak dipakai default.
- **Peredaman noise AI** mengestimasi luma bersih dari sampel di sekitar piksel menggunakan model yang dilatih dengan pola sintetis.
- **Super-resolution 2×** memperkirakan empat nilai luma per sampel dari bidang 640 × 360 untuk membentuk bidang 1280 × 720. Hasilnya dipadukan dengan luma kamera target. Resolusi keluaran kamera virtual tetap 1280 × 720.
