using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Threading;
using Windows.Media.Control;

namespace GeCi.Services;

public class SmtcMonitor : IDisposable
{
    private GlobalSystemMediaTransportControlsSessionManager? _sessionManager;
    private GlobalSystemMediaTransportControlsSession? _currentSession;
    private readonly DispatcherTimer _timer;
    private bool _disposed;

    public event Action<SongChangedEventArgs>? SongChanged;
    public event Action<PlaybackStateChangedArgs>? PlaybackStateChanged;
    public event Action<TimeSpan>? PlaybackPositionChanged;

    public string? CurrentTitle { get; private set; }
    public string? CurrentArtist { get; private set; }
    public TimeSpan CurrentPosition { get; private set; }
    public TimeSpan CurrentDuration { get; private set; }
    public bool IsPlaying { get; private set; }

    public SmtcMonitor()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += Timer_Tick;
    }

    public async Task InitializeAsync()
    {
        try
        {
            _sessionManager = await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            _sessionManager.CurrentSessionChanged += OnCurrentSessionChanged;
            await SubscribeToCurrentSessionAsync();
            _timer.Start();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"SMTC init failed: {ex.Message}");
        }
    }

    private async void OnCurrentSessionChanged(GlobalSystemMediaTransportControlsSessionManager sender, CurrentSessionChangedEventArgs args)
    {
        await SubscribeToCurrentSessionAsync();
    }

    private async Task SubscribeToCurrentSessionAsync()
    {
        if (_sessionManager == null) return;

        if (_currentSession != null)
        {
            _currentSession.MediaPropertiesChanged -= OnMediaPropertiesChanged;
            _currentSession.PlaybackInfoChanged -= OnPlaybackInfoChanged;
        }

        _currentSession = _sessionManager.GetCurrentSession();
        if (_currentSession != null)
        {
            _currentSession.MediaPropertiesChanged += OnMediaPropertiesChanged;
            _currentSession.PlaybackInfoChanged += OnPlaybackInfoChanged;
            await UpdateMediaInfoAsync();
        }
    }

    private async void OnMediaPropertiesChanged(GlobalSystemMediaTransportControlsSession sender, MediaPropertiesChangedEventArgs args)
    {
        await UpdateMediaInfoAsync();
    }

    private void OnPlaybackInfoChanged(GlobalSystemMediaTransportControlsSession sender, PlaybackInfoChangedEventArgs args)
    {
        UpdatePlaybackInfo();
    }

    private async Task UpdateMediaInfoAsync()
    {
        if (_currentSession == null) return;

        try
        {
            var mediaProperties = await _currentSession.TryGetMediaPropertiesAsync();
            var oldTitle = CurrentTitle;
            var oldArtist = CurrentArtist;

            CurrentTitle = mediaProperties.Title;
            CurrentArtist = mediaProperties.Artist;

            if (oldTitle != CurrentTitle || oldArtist != CurrentArtist)
            {
                SongChanged?.Invoke(new SongChangedEventArgs
                {
                    Title = CurrentTitle ?? string.Empty,
                    Artist = CurrentArtist ?? string.Empty,
                    Album = mediaProperties.AlbumTitle ?? string.Empty
                });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to get media properties: {ex.Message}");
        }
    }

    private void UpdatePlaybackInfo()
    {
        if (_currentSession == null) return;

        try
        {
            var playbackInfo = _currentSession.GetPlaybackInfo();
            var wasPlaying = IsPlaying;
            IsPlaying = playbackInfo.PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;

            var timeline = _currentSession.GetTimelineProperties();
            CurrentPosition = timeline.Position;
            CurrentDuration = timeline.EndTime - timeline.StartTime;

            if (wasPlaying != IsPlaying)
            {
                PlaybackStateChanged?.Invoke(new PlaybackStateChangedArgs { IsPlaying = IsPlaying });
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Failed to get playback info: {ex.Message}");
        }
    }

    private void Timer_Tick(object? sender, EventArgs e)
    {
        if (_currentSession == null) return;
        try
        {
            var timeline = _currentSession.GetTimelineProperties();
            CurrentPosition = timeline.Position;
            PlaybackPositionChanged?.Invoke(CurrentPosition);
        }
        catch { }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _timer.Stop();
        if (_currentSession != null)
        {
            _currentSession.MediaPropertiesChanged -= OnMediaPropertiesChanged;
            _currentSession.PlaybackInfoChanged -= OnPlaybackInfoChanged;
        }
        if (_sessionManager != null)
        {
            _sessionManager.CurrentSessionChanged -= OnCurrentSessionChanged;
        }
    }
}

public class SongChangedEventArgs : EventArgs
{
    public string Title { get; set; } = string.Empty;
    public string Artist { get; set; } = string.Empty;
    public string Album { get; set; } = string.Empty;
}

public class PlaybackStateChangedArgs : EventArgs
{
    public bool IsPlaying { get; set; }
}
