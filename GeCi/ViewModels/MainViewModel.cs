using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using GeCi.Models;
using GeCi.Services;

namespace GeCi.ViewModels;

public class MainViewModel : INotifyPropertyChanged, IDisposable
{
    private readonly SmtcMonitor _smtcMonitor;
    private readonly MusicApiService _musicApi;
    private readonly DispatcherTimer _lyricUpdateTimer;
    private readonly HttpClient _httpClient;

    private List<LyricLine> _lyrics = [];
    private int _currentLyricIndex = -1;
    private bool _disposed;

    public event PropertyChangedEventHandler? PropertyChanged;

    private string _title = "未播放";
    public string Title { get => _title; set { _title = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasSong)); } }

    private string _artist = "";
    public string Artist { get => _artist; set { _artist = value; OnPropertyChanged(); } }

    private string _album = "";
    public string Album { get => _album; set { _album = value; OnPropertyChanged(); } }

    private ImageSource? _albumArt;
    public ImageSource? AlbumArt { get => _albumArt; set { _albumArt = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasAlbumArt)); } }

    private ImageSource? _albumArtBlurred;
    public ImageSource? AlbumArtBlurred { get => _albumArtBlurred; set { _albumArtBlurred = value; OnPropertyChanged(); } }

    private List<LyricDisplayItem> _lyricItems = [];
    public List<LyricDisplayItem> LyricItems { get => _lyricItems; set { _lyricItems = value; OnPropertyChanged(); OnPropertyChanged(nameof(HasLyrics)); } }

    private int _currentDisplayIndex = -1;
    public int CurrentDisplayIndex { get => _currentDisplayIndex; set { _currentDisplayIndex = value; OnPropertyChanged(); } }

    private double _progress;
    public double Progress { get => _progress; set { _progress = value; OnPropertyChanged(); } }

    private string _durationText = "0:00";
    public string DurationText { get => _durationText; set { _durationText = value; OnPropertyChanged(); } }

    private string _positionText = "0:00";
    public string PositionText { get => _positionText; set { _positionText = value; OnPropertyChanged(); } }

    private bool _isSearching;
    public bool IsSearching { get => _isSearching; set { _isSearching = value; OnPropertyChanged(); } }

    private string _statusText = "未播放";
    public string StatusText { get => _statusText; set { _statusText = value; OnPropertyChanged(); } }

    public bool HasSong => Title != "未播放" && !string.IsNullOrEmpty(Title);
    public bool HasAlbumArt => AlbumArt != null;
    public bool HasLyrics => LyricItems.Count > 0;

    public MainViewModel()
    {
        _httpClient = new HttpClient();
        _musicApi = new MusicApiService();
        _smtcMonitor = new SmtcMonitor();

        _smtcMonitor.SongChanged += OnSongChanged;
        _smtcMonitor.PlaybackPositionChanged += OnPositionChanged;

        _lyricUpdateTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        _lyricUpdateTimer.Tick += LyricUpdateTimer_Tick;
        _lyricUpdateTimer.Start();

        _ = _smtcMonitor.InitializeAsync();
    }

    private async void OnSongChanged(SongChangedEventArgs e)
    {
        var t = e.Title ?? "";
        var a = e.Artist ?? "";
        System.Diagnostics.Debug.WriteLine($"[VM] SongChanged: [{t}] [{a}]");

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            Title = string.IsNullOrEmpty(t) ? "未知歌曲" : t;
            Artist = a;
            Album = e.Album ?? "";
            AlbumArt = null;
            AlbumArtBlurred = null;
            _lyrics = [];
            _currentLyricIndex = -1;
            LyricItems = [];
            CurrentDisplayIndex = -1;
            IsSearching = true;
            StatusText = $"搜索中: {t} - {a}";

            SongSearchResult? result = null;
            try
            {
                result = await _musicApi.SearchSongAsync(t, a);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[VM] Search threw: {ex}");
                StatusText = $"搜索出错: {ex.Message}";
                IsSearching = false;
                return;
            }

            if (result == null)
            {
                StatusText = $"未找到匹配: {t} - {a}";
                IsSearching = false;
                return;
            }

            Title = result.Title;
            Artist = result.Artist;
            Album = result.Album;
            StatusText = $"已匹配 [{result.Source}] {result.Title}";

            if (!string.IsNullOrEmpty(result.CoverUrl))
            {
                await LoadAlbumArtAsync(result.CoverUrl);
            }

            try
            {
                var (lyric, translation) = await _musicApi.GetLyricAsync(result);
                if (!string.IsNullOrEmpty(lyric))
                {
                    _lyrics = LyricParser.ParseLrc(lyric, translation);
                    LyricItems = _lyrics.Select(l => new LyricDisplayItem
                    {
                        Text = l.Text,
                        Translation = l.Translation,
                        TimestampMs = l.TimestampMs
                    }).ToList();
                    StatusText = _lyrics.Count > 0 ? $"已加载 {_lyrics.Count} 行歌词" : "歌词为空";
                }
                else
                {
                    StatusText = "歌词获取为空";
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[VM] Lyric threw: {ex}");
                StatusText = $"歌词获取出错: {ex.Message}";
            }

            IsSearching = false;
        });
    }

    private void OnPositionChanged(TimeSpan position)
    {
        System.Windows.Application.Current.Dispatcher.Invoke(() =>
        {
            var totalMs = _smtcMonitor.CurrentDuration.TotalMilliseconds;
            Progress = totalMs > 0 ? position.TotalMilliseconds / totalMs : 0;
            PositionText = FormatTime(position);
            DurationText = FormatTime(_smtcMonitor.CurrentDuration);
        });
    }

    private void LyricUpdateTimer_Tick(object? sender, EventArgs e)
    {
        if (_lyrics.Count == 0) return;
        var posMs = (long)_smtcMonitor.CurrentPosition.TotalMilliseconds;
        var newIdx = LyricParser.FindCurrentLineIndex(_lyrics, posMs);
        if (newIdx != _currentLyricIndex)
        {
            _currentLyricIndex = newIdx;
            CurrentDisplayIndex = newIdx;
        }
    }

    private async Task LoadAlbumArtAsync(string url)
    {
        try
        {
            var bytes = await _httpClient.GetByteArrayAsync(url);
            await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
            {
                var bitmap = new BitmapImage();
                using var ms = new MemoryStream(bytes);
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.StreamSource = ms;
                bitmap.DecodePixelWidth = 400;
                bitmap.EndInit();
                bitmap.Freeze();
                AlbumArt = bitmap;

                var w = 60;
                var h = (int)(60.0 * bitmap.PixelHeight / bitmap.PixelWidth);
                var resized = new TransformedBitmap(bitmap, new ScaleTransform(
                    (double)w / bitmap.PixelWidth, (double)h / bitmap.PixelHeight));
                resized.Freeze();
                AlbumArtBlurred = resized;
            });
        }
        catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"[VM] LoadAlbumArt: {ex.Message}"); }
    }

    private static string FormatTime(TimeSpan ts)
        => ts.TotalHours >= 1 ? $"{(int)ts.TotalHours}:{ts.Minutes:D2}:{ts.Seconds:D2}" : $"{ts.Minutes}:{ts.Seconds:D2}";

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _lyricUpdateTimer.Stop();
        _smtcMonitor.Dispose();
        _musicApi.Dispose();
        _httpClient.Dispose();
    }
}

public class LyricDisplayItem : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;
    public string Text { get; set; } = "";
    public string? Translation { get; set; }
    public long TimestampMs { get; set; }
}
