# Kamera Jernih — kamera laptop jadi lebih enak dipakai video call

Kamera bawaan laptop sering kelihatan gelap, pucat, atau kalau dipakai video call berubah aneh: wajah seperti abu-abu, gerakan seperti cat air. **Kamera Jernih** memperbaiki itu tanpa OBS dan tanpa driver kernel baru.

Ada dua bagian:

- **Kamera Jernih V1** — mengatur setelan kamera lewat aplikasi tray (Natural, Balanced, Smooth, Clean, Max Clean).
- **Kamera Jernih HD V2** — kamera virtual bernama **Kamera Jernih HD** yang sudah membawa filter warna, kontras, dan peredam noise. Tinggal klik **Mulai**, pilih kamera di aplikasi video call, lalu klik **Stop**.

V1 dan V2 bisa dipasang berdampingan. V2 tidak menghapus V1.

## Status V2

**V2 belum dirilis ulang.** Release V2.0.0 sudah ditarik karena muncul bercak merah pada gambar. Perbaikan bercak merah sudah lolos uji offline dan Chrome 30 detik di build pengembangan, tetapi belum dirilis ulang ke publik.

Untuk sekarang, pakai **V1** di [Releases v1.0.0](https://github.com/joelhkbn/camera-laptop-hd/releases/tag/v1.0.0). Source V2 tetap ada di folder `v2/` untuk pengembangan.

Syarat V2 jika dijalankan dari source: Windows 10/11 64-bit, .NET Framework 4.8, dan FFmpeg dari WinGet (`%LOCALAPPDATA%\Microsoft\WinGet\Links\ffmpeg.exe`). Kamera target: **USB Camera** (`USB\VID_0C45&PID_6366&MI_00`).

## Sebelum → Sesudah

| Yang dirasakan | Dulu | Sekarang di V2 |
|---|---|---|
| Tampilan wajah | Gelap, pucat, atau abu-abu | Warna lebih hangat dan kulit lebih hidup, mendekati profil Max Clean |
| Gerakan | Berbayang dan seperti cat air saat kepala/rambut bergerak | Tidak berbayang; noise dikurangi hanya di area yang diam |
| Rambut dan mata | Terlihat lembut dan hilang detail | Detail rambut lebih terbaca, tanpa sharpen berlebihan |
| Kabut | Gambar terasa berkabut/washed-out | Kontras dinaikkan ringan supaya gambar lebih jelas |
| Cara pakai | Pilih profil manual di tray V1 | Buka panel, klik **Mulai**, pilih **Kamera Jernih HD**, klik **Stop** |
| Frame rate | Target 30 fps, kualitas sering dikorbankan | 15–16 fps dengan kualitas gambar yang lebih diutamakan |
| Instalasi | Beberapa file terpisah | Satu installer `KameraJernihHD-Setup.exe` |

### Cerita singkat perjalanannya

1. **V1** memperbaiki kamera dengan mengatur kontrol UVC lewat tray. Hasilnya lumayan, tapi pengguna masih harus memilih profil dan kualitasnya belum konsisten.
2. **V2 awal** menambahkan kamera virtual dan filter AI. Di satu frame hasilnya bagus, tapi begitu ada gerakan, wajah dan rambut berubah seperti cat air.
3. **V2 Natural** membuang perataan temporal yang bikin bayangan. Gerakan jadi lebih natural, tapi warna masih pucat dan gambar terasa berkabut.
4. **V2 AO3** menambahkan kehangatan warna, kontras, dan detail rambut yang lebih pas. Pengguna memberi nilai **74/100**; tes Chrome 30 detik mendapat **479/479 frame unik** dengan sekitar **16 fps**. Setelah dipakai lebih lama, muncul bercak merah pada area terang/netral. Release V2.0.0 ditarik; vibrance dihapus, suhu dibuat netral 6500 dengan kehangatan lembut hanya di midtone, dan pemulihan merah dihapus. Bercak merah hilang di uji offline dan Chrome 30 detik, tetapi V2 belum dirilis ulang.

## Apa itu Kamera Jernih HD?

Kamera Jernih HD adalah **kamera virtual**. Aplikasi video call tetap membaca kamera biasa, tapi yang mereka lihat adalah gambar yang sudah dirapikan oleh Kamera Jernih:

- Warna dihangatkan dan dikoreksi supaya kulit tidak pucat.
- Kontras dinaikkan ringan supaya tidak berkabut.
- Noise di area diam dikurangi tanpa membuat gerakan berbayang.
- Detail rambut dan wajah dipertahankan.

Semua diproses lokal di memori. Tidak ada gambar yang disimpan atau dikirim ke internet. Tidak memakai OBS dan tidak memakai iVCam.

## Cara pakai (setelah V2 dirilis ulang)

1. Jalankan `KameraJernihHD-Setup.exe` dan setujui UAC. Installer menyalin komponen ke `C:\Program Files\KameraJernihHD\` dan membuat shortcut **Kamera Jernih HD** di Start Menu.
2. Buka **Kamera Jernih HD** dari Start Menu. Jika komponen belum terpasang, klik **Pasang komponen** dan setujui UAC.
3. Tutup aplikasi kamera lain, lalu klik **Mulai** di panel. Tunggu status **Aktif**.
4. Di Zoom/Meet/Chrome/Windows Camera, pilih kamera **Kamera Jernih HD (Windows Virtual Camera)**.
5. Setelah selesai, tutup preview di aplikasi tujuan lalu klik **Stop**. Kamera fisik dan profil V1 akan dikembalikan.

Jika kamera sibuk, tutup aplikasi kamera lain lalu coba lagi. Gunakan satu aplikasi kamera pada satu waktu.

## Hasil tes

- Chrome 30 detik build perbaikan bercak merah: **480/480** hash frame unik di track, **476/476** di preview, sekitar **16 fps**. Stop mengembalikan profil `Balanced` dan tray V1.
- Uji offline build perbaikan: sekitar **38–42 fps** (p95 25–27 ms), tidak ada frame di atas 66 ms.
- Uji bercak merah offline: variasi warna dinding turun dari 5,88 ke 1,63 (Balanced) dan 7,43 ke 3,41 (Smooth); tidak ada lagi piksel bercak merah di uji bidang.
- Tes V2: `CheckV2` 25 pemeriksaan, `Session`, `UI`, `Neutral`, dan fallback AI lulus.
- Tes V1: 305 pemeriksaan lulus.
- **Belum diuji:** Zoom, Windows Camera, dan Meet belum diverifikasi di sesi ini. Yang sudah diuji adalah Chrome. Kompatibilitas semua aplikasi belum dijamin.

### Batasan yang perlu diketahui

- Kamera ini tetap 720p (1280×720) dengan sensor kecil. Di ruangan sangat redup, noise masih bisa terlihat.
- V2 memilih **15–16 fps** supaya kualitas gambar lebih bagus. Ini bukan kamera 30 fps.
- Warna dan kecerahan bisa sedikit berbeda tergantung lampu ruangan.
- Untuk hasil terbaik: nyalakan lampu ruangan atau hadapkan wajah ke sumber cahaya.

## V1 tetap ada

V1 adalah aplikasi tray **Kamera Jernih** yang mengatur kontrol UVC kamera. Profil V1:

| Profil | FPS | Exposure | Gain | Brightness | Contrast | Gamma | Catatan |
|---|---:|---:|---:|---:|---:|---:|---|
| **Natural** | 7.5 | -3 | 0 | 48 | 40 | 120 | Warna paling natural, gerakan cukup |
| **Balanced** | 15 | -4 | 20 | 32 | 40 | 150 | Lebih halus, sedikit lebih pucat |
| **Smooth** | 30 | -5 | 40 | 32 | 44 | 180 | Paling halus, butuh cahaya |
| **Clean** | 3.6 | -2 | 0 | 16 | 36 | 110 | Lebih terang dan bersih, gerakan tersendat |
| **Max Clean** | 1.6 | -1 | 0 | 0 | 32 | 100 | Paling terang dan bersih, hampir still |
| **Default pabrik** | 30 | -6 | 0 | 0 | 32 | 100 | Setelan pabrik kamera (gelap) |

Semua profil memakai `Saturation 128`, `Hue 0`, `Sharpness 3`, `Backlight 1`, `WhiteBalance Auto`.

V1 installer dan paketnya ada di [Releases v1.0.0](https://github.com/joelhkbn/camera-laptop-hd/releases/tag/v1.0.0). V1 tetap bisa dipakai kalau butuh 30 fps atau ingin memilih profil manual.

## Uninstall V2

1. Hentikan Sesi V2 (klik **Stop**), tutup semua aplikasi kamera.
2. Buka **Settings → Apps → Installed apps → Kamera Jernih HD → Uninstall**, atau jalankan `KameraJernihHD-Setup.exe /uninstall` dari `C:\Program Files\KameraJernihHD\`.
3. V1 tetap terpasang. Untuk melepas V1, gunakan uninstaller V1.

## File dan source

- `dist/KameraJernih-Setup.exe`, `dist/KameraJernih-1.0.0.zip`, `dist/SHA256SUMS` — file V1.
- `comparison.png` — perbandingan visual V1 (default, tweak OBS, HP, Natural, Max Clean, Clean).
- `src/` — source V1 (tray, camctl, installer).
- `v2/` — source dan panduan V2 (belum dirilis ulang).
- `checks/` — pemeriksaan otomatis.
- `DIARY.md` — catatan lengkap perjalanan debugging.
- `V2-HANDOFF.md` — status terbaru V2 untuk serah terima.
- `ARTICLE.md`, `ARTICLE-FB.txt` — artikel cerita debugging untuk grup Laptop Workplus.
- `ubiquitous_language.md` — istilah-istilah proyek.

## Detail teknis singkat

- Kamera: `USB\VID_0C45&PID_6366&MI_00` (Sonix/Microdia), driver UVC Microsoft `usbvideo.sys`, MJPEG 1280×720@30.
- V1 mengubah kontrol VideoProcAmp/CameraControl lewat DirectShow dan menyimpan `CacheUVCControl = 1` di registry perangkat supaya setelan bertahan.
- V2 memakai komponen Media Foundation untuk kamera virtual, FFmpeg untuk filter gambar, dan panel Windows Forms.
- Filter V2 Natural: penghalusan spasial ringan, koreksi warna netral, peredam noise berbasis gerakan, penyesuaian warna hangat, kontras, dan sharpening ringan.
- V2 tidak memasang driver kernel; komponen virtual camera didaftarkan lewat `KJRegister.exe` dan bisa dilepas lewat uninstaller.
- Profil HD V2 memakai setelan kamera **Balanced** (exposure -4, target 15 fps).
