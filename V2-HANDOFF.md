# Serah terima Kamera Jernih HD V2 · 29 Desember 2026, 12.42 WITA

Dokumen ini adalah status terkini untuk melanjutkan pekerjaan. Riwayat lengkap ada di [DIARY.md](DIARY.md) bagian 16–19 dan panduan pemakaian di [v2/README.md](v2/README.md). Arsip handover lama 02.22 WITA sudah digantikan; jangan memakai angka atau status dari arsip itu.

## Ringkasan status

- Repo lokal: `D:\ChatGPT\camera-laptop-hd`, branch **develop/v2-camera**, HEAD **9b07d4e** (`Replace temporal V2 filter with spatial-only natural filter`), sudah di-push ke `origin/develop/v2-camera`. `main` ada di `c39c53e`. **V2 belum di-merge dan belum dirilis.**
- V1 publik: `https://github.com/joelhkbn/camera-laptop-hd`, rilis `v1.0.0` di `https://github.com/joelhkbn/camera-laptop-hd/releases/tag/v1.0.0` berisi `KameraJernih-Setup.exe`, `KameraJernih-1.0.0.zip`, dan `SHA256SUMS`.
- Pengguna mengirim video 12.22 WITA dari build V2 Natural sebelumnya (hash `KJSession.exe` 9f9245ab92fc). Video masih menunjukkan ghosting berat saat bergerak, wajah merah/posterisasi, dan latar terbakar. Penyebabnya bukan hanya Detail/AI: `Session.Filter` memakai `atadenoise` dan `hqdn3d` temporal, `gblur` ganda, `lutyuv` agresif, dan boost chroma 1.65/1.85.
- Perbaikan terakhir: `Session.Filter` diganti menjadi filter spasial ringan tanpa perataan temporal:
  `format=yuv420p,removegrain=m0=4,lutyuv=y='16+219*pow(max(val-16,0)/219,0.42)',eq=saturation=1.08:contrast=1.03,unsharp=5:5:0.5:5:5:0,format=nv12`.
  Default tetap **V2 Natural**; panel menampilkan `Aktif | V2 Natural`. `V2 Detail` dan `AI AMD` tetap eksperimental.
- Installer single-file `KameraJernihHD-Setup.exe` (796.160 byte, 12.32 WITA) ada di `D:\Codex\Build\camera-laptop-hd\v2-x64\bin\` dan sudah disalin ke `D:\Codex\Outputs\camera-laptop-hd\v2\KameraJernihHD-Setup.exe`.
- **Build 12.32 sudah terpasang** elevated `/install /nolaunch` (exit 0) pada 12.33 WITA. Hash terpasang cocok dengan build: `KJSession.exe` 0d810a3ed5ae, `KameraJernihHD.exe` a05949e21fba, `KJHost.exe` 55a89f9d813e, `KJSource.dll` 6b2e97080922. `KJRegister install` exit 0, shortcut Start Menu, entri Uninstall.
- Saat handover: tidak ada sesi V2 aktif; `KameraJernihHD` panel mati karena installer. Tray V1 berjalan dan profil kamera `MATCH balanced: yes`.
- Chrome 30 detik dengan filter baru **belum berhasil**: percobaan elevated gagal `Gagal | Kamera sibuk. Tutup aplikasi kamera lain lalu coba lagi.` karena kamera sedang dipakai. Belum ada verifikasi gerakan di klien nyata dengan filter baru.

## Yang sudah terbukti

- Tes V1: 305 pemeriksaan lulus.
- Tes V2: `CheckV2` 25 lulus; `Session`, `UI`, `Neutral`, dan `AiChecks` fallback lulus; `AiChecks.exe gpu` lulus di AMD Radeon gfx1035 (10,49 ms/frame). `py checks/model.py` lulus.
- `checks/Session.cs` sekarang memeriksa YAVG filter baru 155–164 dan menolak `atadenoise`/`gblur` di `Session.Filter`.
- Chrome lokal 30 detik dengan build Balanced + AI/Detail (sebelum V2 Natural): track 481/481 frame unik, preview 478/478 unik, status ~16 fps, Stop memulihkan Balanced dan tray V1. Screenshot: `D:\Codex\Outputs\camera-laptop-hd\v2\user-video-1151\chrome-balanced\chrome-track.png`.
- Uji offline filter baru pada `raw-balanced.mkv`, `raw-smooth.mkv`, `raw-hd.mkv`, dan simulasi adegan terang: ghosting hilang, wajah terlihat, latar tidak terbakar. Kontak sheet ada di `D:\Codex\Outputs\camera-laptop-hd\v2\user-video-1222\` (`cand-K7-*.png`, `bright-K7.png`), di luar Git.
- Installer 12.03 dan 12.22 WITA pernah di-install elevated `/install /nolaunch` (exit 0). Build 12.32 terpasang dan hash-nya cocok.
- V1.1 `camctl.exe` ada di `D:\Codex\Build\camera-laptop-hd\adaptive-x64\src\camctl.exe`; gunakan ini, bukan `src\camctl.exe` lama.

## Keputusan dan batasan yang masih berlaku

- Target gambar mendekati referensi HP di `comparison.png`, 1280×720. Target 30 fps tidak lagi dikejar; kualitas di adegan redup/backlight lebih penting dan target sesi sekarang 15 fps.
- Nama kamera Windows **Kamera Jernih HD**. Tombol **Mulai** dan **Stop** manual, tanpa aktivasi saat login. Stop melepaskan kamera fisik, mengakhiri kamera virtual, memulihkan profil dan tray V1 sesuai keadaan awal. V1 tetap terpasang berdampingan. UAC untuk komponen V2 sudah diizinkan.
- Prioritas preview lokal Chrome/Meet, Windows Camera, dan Zoom. Jangan bergabung ke rapat atau mengirim gambar. Jangan mengklaim semua aplikasi kompatibel dari hasil satu klien.
- Izin pengambilan gambar lokal di D: saja. Jangan unggah video, screenshot, jalur perangkat lengkap, atau data pribadi ke GitHub, model eksternal, atau subagen. Tidak memakai OBS/iVCam.
- Commit dan push branch pengembangan setelah QA lulus, tanpa merge atau rilis otomatis.
- Baca `AGENTS.md`/instruksi sesi dan `ubiquitous_language.md`. TDD red–green–clean, definisikan istilah baru dahulu. Jangan bergantung pada variabel tool dari sesi lama.

## Belum terbukti / risiko

- Chrome 30 detik dengan filter spasial baru belum dijalankan karena kamera sibuk. Uji offline menunjukkan ghosting hilang, tetapi gerakan di klien nyata belum diverifikasi.
- Zoom, Windows Camera, dan Meet belum diuji dengan filter baru.
- Efek cat air/ghosting di video aplikasi nyata belum dikonfirmasi hilang oleh pengguna.
- Filter baru lebih lembut dan sedikit lebih gelap dari filter lama; perlu penilaian pengguna apakah kecerahan dan ketajaman sudah pas.
- Paket zip lokal `Kamera-Jernih-HD-V2-AI.zip` masih berisi build AI lama; jangan dibagikan sebagai build V2 Natural tanpa dibangun ulang.
- `comparison.png` berisi wajah pengguna dan sudah publik karena repo memang publik atas persetujuan pengguna. Jangan menambah foto/video pribadi lain.

## Urutan kerja berikutnya

1. Pastikan kamera bebas: tutup aplikasi kamera lain, atau hentikan tray V1 lewat panel/alat yang terverifikasi. Jangan kill paksa proses V2 yang sedang aktif.
2. Buka `KameraJernihHD.exe` dari Start Menu, klik **Mulai**, lalu jalankan Chrome 30 detik:
   `cd /d/Codex/Build/camera-laptop-hd/v2-x64/qa && ./venv/Scripts/python.exe pace.py 30 'D:\Codex\Outputs\camera-laptop-hd\v2\user-video-1222\chrome-natural2'`
   Jika `KJSession` butuh elevasi untuk menghentikan tray V1, jalankan `pace.py` elevated. Harapkan `Aktif | V2 Natural`, ~16 fps, frame unik, Stop memulihkan Balanced dan tray V1. Simpan screenshot di D:.
3. Perbarui `DIARY.md` bagian 19 dengan hasil Chrome, lalu commit dan push `develop/v2-camera`.
4. Minta pengguna menguji di aplikasi video (Zoom/Windows Camera/Meet) untuk memastikan ghosting/efek cat air hilang. Uji aplikasi lain bila memungkinkan.
5. Bila kualitas gerakan sudah disetujui pengguna, baru pertimbangkan merge/rilis V2. Jangan merge ke `main` atau membuat rilis V2 tanpa permintaan eksplisit.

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
