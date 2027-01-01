# Kamera Jernih

Kamera Jernih adalah aplikasi Windows untuk memperbaiki kamera laptop yang gelap, pucat, atau berkabut saat video call. Ada dua bagian:

- **Kamera Jernih V1** — aplikasi tray yang mengatur setelan kamera dengan profil siap pakai (Natural, Balanced, Smooth, Clean, Max Clean). Ini yang tersedia sekarang.
- **Kamera Jernih HD V2** — kamera virtual dengan filter warna, kontras, dan peredam noise. **V2 belum dirilis ulang.** Release V2.0.0 ditarik karena muncul bercak merah; perbaikan masih dikerjakan.

Untuk siapa: pengguna Windows 10/11 x64 dengan kamera USB `VID_0C45&PID_6366` (Sonix/Microdia, 720p).

**Unduh V1:** [GitHub Releases v1.0.0](https://github.com/joelhkbn/camera-laptop-hd/releases/tag/v1.0.0) — `KameraJernih-Setup.exe` (installer) atau `KameraJernih-1.0.0.zip` (paket lengkap). Cocokkan dengan `SHA256SUMS`.

## Cara pakai V1

1. Cek dulu ID kamera di Device Manager. Installer ini untuk kamera `VID_0C45&PID_6366`. Kalau ID kamera berbeda, jangan asal pakai installer ini.
2. Jalankan `KameraJernih-Setup.exe` dan setujui UAC. Installer memasang aplikasi di `C:\Program Files\KameraJernih\`, membuat shortcut Startup + Start Menu + entri Uninstall, lalu menjalankan tray app.
3. Klik kanan ikon **Kamera Jernih** di system tray untuk memilih profil. Bawaan: **Natural** (7,5 fps). Double-click ikon untuk apply ulang.
4. Tray app menerapkan profil saat login dan mengecek tiap 10 detik; kalau setelan kamera direset aplikasi lain, setelan dikembalikan.
5. Untuk melepas: Windows Settings → Apps → Kamera Jernih → Uninstall. Kamera dikembalikan ke default.

## Batas dan catatan

- V1 hanya mengubah kontrol kamera UVC lewat driver bawaan Windows. Tidak ada driver kernel baru dan tidak memakai OBS.
- Kamera tetap 720p dengan sensor kecil. Di ruangan redup, noise masih terlihat; nyalakan lampu atau hadapkan wajah ke sumber cahaya.
- Profil lebih terang menurunkan fps (Natural 7,5 fps; Max Clean 1,6 fps; Smooth 30 fps tapi butuh cahaya). Warna bisa sedikit berbeda tergantung lampu ruangan.
- **V2 belum dirilis.** Source V2 ada di folder `v2/` untuk pengembangan. V2 butuh Windows 10/11 64-bit, .NET Framework 4.8, dan FFmpeg dari WinGet. Uji V2 baru di Chrome; Zoom, Windows Camera, dan Meet belum diverifikasi. V2 memilih 15–16 fps demi kualitas gambar (bukan 30 fps).
- Instalasi V1 sudah diuji lewat mode silent `/install natural`, `/uninstall`, dan reinstall; GUI installer belum diklik manual. `CacheUVCControl` sudah diset; reboot penuh belum diuji (tray app apply ulang saat login).
- V1 dan V2 bisa dipasang berdampingan; V2 tidak menghapus V1.

<details>
<summary>Profil V1, uninstall V2, file repo, dan detail teknis</summary>

### Profil V1

| Profil | FPS | Exposure | Gain | Brightness | Contrast | Gamma | Catatan |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | --- |
| **Natural** | 7.5 | -3 | 0 | 48 | 40 | 120 | Warna paling natural, gerakan cukup |
| **Balanced** | 15 | -4 | 20 | 32 | 40 | 150 | Lebih halus, sedikit lebih pucat |
| **Smooth** | 30 | -5 | 40 | 32 | 44 | 180 | Paling halus, butuh cahaya |
| **Clean** | 3.6 | -2 | 0 | 16 | 36 | 110 | Lebih terang dan bersih, gerakan tersendat |
| **Max Clean** | 1.6 | -1 | 0 | 0 | 32 | 100 | Paling terang dan bersih, hampir still |
| **Default pabrik** | 30 | -6 | 0 | 0 | 32 | 100 | Setelan pabrik kamera (gelap) |

Semua profil memakai `Saturation 128`, `Hue 0`, `Sharpness 3`, `Backlight 1`, `WhiteBalance Auto`.

### Uninstall V2 (setelah dirilis ulang)

1. Hentikan Sesi V2 (klik **Stop**), tutup semua aplikasi kamera.
2. Buka **Settings → Apps → Installed apps → Kamera Jernih HD → Uninstall**, atau jalankan `KameraJernihHD-Setup.exe /uninstall` dari `C:\Program Files\KameraJernihHD\`.
3. V1 tetap terpasang. Untuk melepas V1, gunakan uninstaller V1.

### File dan source

- `dist/KameraJernih-Setup.exe`, `dist/KameraJernih-1.0.0.zip`, `dist/SHA256SUMS` — file V1.
- `comparison.png` — perbandingan visual V1.
- `src/` — source V1 (tray, camctl, installer).
- `v2/` — source dan panduan V2 (belum dirilis ulang), lihat [v2/README.md](v2/README.md).
- `checks/` — pemeriksaan otomatis.
- `DIARY.md` — catatan lengkap perjalanan debugging; `V2-HANDOFF.md` — status terbaru V2.
- `ARTICLE.md`, `ARTICLE-FB.txt` — artikel cerita debugging untuk grup Laptop Workplus.
- `ubiquitous_language.md` — istilah proyek.

### Detail teknis singkat

- Kamera: `USB\VID_0C45&PID_6366&MI_00` (Sonix/Microdia), driver UVC Microsoft `usbvideo.sys`, MJPEG 1280×720@30.
- V1 mengubah kontrol VideoProcAmp/CameraControl lewat DirectShow dan menyimpan `CacheUVCControl = 1` di registry perangkat supaya setelan bertahan.
- V2 memakai Media Foundation untuk kamera virtual, FFmpeg untuk filter gambar, dan panel Windows Forms.
- Filter V2 Natural: penghalusan spasial ringan, koreksi warna netral, peredam noise berbasis gerakan, warna hangat, kontras, dan sharpening ringan.
- V2 tidak memasang driver kernel; komponen virtual camera didaftarkan lewat `KJRegister.exe` dan bisa dilepas lewat uninstaller.
- Profil HD V2 memakai setelan kamera **Balanced** (exposure -4, target 15 fps).

</details>
