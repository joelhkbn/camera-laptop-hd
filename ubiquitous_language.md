# Kamera Jernih

- **Kamera target** adalah satu perangkat DirectShow dengan jalur USB VID_0C45, PID_6366, MI_00. Nama tampilan tidak menentukan identitas. Nol atau beberapa kecocokan membatalkan operasi.
- **Profil manual** adalah salah satu dari natural, balanced, smooth, clean, maxclean dan default. Pengguna memilihnya secara langsung.
- **Otomatis** adalah mode bawaan instalasi baru. Nilai tersimpan `auto` berarti belum diukur. Nilai `auto:balanced` atau `auto:smooth` menyimpan hasil terakhir. Login dan timer tidak memulai pengukuran.
- **Ukur ulang** meminta satu pengukuran baru, sama seperti memilih Otomatis atau menjalankan `camctl auto`. Hanya permintaan eksplisit ini yang boleh memulai pengukuran.
- **Kecerahan** adalah rata-rata luma 0–255 dari sampel RGB kamera target dalam memori. Ambang awal 125 memilih Smooth (target 30 fps) atau Balanced di bawahnya (target 15 fps). Target bukan jaminan laju aktual.
- **Pemanasan** adalah pembukaan stream singkat agar kontrol UVC baru berlaku pada stream berikutnya.
- **Kamera sibuk** berarti ada indikasi penggunaan kamera oleh aplikasi lain atau akses stream ditolak. Bila terdeteksi sebelum penerapan, batalkan tanpa menulis kontrol.
