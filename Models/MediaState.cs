using System.Windows.Media.Imaging;

namespace MediaControll.Models;

public sealed record MediaState(
    bool HasSession,
    bool IsPlaying,
    string Title,
    string Artist,
    string SourceApp,
    string SourceAppId,
    BitmapSource? AlbumArt,
    bool CanPlayPause,
    bool CanNext,
    bool CanPrevious)
{
    public static MediaState Empty { get; } = new(
        HasSession: false,
        IsPlaying: false,
        Title: string.Empty,
        Artist: string.Empty,
        SourceApp: string.Empty,
        SourceAppId: string.Empty,
        AlbumArt: null,
        CanPlayPause: false,
        CanNext: false,
        CanPrevious: false);
}
