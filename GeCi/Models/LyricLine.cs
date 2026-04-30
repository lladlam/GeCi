namespace GeCi.Models;

public class LyricLine
{
    public long TimestampMs { get; set; }
    public string Text { get; set; } = string.Empty;
    public string? Translation { get; set; }
}
