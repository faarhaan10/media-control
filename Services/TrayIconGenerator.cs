using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using Drawing = System.Drawing;

namespace MediaControll.Services;

public enum TrayPlaybackState
{
    Idle,
    Paused,
    Playing
}

public sealed class TrayIconGenerator : IDisposable
{
    private const int IconSize = 32;

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private bool? _cachedIsLightTaskbar;
    private Drawing.Icon? _idleIcon;
    private Drawing.Icon? _pausedIcon;
    private Drawing.Icon? _playingIcon;
    private bool _disposed;

    public Drawing.Icon GetIcon(TrayPlaybackState state)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);

        bool isLight = IsLightTaskbar();
        if (_cachedIsLightTaskbar != isLight || _idleIcon is null || _pausedIcon is null || _playingIcon is null)
        {
            DisposeIcons();
            _cachedIsLightTaskbar = isLight;
            _idleIcon = CreateIcon(TrayPlaybackState.Idle, isLight);
            _pausedIcon = CreateIcon(TrayPlaybackState.Paused, isLight);
            _playingIcon = CreateIcon(TrayPlaybackState.Playing, isLight);
        }

        return state switch
        {
            TrayPlaybackState.Playing => _playingIcon,
            TrayPlaybackState.Paused => _pausedIcon,
            _ => _idleIcon
        };
    }

    public static bool IsLightTaskbar()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("SystemUsesLightTheme") is int value)
                return value == 1;
        }
        catch
        {
            // Default to dark taskbar theme on Windows 11.
        }

        return false;
    }

    private static Drawing.Icon CreateIcon(TrayPlaybackState state, bool isLightTaskbar)
    {
        using var bitmap = new Drawing.Bitmap(IconSize, IconSize, Drawing.Imaging.PixelFormat.Format32bppArgb);
        using var graphics = Drawing.Graphics.FromImage(bitmap);

        graphics.Clear(Drawing.Color.Transparent);
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
        graphics.CompositingQuality = CompositingQuality.HighQuality;

        var primaryColor = isLightTaskbar
            ? Drawing.Color.FromArgb(245, 24, 24, 28)
            : Drawing.Color.FromArgb(245, 244, 244, 246);

        var mutedColor = isLightTaskbar
            ? Drawing.Color.FromArgb(145, 60, 60, 72)
            : Drawing.Color.FromArgb(150, 180, 180, 195);

        var playingAccent = isLightTaskbar
            ? Drawing.Color.FromArgb(255, 22, 163, 74)
            : Drawing.Color.FromArgb(255, 34, 197, 94);

        switch (state)
        {
            case TrayPlaybackState.Playing:
                DrawEqualizerBars(graphics, primaryColor, playingAccent);
                break;

            case TrayPlaybackState.Paused:
                DrawPlayTriangle(graphics, primaryColor);
                break;

            default:
                DrawIdleNote(graphics, mutedColor);
                break;
        }

        IntPtr hIcon = bitmap.GetHicon();
        try
        {
            using var tempIcon = Drawing.Icon.FromHandle(hIcon);
            return (Drawing.Icon)tempIcon.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    private static void DrawEqualizerBars(
        Drawing.Graphics g,
        Drawing.Color barColor,
        Drawing.Color accentColor)
    {
        using var barBrush = new Drawing.SolidBrush(barColor);
        using var accentBrush = new Drawing.SolidBrush(accentColor);

        // Three crisp rounded vertical bars with a bright emerald dot indicator.
        using (var path1 = CreateRoundedRect(4.5f, 12f, 5f, 15f, 2.5f))
            g.FillPath(barBrush, path1);

        using (var path2 = CreateRoundedRect(13.5f, 5f, 5f, 22f, 2.5f))
            g.FillPath(barBrush, path2);

        using (var path3 = CreateRoundedRect(22.5f, 10f, 5f, 17f, 2.5f))
            g.FillPath(barBrush, path3);

        // Subtle green active dot near top-right.
        g.FillEllipse(accentBrush, 22f, 2f, 8f, 8f);
    }

    private static void DrawPlayTriangle(Drawing.Graphics g, Drawing.Color color)
    {
        using var brush = new Drawing.SolidBrush(color);
        var points = new[]
        {
            new Drawing.PointF(9f, 5.5f),
            new Drawing.PointF(26f, 16f),
            new Drawing.PointF(9f, 26.5f)
        };
        g.FillPolygon(brush, points);
    }

    private static void DrawIdleNote(Drawing.Graphics g, Drawing.Color color)
    {
        using var pen = new Drawing.Pen(color, 2.8f)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        using var brush = new Drawing.SolidBrush(color);

        // Minimalist single eighth note.
        g.DrawLine(pen, 18.5f, 6.5f, 18.5f, 21.5f);
        g.DrawLine(pen, 18.5f, 6.5f, 25f, 9.5f);
        g.FillEllipse(brush, 9.5f, 18f, 10f, 8f);
    }

    private static GraphicsPath CreateRoundedRect(float x, float y, float width, float height, float radius)
    {
        var path = new GraphicsPath();
        float d = radius * 2f;

        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + width - d, y, d, d, 270, 90);
        path.AddArc(x + width - d, y + height - d, d, d, 0, 90);
        path.AddArc(x, y + height - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    private void DisposeIcons()
    {
        _idleIcon?.Dispose();
        _pausedIcon?.Dispose();
        _playingIcon?.Dispose();
        _idleIcon = null;
        _pausedIcon = null;
        _playingIcon = null;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        DisposeIcons();
    }
}
