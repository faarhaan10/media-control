using MediaControll.Models;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace MediaControll.Services;

public sealed class TrayIconService : IDisposable
{
    private const int MaxTooltipLength = 63;
    private const int SingleClickDelayMs = 220;

    private readonly TrayIconGenerator _iconGenerator;
    private readonly Forms.NotifyIcon _notifyIcon;
    private readonly Forms.Timer _singleClickTimer;
    private readonly Forms.ContextMenuStrip _contextMenu;
    private readonly Forms.ToolStripMenuItem _playPauseItem;
    private readonly Forms.ToolStripMenuItem _nextItem;
    private readonly Forms.ToolStripMenuItem _previousItem;
    private readonly Forms.ToolStripMenuItem _startWithWindowsItem;
    private readonly Forms.ToolStripMenuItem _exitItem;
    private DateTime _pendingLeftClickUtc;
    private bool _suppressNextLeftMouseUp;
    private bool _disposed;

    public event EventHandler<DateTime>? LeftClicked;
    public event EventHandler? DoubleClicked;
    public event EventHandler? MiddleClicked;
    public event EventHandler? PlayPauseClicked;
    public event EventHandler? NextClicked;
    public event EventHandler? PreviousClicked;
    public event EventHandler? StartWithWindowsToggled;
    public event EventHandler? ExitClicked;

    public TrayIconService()
    {
        _iconGenerator = new TrayIconGenerator();

        _contextMenu = new Forms.ContextMenuStrip
        {
            ShowImageMargin = false,
            ShowCheckMargin = true,
            BackColor = Drawing.Color.FromArgb(24, 24, 29),
            ForeColor = Drawing.Color.FromArgb(244, 244, 246),
            Renderer = new DarkMenuRenderer(),
            Font = new Drawing.Font("Segoe UI", 9.5f),
            Padding = new Forms.Padding(4)
        };

        _playPauseItem = CreateMenuItem("Play / Pause", (_, _) => PlayPauseClicked?.Invoke(this, EventArgs.Empty));
        _nextItem = CreateMenuItem("Next", (_, _) => NextClicked?.Invoke(this, EventArgs.Empty));
        _previousItem = CreateMenuItem("Previous", (_, _) => PreviousClicked?.Invoke(this, EventArgs.Empty));

        _startWithWindowsItem = CreateMenuItem("Start with Windows", (_, _) =>
            StartWithWindowsToggled?.Invoke(this, EventArgs.Empty));
        _startWithWindowsItem.CheckOnClick = false;

        _exitItem = CreateMenuItem("Exit", (_, _) => ExitClicked?.Invoke(this, EventArgs.Empty));

        _contextMenu.Items.Add(_playPauseItem);
        _contextMenu.Items.Add(_nextItem);
        _contextMenu.Items.Add(_previousItem);
        _contextMenu.Items.Add(new Forms.ToolStripSeparator());
        _contextMenu.Items.Add(_startWithWindowsItem);
        _contextMenu.Items.Add(new Forms.ToolStripSeparator());
        _contextMenu.Items.Add(_exitItem);

        _contextMenu.Opening += (_, _) =>
        {
            _startWithWindowsItem.Checked = StartupService.IsEnabled();
        };

        _notifyIcon = new Forms.NotifyIcon
        {
            Icon = _iconGenerator.GetIcon(TrayPlaybackState.Idle),
            Text = "MediaControll — Nothing playing",
            ContextMenuStrip = _contextMenu,
            Visible = true
        };

        _singleClickTimer = new Forms.Timer
        {
            Interval = SingleClickDelayMs
        };
        _singleClickTimer.Tick += OnSingleClickTimerTick;

        _notifyIcon.MouseUp += OnNotifyIconMouseUp;
        _notifyIcon.MouseDoubleClick += OnNotifyIconMouseDoubleClick;
    }

    public void SetStartupChecked(bool isChecked)
    {
        if (_disposed)
            return;

        _startWithWindowsItem.Checked = isChecked;
    }

    public void UpdateState(MediaState state)
    {
        if (_disposed)
            return;

        var iconState = !state.HasSession
            ? TrayPlaybackState.Idle
            : state.IsPlaying
                ? TrayPlaybackState.Playing
                : TrayPlaybackState.Paused;

        _notifyIcon.Icon = _iconGenerator.GetIcon(iconState);

        _playPauseItem.Text = state.IsPlaying ? "Pause" : "Play";
        _playPauseItem.Enabled = state.HasSession && state.CanPlayPause;
        _nextItem.Enabled = state.HasSession && state.CanNext;
        _previousItem.Enabled = state.HasSession && state.CanPrevious;

        string tooltip;
        if (!state.HasSession)
        {
            tooltip = "MediaControll — Nothing playing";
        }
        else if (!string.IsNullOrEmpty(state.Artist))
        {
            tooltip = $"{state.Title} — {state.Artist}";
        }
        else
        {
            tooltip = state.Title;
        }

        _notifyIcon.Text = TruncateTooltip(tooltip);
    }

    private void OnSingleClickTimerTick(object? sender, EventArgs e)
    {
        _singleClickTimer.Stop();
        LeftClicked?.Invoke(this, _pendingLeftClickUtc);
    }

    private void OnNotifyIconMouseDoubleClick(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button != Forms.MouseButtons.Left)
            return;

        _singleClickTimer.Stop();
        _suppressNextLeftMouseUp = true;
        DoubleClicked?.Invoke(this, EventArgs.Empty);
    }

    private void OnNotifyIconMouseUp(object? sender, Forms.MouseEventArgs e)
    {
        if (e.Button == Forms.MouseButtons.Left)
        {
            if (_suppressNextLeftMouseUp)
            {
                _suppressNextLeftMouseUp = false;
                return;
            }

            _pendingLeftClickUtc = DateTime.UtcNow;
            _singleClickTimer.Stop();
            _singleClickTimer.Start();
        }
        else if (e.Button == Forms.MouseButtons.Middle)
        {
            MiddleClicked?.Invoke(this, EventArgs.Empty);
        }
    }

    private static Forms.ToolStripMenuItem CreateMenuItem(string text, EventHandler onClick)
    {
        var item = new Forms.ToolStripMenuItem(text)
        {
            ForeColor = Drawing.Color.FromArgb(244, 244, 246),
            Padding = new Forms.Padding(6, 4, 12, 4)
        };
        item.Click += onClick;
        return item;
    }

    private static string TruncateTooltip(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "MediaControll";

        if (text.Length <= MaxTooltipLength)
            return text;

        return text[..(MaxTooltipLength - 1)] + "…";
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _singleClickTimer.Stop();
        _singleClickTimer.Tick -= OnSingleClickTimerTick;
        _singleClickTimer.Dispose();
        _notifyIcon.MouseDoubleClick -= OnNotifyIconMouseDoubleClick;
        _notifyIcon.MouseUp -= OnNotifyIconMouseUp;
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _contextMenu.Dispose();
        _iconGenerator.Dispose();
    }

    private sealed class DarkMenuRenderer : Forms.ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable())
        {
            RoundedEdges = false;
        }

        protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled
                ? Drawing.Color.FromArgb(244, 244, 246)
                : Drawing.Color.FromArgb(115, 115, 128);
            base.OnRenderItemText(e);
        }

        protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e)
        {
            e.ArrowColor = Drawing.Color.FromArgb(200, 200, 212);
            base.OnRenderArrow(e);
        }

        protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;

            using var pen = new Drawing.Pen(Drawing.Color.FromArgb(244, 244, 246), 1.8f)
            {
                StartCap = Drawing.Drawing2D.LineCap.Round,
                EndCap = Drawing.Drawing2D.LineCap.Round,
                LineJoin = Drawing.Drawing2D.LineJoin.Round
            };

            var r = e.ImageRectangle;
            int cx = r.Left + r.Width / 2;
            int cy = r.Top + r.Height / 2;
            g.DrawLines(pen,
            [
                new Drawing.Point(cx - 4, cy),
                new Drawing.Point(cx - 1, cy + 3),
                new Drawing.Point(cx + 4, cy - 3)
            ]);
        }

        protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
        {
            using var pen = new Drawing.Pen(Drawing.Color.FromArgb(46, 46, 56));
            int y = e.Item.Height / 2;
            e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
        }
    }

    private sealed class DarkColorTable : Forms.ProfessionalColorTable
    {
        private static readonly Drawing.Color Bg = Drawing.Color.FromArgb(24, 24, 29);
        private static readonly Drawing.Color Hover = Drawing.Color.FromArgb(42, 42, 52);
        private static readonly Drawing.Color Border = Drawing.Color.FromArgb(48, 48, 58);

        public override Drawing.Color ToolStripDropDownBackground => Bg;
        public override Drawing.Color MenuBorder => Border;
        public override Drawing.Color MenuItemBorder => Hover;
        public override Drawing.Color MenuItemSelected => Hover;
        public override Drawing.Color MenuItemSelectedGradientBegin => Hover;
        public override Drawing.Color MenuItemSelectedGradientEnd => Hover;
        public override Drawing.Color MenuItemPressedGradientBegin => Hover;
        public override Drawing.Color MenuItemPressedGradientEnd => Hover;
        public override Drawing.Color ImageMarginGradientBegin => Bg;
        public override Drawing.Color ImageMarginGradientMiddle => Bg;
        public override Drawing.Color ImageMarginGradientEnd => Bg;
        public override Drawing.Color SeparatorDark => Border;
        public override Drawing.Color SeparatorLight => Border;
        public override Drawing.Color CheckBackground => Drawing.Color.Transparent;
        public override Drawing.Color CheckSelectedBackground => Hover;
        public override Drawing.Color CheckPressedBackground => Hover;
    }
}
