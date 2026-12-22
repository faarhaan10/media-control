using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Animation;
using MediaControll.Models;

namespace MediaControll;

public partial class FlyoutWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExToolWindow = 0x00000080;
    private const double TaskbarInset = 12.0;
    private const double DeactivateDebounceMs = 250.0;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    private DateTime _lastDeactivatedUtc = DateTime.MinValue;
    private bool _hasSession;

    public event EventHandler? PreviousRequested;
    public event EventHandler? PlayPauseRequested;
    public event EventHandler? NextRequested;
    public event EventHandler? OpenSourceAppRequested;

    public FlyoutWindow()
    {
        InitializeComponent();
        UpdateState(MediaState.Empty);
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);

        // Mark as a tool window so the flyout never appears in Alt+Tab.
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd != IntPtr.Zero)
        {
            int exStyle = GetWindowLong(hwnd, GwlExStyle);
            SetWindowLong(hwnd, GwlExStyle, exStyle | WsExToolWindow);
        }
    }

    public void UpdateState(MediaState state)
    {
        _hasSession = state.HasSession;

        if (!state.HasSession)
        {
            SourceText.Visibility = Visibility.Collapsed;
            SourceText.Text = string.Empty;

            TitleText.Text = "Nothing playing";
            TitleText.TextDecorations = null;
            TitleText.Foreground = TitleDefaultBrush;
            ArtistText.Text = "Play media in any app";
            ArtistText.Visibility = Visibility.Visible;

            AlbumArtBrush.ImageSource = null;
            AlbumArtRect.Visibility = Visibility.Collapsed;
            FallbackArtIcon.Visibility = Visibility.Visible;

            AlbumArtBanner.Cursor = System.Windows.Input.Cursors.Arrow;
            AlbumArtBanner.ToolTip = null;
            TrackInfoBanner.Cursor = System.Windows.Input.Cursors.Arrow;
            TrackInfoBanner.ToolTip = null;

            PlayIcon.Visibility = Visibility.Visible;
            PauseIcon.Visibility = Visibility.Collapsed;
            PlayPauseButton.ToolTip = "Play / Pause";

            PreviousButton.IsEnabled = false;
            PlayPauseButton.IsEnabled = false;
            NextButton.IsEnabled = false;
            return;
        }

        string bannerTip = string.IsNullOrWhiteSpace(state.SourceApp)
            ? "Click to open app"
            : $"Click to open {state.SourceApp}";

        AlbumArtBanner.Cursor = System.Windows.Input.Cursors.Hand;
        AlbumArtBanner.ToolTip = bannerTip;
        TrackInfoBanner.Cursor = System.Windows.Input.Cursors.Hand;
        TrackInfoBanner.ToolTip = bannerTip;

        if (!string.IsNullOrWhiteSpace(state.SourceApp))
        {
            SourceText.Text = state.SourceApp.ToUpperInvariant();
            SourceText.Visibility = Visibility.Visible;
        }
        else
        {
            SourceText.Text = string.Empty;
            SourceText.Visibility = Visibility.Collapsed;
        }

        TitleText.Text = string.IsNullOrWhiteSpace(state.Title) ? "Playing media" : state.Title;
        ArtistText.Text = state.Artist;
        ArtistText.Visibility = string.IsNullOrWhiteSpace(state.Artist)
            ? Visibility.Collapsed
            : Visibility.Visible;

        if (state.AlbumArt is not null)
        {
            AlbumArtBrush.ImageSource = state.AlbumArt;
            AlbumArtRect.Visibility = Visibility.Visible;
            FallbackArtIcon.Visibility = Visibility.Collapsed;
        }
        else
        {
            AlbumArtBrush.ImageSource = null;
            AlbumArtRect.Visibility = Visibility.Collapsed;
            FallbackArtIcon.Visibility = Visibility.Visible;
        }

        PlayIcon.Visibility = state.IsPlaying ? Visibility.Collapsed : Visibility.Visible;
        PauseIcon.Visibility = state.IsPlaying ? Visibility.Visible : Visibility.Collapsed;
        PlayPauseButton.ToolTip = state.IsPlaying ? "Pause" : "Play";

        PreviousButton.IsEnabled = state.CanPrevious;
        PlayPauseButton.IsEnabled = state.CanPlayPause;
        NextButton.IsEnabled = state.CanNext;
    }

    public void ToggleFlyout(bool fromTrayClick, DateTime? clickUtc = null)
    {
        if (IsVisible)
        {
            Hide();
            return;
        }

        var referenceUtc = clickUtc ?? DateTime.UtcNow;
        if (fromTrayClick && (referenceUtc - _lastDeactivatedUtc).TotalMilliseconds < DeactivateDebounceMs)
            return;

        ShowFlyout();
    }

    public void ShowFlyout()
    {
        PositionNearTaskbar();

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        var duration = TimeSpan.FromMilliseconds(140);

        CardBorder.Opacity = 0;
        CardTranslate.Y = 10;

        Show();
        Activate();

        var fadeIn = new DoubleAnimation(0, 1, duration) { EasingFunction = ease };
        var slideUp = new DoubleAnimation(10, 0, duration) { EasingFunction = ease };

        CardBorder.BeginAnimation(OpacityProperty, fadeIn);
        CardTranslate.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, slideUp);
    }

    private void PositionNearTaskbar()
    {
        var workArea = SystemParameters.WorkArea;
        // Transparent outer margin is 14 DIPs on every side; align the visible card edge
        // at TaskbarInset DIPs from the bottom-right corner of the work area.
        const double shadowMargin = 14.0;
        Left = workArea.Right - Width + shadowMargin - TaskbarInset;
        Top = workArea.Bottom - Height + shadowMargin - TaskbarInset;
    }

    private void OnWindowDeactivated(object? sender, EventArgs e)
    {
        if (!IsVisible)
            return;

        _lastDeactivatedUtc = DateTime.UtcNow;
        Hide();
    }

    private void OnWindowKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.Escape:
                Hide();
                e.Handled = true;
                break;

            case Key.Space:
                if (PlayPauseButton.IsEnabled)
                    PlayPauseRequested?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;

            case Key.Left:
                if (PreviousButton.IsEnabled)
                    PreviousRequested?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;

            case Key.Right:
                if (NextButton.IsEnabled)
                    NextRequested?.Invoke(this, EventArgs.Empty);
                e.Handled = true;
                break;
        }
    }

    private static readonly System.Windows.Media.SolidColorBrush TitleDefaultBrush = CreateFrozenBrush(244, 244, 246);
    private static readonly System.Windows.Media.SolidColorBrush TitleHoverBrush = CreateFrozenBrush(255, 255, 255);

    private static System.Windows.Media.SolidColorBrush CreateFrozenBrush(byte r, byte g, byte b)
    {
        var brush = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }

    private void OnBannerClick(object sender, MouseButtonEventArgs e)
    {
        if (!_hasSession)
            return;

        OpenSourceAppRequested?.Invoke(this, EventArgs.Empty);
        e.Handled = true;
    }

    private void OnBannerMouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_hasSession)
            return;

        TitleText.Foreground = TitleHoverBrush;
        TitleText.TextDecorations = TextDecorations.Underline;
    }

    private void OnBannerMouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        TitleText.Foreground = TitleDefaultBrush;
        TitleText.TextDecorations = null;
    }

    private void OnPreviousClick(object sender, RoutedEventArgs e)
    {
        PreviousRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnPlayPauseClick(object sender, RoutedEventArgs e)
    {
        PlayPauseRequested?.Invoke(this, EventArgs.Empty);
    }

    private void OnNextClick(object sender, RoutedEventArgs e)
    {
        NextRequested?.Invoke(this, EventArgs.Empty);
    }
}
