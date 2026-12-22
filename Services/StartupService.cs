using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;

namespace MediaControll.Services;

public static class StartupService
{
    public const string StartupTaskId = "MediaControllStartup";

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "MediaControll";
    private const int ErrorSuccess = 0;
    private const int ErrorInsufficientBuffer = 122;

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = false)]
    private static extern int GetCurrentPackageFullName(ref uint packageFullNameLength, StringBuilder? packageFullName);

    public static bool IsPackaged { get; } = DetectIsPackaged();

    public static bool CachedEnabled { get; private set; }

    public static bool IsEnabled()
    {
        if (IsPackaged)
            return CachedEnabled;

        bool enabled = IsRegistryEnabled();
        CachedEnabled = enabled;
        return enabled;
    }

    public static async Task<bool> RefreshStateAsync()
    {
        if (IsPackaged)
        {
            CachedEnabled = await GetPackagedStartupEnabledAsync();
            return CachedEnabled;
        }

        CachedEnabled = IsRegistryEnabled();
        return CachedEnabled;
    }

    public static async Task<bool> SetEnabledAsync(bool enable)
    {
        if (IsPackaged)
        {
            CachedEnabled = await SetPackagedStartupEnabledAsync(enable);
            return CachedEnabled;
        }

        SetRegistryEnabled(enable);
        CachedEnabled = IsRegistryEnabled();
        return CachedEnabled;
    }

    public static bool IsStartedByAutoStart(string[] args)
    {
        if (args.Any(a => string.Equals(a, "--startup", StringComparison.OrdinalIgnoreCase)))
            return true;

        if (IsPackaged)
            return IsActivatedByStartupTask();

        return false;
    }

    private static bool DetectIsPackaged()
    {
        try
        {
            uint length = 0;
            int result = GetCurrentPackageFullName(ref length, null);
            return result == ErrorSuccess || result == ErrorInsufficientBuffer;
        }
        catch
        {
            return false;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<bool> GetPackagedStartupEnabledAsync()
    {
        try
        {
            var task = await StartupTask.GetAsync(StartupTaskId);
            return task.State is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
        }
        catch
        {
            return false;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static async Task<bool> SetPackagedStartupEnabledAsync(bool enable)
    {
        try
        {
            var task = await StartupTask.GetAsync(StartupTaskId);
            if (enable)
            {
                var state = await task.RequestEnableAsync();
                if (state == StartupTaskState.DisabledByUser)
                {
                    // Windows requires users to re-enable in Settings once disabled there.
                    try
                    {
                        Process.Start(new ProcessStartInfo("ms-settings:startupapps")
                        {
                            UseShellExecute = true
                        });
                    }
                    catch
                    {
                        // Ignore if Settings URI cannot be launched.
                    }
                }

                return state is StartupTaskState.Enabled or StartupTaskState.EnabledByPolicy;
            }
            else
            {
                task.Disable();
                return false;
            }
        }
        catch
        {
            return CachedEnabled;
        }
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static bool IsActivatedByStartupTask()
    {
        try
        {
            var activatedArgs = AppInstance.GetActivatedEventArgs();
            return activatedArgs?.Kind == ActivationKind.StartupTask;
        }
        catch
        {
            return false;
        }
    }

    private static bool IsRegistryEnabled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: false);
            var existing = key?.GetValue(ValueName) as string;
            return !string.IsNullOrWhiteSpace(existing);
        }
        catch
        {
            return false;
        }
    }

    private static void SetRegistryEnabled(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(RunKeyPath, writable: true);

            if (enable)
            {
                string? exePath = Environment.ProcessPath;
                if (string.IsNullOrWhiteSpace(exePath))
                    return;

                key.SetValue(ValueName, $"\"{exePath}\" --startup", RegistryValueKind.String);
            }
            else
            {
                key.DeleteValue(ValueName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // Ignore registry permission errors gracefully.
        }
    }
}
