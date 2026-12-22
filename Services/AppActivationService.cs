using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using MediaControll.Models;

namespace MediaControll.Services;

public static class AppActivationService
{
    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;
    private const int SwRestore = 9;

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(IntPtr hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    public static bool ActivateSourceApp(MediaState state)
    {
        if (!state.HasSession)
            return false;

        try
        {
            var targetPids = GetCandidateProcessIds(state.SourceAppId, state.SourceApp);
            if (targetPids.Count > 0)
            {
                var hwnd = FindBestWindow(targetPids, state.Title);
                if (hwnd != IntPtr.Zero)
                {
                    if (IsIconic(hwnd))
                        ShowWindow(hwnd, SwRestore);

                    SetForegroundWindow(hwnd);
                    return true;
                }
            }

            // Fallback for packaged UWP/MSIX apps when no visible window is found.
            if (!string.IsNullOrWhiteSpace(state.SourceAppId) && state.SourceAppId.Contains('!'))
            {
                Process.Start(new ProcessStartInfo("explorer.exe", $"shell:AppsFolder\\{state.SourceAppId}")
                {
                    UseShellExecute = true
                });
                return true;
            }
        }
        catch
        {
            // Never crash if target app closed or denies foreground activation.
        }

        return false;
    }

    private static HashSet<uint> GetCandidateProcessIds(string? appId, string? sourceApp)
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        AddCandidateNames(appId, names);
        AddCandidateNames(sourceApp, names);

        var pids = new HashSet<uint>();
        foreach (var name in names)
        {
            Process[]? procs = null;
            try
            {
                procs = Process.GetProcessesByName(name);
                foreach (var p in procs)
                {
                    pids.Add((uint)p.Id);
                }
            }
            catch
            {
                // Ignore inaccessible processes.
            }
            finally
            {
                if (procs is not null)
                {
                    foreach (var p in procs)
                    {
                        try { p.Dispose(); } catch { }
                    }
                }
            }
        }

        return pids;
    }

    private static void AddCandidateNames(string? raw, HashSet<string> names)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return;

        string lower = raw.ToLowerInvariant();

        if (lower.Contains("chrome")) names.Add("chrome");
        if (lower.Contains("msedge") || lower.Contains("edge")) names.Add("msedge");
        if (lower.Contains("firefox") || lower.Contains("308046b0af4a39cb")) names.Add("firefox");
        if (lower.Contains("brave")) names.Add("brave");
        if (lower.Contains("opera")) names.Add("opera");
        if (lower.Contains("vivaldi")) names.Add("vivaldi");
        if (lower.Contains("spotify")) names.Add("Spotify");
        if (lower.Contains("vlc")) names.Add("vlc");
        if (lower.Contains("applemusic") || lower.Contains("apple music"))
        {
            names.Add("AppleMusic");
        }
        if (lower.Contains("itunes")) names.Add("iTunes");
        if (lower.Contains("zune") || lower.Contains("media player") || lower.Contains("microsoft.media.player"))
        {
            names.Add("Microsoft.Media.Player");
            names.Add("Music.UI");
        }
        if (lower.Contains("tidal")) names.Add("TIDAL");
        if (lower.Contains("deezer")) names.Add("Deezer");
        if (lower.Contains("musicbee")) names.Add("MusicBee");
        if (lower.Contains("foobar")) names.Add("foobar2000");
        if (lower.Contains("potplayer"))
        {
            names.Add("PotPlayerMini64");
            names.Add("PotPlayerMini");
            names.Add("PotPlayer64");
            names.Add("PotPlayer");
        }
        if (lower.Contains("winamp")) names.Add("winamp");
        if (lower.Contains("mpv")) names.Add("mpv");
        if (lower.Contains("discord")) names.Add("Discord");
        if (lower.Contains("telegram")) names.Add("Telegram");

        // Generic fallback from AUMID or executable name.
        string cleaned = raw.Trim();
        int bangIdx = cleaned.IndexOf('!');
        if (bangIdx > 0)
            cleaned = cleaned[..bangIdx];

        int underscoreIdx = cleaned.IndexOf('_');
        if (underscoreIdx > 0)
            cleaned = cleaned[..underscoreIdx];

        if (cleaned.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            cleaned = cleaned[..^4];

        if (!string.IsNullOrWhiteSpace(cleaned) && !cleaned.Contains(' '))
            names.Add(cleaned);

        int lastDot = cleaned.LastIndexOf('.');
        if (lastDot >= 0 && lastDot < cleaned.Length - 1)
        {
            string tail = cleaned[(lastDot + 1)..].Trim();
            if (!string.IsNullOrWhiteSpace(tail) && !tail.Contains(' '))
                names.Add(tail);
        }
    }

    private static IntPtr FindBestWindow(HashSet<uint> targetPids, string? trackTitle)
    {
        IntPtr titleMatch = IntPtr.Zero;
        IntPtr titledWindow = IntPtr.Zero;
        IntPtr anyVisible = IntPtr.Zero;

        string needle = trackTitle?.Trim() ?? string.Empty;

        EnumWindows((hWnd, _) =>
        {
            if (!IsWindowVisible(hWnd))
                return true;

            GetWindowThreadProcessId(hWnd, out uint pid);
            if (!targetPids.Contains(pid))
                return true;

            int exStyle = GetWindowLong(hWnd, GwlExStyle);
            if ((exStyle & WsExToolWindow) != 0)
                return true;

            if (anyVisible == IntPtr.Zero)
                anyVisible = hWnd;

            int length = GetWindowTextLength(hWnd);
            if (length <= 0)
                return true;

            var sb = new StringBuilder(length + 1);
            GetWindowText(hWnd, sb, sb.Capacity);
            string windowTitle = sb.ToString();

            if (string.IsNullOrWhiteSpace(windowTitle))
                return true;

            if (titledWindow == IntPtr.Zero)
                titledWindow = hWnd;

            if (!string.IsNullOrEmpty(needle) &&
                windowTitle.Contains(needle, StringComparison.OrdinalIgnoreCase))
            {
                titleMatch = hWnd;
                return false; // Exact match found; stop enumerating.
            }

            return true;
        }, IntPtr.Zero);

        if (titleMatch != IntPtr.Zero)
            return titleMatch;

        if (titledWindow != IntPtr.Zero)
            return titledWindow;

        return anyVisible;
    }
}
