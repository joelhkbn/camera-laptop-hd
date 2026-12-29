# Verifikasi V1.1

Dari akar repo dengan PowerShell, pilih direktori build yang bisa ditulis.

```powershell
$out = Join-Path $env:TEMP 'KameraJernih-Checks.exe'
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /main:Checks /out:$out src\*.cs checks\Checks.cs
if ($LASTEXITCODE -eq 0) { & $out }
```

Tes memakai jalur USB sintetis, frame buatan, menu WinForms dengan perintah simulasi, dan proses lokal untuk timeout. Tes tidak menjalankan installer, menulis profil asli atau membuka webcam.

Untuk uji perangkat terpisah, hentikan tray manual. Jalankan `camctl status balanced`, catat kondisi awal, lalu `camctl auto`. Cocokkan profil yang dilaporkan dengan `camctl status <profil>`. Uji lagi ketika aplikasi lain mengunci stream. Harapkan kode 3 tanpa perubahan kontrol. Kembalikan profil awal setelah uji. Jangan masukkan foto atau jalur perangkat asli ke Git.

## V2

Dari akar repo:

```powershell
.\v2\build.ps1
& 'D:\Codex\Build\camera-laptop-hd\v2-x64\AiChecks.exe' gpu
py checks\model.py
```

`v2\build.ps1` menjalankan CheckV2, SessionChecks, UiCheck, NeutralChecks, dan AiChecks fallback. `AiChecks.exe gpu` menguji OpenCL AMD dan model; `checks\model.py` memvalidasi bobot Super-resolution 2× terhadap data sintetis terpisah. Tes tidak menyalakan kamera atau menulis profil asli.
