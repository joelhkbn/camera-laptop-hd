# Kamera Jernih HD · V2 untuk Windows 11 x64

## Installer single-file

Jalankan `KameraJernihHD-Setup.exe` (self-elevate UAC). Installer menyalin komponen ke `C:\Program Files\KameraJernihHD\`, mendaftarkan komponen V2, membuat shortcut Start Menu, entri Uninstall, lalu membuka panel. Mode silent: `/install /nolaunch`; uninstall: `/uninstall`.

1. Buka KameraJernihHD.exe seperti biasa. Jika komponen belum terpasang, klik Pasang komponen dan setujui UAC. Pemasangan cukup sekali untuk versi DLL yang sama. Jika akses ditolak karena tray V1 berjalan sebagai administrator, keluar dari tray lalu buka lagi dengan hak biasa.
2. Tutup preview kamera lain. Klik Mulai dan tunggu Aktif. Pilih Kamera Jernih HD (Windows Virtual Camera) di aplikasi video. Jika belum muncul, buka kembali daftar kamera atau aplikasi tujuan.
3. Tutup preview di aplikasi tujuan sebelum klik Stop. Tunggu Berhenti. Kamera virtual hanya tersedia selama Sesi V2. Pengendali sesi mencoba mengembalikan profil manual dan tray V1. Jika pemulihan gagal, tutup aplikasi kamera lalu pilih profil di V1.
4. Untuk melepas komponen V2, hentikan sesi, tutup semua klien lalu klik Lepas komponen dan setujui UAC. V1 tetap terpasang.

Panel V2 menampilkan status dan laju frame terukur. Tanda `--` berarti belum ada pengukuran aktif. Peredaman bintik warna pada V2 Natural hanya menghaluskan komponen warna di dalam setiap frame sebelum Pemulihan warna. Tekstur terang-gelap tetap diproses seperti sebelumnya.

Diperlukan kamera target tunggal, profil awal yang dikenal V1, FFmpeg dari WinGet pada %LOCALAPPDATA%\Microsoft\WinGet\Links\ffmpeg.exe dan .NET Framework 4.8. Gunakan satu klien pada satu waktu. Bila kamera sibuk, tutup klien lain. Profil HD memakai setelan Balanced (exposure -4, target 15 fps) agar wajah tetap terlihat di adegan redup/backlight; kamera virtual tetap 1280×720. Angka fps panel mengukur aliran setelah filter dan dapat berfluktuasi saat pemanasan. Jumlah frame terkirim menghitung pengiriman ke sumber Media Foundation.

Gambar diproses lokal di memori. Koreksi warna netral bekerja pada area terang. Pemulihan warna mengurangi semburat ungu dan memperkuat merah yang lemah pada tingkat terang menengah. Peredaman noise berbasis gerakan mengurangi grain di area diam dan mengutamakan frame terbaru saat ada gerakan. Warna dihangatkan dan kontras dinaikkan ringan agar tidak berkabut. Pada kondisi sangat gelap, detail halus masih bisa hilang. Tidak ada pengaturan tambahan.

Sesi V2 default memakai **V2 Natural**: filter spasial ringan tanpa perataan temporal, Koreksi warna netral, Peredaman noise berbasis gerakan, dan Penyesuaian warna hangat, tanpa Ketajaman adaptif atau AI. Panel menampilkan `V2 Natural`. V2 Detail dan AI AMD (Peredaman noise AI + Super-resolution 2×) tetap ada di kode dan tes sebagai jalur eksperimental, tetapi tidak dipakai default karena menimbulkan artefak watercolor saat objek bergerak. Model dilatih dari pola sintetis (`v2/model/train.py`) dan tidak memerlukan Python saat aplikasi berjalan.

Kamera HP hanya digunakan sebagai sumber Gambar pembanding saat pengujian. Aplikasi berjalan tanpa iVCam dan tetap memakai kamera target. Detail kecil bisa terlihat lembut saat cahaya redup. Sorotan di belakang subjek bisa membuat wajah terlihat gelap. Belum ada jaminan kompatibilitas semua aplikasi.

## Build dari akar repo

Jalankan .\v2\build.ps1 -Native dengan MSVC x64 dan Windows SDK 10.0.26100.0. Build berikutnya tanpa -Native menggunakan DLL dan host yang sudah ada. Jalankan lagi dengan -Native setelah mengubah kode native. Build menjalankan tes kontrol, frame, koreksi warna, sesi, panel, dan fallback AI tanpa menyalakan kamera, lalu menghasilkan `bin\KameraJernihHD-Setup.exe` (single installer). Tes sesi memakai ffmpeg.exe dari PATH untuk memeriksa kecerahan dan bintik gelap pada pola sintetis. Sumber pihak ketiga dan lisensi MIT dirujuk di native.ps1 dan LICENSE-*.txt.

Untuk menguji jalur GPU di mesin dengan AMD OpenCL:

```powershell
& 'D:\Codex\Build\camera-laptop-hd\v2-x64\AiChecks.exe' gpu
py checks\model.py
```
