using System.IO;
using System.Windows;
using MediaControll.Models;
using MediaControll.Services;

namespace MediaControll;

public partial class App : System.Windows.Application
{
    private const string SingleInstanceMutexName = @"Local\MediaControll_SingleInstance";

    private Mutex? _instanceMutex;
    private MediaSessionService? _mediaService;
    private TrayIconService? _trayService;
    private GlobalHotkeyService? _hotkeyService;
    private FlyoutWindow? _flyoutWindow;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Any(a => string.Equals(a, "--self-test", StringComparison.OrdinalIgnoreCase)))
        {
            int code = await RunSelfTestAsync();
            Shutdown(code);
            return;
        }

        _instanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool createdNew);
        if (!createdNew)
        {
            _instanceMutex.Dispose();
            _instanceMutex = null;
            Shutdown(0);
            return;
        }

        _mediaService = new MediaSessionService();
        _flyoutWindow = new FlyoutWindow();
        _trayService = new TrayIconService();
        _hotkeyService = new GlobalHotkeyService();

        // Wire flyout controls to media service.
        _flyoutWindow.PlayPauseRequested += (_, _) => _ = _mediaService.TogglePlayPauseAsync();
        _flyoutWindow.NextRequested += (_, _) => _ = _mediaService.NextAsync();
        _flyoutWindow.PreviousRequested += (_, _) => _ = _mediaService.PreviousAsync();
        _flyoutWindow.OpenSourceAppRequested += (_, _) =>
        {
            AppActivationService.ActivateSourceApp(_mediaService.CurrentState);
            _flyoutWindow.Hide();
        };

        // Wire tray icon interactions.
        _trayService.LeftClicked += (_, clickUtc) => _flyoutWindow.ToggleFlyout(fromTrayClick: true, clickUtc: clickUtc);
        _trayService.DoubleClicked += (_, _) => _ = _mediaService.TogglePlayPauseAsync();
        _trayService.MiddleClicked += (_, _) => _ = _mediaService.TogglePlayPauseAsync();
        _trayService.PlayPauseClicked += (_, _) => _ = _mediaService.TogglePlayPauseAsync();
        _trayService.NextClicked += (_, _) => _ = _mediaService.NextAsync();
        _trayService.PreviousClicked += (_, _) => _ = _mediaService.PreviousAsync();
        _trayService.StartWithWindowsToggled += (_, _) =>
        {
            bool currentlyEnabled = StartupService.IsEnabled();
            StartupService.SetEnabled(!currentlyEnabled);
        };
        _trayService.ExitClicked += (_, _) => Shutdown(0);

        // Wire global hotkey (Ctrl+Alt+M).
        _hotkeyService.HotkeyPressed += (_, _) =>
        {
            Dispatcher.BeginInvoke(() => _flyoutWindow.ToggleFlyout(fromTrayClick: false));
        };
        _hotkeyService.Register();

        // Marshal SMTC state changes onto the UI thread.
        _mediaService.StateChanged += state =>
        {
            Dispatcher.BeginInvoke(() =>
            {
                _flyoutWindow?.UpdateState(state);
                _trayService?.UpdateState(state);
            });
        };

        await _mediaService.InitializeAsync();
    }

    private static async Task<int> RunSelfTestAsync()
    {
        var results = new List<string>();
        try
        {
            using (var iconGen = new TrayIconGenerator())
            {
                var idle = iconGen.GetIcon(TrayPlaybackState.Idle);
                var paused = iconGen.GetIcon(TrayPlaybackState.Paused);
                var playing = iconGen.GetIcon(TrayPlaybackState.Playing);
                if (idle is null || paused is null || playing is null)
                    throw new InvalidOperationException("TrayIconGenerator returned a null icon.");
                results.Add("SELF-TEST OK: TrayIconGenerator (Idle, Paused, Playing)");
            }

            _ = StartupService.IsEnabled();
            results.Add("SELF-TEST OK: StartupService.IsEnabled()");

            var flyout = new FlyoutWindow();
            flyout.UpdateState(MediaState.Empty);
            flyout.UpdateState(new MediaState(
                HasSession: true,
                IsPlaying: true,
                Title: "Sample Track",
                Artist: "Sample Artist",
                SourceApp: "Spotify",
                SourceAppId: "Spotify.exe",
                AlbumArt: null,
                CanPlayPause: true,
                CanNext: true,
                CanPrevious: true));
            flyout.Close();
            results.Add("SELF-TEST OK: FlyoutWindow instantiated and updated");

            using (var media = new MediaSessionService())
            {
                await media.InitializeAsync();
                results.Add($"SELF-TEST OK: MediaSessionService initialized (HasSession={media.CurrentState.HasSession}, Source={media.CurrentState.SourceApp})");
            }

            using (var hotkey = new GlobalHotkeyService())
            {
                hotkey.Register();
                results.Add($"SELF-TEST OK: GlobalHotkeyService (Registered={hotkey.IsRegistered})");
            }

            WriteSelfTestOutput(results);
            return 0;
        }
        catch (Exception ex)
        {
            results.Add($"SELF-TEST FAILED: {ex}");
            WriteSelfTestOutput(results);
            return 1;
        }
    }

    private static void WriteSelfTestOutput(List<string> lines)
    {
        try
        {
            foreach (var line in lines)
            {
                Console.WriteLine(line);
                System.Diagnostics.Debug.WriteLine(line);
            }

            string logPath = Path.Combine(AppContext.BaseDirectory, "selftest.log");
            File.WriteAllLines(logPath, lines);
        }
        catch
        {
            // Do not fail self-test because of logging IO.
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotkeyService?.Dispose();
        _hotkeyService = null;

        _trayService?.Dispose();
        _trayService = null;

        _mediaService?.Dispose();
        _mediaService = null;

        _flyoutWindow?.Close();
        _flyoutWindow = null;

        if (_instanceMutex is not null)
        {
            try
            {
                _instanceMutex.ReleaseMutex();
            }
            catch
            {
                // Ignore if mutex was not owned.
            }

            _instanceMutex.Dispose();
            _instanceMutex = null;
        }

        base.OnExit(e);
    }
}
