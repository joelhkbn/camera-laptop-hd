# Serah terima Kamera Jernih HD V2 · 29 Desember 2026, 12.20 WITA

Dokumen ini adalah status terkini untuk melanjutkan pekerjaan. Riwayat lengkap ada di [DIARY.md](DIARY.md) bagian 16–18 dan panduan pemakaian di [v2/README.md](v2/README.md). Arsip handover lama 02.22 WITA sudah digantikan; jangan memakai angka atau status dari arsip itu.

## Ringkasan status

- Repo lokal: `D:\ChatGPT\camera-laptop-hd`, branch **develop/v2-camera**, HEAD **fd4575c** (`Default V2 to Neutral-only V2 Natural to remove watercolor motion artifacts`), sudah di-push ke `origin/develop/v2-camera`. `main` ada di `c39c53e`. **V2 belum di-merge dan belum dirilis.**
- V1 publik: `https://github.com/joelhkbn/camera-laptop-hd`, rilis `v1.0.0` di `https://github.com/joelhkbn/camera-laptop-hd/releases/tag/v1.0.0` berisi `KameraJernih-Setup.exe`, `KameraJernih-1.0.0.zip`, dan `SHA256SUMS`.
- Perubahan terakhir: default Sesi V2 sekarang **V2 Natural** (Koreksi warna netral saja, tanpa Ketajaman adaptif atau AI). Panel menampilkan `Aktif | V2 Natural`. `V2 Detail` dan `AI AMD` tetap ada di kode dan tes sebagai jalur eksperimental, tetapi tidak dipakai default karena menimbulkan efek cat air saat objek bergerak.
- Build V2 Natural ada di `D:\Codex\Build\camera-laptop-hd\v2-x64\bin\`. Installer single-file `KameraJernihHD-Setup.exe` (796.672 byte, 12.18 WITA) sudah dibangun ulang dan disalin ke `D:\Codex\Outputs\camera-laptop-hd\v2\KameraJernihHD-Setup.exe`.
- **Installer baru belum dipasang.** `C:\Program Files\KameraJernihHD\` masih berisi build 12.03 WITA (Balanced HD + AI/Detail). Hash `KJSession.exe` dan `KameraJernihHD.exe` terpasang berbeda dari build; `KJHost.exe` dan `KJSource.dll` sama.
- Saat handover dibuat, sesi V2 pengguna masih aktif dari build terpasang: `KameraJernihHD.exe`, `KJHost.exe`, `KJSession.exe`, dan `ffmpeg.exe` berjalan. Karena sesi V2 aktif, tray V1 sedang mati; profil kamera terverifikasi `MATCH balanced: yes`. **Jangan kill paksa.** Minta pengguna klik **Stop** di panel lebih dulu.

## Yang sudah terbukti

- Tes V1: 305 pemeriksaan lulus.
- Tes V2: `CheckV2` 25 lulus; `Session`, `UI`, `Neutral`, dan `AiChecks` fallback lulus; `AiChecks.exe gpu` lulus di AMD Radeon gfx1035 (10,49 ms/frame). `py checks/model.py` lulus.
- Chrome lokal 30 detik dengan build Balanced + AI/Detail (sebelum V2 Natural): track 481/481 frame unik, preview 478/478 unik, status ~16 fps, Stop memulihkan Balanced dan tray V1. Screenshot: `D:\Codex\Outputs\camera-laptop-hd\v2\user-video-1151\chrome-balanced\chrome-track.png`.
- Pemeriksaan frame rekaman pengguna: frame setelah filter FFmpeg + Koreksi warna netral terlihat natural; setelah `Detail` dan `AI AMD`, area wajah/kulit menjadi blotchy/painterly dan terbaca sebagai cat air saat bergerak. Karena itu default dipindah ke V2 Natural.
- Installer 12.03 WITA pernah di-install elevated `/install /nolaunch` (exit 0): file ke `C:\Program Files\KameraJernihHD\`, `KJRegister install` exit 0, shortcut Start Menu, entri Uninstall. Hash file terpasang cocok dengan build saat itu.
- V1.1 `camctl.exe` ada di `D:\Codex\Build\camera-laptop-hd\adaptive-x64\src\camctl.exe`; gunakan ini, bukan `src\camctl.exe` lama.

## Keputusan dan batasan yang masih berlaku

- Target gambar mendekati referensi HP di `comparison.png`, 1280×720. Target 30 fps tidak lagi dikejar; kualitas di adegan redup/backlight lebih penting dan target sesi sekarang 15 fps.
- Nama kamera Windows **Kamera Jernih HD**. Tombol **Mulai** dan **Stop** manual, tanpa aktivasi saat login. Stop melepaskan kamera fisik, mengakhiri kamera virtual, memulihkan profil dan tray V1 sesuai keadaan awal. V1 tetap terpasang berdampingan. UAC untuk komponen V2 sudah diizinkan.
- Prioritas preview lokal Chrome/Meet, Windows Camera, dan Zoom. Jangan bergabung ke rapat atau mengirim gambar. Jangan mengklaim semua aplikasi kompatibel dari hasil satu klien.
- Izin pengambilan gambar lokal di D: saja. Jangan unggah video, screenshot, jalur perangkat lengkap, atau data pribadi ke GitHub, model eksternal, atau subagen. Tidak memakai OBS/iVCam.
- Commit dan push branch pengembangan setelah QA lulus, tanpa merge atau rilis otomatis.
- Baca `AGENTS.md`/instruksi sesi dan `ubiquitous_language.md`. TDD red–green–clean, definisikan istilah baru dahulu. Jangan bergantung pada variabel tool dari sesi lama.

## Belum terbukti / risiko

- Chrome 30 detik dengan **V2 Natural** belum dijalankan karena sesi V2 pengguna masih aktif saat perbaikan dibuat. Frame Neutral-only sudah diperiksa visual dan tes unit lulus, tetapi gerakan di klien nyata belum diverifikasi.
- Zoom, Windows Camera, dan Meet belum diuji dengan V2 Natural.
- Efek cat air di video aplikasi nyata belum dikonfirmasi hilang oleh pengguna.
- Paket zip lokal `Kamera-Jernih-HD-V2-AI.zip` masih berisi build AI lama; jangan dibagikan sebagai build V2 Natural tanpa dibangun ulang.
- `comparison.png` berisi wajah pengguna dan sudah publik karena repo memang publik atas persetujuan pengguna. Jangan menambah foto/video pribadi lain.

## Urutan kerja berikutnya

1. Minta pengguna klik **Stop** di panel `Kamera Jernih HD`. Pastikan `KameraJernihHD`, `KJHost`, `KJSession`, dan `ffmpeg` berhenti, tray V1 kembali, dan profil `MATCH balanced: yes`.
2. Install installer baru elevated: `D:\Codex\Outputs\camera-laptop-hd\v2\KameraJernihHD-Setup.exe /install /nolaunch /log <file log>`. Verifikasi exit 0, hash file terpasang sama dengan `D:\Codex\Build\camera-laptop-hd\v2-x64\bin\`, shortcut, dan entri Uninstall.
3. Jalankan Chrome 30 detik dengan V2 Natural:
   `cd /d/Codex/Build/camera-laptop-hd/v2-x64/qa && ./venv/Scripts/python.exe pace.py 30 'D:\Codex\Outputs\camera-laptop-hd\v2\user-video-1151\chrome-natural'`
   Harapkan `Aktif | V2 Natural`, ~16 fps, frame unik, Stop memulihkan Balanced dan tray V1. Simpan screenshot di D:.
4. Perbarui `DIARY.md` bagian 18 dengan hasil install dan Chrome V2 Natural, lalu commit dan push `develop/v2-camera`.
5. Minta pengguna menguji di aplikasi video (Zoom/Windows Camera/Meet) untuk memastikan efek cat air hilang. Uji aplikasi lain bila memungkinkan.
6. Bila kualitas gerakan sudah disetujui pengguna, baru pertimbangkan merge/rilis V2. Jangan merge ke `main` atau membuat rilis V2 tanpa permintaan eksplisit.

## Perintah lokal PowerShell dari akar repo

```powershell
$b='D:\Codex\Build\camera-laptop-hd\v2-x64'
$ctl='D:\Codex\Build\camera-laptop-hd\adaptive-x64\src\camctl.exe'
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
git status -sb
& $ctl status balanced | Select-String MATCH
& $csc /nologo "/out:$b\Check.exe" checks\V2.cs v2\Frames.cs
if ($LASTEXITCODE -eq 0) { & "$b\Check.exe" }
# Build V2 lengkap, tes, dan installer single-file
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "v2/build.ps1"
# Tes GPU eksperimental
& "$b\AiChecks.exe" gpu
py checks\model.py
```

Build native hanya perlu bila sumber native berubah: `.\v2\native.ps1` lalu build ulang `KJRegister.exe` karena DLL tertanam di dalamnya. Jangan ubah instalasi V1.

## Arsip singkat handover 02.22 WITA

Handover lama berhenti saat kalibrasi karena kuota. Saat itu tray V1 sempat mati dan kamera tertinggal di exposure -5, gain 13, sharpness 2; tray sudah dijalankan kembali dan status akhirnya `MATCH balanced: yes`. Komponen COM V2 sudah terpasang. Eksperimen awal memakai target fisik USB VID_0C45&PID_6366&MI_00, MJPEG 1280×720, dan filter FFmpeg awal; hasil 8/16 FPS saat itu tidak boleh dipakai untuk mengklaim 30 FPS. Semua keputusan yang masih berlaku sudah dipindahkan ke bagian di atas.
