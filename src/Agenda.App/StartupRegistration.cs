using Microsoft.Win32;

namespace Agenda.App;

internal static class StartupRegistration
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "WeeklyOutlookAgenda";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath);
        return key?.GetValue(ValueName) is string;
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath, writable: true);
        if (enabled)
        {
            var path = Environment.ProcessPath
                ?? throw new IOException("Cannot determine the app path for Windows startup.");
            if (!path.EndsWith("Agenda.App.exe", StringComparison.OrdinalIgnoreCase))
                throw new IOException("Run the published Agenda.App.exe before enabling Windows startup.");
            key.SetValue(ValueName, $"\"{path}\" --startup");
        }
        else
        {
            key.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }
}
