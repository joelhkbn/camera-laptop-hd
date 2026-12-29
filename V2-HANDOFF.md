> Arsip sebelum implementasi. Untuk status terbaru baca [DIARY bagian 16](DIARY.md) dan [panduan V2](v2/README.md).

# Serah terima Kamera Jernih HD V2 · 29 Desember 2026, 02.22 WITA

**Berhenti atas permintaan pengguna karena kuota.** Pengembangan terputus saat Codex restart di tengah kalibrasi. Setelah restart, tray V1 sempat mati dan kamera tertinggal pada exposure -5, gain 13, sharpness 2. Tray asli sudah dijalankan kembali. Status akhir terverifikasi `MATCH balanced: yes`, proses KameraJernih ada, KJHost dan FFmpeg tidak berjalan. Komponen COM V2 masih terpasang. Jangan pasang ulang tanpa memeriksa keadaan lokal.

## Tujuan dan keputusan yang sudah disetujui

- Target gambar mendekati referensi HP di comparison.png sambil mempertahankan 1280×720, 30 frame unik/detik. Jangan menyamakan FPS nominal dengan FPS aktual. Berikan screenshot pembanding, lihat sendiri kualitasnya.
- Nama kamera Windows **Kamera Jernih HD**. Tombol **Mulai** dan **Stop** manual, tanpa aktivasi saat login. Stop melepaskan kamera fisik, mengakhiri kamera virtual, memulihkan profil dan tray V1 sesuai keadaan awal. V1 tetap terpasang berdampingan. UAC untuk komponen V2 sudah diizinkan.
- Prioritas preview lokal Chrome/Meet, Windows Camera dan Zoom (tersedia di mesin ini). Jangan bergabung ke rapat atau mengirim gambar. Uji aplikasi lain sesuai ketersediaan. Tidak boleh mengklaim semua aplikasi kompatibel dari hasil satu klien.
- Izin pengambilan gambar lokal di D: saja. Jangan unggah video, screenshot, jalur perangkat lengkap, atau data pribadi ke GitHub, model eksternal, atau subagen. Tidak memakai OBS/iVCam. Commit dan push branch pengembangan setelah QA lulus, tanpa rilis atau merge otomatis.
- Baca AGENTS.md/instruksi sesi dan ubiquitous_language.md. Batas di atas telah disepakati. TDD red–green–clean, definisikan istilah baru dahulu. Hanya delegasi gratis terverifikasi lewat efisiensi.py dengan contoh sintetis. Jangan bergantung pada variabel tool dari sesi lama.

## Lokasi dan yang sudah terbukti

Repo lokal di D:\ChatGPT\camera-laptop-hd. Branch **develop/v2-camera**, HEAD **2de5f71** dari develop/v1.1-adaptive. Belum ada commit atau push V2. Perubahan masih di working tree, termasuk file untracked di v2/ dan checks/V2.cs. Jangan checkout bersih atau git clean. Build V1 di src/ adalah biner lama. Gunakan camctl V1.1 dari lokasi build di bawah.

- Build V2 di D:\Codex\Build\camera-laptop-hd\v2-x64. Di bin ada KJHost.exe, KJSource.dll dan KJRegister.exe. Mesin Windows 11 x64, Ryzen 5 6600H, MSVC 14.44, SDK 10.0.26100.0, FFmpeg 9.0.2. v2/native.ps1 memakai checkout VCamSample dan WIL berlisensi MIT yang dipatok ke commit tertentu. File lisensi ada di v2/.
- v2/MediaStream.cpp dan FrameGenerator.h mengadaptasi Media Foundation untuk NV12 1280×720, 30/1. Klien membaca pipa lokal KameraJernihHD.8bd55803 dan menampilkan hitam bila gagal membaca. v2/Frames.cs menyediakan pengirim C# dengan buffer terbaru 1.382.400 byte, kedaluwarsa 400 ms. Tes checks/V2.cs red saat kelas belum ada lalu **16 pemeriksaan lulus**. Belum membuktikan pengiriman lewat Windows Frame Server.
- v2/Register.cs membungkus DLL. KJRegister.exe setup dengan UAC berhasil. V1 sudah dijalankan kembali tanpa elevasi. DLL di C:\Program Files\KameraJernihHD\KJSource.dll dan registrasi HKLM\SOFTWARE\Classes\CLSID\{8BD55803-225A-4BD8-88D3-2AE1BA011881}\InprocServer32 diverifikasi. SHA-256 DLL terpasang dan hasil build sama, 6B2E970809221ABC986C2B72EA405CE1A4153465DC4F0637B5A14DECA9202D9B.
- KJHost.exe sebelum registrasi mendapat 80040154, sesudah registrasi mencetak 00000000 dan keluar 0 saat stdin ditutup. Ini hanya uji Start/Remove. Host harus tetap hidup dengan stdin terbuka selama sesi. Kirim newline untuk Stop. Saat host mati perangkat sesi tidak diharapkan tetap muncul. Perintah remove dengan UAC tersedia untuk melepas DLL dan CLSID khusus V2, belum diuji. Jangan jalankan hanya karena melanjutkan sesi.
- **Belum ada aplikasi pengendali V2**, tombol, integrasi capture → filter → Frames → host, installer lengkap, verifikasi frame lewat klien, atau screenshot perbandingan V2 final. Jangan menyebut V2 siap pakai.

## Eksperimen kamera yang berhenti di tengah jalan

Folder lokal D:\Codex\Outputs\camera-laptop-hd\v2. Target fisik satu USB VID_0C45&PID_6366&MI_00, pilih berdasarkan jalur DirectShow unik, jangan nama generik. MJPEG 1280×720 pada permintaan 30 fps. Profil Smooth memakai exposure -5, gain 40, brightness 32, contrast 44, gamma 180, sharpness 3. Saat V1 masih aktif, tray mereset Smooth ke Balanced dalam 10 detik. cal.mkv hanya 299 paket dalam 12 detik. Jangan jadikan seluruh klip itu bukti 30 FPS. raw.png dan check1.png adalah eksperimen frame 50 dengan noise berat, bukan hasil akhir. Filter awal berjalan sekitar 94 fps offline saja.

Saat tray dijeda, semua kandidat memakai exposure -5, sharpness 2, WB auto, saturasi 128. Urutan parameter berikut gain / brightness / contrast / gamma.

| Kandidat | Nilai | Hasil |
|---|---|---|
| dim | 4 / 32 / 40 / 170 | dim.mkv terverifikasi 80 paket, 2,666 detik, 1280×720. Periksa visual dan frame unik sebelum merekam ulang. |
| mid | 13 / 32 / 40 / 162 | Terputus saat perubahan kontrol, tidak ada mid.mkv. |
| gain | 22 / 24 / 38 / 160 | Belum dilakukan. |

Filter FFmpeg awal untuk dibandingkan dan diperbaiki, jangan langsung dijadikan preset final.

```text
format=yuv420p,hqdn3d=6:9:8:12,gblur=sigma=1.3:planes=6,lutyuv=y='if(lt(val,53),16+max(0,val-42)*1.1,28+190*(1-exp((53-val)/35)))':u='124+(val-128)*1.7':v='129+(val-128)*1.9',unsharp=9:9:0.72:5:5:0,format=nv12
```

Pembanding lama di D:\Codex\Outputs\camera-laptop-hd\jernih-20261229-020635 berisi Filter-FFmpeg.txt, photo-ab.png (8 FPS), call-ab.png (16 FPS), foto-final.png, Bandingkan.mp4. Natural memberi wajah lebih bersih tetapi terlalu lambat. Jangan gunakan hasil 8/16 FPS untuk mengklaim kualitas 30 FPS.

## Urutan kerja berikutnya

1. Cek git status, tray, profil dan registrasi. Lanjutkan dari **dim.mkv**. Buat tes integrasi pola sintetis bergerak melalui Frames.Start + KJHost dengan stdin tetap terbuka dan klien Windows nyata. Pastikan bukan hitam, urutan frame benar, reconnect, Stop dan kegagalan sumber. Tinjau timeout, hak pipa, allocator NV12, penanganan Start(nullptr), dan penghentian thread saat client lambat. Jangan mengubah akses global.
2. Selesaikan kalibrasi mid dan gain. Hentikan hanya tray dari jalur instalasi V1 yang sudah diverifikasi dan hanya jika aktif. Simpan profil sebelumnya. Gunakan pemulihan di finally serta mekanisme pemulihan bila aplikasi mati mendadak. Setelah perubahan kontrol lakukan warm-up, verifikasi sebelum dan sesudah. Hindari camctl.exe versi lama yang dapat salah memilih kamera. Rancang profil V2 di atas kontrol camctl yang aman dengan TDD.
3. Bangun pengendali manual dan paket yang dapat dijalankan. FFmpeg membaca MJPEG fisik dan mengeluarkan rawvideo NV12 melalui stdout tanpa duplikasi FPS. Baca tepat satu frame sebelum publish, kuras stderr secara asinkron, pantau error, hentikan semua proses milik sesi saat Stop. Hindari konflik V1. Jangan aktifkan atau rekam kamera di latar tanpa permintaan.
4. Uji selama minimal 30 detik per sesi. Ukur timestamp dan frame unik di sumber dan klien, latensi, CPU, gerakan, noise, detail mata dan warna. Uji beberapa siklus Mulai/Stop, kamera sibuk, serta pemulihan V1. Uji preview aplikasi yang disetujui secara lokal. Lihat langsung gambar hasil, buat perbandingan dari timestamp yang sama, sertakan hasil klien virtual nyata dan sebutkan batas pengujian. Simpan semua di D: di luar Git. Perbarui DIARY.md dan cek staged files sebelum push.

## Perintah lokal PowerShell dari akar repo

```powershell
$b='D:\Codex\Build\camera-laptop-hd\v2-x64'
$ctl='D:\Codex\Build\camera-laptop-hd\adaptive-x64\src\camctl.exe'
$csc="$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
git status -sb
& $ctl status balanced | Select-String MATCH
& $csc /nologo "/out:$b\Check.exe" checks\V2.cs v2\Frames.cs
if ($LASTEXITCODE -eq 0) { & "$b\Check.exe" }
# Hanya bila sumber native berubah
& .\v2\native.ps1
if ($LASTEXITCODE -eq 0) { & $csc /nologo /platform:x64 /target:winexe /win32manifest:src\app.manifest "/resource:$b\bin\KJSource.dll,KJSource.dll" "/out:$b\bin\KJRegister.exe" v2\Register.cs }
```

Build ulang KJRegister setiap DLL berubah karena DLL tertanam di dalamnya. Jalankan install dengan UAC hanya jika perlu. Argumen remove melepas komponen V2. Jangan ubah instalasi V1.
