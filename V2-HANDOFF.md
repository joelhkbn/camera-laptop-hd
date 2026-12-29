# Serah terima Kamera Jernih HD V2 · 29 Desember 2026, 15.50 WITA

## Perbaikan bercak merah · 29 Desember 2026, 15.50 WITA

- Filter: `vibrance` dihapus, `colortemperature` netral 6500, blok `RedBoost` dihapus dari `Neutral`. Kehangatan lembut hanya di midtone (`du -1`, `dv +2` maksimal, `warm=Limit(min(light-40,145-light),0,32)`), area terang netral. Build 5550/5800/6000 dinilai pengguna terlalu hangat/"padang pasir". `checks/Session.cs` CheckChroma memakai 170/135 dan CheckDetail membandingkan UV dengan Neutral; `checks/Neutral.cs` menguji `CheckNoRedPatch` dan `CheckWarmth`.
- Build `D:\Codex\Build\camera-laptop-hd\v2-x64\natural-clean`; installer 803.840 byte SHA-256 `e366197f2e64282be05c437b7825635059376068ea6b7d2fa42c6175462d38be`. Dipasang elevated `/install /nolaunch` 16.09 WITA (exit 0); hash terpasang cocok (`KJSession` 9cd301a0c1a7, `KameraJernihHD` 85b33334fd3c, `KJControl` c283bffec8d6, `KJHost` 997c0344908c, `KJSource.dll` 0cc3b791ee51).
- Tes: CheckV2 25, Session, UI, Neutral, AI fallback lulus; V1 305 lulus.
- Offline W6500C vs AO3: Balanced wall_std 5,88→1,63, wall_red 5,81→0,00, cab_red 40,61→0,10, face_std 10,63→1,87, face_p95 36,88→9,09, redpatch 2,07→0,00. Smooth wall_std 7,43→3,41, wall_red 5,18→0,62, cab_red 32,71→0,06, face_std 14,30→3,61, face_p95 36,36→8,62, redpatch 1,47→0,00. RGB dinding R-B +8,4→+1,3; wajah R-G 6,8. Playback 41,8 fps (p95 24,8 ms) dan 38,6 fps (p95 26,8 ms), 0 frame >66 ms.
- Chrome 30 detik dengan KJSession terpasang: `Aktif | V2 Natural`, track 480/480 unik, preview 476/476 unik, ~16 fps, Stop `Berhenti`, tray V1 PID 76212, `MATCH balanced: yes`. Screenshot `D:\Codex\Outputs\camera-laptop-hd\v2\clean-verify-1610\chrome-track.png`; bukti perbandingan `D:\Codex\Outputs\camera-laptop-hd\v2\red-review\compare-W6500C-AO3.png` dan `compare-W6500C-AO3-motion.mp4`.
- Release publik `v2.0.0` tetap ditarik dan belum dirilis ulang. `develop/v2-camera` memuat perbaikan; `main` masih berisi README penarikan rilis. Jangan rilis ulang tanpa permintaan eksplisit pengguna.

## Status terbaru · rilis v2.0.0 DITARIK

- Pengguna melaporkan bercak merah pada build AO3 dan meminta release V2 dibatalkan. Release GitHub `v2.0.0`, aset, dan tag `v2.0.0` (remote/lokal) sudah dihapus; release tersisa hanya `v1.0.0`. `README.md` sekarang menyatakan V2 belum dirilis dan tidak memuat link download V2.
- Diagnosis offline awal: bercak merah tampak di dinding netral, lemari, rambut, wajah, dan baju. Penyebab paling mungkin adalah `vibrance=1.0` + `colortemperature=6000` + kontras 1.35 yang memperkuat noise kroma, ditambah `RedBoost` di Koreksi warna netral yang ikut menaikkan merah pada piksel netral yang sedikit condong merah. Variasi R0–R10 ada di `D:\Codex\Outputs\camera-laptop-hd\v2\red-review`.
- Instalasi AO3 masih ada di laptop dan belum diperbaiki; V1 tetap terpasang dan tray V1 berjalan. Jangan rilis ulang sebelum bercak merah hilang dan lolos uji.

## Rilis v2.0.0 (ditarik) · 29 Desember 2026, 15.25 WITA

- Pengguna meminta push release V2 dan README baru dengan progress sebelum→sesudah dalam bahasa awam. `README.md` ditulis ulang; `dist/KameraJernihHD-Setup.exe` (803.840 byte), `dist/Kamera-Jernih-HD-V2.0.0.zip`, dan `dist/SHA256SUMS-V2` disiapkan.
- `main` digabung fast-forward ke `develop/v2-camera`; tag `v2.0.0` dibuat; release GitHub: `https://github.com/joelhkbn/camera-laptop-hd/releases/tag/v2.0.0`. V1 tetap di release `v1.0.0`. Terverifikasi: `main` `1ccf398`, tag `v2.0.0` `8dfbc08`, aset `KameraJernihHD-Setup.exe` (803.840 byte), `Kamera-Jernih-HD-V2.0.0.zip` (391.565 byte), `SHA256SUMS-V2` (187 byte) sudah uploaded; README publik sudah memuat V2.0.0.
- Tes sebelum rilis: V1 305 pemeriksaan lulus; V2 CheckV2 25, Session, UI, Neutral, AI fallback lulus; Chrome AO3 479/479 frame unik, 473/473 preview, ~16 fps; V1 tray dan `MATCH balanced: yes` setelah Stop.
- Catatan rilis: Zoom, Windows Camera, dan Meet belum diuji; README menyebut batasan ini. V2 belum diuji di semua aplikasi.

## Status terpasang 15.15 WITA · AO3

- Repo `D:\ChatGPT\camera-laptop-hd`, branch **develop/v2-camera**. V1 publik tetap `v1.0.0`; V2 pernah digabung ke `main` lalu rilisnya ditarik. Build terpasang sekarang adalah perbaikan `natural-clean`; lihat bagian Perbaikan bercak merah di atas.

- Pengguna menilai AO3 74/100 ("udah bagus"). AO3 dipasang elevated `/install /nolaunch` pukul 15.13 WITA (exit 0): installer `KameraJernihHD-Setup.exe` 803.840 byte, salinan di `D:\Codex\Outputs\camera-laptop-hd\v2\KameraJernihHD-Setup.exe`, backup installer sebelumnya `backup-1249.exe`. Hash terpasang cocok dengan build `natural-motion`: `KJSession.exe` 6610b1e7b8c7, `KameraJernihHD.exe` d821fe288b7f, `KJHost.exe` 997c0344908c, `KJSource.dll` 0cc3b791ee51. `KJRegister install` exit 0, shortcut Start Menu, entri Uninstall.
- Chrome 30 detik dengan KJSession terpasang (`C:\Program Files\KameraJernihHD\KJSession.exe`): `Aktif | V2 Natural`; track 479/479 hash unik; preview 473/473 unik; sekitar 16 fps; Stop mencetak `Berhenti`. Tray V1 kembali aktif (PID 63020) dan profil `MATCH balanced: yes`. Screenshot: `D:\Codex\Outputs\camera-laptop-hd\v2\ao3-verify-1513\chrome-track.png`.
- Belum diuji di Zoom/Windows Camera/Meet. V2 belum di-merge ke `main` dan belum dirilis.

## Riwayat kandidat 13.30 WITA · Peredaman noise berbasis gerakan

- Saat itu instalasi dan kamera tidak disentuh; versi terpasang masih commit **9c4e6de** (`natural-mint`), sudah terverifikasi Chrome 30 detik 481/481 hash unik di track, 478/478 di preview, sekitar 16 fps. Panel V2 gelap aksen mint, empat tombol lama, profil HD tetap.
- Kandidat 13.05 dengan **Kontras bayangan** ditolak setelah evaluasi offline: wajah menjadi bercak gelap/merah dan rambut terlalu kontras. Penyebabnya bukan filter spasial, melainkan tahap Kontras bayangan. Kode Kontras bayangan sudah dihapus dari working tree.
- Kandidat baru di working tree: filter spasial (`removegrain=m0=3`, `boxblur` kroma, gamma 0.42, saturasi 1.08, `vibrance=1.0`, `colortemperature=6000`, kontras 1.35, `unsharp=5:5:0.8`) + Koreksi warna netral baseline `9c4e6de` + **Peredaman noise berbasis gerakan** (`Detail.ApplyMotion`). Tidak ada Kontras bayangan. Pengguna menilai kandidat warna baseline 65/100, lalu mengirim referensi Max Clean 1.6 fps; W1 dinilai "lumayan" tetapi berkabut, kontras dinaikkan ke 1.35 (AI1, dinilai 69/100), lalu `removegrain` diturunkan ke m0=2 dan unsharp dinaikkan ke 1.0 (AN3) karena detail rambut kurang; AN3 dinilai terlalu tajam, sehingga dipilih m0=3 + unsharp 0.8 (AO3).
- Build kandidat: `D:\Codex\Build\camera-laptop-hd\v2-x64\natural-motion`. Tes lulus: CheckV2 25, Session, UI, Neutral, AI fallback. `checks/Session.cs` sekarang menguji gerakan, warna, filter kroma, dan luma; tes Kontras bayangan dihapus karena fiturnya dibuang.
- Uji offline pada rekaman lokal (`raw-balanced.mkv`, `raw-smooth.mkv`, 90 frame): `Playback.exe` memproses 39,5 fps (p95 25,8 ms) dan 37,3 fps (p95 26,4 ms), tidak ada frame >66 ms. Ini belum mengukur fps Chrome.
- Metrik noise/detail: wall std 1,60→0,58 (balanced) dan 2,23→0,77 (smooth); cheek 3,14→1,19 dan 10,54→9,69; hair 3,99→1,48 dan 12,72→11,95. Angka hair turun karena grain berkurang; pemeriksaan visual menunjukkan rambut tetap terbaca dan tidak berbayang.
- Bukti privat di `D:\Codex\Outputs\camera-laptop-hd\v2\motion-review\`: `compare-AO3-final.png`, `motion-AO3-smooth.mp4`, `compare-AN3-final.png`, `motion-AN3-smooth.mp4`, `compare-AI1-final.png`, `motion-AI1-smooth.mp4`, `compare-motion-colorfix.png`, `motion-colorfix-smooth.mp4`, `compare-motion-candidate.png`, `motion-candidate-smooth.mp4`, `E-face70.png`, `motion-E.png`, `compare-E-smooth.png`, `motion-baseline.png`. Jangan masukkan gambar ke Git atau kirim ke pihak lain.
- Kandidat AO3 sudah dipasang dan lolos Chrome 30 detik; lihat bagian Status terpasang di atas.

## Status terverifikasi

- Repo `D:\ChatGPT\camera-laptop-hd`, branch **develop/v2-camera**. V1 publik tetap `v1.0.0`; V2 belum digabung ke `main` atau dirilis.
- Build dan installer kandidat ada di `D:\Codex\Build\camera-laptop-hd\v2-x64\natural-motion\bin`. Installer juga tersedia di `D:\Codex\Outputs\camera-laptop-hd\v2\KameraJernihHD-Setup.exe`. Folder `bin` di induk `v2-x64` masih build lama. Jangan jalankan `pace.py` untuk memeriksa instalasi baru karena membuka bin lama dan membuat sesi sendiri; gunakan `KJSession.exe` terpasang atau panel.
- Instalasi V2 AO3 terverifikasi; lihat Status terpasang. Instalasi V1 tidak diubah.
- Chrome offline 30 detik dengan AO3: 479/479 hash unik di track, 473/473 di preview, sekitar 16 fps. Stop mengembalikan profil `MATCH balanced: yes` dan tray V1 aktif.
- Bukti privat instalasi AO3 ada di `D:\Codex\Outputs\camera-laptop-hd\v2\ao3-verify-1513\chrome-track.png`. Bukti privat lama tetap di `natural-verify-1246\mint`.

## Keputusan dan batasan yang masih berlaku

- Target gambar mendekati referensi HP di `comparison.png`, 1280×720. Target 30 fps tidak lagi dikejar; kualitas di adegan redup/backlight lebih penting dan target sesi sekarang 15 fps.
- Nama kamera Windows **Kamera Jernih HD**. Tombol **Mulai** dan **Stop** manual, tanpa aktivasi saat login. Stop melepaskan kamera fisik, mengakhiri kamera virtual, memulihkan profil dan tray V1 sesuai keadaan awal. V1 tetap terpasang berdampingan. UAC untuk komponen V2 sudah diizinkan.
- Prioritas preview lokal Chrome/Meet, Windows Camera, dan Zoom. Jangan bergabung ke rapat atau mengirim gambar. Jangan mengklaim semua aplikasi kompatibel dari hasil satu klien.
- Izin pengambilan gambar lokal di D: saja. Jangan unggah video, screenshot, jalur perangkat lengkap, atau data pribadi ke GitHub, model eksternal, atau subagen. Tidak memakai OBS/iVCam.
- Commit dan push branch pengembangan setelah QA lulus, tanpa merge atau rilis otomatis.
- Baca `AGENTS.md`/instruksi sesi dan `ubiquitous_language.md`. TDD red–green–clean, definisikan istilah baru dahulu. Jangan bergantung pada variabel tool dari sesi lama.

## Belum terbukti / risiko

- AO3 sudah lolos Chrome, tetapi belum diuji di Zoom, Windows Camera, atau Meet.
- Zoom, Windows Camera, dan Meet belum diuji dengan AO3.
- Pengguna menilai AO3 74/100; masih ada sedikit noise/grain di adegan redup dan detail rambut belum setara Max Clean 1.6 fps.
- Efek cat air/ghosting di video aplikasi nyata belum dikonfirmasi hilang oleh pengguna setelah AO3.
- Paket zip lokal `Kamera-Jernih-HD-V2-AI.zip` masih berisi build AI lama; jangan dibagikan sebagai build V2 Natural tanpa dibangun ulang.
- `comparison.png` berisi wajah pengguna dan sudah publik karena repo memang publik atas persetujuan pengguna. Jangan menambah foto/video pribadi lain.

## Urutan kerja berikutnya

1. Minta pengguna menguji build perbaikan `natural-clean` di Zoom/Windows Camera/Meet dan konfirmasi bercak merah hilang di video nyata. Jangan bergabung ke rapat atau mengirim gambar.
2. Bila pengguna minta tuning lanjutan, lakukan offline dulu dan tunjukkan perbandingan gerakan (bukan hanya satu frame).
3. Jangan rilis ulang atau merge ke `main` tanpa permintaan eksplisit pengguna.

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
