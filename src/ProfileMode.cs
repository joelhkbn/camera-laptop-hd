using System;
using System.Diagnostics;
using System.IO;

internal static class ProfileMode
{
    internal static readonly string[] Names = { "auto", "natural", "balanced", "smooth", "clean", "maxclean", "default" };
    internal static readonly string[] Labels = {
        "Otomatis (15-30 fps)", "Natural 7.5 fps", "Balanced 15 fps", "Smooth 30 fps",
        "Clean 3.6 fps", "Max Clean 1.6 fps", "Default pabrik kamera"
    };

    internal static string Upgrade(bool installed, string stored, string request)
    {
        string previous = installed ? Install(stored) : "auto";
        if (request == null || (request == "auto" && previous.StartsWith("auto"))) return previous;
        if (Array.IndexOf(Names,request) < 0) throw new ArgumentException("Profil tidak dikenal.");
        return request;
    }

    internal static string Choose(int y)
    {
        if (y < 0 || y > 255) return null;
        return y < 125 ? "balanced" : "smooth";
    }

    internal static string Install(string value)
    {
        if (value == "auto:smooth" || value == "auto:balanced") return value;
        return Array.IndexOf(Names, value) >= 0 ? value : "auto";
    }

    internal static string AfterInstall(string previous, string requested, int code, string output)
    {
        if (requested.StartsWith("auto")) return Install(requested);
        return Result(requested, code, output) ?? Install(previous);
    }

    internal static string Background(string value, bool login)
    {
        value = Install(value);
        if (value.StartsWith("auto")) return null;
        return (login ? "apply " : "ensure ") + value;
    }

    internal static string Result(string request, int code, string output)
    {
        if (code != 0 || string.IsNullOrEmpty(output)) return null;
        string[] fields = output.Trim().Split(' ');
        if (fields.Length < 2 || fields[0] != "OK") return null;
        if (request == "auto")
        {
            int y;
            if (fields.Length != 3 || !fields[2].StartsWith("Y=") || !int.TryParse(fields[2].Substring(2), out y)) return null;
            return Choose(y) == fields[1] ? "auto:" + fields[1] : null;
        }
        return request == fields[1] && Array.IndexOf(Names, request) > 0 ? request : null;
    }

    internal static int Run(string exe, string args, out string output, int timeout = 15000)
    {
        try
        {
            var psi = new ProcessStartInfo(exe, args) {
                CreateNoWindow = true, UseShellExecute = false,
                RedirectStandardOutput = true, RedirectStandardError = true,
                WorkingDirectory = Path.GetDirectoryName(exe)
            };
            using (Process p = Process.Start(psi))
            {
                var stdout = p.StandardOutput.ReadToEndAsync();
                var stderr = p.StandardError.ReadToEndAsync();
                if (!p.WaitForExit(timeout))
                {
                    try { p.Kill(); } catch { }
                    output = "Waktu tunggu kamera habis.";
                    return -1;
                }
                output = (stdout.Result + stderr.Result).Trim();
                return p.ExitCode;
            }
        }
        catch (Exception ex) { output = ex.Message; return -1; }
    }
}
