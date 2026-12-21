using Microsoft.Win32;

namespace MonitorDeadzone.Core;

/// <summary>Per-user Run key entry that starts the app in the tray at sign-in.</summary>
public static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "MonitorDeadzone";
    public const string TrayArgument = "--tray";

    public static string CommandFor(string exePath) => $"\"{exePath}\" {TrayArgument}";

    public static void Set(bool enabled, string exePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
            key.SetValue(ValueName, CommandFor(exePath));
        else
            key.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
