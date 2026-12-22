using System.Runtime.InteropServices;
using System.Windows.Interop;

namespace MediaControll.Services;

public sealed class GlobalHotkeyService : IDisposable
{
    private const int HotkeyId = 0x4D43; // "MC"
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModNoRepeat = 0x4000;
    private const uint VkM = 0x4D;
    private const int WmHotkey = 0x0312;
    private static readonly IntPtr HwndMessage = new(-3);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private HwndSource? _hwndSource;
    private bool _registered;
    private bool _disposed;

    public event EventHandler? HotkeyPressed;

    public bool IsRegistered => _registered;

    public void Register()
    {
        if (_disposed || _hwndSource is not null)
            return;

        try
        {
            var parameters = new HwndSourceParameters("MediaControllHotkeyWindow")
            {
                ParentWindow = HwndMessage,
                Width = 0,
                Height = 0
            };

            _hwndSource = new HwndSource(parameters);
            _hwndSource.AddHook(WndProc);

            _registered = RegisterHotKey(
                _hwndSource.Handle,
                HotkeyId,
                ModControl | ModAlt | ModNoRepeat,
                VkM);
        }
        catch
        {
            _registered = false;
        }
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WmHotkey && wParam.ToInt32() == HotkeyId)
        {
            HotkeyPressed?.Invoke(this, EventArgs.Empty);
            handled = true;
        }

        return IntPtr.Zero;
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        if (_hwndSource is not null)
        {
            if (_registered)
            {
                try
                {
                    UnregisterHotKey(_hwndSource.Handle, HotkeyId);
                }
                catch
                {
                    // Ignore cleanup errors.
                }

                _registered = false;
            }

            _hwndSource.RemoveHook(WndProc);
            _hwndSource.Dispose();
            _hwndSource = null;
        }
    }
}
