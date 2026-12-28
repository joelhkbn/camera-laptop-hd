# Kamera Jernih — perbaikan kamera laptop (USB Camera VID_0C45&PID_6366)

Paket ini memperbaiki kualitas kamera bawaan laptop **USB Camera** (`USB\VID_0C45&PID_6366&MI_00`) di level kontrol UVC + auto-apply, tanpa OBS dan tanpa driver kernel baru. Kamera ini memakai driver UVC bawaan Windows (`usbvideo.sys`), jadi yang diubah adalah setelan kontrol UVC kamera (brightness, contrast, gamma, saturation, gain, exposure, white balance, sharpness) dan cara setelan itu dipertahankan.

## V1.1 Adaptive (branch pengembangan)

Biner dan tautan rilis v1.0.0 masih versi lama. Bangun versi ini dengan `src\build-all.cmd` dari salinan kerja terpisah. Hasilnya ada di `src` dan `dist`. Windows memerlukan .NET Framework 4.8. Tidak perlu FFmpeg untuk menjalankan Otomatis.

**Instalasi baru** memakai Otomatis dengan status belum diukur. Pembaruan tanpa pilihan baru mempertahankan profil lama. Klik kanan ikon tray lalu pilih **Profil kamera → Otomatis** atau **Ukur ulang**. Lampu kamera bisa menyala. Tutup dulu aplikasi lain yang menggunakan webcam. Tidak ada foto atau video yang disimpan.

- Otomatis membaca satu frame setelah sekitar satu detik. Kecerahan di bawah 125 memilih Balanced (target 15 fps), selebihnya Smooth (target 30 fps). Ini ambang awal dari gambar dengan pengaturan saat ini. Perubahan profil, komposisi gambar dan pencahayaan bisa memengaruhi hasil.
- Saat login, Otomatis menampilkan pilihan terakhir tanpa membuka kamera. Jika driver mereset kontrol, klik **Ukur ulang**. Timer 10 detik hanya berlaku untuk profil manual.
- Perintah mandiri `camctl auto` mengukur dan menerapkan satu kali. Contoh sukses `OK balanced Y=84`. Kode keluar 0 berarti sukses, 1 kamera target tidak unik atau tidak ditemukan, 2 penerapan gagal, 3 kamera sibuk atau pengukuran gagal. CLI tidak menyimpan pilihan tray. Keluar dari tray manual sebelum menguji CLI agar timer tidak mengganti hasilnya.
- Kamera target ditentukan melalui jalur USB yang unik. Deteksi sibuk memakai indikasi Windows dan akses stream. Indikasi penggunaan webcam lain juga bisa memblokir operasi. Kegagalan setelah kontrol mulai ditulis bisa meninggalkan sebagian pengaturan berubah.
- Lihat [istilah proyek](ubiquitous_language.md) dan [uji lokal](checks/README.md).

## Download (Windows 10/11 x64)

Installer Windows ada di [Releases v1.0.0](https://github.com/joelhkbn/camera-laptop-hd/releases/tag/v1.0.0):

- `KameraJernih-Setup.exe` — installer (self-elevate UAC, GUI Install/Uninstall; support `/install <profil>` dan `/uninstall`).
- `KameraJernih-1.0.0.zip` — paket installer + README + DIARY + comparison.
- `SHA256SUMS` — checksum file.

Source code ada di folder `src/`.

## Kenapa kameranya jelek?

- Default pabrik: `Gain 0`, `Exposure -6` (sekitar 1/64 s), `Brightness 0`, `Gamma 100`. Di ruangan redup hasilnya hampir hitam.
- Tweak OBS (brightness 47, gamma 298, gain 20, contrast 52) menaikkan gambar dengan cara menguatkan noise sensor; hasilnya terang tapi washed-out dan berisik.
- Kamera ini hanya 720p (1280x720 MJPEG 30 fps) dengan sensor kecil. Kamera HP punya sensor jauh lebih besar dan computational photography, jadi di cahaya redup kamera ini tidak akan 100% menyamai HP. Dengan setelan yang benar + cahaya ruangan yang cukup, hasilnya jauh lebih bersih dan natural.

## Yang dilakukan installer

1. Menulis `CacheUVCControl = 1` di registry hardware kamera (`HKLM\SYSTEM\CurrentControlSet\Enum\USB\VID_0C45&PID_6366&MI_00\<instance>\Device Parameters`). Ini fitur driver UVC Windows supaya nilai kontrol UVC (brightness, contrast, gain, gamma, hue, saturation, sharpness, white balance) bertahan setelah reboot.
2. Untuk profil manual, menerapkan profil UVC pilihan lewat DirectShow (`IAMVideoProcAmp` + `IAMCameraControl`), lalu melakukan warm-up stream supaya setelan langsung aktif untuk aplikasi berikutnya.
3. Memasang tray app **Kamera Jernih** yang otomatis menerapkan profil manual saat login dan mengecek tiap 10 detik (kalau ada aplikasi yang mereset kontrol kamera, setelan dikembalikan).
4. Membuat shortcut Startup, shortcut Start Menu, dan entri Uninstall di Windows.

Tidak ada driver kernel yang dipasang. Kamera tetap memakai driver UVC Microsoft; installer hanya mengatur kontrol UVC dan registry device.

## Profil kamera

Klik kanan ikon **Kamera Jernih** di system tray → **Profil kamera**.

| Profil | FPS | Exposure | Gain | Brightness | Contrast | Gamma | Catatan |
|---|---:|---:|---:|---:|---:|---:|---|
| **Natural** | 7.5 | -3 | 0 | 48 | 40 | 120 | Warna paling natural, gerakan cukup untuk streaming/talking head |
| **Balanced** | 15 | -4 | 20 | 32 | 40 | 150 | Lebih halus, sedikit lebih pucat |
| **Smooth** | 30 | -5 | 40 | 32 | 44 | 180 | Paling halus, warna paling pucat (butuh cahaya) |
| **Clean** | 3.6 | -2 | 0 | 16 | 36 | 110 | Lebih terang & bersih, gerakan tersendat |
| **Max Clean** | 1.6 | -1 | 0 | 0 | 32 | 100 | Paling terang & bersih, hampir still |
| **Default pabrik** | 30 | -6 | 0 | 0 | 32 | 100 | Setelan pabrik kamera (gelap) |

Semua profil memakai `Saturation 128`, `Hue 0`, `Sharpness 3`, `Backlight 1`, `WhiteBalance Auto`.

Tradeoff utamanya adalah **fps vs noise**: semakin panjang exposure (angka exposure makin mendekati -1), semakin terang dan bersih, tapi fps turun. Di ruangan yang lebih terang, profil **Balanced** atau **Smooth** bisa terlihat lebih baik; di ruangan redup, **Natural** atau **Clean** lebih cocok.

## Cara pakai

- Setelah install, tray app jalan otomatis. Ikon kamera kecil muncul di system tray.
- Klik kanan ikon → pilih profil. Perubahan langsung diterapkan.
- Klik dua kali ikon → terapkan ulang profil manual aktif.
- **Reset ke default kamera** → kembalikan kamera ke setelan pabrik (tray app akan memakai profil `default`).
- **Buka README** → buka file ini.
- **Keluar** → tray app berhenti; setelan kamera tetap seperti terakhir.

Untuk hasil terbaik: nyalakan lampu ruangan atau hadapkan wajah ke sumber cahaya. Kamera ini sangat kekurangan cahaya di ruangan redup.

## Uninstall

- Lewat **Settings → Apps → Installed apps → Kamera Jernih → Uninstall**, atau
- Jalankan `KameraJernih-Setup.exe /uninstall` dari `C:\Program Files\KameraJernih\`, atau
- Buka installer lalu klik **Uninstall**.

Uninstall akan menghentikan tray app, menghapus shortcut, menghapus `CacheUVCControl`, dan mengembalikan kontrol kamera ke default pabrik.

## Hasil verifikasi v1.0.0 (28–29 Des 2026)

- Installer silent (`/install natural`) berhasil: file ke `C:\Program Files\KameraJernih\`, `CacheUVCControl=1`, profil `natural` aktif (`MATCH natural: yes`), Startup shortcut, Start Menu shortcuts, entri Uninstall, tray app jalan.
- Tray auto-ensure: setelah kamera di-reset ke default, dalam ≤13 detik tray app mengembalikan profil `natural`.
- Uninstall lewat copy temp (`/uninstall-run`) berhasil menghapus `C:\Program Files\KameraJernih\`, Startup shortcut, Start Menu folder, entri Uninstall; install ulang setelahnya berhasil.
- Capture final: `natural` YAVG 101.9 / SAT 5.23 (7.5 fps); `maxclean` YAVG 128.0 / SAT 7.01 (1.6 fps). Lihat `comparison.png` untuk perbandingan default vs tweak OBS vs HP vs profil kita.
- Persistensi `CacheUVCControl` setelah reboot penuh belum diuji; tray app + Startup shortcut tetap apply ulang saat login.

## File

- `dist/KameraJernih-Setup.exe` — installer final (self-elevate UAC, GUI Install/Uninstall; support `/install <profil>` dan `/uninstall`).
- `dist/KameraJernih-1.0.0.zip` — paket installer + README + DIARY + comparison.
- `dist/SHA256SUMS` — checksum SHA-256 untuk installer dan paket zip.
- `comparison.png` — perbandingan visual.
- `src/camctl.cs` — tool kontrol UVC (apply/ensure/reset/status/watch/warm-up).
- `src/KameraJernih.cs` — tray app auto-apply.
- `src/Setup.cs` — source installer.
- `src/build-all.cmd` — build ulang semuanya dengan csc .NET Framework 4.8.
- `DIARY.md` — catatan lengkap perjalanan debugging, temuan, dan ide untuk model berikutnya.
- `ARTICLE.md` — artikel cerita debugging untuk grup Laptop Workplus (versi Markdown).
- `ARTICLE-FB.txt` — versi siap copy-paste ke postingan Facebook.
- `tests/` — hasil capture/eksperimen.
- `recon/` — hasil recon: probe Sonix XU, repo referensi, log, skrip elevated.

## Detail teknis singkat

- Device: `USB\VID_0C45&PID_6366&MI_00` (Sonix/Microdia), driver `usbvideo.sys` (Microsoft UVC), max format MJPEG 1280x720@30, YUY2 640x480@30 / 1280x720@10.
- Kontrol VideoProcAmp: Brightness -64..64 (default 0), Contrast 0..64 (32), Hue -40..40 (0), Saturation 0..128 (50), Sharpness 0..6 (3), Gamma 72..500 (100), WhiteBalance 2800..6500 (auto/manual), Backlight 0..2 (1), Gain 0..100 (0).
- Kontrol CameraControl: Exposure -13..-1 (default -6), mapping kasar: -13..-5 = 30 fps, -4 = 15 fps, -3 = 7.5 fps, -2 = 3.6 fps, -1 = 1.6 fps.
- Quirk penting: setelah kontrol diubah lewat DirectShow saat kamera tidak streaming, stream pertama masih memakai nilai lama; stream kedua baru memakai nilai baru. `camctl apply` mengatasinya dengan warm-up graph (start/stop stream sekali). Perubahan saat kamera sedang streaming langsung berlaku.
- `CacheUVCControl=1` sudah diset dan nilai VideoProcAmp bertahan setelah `pnputil /restart-device`; persistensi setelah reboot penuh belum diuji di sesi ini (lihat DIARY.md).
