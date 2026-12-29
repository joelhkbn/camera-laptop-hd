# Serah terima Kamera Jernih HD V2 · 29 Desember 2026, 12.52 WITA

## Status terverifikasi

- Repo D:\ChatGPT\camera-laptop-hd, branch develop/v2-camera. Lihat git log -1 untuk HEAD. V1 publik tetap v1.0.0. V2 belum digabung ke main atau dirilis.
- Lanjutan dari handover DeepSeek 795f9a9. Chrome 30 detik dengan filter spasial awal lolos 480/480 hash unik di track. Bintik jingga kemudian diperbaiki dengan Peredaman bintik warna khusus komponen warna. Detail pengujian di DIARY.md bagian 19–20.
- Pengguna memilih V2 Natural 15–16 fps, Panel V2 gelap dengan aksen mint, empat tombol lama dan pemasangan V2. Tanpa perataan temporal gambar, V2 Detail dan AI AMD tetap eksperimental.
- Build dan installer aktif di D:\Codex\Build\camera-laptop-hd\v2-x64\natural-mint\bin. Installer juga tersedia di D:\Codex\Outputs\camera-laptop-hd\v2\KameraJernihHD-Setup.exe. Folder bin di induk v2-x64 masih build lama. Jangan jalankan pace.py untuk memeriksa instalasi baru karena membuka bin lama dan membuat sesi sendiri.
- Instalasi V2 terverifikasi. Awalan SHA-256 installer ebae9e27e3e7, KJSession 1cabe18658fc, KameraJernihHD ac8968f5af45. Instalasi V1 tidak diubah. Tray V1 sebelumnya elevated menghalangi Mulai. Tray sudah dijalankan ulang dengan hak biasa.
- Mulai dan Stop panel terpasang lolos tanpa elevasi. Chrome offline 30 detik, 481/481 hash unik di track, 478/478 di preview, sekitar 16 fps. Panel Berhenti, profil MATCH balanced yes dan tray V1 aktif. Periksa kembali saat meneruskan.
- Bukti privat hanya di D:\Codex\Outputs\camera-laptop-hd\v2\natural-verify-1246\mint. comparison.png adalah crop frame sama sebelum dan sesudah. chrome-track.png dan panel.jpg diambil langsung. Backup installer lama di folder induk dengan nama backup-1232.exe.

## Keputusan dan batasan yang masih berlaku

- Target gambar mendekati referensi HP di `comparison.png`, 1280×720. Target 30 fps tidak lagi dikejar; kualitas di adegan redup/backlight lebih penting dan target sesi sekarang 15 fps.
- Nama kamera Windows **Kamera Jernih HD**. Tombol **Mulai** dan **Stop** manual, tanpa aktivasi saat login. Stop melepaskan kamera fisik, mengakhiri kamera virtual, memulihkan profil dan tray V1 sesuai keadaan awal. V1 tetap terpasang berdampingan. UAC untuk komponen V2 sudah diizinkan.
- Prioritas preview lokal Chrome/Meet, Windows Camera, dan Zoom. Jangan bergabung ke rapat atau mengirim gambar. Jangan mengklaim semua aplikasi kompatibel dari hasil satu klien.
- Izin pengambilan gambar lokal di D: saja. Jangan unggah video, screenshot, jalur perangkat lengkap, atau data pribadi ke GitHub, model eksternal, atau subagen. Tidak memakai OBS/iVCam.
- Commit dan push branch pengembangan setelah QA lulus, tanpa merge atau rilis otomatis.
- Baca `AGENTS.md`/instruksi sesi dan `ubiquitous_language.md`. TDD red–green–clean, definisikan istilah baru dahulu. Jangan bergantung pada variabel tool dari sesi lama.

## Belum terbukti / risiko

- Zoom, Windows Camera, dan Meet belum diuji dengan filter baru.
- Efek cat air/ghosting di video aplikasi nyata belum dikonfirmasi hilang oleh pengguna.
- Filter baru lebih lembut dan sedikit lebih gelap dari filter lama; perlu penilaian pengguna apakah kecerahan dan ketajaman sudah pas.
- Paket zip lokal `Kamera-Jernih-HD-V2-AI.zip` masih berisi build AI lama; jangan dibagikan sebagai build V2 Natural tanpa dibangun ulang.
- `comparison.png` berisi wajah pengguna dan sudah publik karena repo memang publik atas persetujuan pengguna. Jangan menambah foto/video pribadi lain.

## Urutan kerja berikutnya

1. Tinjau gerakan dan kecerahan wajah dengan pengguna. Foto tunggal atau angka fps tidak membuktikan ghosting hilang. Noise terang-gelap dan sebagian bercak warna masih terlihat pada cahaya latar kuat.
2. Prioritaskan preview lokal klien berikutnya setelah memastikan Kamera Jernih HD dipilih. Jangan menjalankan dua sesi bersamaan. Untuk menguji Chrome ulang, klik Mulai di Panel V2 lalu dari direktori QA jalankan .\venv\Scripts\python.exe track.py 30 <folder-baru-di-D>. Tutup klien, klik Stop, periksa tray dan Balanced.
3. Gunakan rekaman lokal yang sama untuk mengecek regresi luma, warna dan gerakan sebelum memasang perubahan baru. Jangan merge atau rilis tanpa permintaan eksplisit.

## Perintah lokal PowerShell dari akar repo

```powershell
$b='D:\Codex\Build\camera-laptop-hd\v2-x64\natural-mint'
$ctl='D:\Codex\Build\camera-laptop-hd\adaptive-x64\src\camctl.exe'
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
git status -sb
& $ctl status balanced | Select-String MATCH
& $csc /nologo "/out:$b\Check.exe" checks\V2.cs v2\Frames.cs
if ($LASTEXITCODE -eq 0) { & "$b\Check.exe" }
# Build V2 lengkap, tes, dan installer single-file
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "v2/build.ps1" -Build $b
# Tes GPU eksperimental
& "$b\AiChecks.exe" gpu
py checks\model.py
```

Build native hanya perlu bila sumber native berubah: `.\v2\native.ps1` lalu build ulang `KJRegister.exe` karena DLL tertanam di dalamnya. Jangan ubah instalasi V1.
