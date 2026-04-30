namespace GeCi.Models;

public class SongInfo
{
    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;
    public string? CoverUrl { get; set; }
    public long DurationMs { get; set; }
    public string? NeteaseId { get; set; }
}
