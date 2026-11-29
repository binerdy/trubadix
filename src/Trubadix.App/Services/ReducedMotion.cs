using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Trubadix.App.Services;

public static partial class ReducedMotion
{
    private const uint GetClientAreaAnimation = 0x1042;

    public static bool IsRequested()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                return SystemParametersInfo(GetClientAreaAnimation, 0, out var enabled, 0) && !enabled;
            }

            if (OperatingSystem.IsMacOS())
            {
                return MacDefault("com.apple.universalaccess", "reduceMotion") == "1";
            }
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
        }

        return false;
    }

    private static string? MacDefault(string domain, string key)
    {
        using var process = Process.Start(new ProcessStartInfo("/usr/bin/defaults", ["read", domain, key])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        });
        if (process is null || !process.WaitForExit(1000))
        {
            return null;
        }

        return process.StandardOutput.ReadToEnd().Trim();
    }

    [LibraryImport("user32.dll", EntryPoint = "SystemParametersInfoW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SystemParametersInfo(uint action, uint param, [MarshalAs(UnmanagedType.Bool)] out bool value, uint winIni);
}
