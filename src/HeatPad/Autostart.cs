using Microsoft.Win32;

namespace HeatPad;

/// <summary>Starts the app at the logon of the current user, through the Run key of the user registry.</summary>
internal static class Autostart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "HeatPadRGB";

    // The name of the Run value before version 0.4.0, when the app was named "Razer Chroma Heat Pad".
    private const string LegacyValueName = "RazerChromaHeatPad";

    private static string Command => "\"" + Application.ExecutablePath + "\"";

    /// <summary>True if the Run key starts this exe.</summary>
    public static bool IsEnabled
    {
        get
        {
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(ValueName) is string value
                && string.Equals(value, Command, StringComparison.OrdinalIgnoreCase);
        }
    }

    public static void Enable()
    {
        using RegistryKey key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.DeleteValue(LegacyValueName, throwOnMissingValue: false);
        key.SetValue(ValueName, Command);
    }

    public static void Disable()
    {
        using RegistryKey? key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
        key?.DeleteValue(LegacyValueName, throwOnMissingValue: false);
    }
}
