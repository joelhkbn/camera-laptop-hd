# Serah terima Kamera Jernih HD V2 · 29 Desember 2026, 13.30 WITA

## Lanjutan 13.30 WITA · kandidat Peredaman noise berbasis gerakan

- Instalasi dan kamera tidak disentuh. Versi terpasang tetap commit **9c4e6de** (`natural-mint`), sudah terverifikasi Chrome 30 detik 481/481 hash unik di track, 478/478 di preview, sekitar 16 fps. Panel V2 gelap aksen mint, empat tombol lama, profil HD tetap.
- Kandidat 13.05 dengan **Kontras bayangan** ditolak setelah evaluasi offline: wajah menjadi bercak gelap/merah dan rambut terlalu kontras. Penyebabnya bukan filter spasial, melainkan tahap Kontras bayangan. Kode Kontras bayangan sudah dihapus dari working tree.
- Kandidat baru di working tree: filter spasial (`removegrain=m0=3`, `boxblur` kroma, gamma 0.42, saturasi 1.08, `vibrance=1.0`, `colortemperature=6000`, kontras 1.35, `unsharp=5:5:0.8`) + Koreksi warna netral baseline `9c4e6de` + **Peredaman noise berbasis gerakan** (`Detail.ApplyMotion`). Tidak ada Kontras bayangan. Pengguna menilai kandidat warna baseline 65/100, lalu mengirim referensi Max Clean 1.6 fps; W1 dinilai "lumayan" tetapi berkabut, kontras dinaikkan ke 1.35 (AI1, dinilai 69/100), lalu `removegrain` diturunkan ke m0=2 dan unsharp dinaikkan ke 1.0 (AN3) karena detail rambut kurang; AN3 dinilai terlalu tajam, sehingga dipilih m0=3 + unsharp 0.8 (AO3).
- Build kandidat: `D:\Codex\Build\camera-laptop-hd\v2-x64\natural-motion`. Tes lulus: CheckV2 25, Session, UI, Neutral, AI fallback. `checks/Session.cs` sekarang menguji gerakan, warna, filter kroma, dan luma; tes Kontras bayangan dihapus karena fiturnya dibuang.
- Uji offline pada rekaman lokal (`raw-balanced.mkv`, `raw-smooth.mkv`, 90 frame): `Playback.exe` memproses 39,5 fps (p95 25,8 ms) dan 37,3 fps (p95 26,4 ms), tidak ada frame >66 ms. Ini belum mengukur fps Chrome.
- Metrik noise/detail: wall std 1,60→0,58 (balanced) dan 2,23→0,77 (smooth); cheek 3,14→1,19 dan 10,54→9,69; hair 3,99→1,48 dan 12,72→11,95. Angka hair turun karena grain berkurang; pemeriksaan visual menunjukkan rambut tetap terbaca dan tidak berbayang.
- Bukti privat di `D:\Codex\Outputs\camera-laptop-hd\v2\motion-review\`: `compare-AO3-final.png`, `motion-AO3-smooth.mp4`, `compare-AN3-final.png`, `motion-AN3-smooth.mp4`, `compare-AI1-final.png`, `motion-AI1-smooth.mp4`, `compare-motion-colorfix.png`, `motion-colorfix-smooth.mp4`, `compare-motion-candidate.png`, `motion-candidate-smooth.mp4`, `E-face70.png`, `motion-E.png`, `compare-E-smooth.png`, `motion-baseline.png`. Jangan masukkan gambar ke Git atau kirim ke pihak lain.
- Kandidat **belum dipasang** dan belum diuji Chrome. Wajib tunjukkan perbandingan ke pengguna lebih dulu; kamera dan instalasi tetap tidak disentuh sampai disetujui.

## Status terverifikasi

- Repo `D:\ChatGPT\camera-laptop-hd`, branch **develop/v2-camera**, HEAD kandidat **63c1a2e** (`Balance V2 Natural sharpening with removegrain m0=3 and unsharp 0.8`). V1 publik tetap `v1.0.0`; V2 belum digabung ke `main` atau dirilis.
- Build dan installer aktif di `D:\Codex\Build\camera-laptop-hd\v2-x64\natural-mint\bin`. Installer juga tersedia di `D:\Codex\Outputs\camera-laptop-hd\v2\KameraJernihHD-Setup.exe`. Folder `bin` di induk `v2-x64` masih build lama. Jangan jalankan `pace.py` untuk memeriksa instalasi baru karena membuka bin lama dan membuat sesi sendiri.
- Instalasi V2 terverifikasi. Awalan SHA-256 installer `ebae9e27e3e7`, KJSession `1cabe18658fc`, KameraJernihHD `ac8968f5af45`. Instalasi V1 tidak diubah. Tray V1 sebelumnya elevated menghalangi Mulai; tray sudah dijalankan ulang dengan hak biasa.
- Mulai dan Stop panel terpasang lolos tanpa elevasi. Chrome offline 30 detik, 481/481 hash unik di track, 478/478 di preview, sekitar 16 fps. Panel Berhenti, profil `MATCH balanced: yes`, dan tray V1 aktif. Periksa kembali saat meneruskan.
- Bukti privat hanya di `D:\Codex\Outputs\camera-laptop-hd\v2\natural-verify-1246\mint`. `comparison.png` adalah crop frame sama sebelum dan sesudah. `chrome-track.png` dan `panel.jpg` diambil langsung. Backup installer lama di folder induk dengan nama `backup-1232.exe`.

## Keputusan dan batasan yang masih berlaku

- Target gambar mendekati referensi HP di `comparison.png`, 1280×720. Target 30 fps tidak lagi dikejar; kualitas di adegan redup/backlight lebih penting dan target sesi sekarang 15 fps.
- Nama kamera Windows **Kamera Jernih HD**. Tombol **Mulai** dan **Stop** manual, tanpa aktivasi saat login. Stop melepaskan kamera fisik, mengakhiri kamera virtual, memulihkan profil dan tray V1 sesuai keadaan awal. V1 tetap terpasang berdampingan. UAC untuk komponen V2 sudah diizinkan.
- Prioritas preview lokal Chrome/Meet, Windows Camera, dan Zoom. Jangan bergabung ke rapat atau mengirim gambar. Jangan mengklaim semua aplikasi kompatibel dari hasil satu klien.
- Izin pengambilan gambar lokal di D: saja. Jangan unggah video, screenshot, jalur perangkat lengkap, atau data pribadi ke GitHub, model eksternal, atau subagen. Tidak memakai OBS/iVCam.
- Commit dan push branch pengembangan setelah QA lulus, tanpa merge atau rilis otomatis.
- Baca `AGENTS.md`/instruksi sesi dan `ubiquitous_language.md`. TDD red–green–clean, definisikan istilah baru dahulu. Jangan bergantung pada variabel tool dari sesi lama.

## Belum terbukti / risiko

- Kandidat Peredaman noise berbasis gerakan belum dipasang dan belum diuji di Chrome atau aplikasi video. Uji offline menunjukkan noise turun dan gerakan tidak berbayang, tetapi belum ada verifikasi klien nyata.
- Zoom, Windows Camera, dan Meet belum diuji dengan kandidat ini.
- Peredaman noise berbasis gerakan dapat membuat tekstur halus (rambut, mata) sedikit lebih lembut pada gerakan cepat; perlu penilaian pengguna.
- Efek cat air/ghosting di video aplikasi nyata belum dikonfirmasi hilang oleh pengguna.
- Paket zip lokal `Kamera-Jernih-HD-V2-AI.zip` masih berisi build AI lama; jangan dibagikan sebagai build V2 Natural tanpa dibangun ulang.
- `comparison.png` berisi wajah pengguna dan sudah publik karena repo memang publik atas persetujuan pengguna. Jangan menambah foto/video pribadi lain.

## Urutan kerja berikutnya

1. Tunjukkan perbandingan kandidat AO3 (`compare-AO3-final.png`, `motion-AO3-both.mp4`, `motion-AO3-smooth.gif`, `motion-AO3-sequence.png`) ke pengguna; pengguna meminta bukti gerakan lebih dari satu frame. Minta penilaian wajah, rambut, dan gerakan.
2. Bila disetujui, buat installer dari build `natural-motion`, pasang elevated `/install /nolaunch`, verifikasi hash, lalu uji Chrome 30 detik dengan panel terpasang. Jangan memakai `pace.py` dari bin lama.
3. Bila belum disetujui, tuning Peredaman noise berbasis gerakan secara offline; jangan pasang kandidat.
4. Setelah lolos Chrome, minta pengguna menguji di Zoom/Windows Camera/Meet. Jangan merge atau rilis V2 tanpa permintaan eksplisit.

## Perintah lokal PowerShell dari akar repo

```powershell
$b='D:\Codex\Build\camera-laptop-hd\v2-x64\natural-motion'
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

## Riwayat kandidat 13.05 WITA

Kandidat dengan Kontras bayangan dibangun di `D:\Codex\Build\camera-laptop-hd\v2-x64\natural-shadow` dan bukti privatnya di `D:\Codex\Outputs\camera-laptop-hd\v2\natural-shadow-20261229`. Kandidat itu tidak dipasang dan tidak dipakai lagi karena bercak gelap/merah di wajah. Sumber kandidat spasial sebelumnya ada di `D:\Codex\Build\camera-laptop-hd\v2-x64\motion-review\spatial.cs`.
