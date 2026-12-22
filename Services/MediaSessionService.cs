using System.IO;
using System.Windows.Media.Imaging;
using MediaControll.Models;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace MediaControll.Services;

public sealed class MediaSessionService : IDisposable
{
    private readonly object _sessionLock = new();
    private GlobalSystemMediaTransportControlsSessionManager? _manager;
    private GlobalSystemMediaTransportControlsSession? _currentSession;
    private int _updateVersion;
    private bool _disposed;

    public event Action<MediaState>? StateChanged;

    public MediaState CurrentState { get; private set; } = MediaState.Empty;

    public async Task InitializeAsync()
    {
        if (_disposed)
            return;

        try
        {
            _manager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _manager.CurrentSessionChanged += OnManagerSessionChanged;
            _manager.SessionsChanged += OnManagerSessionsChanged;

            AttachToCurrentSession();
            await RefreshStateAsync();
        }
        catch
        {
            PublishState(MediaState.Empty);
        }
    }

    public async Task TogglePlayPauseAsync()
    {
        var session = GetSession();
        if (session is null)
            return;

        try
        {
            await session.TryTogglePlayPauseAsync();
        }
        catch
        {
            // Session may have disappeared between UI click and invocation.
        }
    }

    public async Task NextAsync()
    {
        var session = GetSession();
        if (session is null)
            return;

        try
        {
            await session.TrySkipNextAsync();
        }
        catch
        {
            // Ignore transient session errors.
        }
    }

    public async Task PreviousAsync()
    {
        var session = GetSession();
        if (session is null)
            return;

        try
        {
            await session.TrySkipPreviousAsync();
        }
        catch
        {
            // Ignore transient session errors.
        }
    }

    private GlobalSystemMediaTransportControlsSession? GetSession()
    {
        lock (_sessionLock)
        {
            return _currentSession;
        }
    }

    private void OnManagerSessionChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        CurrentSessionChangedEventArgs args)
    {
        AttachToCurrentSession();
        _ = RefreshStateAsync();
    }

    private void OnManagerSessionsChanged(
        GlobalSystemMediaTransportControlsSessionManager sender,
        SessionsChangedEventArgs args)
    {
        AttachToCurrentSession();
        _ = RefreshStateAsync();
    }

    private void AttachToCurrentSession()
    {
        if (_disposed || _manager is null)
            return;

        GlobalSystemMediaTransportControlsSession? nextSession = null;
        try
        {
            nextSession = _manager.GetCurrentSession();
            if (nextSession is null)
            {
                var sessions = _manager.GetSessions();
                if (sessions.Count > 0)
                    nextSession = sessions[0];
            }
        }
        catch
        {
            nextSession = null;
        }

        lock (_sessionLock)
        {
            if (ReferenceEquals(_currentSession, nextSession))
                return;

            if (_currentSession is not null)
            {
                try
                {
                    _currentSession.MediaPropertiesChanged -= OnSessionMediaPropertiesChanged;
                    _currentSession.PlaybackInfoChanged -= OnSessionPlaybackInfoChanged;
                }
                catch
                {
                    // Ignore errors when detaching from closed sessions.
                }
            }

            _currentSession = nextSession;

            if (_currentSession is not null)
            {
                try
                {
                    _currentSession.MediaPropertiesChanged += OnSessionMediaPropertiesChanged;
                    _currentSession.PlaybackInfoChanged += OnSessionPlaybackInfoChanged;
                }
                catch
                {
                    _currentSession = null;
                }
            }
        }
    }

    private void OnSessionMediaPropertiesChanged(
        GlobalSystemMediaTransportControlsSession sender,
        MediaPropertiesChangedEventArgs args)
    {
        _ = RefreshStateAsync();
    }

    private void OnSessionPlaybackInfoChanged(
        GlobalSystemMediaTransportControlsSession sender,
        PlaybackInfoChangedEventArgs args)
    {
        _ = RefreshStateAsync();
    }

    private async Task RefreshStateAsync()
    {
        if (_disposed)
            return;

        int version = Interlocked.Increment(ref _updateVersion);
        var session = GetSession();

        if (session is null)
        {
            if (version == Volatile.Read(ref _updateVersion))
                PublishState(MediaState.Empty);
            return;
        }

        try
        {
            var playbackInfo = session.GetPlaybackInfo();
            var controls = playbackInfo?.Controls;

            bool isPlaying = playbackInfo?.PlaybackStatus ==
                GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

            bool canPlayPause = controls is null
                || controls.IsPlayPauseToggleEnabled
                || controls.IsPlayEnabled
                || controls.IsPauseEnabled;
            bool canNext = controls?.IsNextEnabled ?? false;
            bool canPrevious = controls?.IsPreviousEnabled ?? false;

            string sourceApp = FormatSourceApp(session.SourceAppUserModelId);

            string title = string.Empty;
            string artist = string.Empty;
            IRandomAccessStreamReference? thumbnailRef = null;

            try
            {
                var props = await session.TryGetMediaPropertiesAsync();
                if (props is not null)
                {
                    title = props.Title?.Trim() ?? string.Empty;
                    artist = props.Artist?.Trim() ?? string.Empty;
                    if (string.IsNullOrEmpty(artist))
                        artist = props.AlbumArtist?.Trim() ?? string.Empty;
                    thumbnailRef = props.Thumbnail;
                }
            }
            catch
            {
                // Some sessions throw briefly while transitioning tracks.
            }

            if (version != Volatile.Read(ref _updateVersion) || _disposed)
                return;

            BitmapSource? albumArt = await LoadThumbnailAsync(thumbnailRef);

            if (version != Volatile.Read(ref _updateVersion) || _disposed)
                return;

            if (string.IsNullOrEmpty(title))
                title = string.IsNullOrEmpty(sourceApp) ? "Playing media" : sourceApp;

            PublishState(new MediaState(
                HasSession: true,
                IsPlaying: isPlaying,
                Title: title,
                Artist: artist,
                SourceApp: sourceApp,
                SourceAppId: session.SourceAppUserModelId ?? string.Empty,
                AlbumArt: albumArt,
                CanPlayPause: canPlayPause,
                CanNext: canNext,
                CanPrevious: canPrevious));
        }
        catch
        {
            if (version == Volatile.Read(ref _updateVersion) && !_disposed)
                PublishState(MediaState.Empty);
        }
    }

    private static async Task<BitmapSource?> LoadThumbnailAsync(IRandomAccessStreamReference? thumbnailRef)
    {
        if (thumbnailRef is null)
            return null;

        try
        {
            using var randomAccessStream = await thumbnailRef.OpenReadAsync();
            if (randomAccessStream is null || randomAccessStream.Size == 0)
                return null;

            using var readStream = randomAccessStream.AsStreamForRead();
            using var memoryStream = new MemoryStream();
            await readStream.CopyToAsync(memoryStream);
            if (memoryStream.Length == 0)
                return null;

            memoryStream.Position = 0;

            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.DecodePixelWidth = 152;
            bitmap.StreamSource = memoryStream;
            bitmap.EndInit();
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    private void PublishState(MediaState state)
    {
        CurrentState = state;
        StateChanged?.Invoke(state);
    }

    private static string FormatSourceApp(string? aumid)
    {
        if (string.IsNullOrWhiteSpace(aumid))
            return string.Empty;

        string lower = aumid.ToLowerInvariant();

        if (lower.Contains("spotify")) return "Spotify";
        if (lower.Contains("chrome")) return "Chrome";
        if (lower.Contains("msedge") || lower.Contains("edge")) return "Edge";
        if (lower.Contains("firefox")) return "Firefox";
        if (lower.Contains("brave")) return "Brave";
        if (lower.Contains("opera")) return "Opera";
        if (lower.Contains("vivaldi")) return "Vivaldi";
        if (lower.Contains("vlc")) return "VLC";
        if (lower.Contains("applemusic") || lower.Contains("appleinc.applemusic")) return "Apple Music";
        if (lower.Contains("itunes")) return "iTunes";
        if (lower.Contains("zune") || lower.Contains("zunemusic")) return "Media Player";
        if (lower.Contains("tidal")) return "TIDAL";
        if (lower.Contains("deezer")) return "Deezer";
        if (lower.Contains("musicbee")) return "MusicBee";
        if (lower.Contains("foobar")) return "foobar2000";
        if (lower.Contains("potplayer")) return "PotPlayer";
        if (lower.Contains("winamp")) return "Winamp";
        if (lower.Contains("mpv")) return "mpv";
        if (lower.Contains("soundcloud")) return "SoundCloud";
        if (lower.Contains("netflix")) return "Netflix";
        if (lower.Contains("telegram")) return "Telegram";
        if (lower.Contains("discord")) return "Discord";

        string cleaned = aumid;

        int bangIdx = cleaned.IndexOf('!');
        if (bangIdx > 0)
            cleaned = cleaned[..bangIdx];

        int underscoreIdx = cleaned.IndexOf('_');
        if (underscoreIdx > 0)
            cleaned = cleaned[..underscoreIdx];

        if (cleaned.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
            cleaned = cleaned[..^4];

        int lastDot = cleaned.LastIndexOf('.');
        if (lastDot >= 0 && lastDot < cleaned.Length - 1)
            cleaned = cleaned[(lastDot + 1)..];

        cleaned = cleaned.Trim();
        if (string.IsNullOrEmpty(cleaned))
            return string.Empty;

        return char.ToUpperInvariant(cleaned[0]) + cleaned[1..];
    }

    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        Interlocked.Increment(ref _updateVersion);

        lock (_sessionLock)
        {
            if (_currentSession is not null)
            {
                try
                {
                    _currentSession.MediaPropertiesChanged -= OnSessionMediaPropertiesChanged;
                    _currentSession.PlaybackInfoChanged -= OnSessionPlaybackInfoChanged;
                }
                catch
                {
                    // Ignore cleanup errors.
                }

                _currentSession = null;
            }
        }

        if (_manager is not null)
        {
            try
            {
                _manager.CurrentSessionChanged -= OnManagerSessionChanged;
                _manager.SessionsChanged -= OnManagerSessionsChanged;
            }
            catch
            {
                // Ignore cleanup errors.
            }

            _manager = null;
        }
    }
}
