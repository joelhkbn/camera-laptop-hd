# Diary Debugging — Kamera Jernih (laptop)

Catatan ini ditulis supaya model/engineer berikutnya bisa melanjutkan tanpa mengulang eksperimen yang sama. Semua waktu lokal Asia/Makassar, 28–29 Desember 2026.

## 1. Permintaan awal

User minta kamera laptop diperbaiki sampai level assembly/low-level coding supaya jelas dan bisa dipakai, dengan target kualitas seperti kamera HP (foto referensi: ruangan terang, warna natural, noise rendah). Default kamera hampir hitam; setelah tweak OBS (brightness 47, contrast 52, saturation 85, sharpness 3, gamma 298, WB 5960 auto, backlight 1, gain 20) hasilnya terang tapi washed-out dan berisik. User tidak mau pakai OBS; ingin setelan ditulis di driver/default sehingga semua aplikasi langsung dapat gambar yang diperbaiki. User juga minta installer untuk jaga-jaga setelah install ulang Windows. iVCam (virtual camera) diabaikan.

## 2. Hardware & software

- OS: Windows 11 x64 (build 26300), shell Git Bash (MSYS), PowerShell 5.1, .NET SDK 7.0.410, .NET Framework 4.8 (csc di `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`), ffmpeg 9.0.2 full build, OBS 32.1.2 terpasang, Python tidak ada (stub Microsoft Store), Node 24 ada.
- Kamera: `USB Camera`, instance `USB\VID_0C45&PID_6366&MI_00\7&2138754&0&0000`, VID/PID Sonix/Microdia `0C45:6366`. Driver: Microsoft `usbvideo.sys` (`usbvideo.inf`, versi 10.0.26100.10248), bukan driver vendor. Service `usbvideo`, lower filter `WdmCompanionFilter` (SecureUSBVideo).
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
- Sudah diset `CacheUVCControl=1` di `...\VID_0C45&PID_6366&MI_00\7&2138754&0&0000\Device Parameters` (via elevated PowerShell).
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
