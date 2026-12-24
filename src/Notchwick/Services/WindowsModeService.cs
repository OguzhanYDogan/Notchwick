using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using Microsoft.Win32;
using Notchwick.Core.Themes;

namespace Notchwick.Services;

/// <summary>
/// Windows' own light or dark mode (taskbar, Start menu, notification centre; not the apps). What it was is written
/// to a file before the first change, so it can be put back even after a crash.
/// </summary>
public sealed class WindowsModeService(string folder)
{
    private const string Key = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", ValueName = "SystemUsesLightTheme";

    private Task _announcing = Task.CompletedTask;

    private string BackupPath => Path.Combine(folder, "windows-mode-backup.json");

    public static bool IsLight => WindowsModePlan.IsLight(Read());

    public void Follow(bool light) => Run(WindowsModePlan.Follow(light, Read(), LoadBackup()));

    public void Restore()
    {
        if (LoadBackup() is { } backup) Run(WindowsModePlan.Restore(Read(), backup));
    }

    /// <summary>For when the app is closing: lets Windows hear about the last change first.</summary>
    public void Flush() => _announcing.Wait(TimeSpan.FromMilliseconds(500));

    private void Run(WindowsModeStep step)
    {
        if (step.Backup != null) SaveBackup(step.Backup); // before the change it is for
        if (step.Write)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(Key))
            {
                if (step.Value is { } value) key.SetValue(ValueName, value, RegistryValueKind.DWord);
                else key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
            _announcing = Task.Run(Announce); // a slow window must not hold up the notch
        }
        if (step.Backup == null && File.Exists(BackupPath)) File.Delete(BackupPath);
    }

    /// <summary>Tells the taskbar and open windows.</summary>
    private static void Announce() =>
        SendMessageTimeout(0xFFFF, 0x001A, 0, "ImmersiveColorSet", 2, 200, out _); // HWND_BROADCAST, WM_SETTINGCHANGE

    private static int? Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(Key);
        return key?.GetValue(ValueName) as int?;
    }

    private WindowsModeBackup? LoadBackup()
    {
        try { return File.Exists(BackupPath) ? JsonSerializer.Deserialize<WindowsModeBackup>(File.ReadAllText(BackupPath)) : null; }
        catch (JsonException ex) { Log.Error("windowsmode.backup", ex); return null; }
    }

    private void SaveBackup(WindowsModeBackup backup)
    {
        Directory.CreateDirectory(folder);
        var tmp = BackupPath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(backup));
        File.Move(tmp, BackupPath, overwrite: true);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern nint SendMessageTimeout(nint hwnd, uint msg, nint wParam, string lParam, uint flags, uint timeout, out nint result);
}
