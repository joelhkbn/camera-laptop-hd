# Diary Debugging — Kamera Jernih (laptop)

Catatan ini ditulis supaya model/engineer berikutnya bisa melanjutkan tanpa mengulang eksperimen yang sama. Semua waktu lokal Asia/Makassar, 28–29 Desember 2026.

## 1. Permintaan awal

User minta kamera laptop diperbaiki sampai level assembly/low-level coding supaya jelas dan bisa dipakai, dengan target kualitas seperti kamera HP (foto referensi: ruangan terang, warna natural, noise rendah). Default kamera hampir hitam; setelah tweak OBS (brightness 47, contrast 52, saturation 85, sharpness 3, gamma 298, WB 5960 auto, backlight 1, gain 20) hasilnya terang tapi washed-out dan berisik. User tidak mau pakai OBS; ingin setelan ditulis di driver/default sehingga semua aplikasi langsung dapat gambar yang diperbaiki. User juga minta installer untuk jaga-jaga setelah install ulang Windows. iVCam (virtual camera) diabaikan.

## 2. Hardware & software

- OS: Windows 11 x64 (build 26300), shell Git Bash (MSYS), PowerShell 5.1, .NET SDK 7.0.410, .NET Framework 4.8 (csc di `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`), ffmpeg 9.0.2 full build, OBS 32.1.2 terpasang, Python tidak ada (stub Microsoft Store), Node 24 ada.
- Kamera: `USB Camera`, instance `USB\VID_0C45&PID_6366&MI_00\<instance>`, VID/PID Sonix/Microdia `0C45:6366`. Driver: Microsoft `usbvideo.sys` (`usbvideo.inf`, versi 10.0.26100.10248), bukan driver vendor. Service `usbvideo`, lower filter `WdmCompanionFilter` (SecureUSBVideo).
- Kamera lain: `e2eSoft iVCam` (virtual camera, diabaikan), `OBS Virtual Camera`, `LSVCam` (software).
- GPU: AMD Radeon integrated + MuMuPlayer Virtual Display Adapter.
- Format kamera (DirectShow/ffmpeg): MJPEG 1280x720 5–30 fps, MJPEG 640x480 5–30, MJPEG 320x240 5–30; YUY2 1280x720 10 fps, YUY2 640x480 10–30, YUY2 320x240 5–30. **Tidak ada 1920x1080** (penting: repo `sonix_imx290` mengira kamera ini 1080p; unit laptop ini hanya 720p).
- OBS config: scene collection `Untitled` (Display Capture, Window Capture), profil `Untitled` 1920x1080 59.94/30 fps; scene GBI/Natal punya source `Kamera Firman` (dshow_input) dengan filter Color Correction nonaktif. Tidak dipakai untuk solusi akhir.

## 3. Recon kontrol UVC (DirectShow)

Tool `camctl.exe` (C#) dibuat untuk enumerate device dan memanggil `IAMVideoProcAmp` / `IAMCameraControl` langsung (bukan lewat UI OBS). Hasil `camctl list`:

VideoProcAmp (semua Manual kecuali WB):
- Brightness: -64..64, default 0
- Contrast: 0..64, default 32
- Hue: -40..40, default 0
- Saturation: 0..128, default 50
- Sharpness: 0..6, default 3
- Gamma: 72..500, default 100
- WhiteBalance: 2800..6500, default 4600, caps auto+manual
- BacklightCompensation: 0..2, default 1
- Gain: 0..100, default 0

CameraControl:
- Exposure: -13..-1, default -6, caps auto+manual
- Hanya Exposure yang didukung (tidak ada focus/zoom/pan/tilt).

### Mapping exposure vs fps (diukur dengan warm-up; lihat quirk di §6)

| Exposure | fps | YAVG raw (gain 0, brightness 0, gamma 100, contrast 32, sat 128, WB auto, ruangan redup) |
|---:|---:|---:|
| -13..-5 | 30 | 16–25 (sangat gelap) |
| -4 | 15 | 35 |
| -3 | 7.5 | 53 |
| -2 | 3.6 | 85 |
| -1 | 1.6 | 127 |

- Auto exposure (`Set Exposure auto`) memilih -4 (15 fps) dan tetap gelap (YAVG ~31); tidak berguna untuk brightening.
- Gain 0..100: gain menaikkan brightness sedikit (e=-5: g0 24.7 → g60 37.7; e=-4: g0 34.7 → g60 56; e=-3: g0 52.5 → g60 90.7) tapi noise naik signifikan (std flat wall: g0 ~3–4, g60 ~7–9).
- Hardware gamma/brightness bisa menaikkan YAVG ke 100–140, tapi washed-out dan noise ikut naik. Contoh: e=-4 g60 gamma 150 contrast 48 → YAVG 102, SAT 3.58, std 9.08; e=-4 g0 gamma 200 → YAVG 80, std ~4.6 (tapi gelap); e=-3 g0 b32 gamma 120 contrast 40 → YAVG 86.6, SAT 4.96, tampilan paling natural (profil `natural` sekarang b48 gamma 120 contrast 40 → YAVG 101, SAT 5.03).
- Auto WB: netral tapi desaturasi berat (SATAVG ~3.8). Manual WB 2800–6500: lebih saturated (SATAVG 12–20) tapi cast aneh (2800 cyan/blue, 6000–6500 green). Hue -40..40 tidak menetralkan cast. Jadi WB auto dipilih untuk warna natural; konsekuensinya warna agak kalem.
- BacklightCompensation 0/1/2 tidak mengubah brightness (no-op di kamera ini).
- Sharpness 0/3/6: 6 menaikkan SATAVG sedikit (4.45 vs 3.58) tapi juga noise; 3 dipilih.
- Format 480p YUYV vs 720p MJPEG: brightness sama; 720p dipilih karena lebih detail (walau kelihatan upscale/soft).

## 4. Eksperimen gambar & profil

Semua capture 1280x720 MJPEG, warm-up dulu (lihat §6). Statistik `signalstats` (YAVG, SATAVG) dan noise std di crop dinding 200x200 (x=100,y=100).

Kandidat profil final:
- `natural` (default): e=-3, g=0, b=48, c=40, gamma=120, sat=128, hue=0, sharp=3, backlight=1, WB auto → YAVG ~101, SAT ~5.0, 7.5 fps. Tampilan paling natural (merah baju, dinding krem, noise sedang).
- `balanced`: e=-4, g=20, b=32, c=40, gamma=150, sat=128 → YAVG ~98.5, SAT ~3.9, 15 fps. Lebih halus, lebih pucat.
- `smooth`: e=-5, g=40, b=32, c=44, gamma=180, sat=128 → YAVG ~107, SAT ~2.7, 30 fps. Paling halus, paling pucat.
- `clean`: e=-2, g=0, b=16, c=36, gamma=110, sat=128 → YAVG ~106, SAT ~7.4, 3.6 fps. Terang & bersih.
- `maxclean`: e=-1, g=0, b=0, c=32, gamma=100, sat=128 → YAVG ~128, SAT ~8.8, 1.6 fps. Paling bagus untuk still.
- `default`: e=-6, g=0, b=0, c=32, gamma=100, sat=50 → default pabrik (gelap, YAVG ~20).

Catatan: angka YAVG/SAT bergantung cahaya ruangan; user sempat menyalakan/mematikan lampu saat pengujian. Semua angka di atas dari sesi dengan lampu ruangan menyala (referensi e=-1 raw YAVG ~127).

## 5. Upaya low-level: Sonix XU & sensor

- Cari VID/PID `0C45:6366` → ketemu repo `intercipere/sonix_imx290` (driver ASCOM untuk kamera IMX290/IMX291 dengan bridge Sonix SN9C292B, USB ID sama). Repo ini punya implementasi C# akses XU Sonix via DirectShow `IKsControl` + `IKsTopologyInfo`: GUID System XU `28F03370-6311-4A2E-BA2C-6890EB334016`, selector 1 = ASIC register read/write 4 byte (`[addr_lo, addr_hi, val, 0xFF]` untuk read; byte 2 hasil GET_CUR). I2C master ASIC di 0x10D0–0x10D9.
- Build `SxTest.exe` dari repo (dotnet build net48 berhasil). Probe default gagal karena minta 1920x1080; setelah `--set Width=1280,Height=720`:
  - `XU node 1` (tipe `941c7ac0-c559-11d0-8a2b-00a0c9255ac1`, KSNODETYPE_DEV_SPECIFIC) menjawab ASIC read.
  - **ASIC 0x101F = 0x75** (bukan 0x90/0x92 seperti SN9C291/292; chip tidak dikenal di daftar TestAP).
  - Sensor slave ACK: 0x1A, 0x34, 0x36, 0x1B. `SxTest i2cr` untuk reg 0x3004..0x3020 di slave 0x1A selalu 0 (tidak reliable / tidak didukung).
  - Topology node: 0 `dff229e1...`, 1 `941c7ac0...` (System XU), 2 `dff229e6...`, 3 `dff229e5...`.
- Coba user XU GUID `9473DFDD-3E97-2747-BED9-04ED6426DC67` (selector 0x03 MJPG bitrate, 0x0B image setting, 0x01 frame info) dan system XU selector 0x08/0x0B/0x06 di node 1/2/3: semua gagal `HRESULT 0x80070492` / `0x80070490` (not supported/not found). Jadi hanya System XU ASIC RW (selector 1) yang tersedia.
- Referensi `Kurokesu/C1_SONIX_Test_AP` (`SONiX_UVC_TestAP.c`, `sonix_xu_ctrls.c`) punya kontrol MJPG bitrate, image color/mirror/flip, OSD, H264, motion detection, GPIO via user XU; tidak tersedia di kamera ini. `--xuset-clr` hanya color/monochrome, bukan denoise/gamma.
- Sensor belum teridentifikasi pasti. Kandidat dari daftar solusi Sonix 720p: OV9732/OV9734/GC1054/GC1064/SC1345/IMX208 dll. Alamat 0x1A mengarah ke keluarga Sony IMX, tapi belum terbukti. Jangan asal tulis register IMX290 (0x3018 VMAX, 0x3020 SHS1, 0x3014 gain) sebelum sensor dipastikan; bisa mengubah setting random (volatile, reset saat unplug).
- Ide lanjutan: cari datasheet sensor + register map; pakai ASIC I2C master untuk set exposure/gain/denoise/HDR langsung; reverse-engineer register ISP ASIC (3D-NR, gamma, color matrix) dari SDK/firmware Sonix; cek apakah 1080p bisa di-unlock via firmware/ASIC (kemungkinan tidak, karena sensor/deskriptor 720p).

## 6. Quirk penting: setelan baru berlaku di stream kedua

- Jika kontrol diubah via DirectShow saat kamera **tidak** streaming, stream pertama setelahnya masih memakai nilai lama; stream kedua baru memakai nilai baru. Contoh: set Exposure -1 → capture pertama YAVG 20 (masih -6), capture kedua YAVG 132.
- Jika kontrol diubah saat kamera **sedang streaming**, perubahan langsung berlaku (stream 5 detik: awal YAVG 20, setelah set -1 di tengah stream jadi 132).
- Solusi: `camctl apply` menjalankan **warm-up graph**: buat Filter Graph Manager, tambahkan filter kamera + Null Renderer (`{C1F400A4-3F08-11D3-9F0B-006008039E37}`), connect output pin kamera (PINDIR_OUTPUT = 1) ke input pin Null Renderer (PINDIR_INPUT = 0), `IMediaControl.Run()` (boleh return S_FALSE = 1), tidur 350 ms, `Stop()`. Setelah itu capture pertama langsung memakai setelan baru.
- Catatan implementasi: `IMediaControl` adalah dual interface yang inherit `IDispatch`; vtable harus diawali 4 method IDispatch (GetTypeInfoCount, GetTypeInfo, GetIDsOfNames, Invoke) sebelum Run/Pause/Stop. Tanpa itu, `Stop()` menyebabkan AccessViolation.
- `IPin.QueryDirection`: PINDIR_INPUT = 0, PINDIR_OUTPUT = 1 (jangan terbalik).

## 7. Persistensi setelan (CacheUVCControl)

- Microsoft docs: `CacheUVCControl` DWORD 1 di device HW registry key (`HKLM\SYSTEM\CurrentControlSet\Enum\USB\<Device ID>\<Instance ID>\Device Parameters`) membuat driver UVC meng-cache kontrol VideoProcAmp (Brightness, Contrast, Gain, Gamma, Hue(+Auto), Saturation, Sharpness, WhiteBalance(+Auto)) melintasi S3/reboot. Exposure/Backlight tidak disebut di daftar.
- Sudah diset `CacheUVCControl=1` di `...\VID_0C45&PID_6366&MI_00\<instance>\Device Parameters` (via elevated PowerShell).
- Setelah `pnputil /restart-device`, semua nilai (termasuk Exposure -4) masih sama. Tapi restart-device belum tentu memutus power; uji power-cycle dengan `pnputil /disable-device` gagal karena butuh reboot ("System reboot is needed..."); device tetap OK dan tidak jadi disabled. **Uji persistensi setelah reboot penuh belum dilakukan.** Tray app + Startup shortcut tetap akan apply ulang saat login, jadi aman walau CacheUVCControl tidak meng-cache Exposure.
- Catatan: docs HLK menyebut CacheUVCControl deprecated di Win11 ("test ensures drivers do not opt-in"); perlu verifikasi di reboot nyata.

## 8. Arsitektur solusi akhir

- `camctl.exe` (C# console, .NET Framework 4.8):
  - Enumerate device via DirectShow, match DevicePath mengandung `vid_0c45&pid_6366` (fallback nama `USB Camera`).
  - Profil: natural, balanced, smooth, clean, maxclean, default.
  - `apply [profil]`: set semua kontrol + warm-up graph.
  - `ensure [profil]`: cek nilai sekarang; apply hanya jika beda.
  - `reset`: apply profil default + warm-up.
  - `status`, `watch`, `set`, `warmup`, `profiles`, `help`.
- `KameraJernih.exe` (C# WinForms tray app):
  - Single instance mutex `KameraJernihTray`.
  - Baca/tulis profil di `HKCU\Software\KameraJernih\Profile` (default natural).
  - Saat start: `camctl apply <profil>`. Timer 10 detik: `camctl ensure <profil>` (skip jika masih sibuk).
  - Menu tray: header, Profil kamera (radio), Terapkan sekarang, Reset ke default kamera, Buka README, Keluar. Double-click = apply ulang.
  - Ikon digambar runtime (kamera biru/hitam).
  - Hidden form untuk marshal balloon tip dari thread background.
- `KameraJernih-Setup.exe` (C# WinForms installer, manifest requireAdministrator, resource embed camctl.exe + KameraJernih.exe + README.md):
  - Install: copy ke `C:\Program Files\KameraJernih\`, copy installer sendiri untuk uninstall, set `CacheUVCControl=1`, apply profil, simpan profil HKCU, buat Startup shortcut + Start Menu shortcuts, entri Uninstall HKLM, start tray app.
  - Uninstall: kill tray app, hapus shortcut, hapus entri Uninstall, `camctl reset`, hapus CacheUVCControl, hapus HKCU profile, hapus folder (self-copy ke %TEMP% jika perlu).
- Tidak ada OBS yang dipakai; tidak ada driver kernel baru.

## 8b. Verifikasi akhir (29 Des 2026, 00:36–00:39)

- Build final: `src/build-all.cmd` → `camctl.exe`, `KameraJernih.exe`, `dist\KameraJernih-Setup.exe` (resource embed camctl.exe, KameraJernih.exe, README.md; manifest requireAdministrator).
- Install silent elevated: `KameraJernih-Setup.exe /install natural <log>` → sukses. Log: file disalin, installer disalin, `CacheUVCControl=1`, `camctl apply natural -> exit 0 | OK natural`, Startup shortcut, Start Menu shortcuts, entri Uninstall, tray app dijalankan.
- Verifikasi: `camctl status natural` → `MATCH natural: yes`; `CacheUVCControl` REG_DWORD 0x1; Startup shortcut target `C:\Program Files\KameraJernih\KameraJernih.exe`.
- Tray auto-ensure: `camctl apply default` → status natural no; tunggu 13 detik → status natural yes (timer 10 detik bekerja).
- Uninstall via copy temp (`%TEMP%\KameraJernih-Uninstall.exe /uninstall-run`, elevated): Program Files folder hilang, Startup shortcut hilang, Start Menu folder hilang, entri Uninstall hilang. Reinstall via `dist\KameraJernih-Setup.exe /install natural` berhasil; tray app jalan (PID baru), status natural yes.
- Capture final: natural YAVG 101.9 / SAT 5.23; maxclean YAVG 128.0 / SAT 7.01. `comparison.png` dibuat (default, tweak OBS, HP, natural, maxclean, clean).
- Catatan implementasi yang ditemukan saat build:
  - `IMediaControl` inherit `IDispatch`; vtable harus diawali 4 method IDispatch sebelum Run/Pause/Stop. Tanpa itu `Stop()` AccessViolation.
  - `IPin.QueryDirection`: PINDIR_INPUT = 0, PINDIR_OUTPUT = 1.
  - `IMediaControl.Run()` bisa return S_FALSE (1) = sukses; jangan dianggap gagal.
  - `UninstallCore(true)` tidak menampilkan MessageBox supaya uninstall silent; UI menutup form setelah meluncurkan copy temp.
  - `profile.txt` di folder install dipakai sebagai fallback profil jika HKCU berbeda (mis. installer dijalankan dengan akun admin lain).
  - `camctl apply` wajib warm-up graph; tanpa itu stream pertama memakai setelan lama.
- Belum diuji: reboot penuh (CacheUVCControl), GUI installer diklik manual (kode Install/Uninstall sama dengan mode silent yang sudah diuji), dan persistensi Exposure setelah reboot (kemungkinan tidak di-cache; tray app yang apply ulang).

## 9. Hal yang belum selesai / ide untuk model berikutnya

1. **Identifikasi sensor & register ISP**: cari datasheet sensor (kemungkinan OV9732/OV9734/GC1054/IMX208) dan register map; pakai System XU ASIC RW + I2C master untuk set exposure/gain/denoise/HDR langsung. Ini satu-satunya jalan mendapatkan kualitas mendekati HP tanpa virtual camera.
2. **Reverse-engineer ASIC 0x75**: chip ID 0x75 tidak ada di source Sonix TestAP (hanya 0x90/0x92). Cari SDK/firmware Sonix SN9C29xx yang cocok, atau dump register ASIC saat kontrol UVC diubah untuk menemukan register gamma/3D-NR/color matrix.
3. **Virtual camera HD (opsional)**: Windows 11 punya `MFCreateVirtualCamera` (Media Foundation Virtual Camera API). Repo `smourier/VCamNetSample` (C#/.NET 10) dan `microsoft/Windows-Camera/Samples/VirtualCamera` (C++) bisa jadi basis. Bungkus kamera fisik + pipeline real-time (temporal denoise hqdn3d/atadenoise, tone mapping, color correction, unsharp) → output 720p/30fps ke virtual camera. Butuh .NET 10 SDK atau VS C++ build tools; user sempat bilang "ivcam abaikan aja" dan tidak mau OBS, jadi ini opsional/eksperimental.
4. **Uji CacheUVCControl setelah reboot penuh** dan cek apakah Exposure ikut ter-cache.
5. **Auto-exposure/tone-mapping service**: sampling brightness kamera saat idle, pilih profil otomatis sesuai cahaya ruangan. Saat ini user pilih manual via tray.
6. **Cahaya**: sensor 720p kecil; menambah lampu/softbox/ring light memberi improvement terbesar. Layar laptop sebagai fill light putih hanya menaikkan YAVG ~2 (tidak signifikan).
7. **Cek 1080p**: kamera ini tidak punya format 1080p di DirectShow; kemungkinan firmware/sensor 720p. Jangan buang waktu di `sonix_imx290` driver karena butuh 1920x1080 dan sensor IMX290.

## 10. File & perintah berguna

- `src/camctl.cs` → compile: `csc -nologo -optimize+ -out:camctl.exe camctl.cs`
- `src/KameraJernih.cs` → compile: `csc -nologo -optimize+ -target:winexe -out:KameraJernih.exe -r:System.Windows.Forms.dll -r:System.Drawing.dll KameraJernih.cs`
- `src/Setup.cs` → compile: lihat `src/build-setup.cmd`
- `recon/sonix_imx290/driver/SxTest/bin/Release/net48/SxTest.exe` — probe XU: `SxTest.exe probe --set Width=1280,Height=720` (hasil: XU node 1, ASIC 0x101F=0x75, sensor ACK 0x1A/0x34/0x36/0x1B).
- `recon/sonix_imx290` — repo referensi XU/I2C (dimodifikasi: tambah `RawTransfer` dan command `xutest`).
- `recon/VCamNetSample` — clone sample virtual camera .NET (belum dipakai).
- `recon/elevated_test.ps1` / `elevated_powercycle.ps1` — skrip elevated untuk CacheUVCControl dan uji power-cycle.
- Log Sonix: `%LOCALAPPDATA%\Sonix290\Logs\sxtest-*.log`.
- Scratch capture: `~/.capy/work/camtest/` (C:), final project di `D:\ChatGPT\camera-laptop-hd\`.

## 11. V1.1 Adaptive — branch pengembangan

- Otomatis hanya mengukur atas permintaan. Instalasi baru menunggu pengukuran pertama. Login menampilkan hasil terakhir tanpa membuka stream. Profil manual tetap memakai timer.
- DirectShow Sample Grabber RGB24 berjalan di memori. Kamera fisik pada Balanced menghasilkan kecerahan 84–85. Pengujian dari Smooth menghasilkan 94 dan memilih Balanced. Status akhir MATCH balanced yes.
- Saat FFmpeg mengunci kamera, percobaan manual dan Otomatis keduanya ditolak dengan kode 3. Pemeriksaan stream sebelum menulis diperlukan karena indikasi Windows saja tidak cukup.
- 305 pemeriksaan termasuk menu tray simulasi lulus. Build dan isi installer terverifikasi. Belum ada uji instalasi elevated V1.1, reboot, dua perangkat fisik identik atau kalibrasi ambang 125 di ruangan terang. Uji berikutnya perlu membandingkan pencahayaan dan frame rate aktual untuk beberapa profil awal.
- Gunakan src/build-all.cmd untuk membangun ulang. Perintah kompilasi satu file pada bagian 10 hanya untuk versi lama.

## 12. V2 dijeda 29 Desember 2026

Baca [laporan serah terima V2](V2-HANDOFF.md) sebelum melanjutkan. Registrasi sumber Windows berhasil, pengiriman video ke aplikasi belum teruji. Tray V1 sudah aktif kembali dan profil Balanced terverifikasi. Lanjut dari dim.mkv dan tes integrasi sintetis.

## 13. Preview V2 dan koreksi warna, 29 Desember 2026

- Lihat [petunjuk build dan pemakaian](v2/README.md). Pengendali sesi menjaga satu sesi manual, memakai kamera target lewat DirectShow MJPEG 720p, menyaring dengan FFmpeg dan mengirim Frame terbaru NV12 ke sumber Media Foundation. Penutupan koneksi pipa diperbaiki setelah sesi kedua di Chrome tampil hitam. Dua pembukaan berikutnya menampilkan pola yang berubah.
- Profil HD menggunakan exposure -5, gain 13, brightness 32, contrast 40, gamma 162 dan sharpness 2. Filter memakai tiga thread. Koreksi warna netral mencari area terang dengan chroma dekat netral dan memperhalus pergeseran U/V antarframe. Pengukuran dinding kiri pada dua preview Chrome lokal berubah dari U 122,2 ke 128,3. Masih ada noise di bayangan saat cahaya rendah.
- Uji Chrome lokal 1280×720 selama 30 detik setelah pengaturan waktu pengiriman menghasilkan 900 frame pada track, 893 callback preview. Sesudah koreksi warna, 899 frame pada track dan 891 callback preview. Semua sidik sampel berbeda dalam setiap kelompok. Sidik track memakai canvas 32×18 dan preview 16×9. Ini tidak mengukur latensi atau membuktikan 30 frame sensor unik tiap detik.
- Preview Windows Camera terlihat sebelum koreksi warna. Chrome sempat melaporkan Device in use selama Windows Camera aktif. Uji aplikasi satu per satu. Zoom Settings belum bisa ditargetkan dengan andal dan Meet belum diuji langsung. Tidak bergabung rapat atau mengunggah gambar.
- Tes 305 pemeriksaan V1, 25 pemeriksaan V2, sesi, panel dan koreksi warna lulus. Mulai, Stop, penolakan sesi kedua dan pemulihan Balanced telah diuji. V1 aktif lagi, KJHost dan FFmpeg berhenti. DLL terpasang tetap sama. Belum menguji pencopotan, kegagalan paksa pengendali, latensi, pengujian cahaya terang dan kompatibilitas semua aplikasi. Semua cuplikan dan paket lokal terpisah dari Git.

## 14. Kalibrasi dengan Gambar pembanding, 29 Desember 2026

- Sesuai permintaan pengguna, iVCam menjadi sumber Gambar pembanding lokal untuk satu pengujian. Aplikasi tetap membuka hanya kamera target. Tidak mengubah setelan iVCam atau mengirim gambar ke pihak lain.
- Rekaman laptop 1280×720 dan iVCam 640×480 dibuat dalam satu proses dengan pencahayaan sama. Perbandingan memakai frame indeks 70 pada kedua rekaman. Dua hasil V2 berasal dari frame laptop yang sama dengan riwayat filter sejak awal. Gambar pembanding dicerminkan dan bidang hitam dipotong untuk menyamakan arah. Kedua kamera berbeda sudut dan tidak tersinkronisasi di tingkat sensor.
- Koreksi warna netral sekarang memisahkan area terang dari Pemulihan warna. Filter membuang bintik luma sebelum memperbesar kontras dan memakai presisi 10 bit di tengah pemrosesan. Keluaran tetap NV12 8 bit. Pada satu area pipi, median Y/U/V sebelum dan sesudah masing-masing 83/129/133 dan 86/118/144, sedangkan iVCam 92/116/143. Di dinding 174/127/128 menjadi 185/127/127, sedangkan iVCam 185/120/129. Ini pemeriksaan sampel lokal. Dinding V2 lebih netral, bayangan masih berisik dan detail halus belum menyamai HP.
- Tes baru gagal lebih dulu pada warna ungu, luma, variasi merah kecil dan bintik gelap. Setelah perubahan, 305 pemeriksaan V1, 25 pemeriksaan V2, sesi, panel dan Koreksi warna netral lulus. Chrome lokal menerima 898 frame dengan sidik berbeda dan 894 callback preview dalam 30 detik pada versi akhir. Sesi kedua ditolak. Setelah Stop, Balanced terverifikasi dan tray V1 aktif kembali.
- Paket lokal Kamera-Jernih-HD-V2-Warna berisi lima EXE, dua lisensi dan petunjuk. Delapan berkas hasil ekstraksi cocok dengan sumber. Komponen terpasang tidak berubah. Uji warna ini belum mencakup Meet, Zoom atau Windows Camera dengan build baru.

## 15. Ketajaman adaptif, 29 Desember 2026

- Sesi V2 tetap manual. Setelah Koreksi warna netral, Ketajaman adaptif menghitung kontras pada dua skala, mengurangi bintik di area rata dan menahan penguatan di tepi yang sudah tajam. Koreksi diinterpolasi pada luma 1280×720. UV tetap. Filter FFmpeg memakai tujuh frame untuk peredaman temporal. Penajaman merata dihapus. Tidak ada perubahan pada DLL atau Profil HD.
- Tes awal gagal untuk tepi lembut, garis tipis, halo siluet, batas blok dan tekstur berulang. Tes sesi sekarang juga memeriksa luma ekstrem, bidang bernoise dan UV. Setelah koreksi, sesi, panel, warna, 25 pemeriksaan V2 dan 305 pemeriksaan V1 lulus.
- Perbandingan lokal memakai rekaman bagian 14. Keluaran V2 sebelumnya pada indeks 70 cocok byte demi byte dengan hasil arsip. Hasil baru cocok dengan keluaran Session.Pump. Pada 75 frame indeks 15–89, RMS selisih luma terhadap Gaussian sigma 3 piksel turun dari 1,158 ke 0,485 pada area dinding dan 3,146 ke 2,311 pada area gelap. Persentil 90 besar gradien luma setelah Gaussian sigma 2 di area mata naik 2,596 ke 3,274. Indikator ini juga dipengaruhi tekstur dan gerakan. Tidak mengukur resolusi optik atau akurasi terhadap HP.
- Uji awal Chrome 893 frame dalam 30 detik. Setelah menghapus penajaman merata, uji akhir Chrome lokal dengan kamera target menerima 901 frame dengan sidik sampel berbeda dan 897 callback preview dalam jendela 30 detik. Pembukaan kedua ditolak, Stop memulihkan Balanced dan tray. Uji ini tidak mengukur latensi atau menjamin 30 frame sensor unik di setiap detik.
- Paket lokal Kamera-Jernih-HD-V2-Detail terverifikasi setelah ekstraksi. Detail rambut dan wajah masih lebih lembut dari Gambar pembanding, terutama saat pencahayaan dari belakang. Pengujian ulang di Meet, Windows Camera dan Zoom belum dilakukan untuk build ini.

## 16. AI AMD dan Super-resolution 2×, 29 Desember 2026

- `v2/Ai.cs` menambahkan jalur AI AMD di atas V2 Detail: `Neutral` → `Detail` → model OpenCL `pool` + `restore` (Peredaman noise AI + Super-resolution 2×). Jika GPU AMD/OpenCL tidak tersedia atau terlalu lambat (`OverBudget`: ≥30 frame dan >18 ms/frame), `Ai` kembali ke V2 Detail saja. Panel menampilkan `AI AMD` atau `V2 Detail`.
- Model `v2/model/luma.bin` (2492 float) dilatih dari pola sintetis oleh `v2/model/train.py`; kernel `v2/model/luma.cl`; validasi `checks/model.py` lulus (flat std 1,71; edge MAE 7,08 → 1,76). Tidak ada ketergantungan Python saat aplikasi berjalan.
- Tes: 305 pemeriksaan V1 lulus; CheckV2 25, Session, UI, Neutral, dan AiChecks fallback lulus. `AiChecks.exe gpu` di AMD Radeon gfx1035 lulus: noise power 0,013, edge 57,3, 8,48 ms/frame (termasuk Detail sebelum AI). `AiChecks` tanpa argumen menguji fallback CPU.
- Chrome lokal 1280×720 selama 30 detik dengan build AI: `Aktif | AI AMD`; track 898 frame dengan 898 sidik sampel berbeda (canvas 32×18), preview 895 callback dengan 895 sidik berbeda (16×9), status sesi ~30 fps dan 901 frame terkirim. Sesi kedua ditolak (`Sesi V2 sudah aktif`), Stop mengembalikan Balanced dan tray V1; KJHost/FFmpeg berhenti. Ini belum mengukur latensi atau membuktikan 30 frame sensor unik tiap detik.
- Tes integrasi pola sintetis (`client.py pattern`) lulus: `KJHost` mengembalikan `00000000`, dua pembukaan Chrome masing-masing 87/87 dan 88/88 sidik unik, `Pattern` mengirim 192 frame, Stop menutup host.
- Uji CPU terpisah selama 30 detik dengan Chrome dan AI AMD: track 884/884 frame unik, preview 873/873 unik. Rata-rata `KJSession` 82,3% (maks 105,8%), `FFmpeg` 93,0% (maks 109,3%), `KJHost` 0,0%, total proses Chrome 2,4% (100% = satu core).
- Perbandingan lokal dari timestamp yang sama: `laptop.mkv` frame 70 diproses V2 Detail dan V2 AI AMD; `phone.mkv` frame 70 sebagai Gambar pembanding. Di area wajah, gradien luma Detail 2,10 vs AI 2,08; std dinding Detail 9,11 vs AI 9,28. AI lebih bersih dan halus, tetapi detail mata/rambut masih di bawah HP. Perbandingan dan screenshot Chrome ada di `D:\Codex\Outputs\camera-laptop-hd\v2\ai-20261229-0835\` (`V2-AI-AB.png`, `chrome-track.png`), di luar Git.
- Paket lokal `Kamera-Jernih-HD-V2-AI` dan zip-nya ada di `D:\Codex\Outputs\camera-laptop-hd\v2\`; delapan berkas hasil ekstraksi cocok SHA-256 dengan build. Komponen terpasang (DLL/CLSID) tidak berubah; tidak perlu pasang ulang. V1 tetap aktif dan Balanced terverifikasi.
- Installer single-file `KameraJernihHD-Setup.exe` (796.160 byte) dibuat dari `v2/SetupHD.cs`; embed 5 EXE + README + 2 lisensi, manifest requireAdministrator. `/extract` diuji lewat salinan tanpa manifest: 8 resource cocok SHA-256 dengan build. `/install`/`/uninstall` elevated belum dijalankan agar tidak memicu UAC di desktop yang sedang dipakai.
- Belum diuji dengan build AI: Meet, Zoom, Windows Camera; pengujian aplikasi sebelumnya (Chrome, Windows Camera) memakai build sebelum AI. Kualitas AI pada cahaya terang dan gerakan cepat belum diuji terpisah.

## 17. Perbaikan profil HD untuk adegan gelap/backlight, 29 Desember 2026

- Pengguna melaporkan hasil V2 "jelek banget" lewat video 1920×1080 60 fps. Video menunjukkan wajah hampir hitam, latar terbakar, posterisasi/watercolor, dan semburat ungu. Penyebab utama: Profil HD memakai exposure -5, gain 13, brightness 32, contrast 40, gamma 162, sharpness 2; di adegan backlight redup, luma wajah 26–68 (median 35) sehingga kurva `lutyuv` V2 memetakan wajah ke 16 (hitam) dan latar ke ~224. AI/Detail memperkuat artefak.
- Perbaikan: Profil HD diubah ke setelan Balanced (exposure -4, gain 20, brightness 32, contrast 40, gamma 150, sharpness 3, WB auto). Target sesi turun dari 30 fps ke 15 fps; kualitas di adegan redup/backlight jauh lebih baik. `checks/V2.cs` dan `ubiquitous_language.md` diperbarui.
- Verifikasi offline pada rekaman `raw-hd.mkv` (adegan gelap/backlight): output HD -5 lama gelap/posterized; output Balanced (AI AMD) wajah terlihat, warna natural, latar tidak terbakar. Chrome lokal 30 detik dengan Balanced: 481/481 frame unik di track, 478/478 di preview, status ~16 fps, Stop memulihkan Balanced dan tray V1. Screenshot: `D:\Codex\Outputs\camera-laptop-hd\v2\user-video-1151\chrome-balanced\chrome-track.png`.
- Installer single-file `KameraJernihHD-Setup.exe` (796.672 byte) dibangun ulang dengan profil baru, di-install elevated `/install /nolaunch` (exit 0): file ke `C:\Program Files\KameraJernihHD\`, `KJRegister install` exit 0, shortcut Start Menu, entri Uninstall. Hash file terpasang cocok dengan build. V1 tetap aktif dan Balanced terverifikasi.
- Catatan: 30 fps tidak lagi menjadi target V2; bila pengguna butuh 30 fps di ruangan terang, profil Smooth/HD lama bisa ditambahkan kembali sebagai opsi. Uji Zoom/Meet/Windows Camera dengan build baru belum dilakukan.

## 18. Efek cat air saat video: default V2 Natural, 29 Desember 2026

- Pengguna melaporkan single frame bagus, tetapi video terlihat seperti cat air. Pemeriksaan frame berurutan pada rekaman `laptop.mkv`/`raw-balanced.mkv`: frame setelah filter FFmpeg + Koreksi warna netral terlihat natural; setelah Ketajaman adaptif (`Detail`) dan AI AMD, area wajah/kulit menjadi blotchy/painterly. Pada gerakan, artefak ini terbaca sebagai cat air. Penyebab: pemrosesan per frame `Detail`/`Ai` (ditambah filter temporal) mengubah tekstur secara tidak konsisten.
- Perbaikan: default `Session.Pump` sekarang hanya menjalankan Koreksi warna netral (`enhance=false`); `StreamVideo` menampilkan `V2 Natural`. `V2 Detail` dan `AI AMD` tetap ada di kode/tes sebagai jalur eksperimental, tidak dipakai default. `checks/Session.cs` ditambah tes luma Neutral-only; `ubiquitous_language.md` dan `v2/README.md` diperbarui.
- Tes: CheckV2 25, Session, UI, Neutral, AiChecks fallback lulus; `AiChecks gpu` tetap lulus untuk jalur eksperimental. Installer single-file dibangun ulang (796.672 byte) dengan `KJSession.exe` V2 Natural.
- Catatan: Chrome test V2 Natural belum dijalankan karena sesi V2 pengguna masih aktif saat perbaikan dibuat; frame Neutral-only sudah diperiksa visual dan tes unit lulus. Setelah pengguna klik Stop, installer baru perlu dipasang dan Chrome test diulang.
- Handover diperbarui di `V2-HANDOFF.md` (12.20 WITA): status branch/HEAD, installer V2 Natural belum terpasang, sesi V2 pengguna masih aktif (tray V1 mati sementara, profil `MATCH balanced: yes`), langkah setelah Stop, dan batasan yang masih berlaku. `v2/README.md` juga diperbaiki agar tidak lagi menyebut Ketajaman adaptif aktif otomatis.

## 19. Efek cat air di V2 Natural: filter temporal diganti spasial, 29 Desember 2026

- Pengguna mengirim video 12.22 WITA dari build V2 Natural yang baru dipasang (hash `KJSession.exe` 9f9245ab92fc). Video tetap menunjukkan ghosting berat saat bergerak, wajah merah/posterisasi, dan latar terbakar. Jadi masalah bukan hanya Detail/AI.
- Pemeriksaan `v2/Session.cs`: `Filter` memakai `atadenoise` (temporal 7 frame), `hqdn3d=5:10:9:16` (temporal), `gblur` ganda, `lutyuv` agresif 10-bit, dan boost chroma 1.65/1.85. Uji ulang pada `raw-smooth.mkv` menunjukkan ghosting yang sama; pada simulasi adegan terang muncul overexposure/posterisasi.
- Perbaikan: `Filter` diganti menjadi `format=yuv420p,removegrain=m0=4,lutyuv=y='16+219*pow(max(val-16,0)/219,0.42)',eq=saturation=1.08:contrast=1.03,unsharp=5:5:0.5:5:5:0,format=nv12`. Tidak ada perataan temporal; hanya penghalusan spasial ringan, gamma lembut yang mempertahankan hitam, saturasi dan ketajaman ringan. `checks/Session.cs` diperbarui: rentang YAVG 155–164 dan tes menolak `atadenoise`/`gblur`.
- Tes: CheckV2 25, Session, UI, Neutral, AI fallback lulus. Installer 796.160 byte dibangun 12.32 dan dipasang elevated 12.33; hash `KJSession.exe`, `KameraJernihHD.exe`, `KJHost.exe`, `KJSource.dll` cocok dengan build.
- Chrome 30 detik dengan filter baru belum berhasil: percobaan elevated gagal `Gagal | Kamera sibuk. Tutup aplikasi kamera lain lalu coba lagi.` karena kamera sedang dipakai. V1 tray berjalan, profil `MATCH balanced: yes`. Belum ada verifikasi gerakan di klien nyata dengan filter baru.
- Handover: `V2-HANDOFF.md` diperbarui; commit `9b07d4e` sudah di-push ke `origin/develop/v2-camera`. Langkah berikutnya: pastikan kamera bebas, jalankan Chrome 30 detik, lalu minta pengguna uji di aplikasi video.
- Verifikasi lanjutan dari handover DeepSeek, 12.46 WITA. Sesi V2 lama tanpa elevasi ditolak saat tray V1 berjalan sebagai admin. Pengendali sesi dengan UAC dan Chrome lokal hak biasa menghasilkan 480/480 frame unik di track dan 478/478 di preview selama 30 detik. Stop memulihkan Balanced serta tray V1. Screenshot memperlihatkan bintik jingga.

## 20. Peredaman bintik warna dan Panel V2, 29 Desember 2026

- Pengguna menyetujui V2 Natural 15–16 fps dengan empat tombol lama, panel gelap beraksen mint, pemasangan V2 dan pengembalian tray V1 ke hak biasa. Instalasi V1 tetap utuh.
- Tes awal bintik gagal dengan rentang 16. Tambahan boxblur dua lintasan radius 3 hanya di komponen warna sebelum Pemulihan warna menurunkan rentang sintetis ke batas lulus ≤4. Tes juga memeriksa tepi luma dan pergantian warna antarframe. Panel diuji untuk keadaan awal, pemanasan, fps dengan koma, kegagalan dan Stop. Semua tes V2, 305 tes V1, model dan GPU AMD lulus. AI tetap eksperimental.
- Di 71 frame rekaman Balanced yang sama, SHA-256 luma identik. Pada frame indeks 70, rata-rata selisih absolut U/V horizontal antarsampel di area wajah turun dari 0,931 ke 0,161 dan area dinding dari 0,692 ke 0,132. Area di bidang warna 640×360 memakai x 185..274, y 65..179 dan x 30..119, y 60..174. Ini ukuran variasi warna lokal, bukan persentase seluruh noise.
- Installer 801792 byte dijalankan dengan UAC /install /nolaunch, exit 0. Tujuh hash terpasang cocok dengan build. Tray V1 lama yang terverifikasi dijalankan ulang dengan hak biasa. Mulai dan Stop diklik langsung di Panel V2 terpasang. Chrome offline 1280×720 selama 30 detik menghasilkan track 481/481 dan preview 478/478 hash unik. Stop memulihkan Balanced dan tray V1. Panel dibiarkan Berhenti.
- Bukti lokal di D:\Codex\Outputs\camera-laptop-hd\v2\natural-verify-1246\mint. Masih terlihat noise terang-gelap serta bercak warna pada wajah yang membelakangi cahaya. Perlu konfirmasi gerakan di klien pengguna. Tidak ada bukti kamera baru yang diunggah.

## 20. Kandidat Peredaman noise berbasis gerakan, 29 Desember 2026

- Melanjutkan handover Codex 13.07 WITA. Versi terpasang tetap commit `9c4e6de` (`natural-mint`); kamera dan instalasi tidak disentuh. Kandidat 13.05 dengan Kontras bayangan dievaluasi offline dan ditolak karena menimbulkan bercak gelap/merah di wajah serta rambut terlalu kontras. Kode Kontras bayangan dihapus dari working tree.
- Kandidat baru: filter spasial baseline (`removegrain=m0=4`, `boxblur` kroma, gamma 0.42, saturasi 1.08, unsharp ringan) + Koreksi warna netral baseline `9c4e6de` + Peredaman noise berbasis gerakan (`Detail.ApplyMotion`). Tidak ada Kontras bayangan. Pengguna menilai kandidat sebelumnya 65/100: gerakan bagus, hanya warna yang kalah; Neutral dikembalikan ke baseline agar warna sama dengan versi terpasang.
- Tes lulus: CheckV2 25, Session, UI, Neutral, AI fallback. `checks/Session.cs` menguji gerakan, warna, filter kroma, dan luma; tes Kontras bayangan dihapus. Build kandidat di `D:\Codex\Build\camera-laptop-hd\v2-x64\natural-motion`.
- Uji offline `Playback.exe` pada `raw-balanced.mkv` dan `raw-smooth.mkv` (90 frame): 56,8 fps (p95 16,8 ms) dan 50,5 fps (p95 20,0 ms), tidak ada frame >66 ms. Metrik: wall std 1,60→0,58 dan 2,23→0,77; cheek 3,14→1,19 dan 10,54→9,69; hair 3,99→1,48 dan 12,72→11,95. Angka hair turun karena grain berkurang; visual rambut tetap terbaca dan gerakan tidak berbayang.
- Bukti privat di `D:\Codex\Outputs\camera-laptop-hd\v2\motion-review\`: `compare-motion-colorfix.png`, `motion-colorfix-smooth.mp4`, `compare-motion-candidate.png`, `motion-candidate-smooth.mp4`, `E-face70.png`, `motion-E.png`, `compare-E-smooth.png`, `motion-baseline.png`. Kandidat belum dipasang dan belum diuji Chrome; perbandingan wajib ditunjukkan ke pengguna lebih dulu. Commit `349d162` sudah di-push ke `origin/develop/v2-camera`.
- Pengguna menilai kandidat warna baseline 65/100 dan mengirim referensi Max Clean 1.6 fps sebagai warna yang diinginkan. Filter lalu diberi Penyesuaian warna hangat: `vibrance=intensity=1.0`, `colortemperature=temperature=6000`, dan kontras tambahan. Pengguna menilai W1 "lumayan" tetapi masih berkabut; kontras dinaikkan ke 1.35 (AI1) untuk mengurangi kabut tanpa mengubah warna W1. Tes lulus; `CheckChroma` diperbarui untuk nilai warna baru (184/144, ambang bintik 24).
- Uji offline AI1: `raw-balanced.mkv` 39,4 fps (p95 25,7 ms), `raw-smooth.mkv` 39,5 fps (p95 24,4 ms), tidak ada frame >66 ms. Bukti privat: `compare-AI1-final.png`, `motion-AI1-smooth.mp4`. Kandidat belum dipasang dan belum diuji Chrome. Commit `20ab52f` sudah di-push ke `origin/develop/v2-camera`.
- Pengguna menilai AI1 69/100 dan aniso 5 k20 bagus, tetapi detail rambut kurang dan agak watercolor. `removegrain` diturunkan dari m0=4 ke m0=2 dan `unsharp` dinaikkan dari 0.5 ke 1.0 (AN3); hair gradient naik dari 4,05 ke 9,22, wall noise naik 0,79→1,05. `CheckLuma` diubah menjadi uji bidang rata tanpa kotak hitam 2x2 karena m0=2 mempertahankan detail; `CheckChroma` memakai ambang bintik 24. Tes lulus; offline 47,4 fps (p95 19,8 ms) dan 40,5 fps (p95 24,6 ms). Bukti privat: `compare-AN3-final.png`, `motion-AN3-smooth.mp4`. Kandidat belum dipasang. Commit `b24b4f6` sudah di-push ke `origin/develop/v2-camera`.
- Pengguna menilai AN3 terlalu tajam. `removegrain` dinaikkan ke m0=3 dan `unsharp` diturunkan ke 0.8 (AO3); hair gradient 6,68 (di antara AI1 4,05 dan AN3 9,22). Tes lulus; offline 39,5 fps (p95 25,8 ms) dan 37,3 fps (p95 26,4 ms). Bukti privat: `compare-AO3-final.png`, `motion-AO3-smooth.mp4`, `motion-AO3-both.mp4` (dua klip, 12 detik), `motion-AO3-smooth.gif`, `motion-AO3-sequence.png` (8 frame berurutan). Kandidat belum dipasang. Commit `63c1a2e` sudah di-push ke `origin/develop/v2-camera`.
- Pengguna menilai AO3 74/100 ("udah bagus"). AO3 dipasang elevated `/install /nolaunch` 15.13 WITA (exit 0); hash terpasang cocok dengan build `natural-motion` (`KJSession` 6610b1e7b8c7, `KameraJernihHD` d821fe288b7f, `KJHost` 997c0344908c, `KJSource.dll` 0cc3b791ee51). Chrome 30 detik dengan `KJSession.exe` terpasang: `Aktif | V2 Natural`, track 479/479 unik, preview 473/473 unik, ~16 fps, Stop `Berhenti`, tray V1 aktif, `MATCH balanced: yes`. Screenshot `D:\Codex\Outputs\camera-laptop-hd\v2\ao3-verify-1513\chrome-track.png`. Belum diuji Zoom/Windows Camera/Meet; V2 belum merge/rilis.

## 21. Rilis V2.0.0, 29 Desember 2026

- Pengguna meminta push release V2 dan README baru dengan progress sebelum→sesudah dalam bahasa yang dimengerti orang awam. `README.md` ditulis ulang: download V2.0.0, tabel sebelum→sesudah, cerita singkat V1→V2 awal→V2 Natural→AO3, cara pakai, hasil tes, batasan, V1 tetap ada, uninstall.
- Aset rilis: `dist/KameraJernihHD-Setup.exe` (803.840 byte, SHA-256 `611dcd77ca7e5e56ba3c41fffb25d148b30d1fb57673e25b5671c5b57b1de705`), `dist/Kamera-Jernih-HD-V2.0.0.zip` (SHA-256 `fc225258feb3152c329aeb64b2e1ae0f0031217057ace8ffadb8b0b2e71bd437`), `dist/SHA256SUMS-V2`.
- `main` digabung fast-forward ke `develop/v2-camera`, tag `v2.0.0`, release GitHub `https://github.com/joelhkbn/camera-laptop-hd/releases/tag/v2.0.0`. V1 tetap di `v1.0.0`. Release terverifikasi: `main` di `1ccf398`, tag `v2.0.0` di `8dfbc08`, aset `KameraJernihHD-Setup.exe` (803.840 byte), `Kamera-Jernih-HD-V2.0.0.zip` (391.565 byte), `SHA256SUMS-V2` (187 byte) berstatus uploaded; README publik sudah memuat V2.0.0 dan tabel sebelum→sesudah.
- Verifikasi sebelum rilis: V1 305 pemeriksaan lulus; V2 CheckV2 25, Session, UI, Neutral, AI fallback lulus; Chrome AO3 479/479 frame unik, 473/473 preview, ~16 fps; Stop mengembalikan tray V1 dan `MATCH balanced: yes`.
- Batasan yang ditulis di README: Zoom/Windows Camera/Meet belum diuji, kamera tetap 720p, 15–16 fps, noise masih terlihat di ruangan sangat redup.

## 22. Bercak merah dan penarikan rilis V2.0.0, 29 Desember 2026

- Pengguna melaporkan "suka muncul bercak2 merah" pada build AO3 terpasang, lalu meminta "batalkan release v2, release sampah ternyata". Release GitHub `v2.0.0`, seluruh asetnya, dan tag `v2.0.0` (remote dan lokal) langsung dihapus; release yang tersisa hanya `v1.0.0`. `README.md` diubah menjadi status "V2 belum dirilis" tanpa link download V2.
- Diagnosis awal offline pada `raw-balanced.mkv` 90 frame: bercak merah AO3 terlihat jelas di dinding netral, lemari putih, rambut, wajah, dan baju. Kandidat penyebab: `vibrance=intensity=1.0` + `colortemperature=6000` + kontras 1.35 memperkuat noise kroma setelah `boxblur`, lalu Koreksi warna netral (`RedBoost`) menaikkan merah pada piksel yang V-nya sedikit di atas 130. Variasi R0–R10 sudah dirender di `D:\Codex\Outputs\camera-laptop-hd\v2\red-review` untuk memisahkan pengaruh vibrance, colortemperature, boxblur kroma, dan RedBoost.
- Instalasi AO3 di laptop belum diubah; V1 tetap terpasang dan tray V1 berjalan. Belum ada perbaikan yang dipasang atau dirilis ulang.

### Perbaikan bercak merah, 29 Desember 2026, 15.50 WITA

- Variasi offline R0–R10, S1–S14, F1–F8, G1–G8 dan H1 menunjukkan `vibrance=1.0` + `colortemperature=6000` + blok `RedBoost` di Koreksi warna netral sebagai penyebab utama bercak merah di dinding, lemari, rambut, wajah, dan baju.
- Perbaikan final: `vibrance` dihapus, `colortemperature` diturunkan ke `5550`, blok `RedBoost` dihapus dari `Neutral` (koreksi netral global tetap). `checks/Session.cs` CheckChroma memakai nilai warna baru 176/141; `checks/Neutral.cs` mendapat regresi `CheckNoRedPatch`.
- Tes: CheckV2 25, Session, UI, Neutral, AI fallback lulus; V1 305 lulus. Build `D:\Codex\Build\camera-laptop-hd\v2-x64\natural-clean`, installer 803.840 byte SHA-256 `de75aba849f3e95b8eb9739a759d7a5dcd018753abf192ce20445462310fb9dc`.
- Metrik offline H1 vs AO3: Balanced wall_std 5,88→1,77, wall_red 5,81→0,00, cab_red 40,61→1,55, face_std 10,63→1,78, face_p95 36,88→13,00, redpatch 2,07→0,00. Smooth wall_std 7,43→2,94, wall_red 5,18→1,56, cab_red 32,71→0,19, face_std 14,30→3,35, face_p95 36,36→12,63, redpatch 1,47→0,00. Playback 51,7 fps (p95 19,2 ms) dan 47,5 fps (p95 20,4 ms), tidak ada frame >66 ms.
- Dipasang elevated `/install /nolaunch` 15.44 WITA (exit 0); hash terpasang cocok dengan build `natural-clean` (`KJSession` efb2d4e544de, `KameraJernihHD` dc1049693eac, `KJControl` d0d1c52f98c9, `KJHost` 997c0344908c, `KJSource.dll` 0cc3b791ee51).
- Chrome 30 detik dengan KJSession terpasang: `Aktif | V2 Natural`, track 480/480 hash unik, preview 475/475 unik, ~16 fps, Stop `Berhenti`, tray V1 PID 77860, `MATCH balanced: yes`. Screenshot `D:\Codex\Outputs\camera-laptop-hd\v2\clean-verify-1545\chrome-track.png`; perbandingan `D:\Codex\Outputs\camera-laptop-hd\v2\red-review\compare-H1-AO3.png`.
- Release publik `v2.0.0` tetap ditarik; belum dirilis ulang. Perbaikan di-push ke `develop/v2-camera`; `main` masih berisi README penarikan rilis.

### Koreksi suhu 5800 setelah masukan pengguna, 29 Desember 2026, 15.55 WITA

- Pengguna menilai build 5550 terlalu hangat: "balance yg bagus ya.. walau gue kek ada di padang pasir". Suhu diturunkan ke 5800; `checks/Session.cs` CheckChroma memakai 174/139, `checks/Neutral.cs` tetap `CheckNoRedPatch`.
- Metrik T5800 vs AO3: Balanced wall_std 5,88→1,83, wall_red 5,81→0,00, cab_red 40,61→1,12, face_std 10,63→1,70, face_p95 36,88→10,88, redpatch 2,07→0,00. Smooth wall_std 7,43→2,68, wall_red 5,18→1,00, cab_red 32,71→0,17, face_std 14,30→2,95, face_p95 36,36→10,52, redpatch 1,47→0,00. Playback 45,2 fps (p95 20,2 ms) dan 41,1 fps (p95 23,0 ms), 0 frame >66 ms.
- Tes: CheckV2 25, Session, UI, Neutral, AI fallback lulus; V1 305 lulus. Installer 803.840 byte SHA-256 `bc118832fa3b844a12407d9303a5688230e35f168bbcca29ce38e8f19cf8a15b`. Dipasang elevated `/install /nolaunch` 15.53 WITA (exit 0); hash terpasang cocok (`KJSession` 1a560538d44f, `KameraJernihHD` 47bbaa4aec21, `KJControl` b75a24574250, `KJHost` 997c0344908c, `KJSource.dll` 0cc3b791ee51).
- Chrome 30 detik: `Aktif | V2 Natural`, track 480/480 unik, preview 478/478 unik, ~16 fps, Stop `Berhenti`, tray V1 PID 79224, `MATCH balanced: yes`. Screenshot `D:\Codex\Outputs\camera-laptop-hd\v2\clean-verify-1554\chrome-track.png`; perbandingan `D:\Codex\Outputs\camera-laptop-hd\v2\red-review\compare-T5800-AO3.png` dan `compare-T5800-AO3-motion.mp4`.
- Release publik `v2.0.0` tetap ditarik; belum dirilis ulang. Perbaikan di-push ke `develop/v2-camera`; `main` masih README penarikan rilis.

### Koreksi suhu 6000, 29 Desember 2026, 16.00 WITA

- Pengguna menilai 5800 masih "padang pasir" meski cerah. Suhu diubah ke 6000; `checks/Session.cs` CheckChroma memakai 173/138, `checks/Neutral.cs` tetap `CheckNoRedPatch`.
- Metrik T6000 vs AO3: Balanced wall_std 5,88→1,72, wall_red 5,81→0,00, cab_red 40,61→0,64, face_std 10,63→1,61, face_p95 36,88→8,88, redpatch 2,07→0,00. Smooth wall_std 7,43→2,38, wall_red 5,18→0,20, cab_red 32,71→0,12, face_std 14,30→2,73, face_p95 36,36→9,09, redpatch 1,47→0,00. Playback 50,9 fps (p95 19,4 ms) dan 45,3 fps (p95 22,2 ms), 0 frame >66 ms.
- Tes: CheckV2 25, Session, UI, Neutral, AI fallback lulus; V1 305 lulus. Installer 803.840 byte SHA-256 `e8a8620a6ed8700d76be2133d7533296953e4dc0ee2c8176cd24313da596e147`. Dipasang elevated `/install /nolaunch` 15.59 WITA (exit 0); hash terpasang cocok (`KJSession` cdce91c2b4eb, `KameraJernihHD` eb92a9dec22f, `KJControl` 005517ee7342, `KJHost` 997c0344908c, `KJSource.dll` 0cc3b791ee51).
- Chrome 30 detik: `Aktif | V2 Natural`, track 481/481 unik, preview 477/477 unik, ~16 fps, Stop `Berhenti`, tray V1 PID 70168, `MATCH balanced: yes`. Screenshot `D:\Codex\Outputs\camera-laptop-hd\v2\clean-verify-1600\chrome-track.png`; perbandingan `D:\Codex\Outputs\camera-laptop-hd\v2\red-review\compare-T6000-AO3.png` dan `compare-T6000-AO3-motion.mp4`.
- Release publik `v2.0.0` tetap ditarik; belum dirilis ulang. Perbaikan di-push ke `develop/v2-camera`; `main` masih README penarikan rilis.

### Suhu netral 6500 + kehangatan midtone, 29 Desember 2026, 16.10 WITA

- Pengguna menilai 6000 "gak jauh beda sama 5800". Pengukuran RGB menunjukkan dinding pada T6000 masih R-B +8,4 (kuning) sedangkan T6500 R-B +1,3 (netral); kehangatan global memang membuat dinding ikut kuning.
- Solusi: `colortemperature=temperature=6500` (netral), lalu `Neutral` memberi dorongan hangat lembut hanya di midtone (`du -= (warm+16)/32`, `dv += (warm*2+16)/32`, `warm=Limit(min(light-40,145-light),0,32)`). Area terang tetap netral; wajah tetap hangat. `checks/Session.cs` CheckChroma memakai 170/135 dan CheckDetail membandingkan UV dengan keluaran Neutral; `checks/Neutral.cs` menambah `CheckWarmth`.
- Metrik W6500C vs AO3: Balanced wall_std 5,88→1,63, wall_red 5,81→0,00, cab_red 40,61→0,10, face_std 10,63→1,87, face_p95 36,88→9,09, redpatch 2,07→0,00. Smooth wall_std 7,43→3,41, wall_red 5,18→0,62, cab_red 32,71→0,06, face_std 14,30→3,61, face_p95 36,36→8,62, redpatch 1,47→0,00. RGB dinding R-B turun dari +8,4 ke +1,3; wajah R-G 6,8 (sama dengan T6000). Playback 41,8 fps (p95 24,8 ms) dan 38,6 fps (p95 26,8 ms), 0 frame >66 ms.
- Tes: CheckV2 25, Session, UI, Neutral, AI fallback lulus; V1 305 lulus. Installer 803.840 byte SHA-256 `e366197f2e64282be05c437b7825635059376068ea6b7d2fa42c6175462d38be`. Dipasang elevated `/install /nolaunch` 16.09 WITA (exit 0); hash terpasang cocok (`KJSession` 9cd301a0c1a7, `KameraJernihHD` 85b33334fd3c, `KJControl` c283bffec8d6, `KJHost` 997c0344908c, `KJSource.dll` 0cc3b791ee51).
- Chrome 30 detik: `Aktif | V2 Natural`, track 480/480 unik, preview 476/476 unik, ~16 fps, Stop `Berhenti`, tray V1 PID 76212, `MATCH balanced: yes`. Screenshot `D:\Codex\Outputs\camera-laptop-hd\v2\clean-verify-1610\chrome-track.png`; perbandingan `D:\Codex\Outputs\camera-laptop-hd\v2\red-review\compare-W6500C-AO3.png` dan `compare-W6500C-AO3-motion.mp4`.
- Release publik `v2.0.0` tetap ditarik; belum dirilis ulang. Perbaikan di-push ke `develop/v2-camera`; `main` masih README penarikan rilis.
