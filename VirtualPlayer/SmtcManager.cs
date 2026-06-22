using Windows.Media;
using Windows.Media.Playback;
using Windows.Storage.Streams;

namespace VirtualPlayer;

/// <summary>
/// Manages System Media Transport Controls (SMTC) integration.
/// Injects virtual media playback info into Windows for third-party software to read.
/// </summary>
public class SmtcManager : IDisposable
{
    private readonly MediaPlayer _player;          // MUST be kept alive — owns the SMTC session
    private readonly SystemMediaTransportControls _controls;
    private System.Timers.Timer? _positionTimer;
    private TimeSpan _position = TimeSpan.Zero;
    private TimeSpan _duration = TimeSpan.FromMinutes(3);
    private bool _isPlaying;

    public event Action<TimeSpan>? PositionChanged;

    public bool IsPlaying => _isPlaying;
    public TimeSpan Position => _position;
    public TimeSpan Duration => _duration;

    public SmtcManager(IntPtr windowHandle)
    {
        // MediaPlayer.SystemMediaTransportControls is the officially supported
        // way for desktop apps to get SMTC without ISystemMediaTransportControlsInterop.
        _player = new MediaPlayer();
        _controls = _player.SystemMediaTransportControls;
    }

    public void Initialize()
    {
        _controls.IsPlayEnabled = true;
        _controls.IsPauseEnabled = true;
        _controls.IsStopEnabled = true;
        _controls.IsNextEnabled = true;
        _controls.IsPreviousEnabled = true;

        _controls.DisplayUpdater.Type = MediaPlaybackType.Music;

        _controls.ButtonPressed += OnButtonPressed;

        _positionTimer = new System.Timers.Timer(1000);
        _positionTimer.Elapsed += (_, _) =>
        {
            if (!_isPlaying) return;
            _position += TimeSpan.FromSeconds(1);
            if (_position >= _duration)
                _position = TimeSpan.Zero;

            System.Windows.Application.Current?.Dispatcher.Invoke(() =>
            {
                PositionChanged?.Invoke(_position);
                UpdateTimeline();
            });
        };
        _positionTimer.Start();
    }

    public void SetMediaInfo(
        string title,
        string artist,
        string album,
        string albumArtist = "",
        string genres = "",
        string? thumbnailPath = null)
    {
        var updater = _controls.DisplayUpdater;
        updater.Type = MediaPlaybackType.Music;

        var props = updater.MusicProperties;
        props.Title = string.IsNullOrWhiteSpace(title) ? "Untitled" : title;
        props.Artist = string.IsNullOrWhiteSpace(artist) ? "Unknown Artist" : artist;
        props.AlbumTitle = album;
        props.AlbumArtist = albumArtist;

        props.Genres.Clear();
        if (!string.IsNullOrWhiteSpace(genres))
        {
            foreach (var g in genres.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                props.Genres.Add(g);
        }

        if (!string.IsNullOrWhiteSpace(thumbnailPath))
        {
            try
            {
                if (Uri.TryCreate(thumbnailPath, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == "http" || uri.Scheme == "https"))
                {
                    updater.Thumbnail = RandomAccessStreamReference.CreateFromUri(uri);
                }
                else if (System.IO.File.Exists(thumbnailPath))
                {
                    var file = Windows.Storage.StorageFile
                        .GetFileFromPathAsync(thumbnailPath).GetAwaiter().GetResult();
                    updater.Thumbnail = RandomAccessStreamReference.CreateFromFile(file);
                }
            }
            catch { /* non-fatal */ }
        }
        else
        {
            updater.Thumbnail = null;
        }

        updater.Update();
    }

    public void SetPlaybackStatus(MediaPlaybackStatus status)
    {
        _controls.PlaybackStatus = status;
        _isPlaying = status == MediaPlaybackStatus.Playing;
        if (!_isPlaying)
            UpdateTimeline();
    }

    public void SetTimeline(TimeSpan position, TimeSpan duration)
    {
        _position = position;
        _duration = duration;
        UpdateTimeline();
    }

    public void ClearMediaInfo()
    {
        _isPlaying = false;
        _position = TimeSpan.Zero;

        var updater = _controls.DisplayUpdater;
        updater.Type = MediaPlaybackType.Music;
        updater.MusicProperties.Title = "";
        updater.MusicProperties.Artist = "";
        updater.MusicProperties.AlbumTitle = "";
        updater.MusicProperties.AlbumArtist = "";
        updater.MusicProperties.Genres.Clear();
        updater.Thumbnail = null;
        updater.Update();

        _controls.PlaybackStatus = MediaPlaybackStatus.Closed;
    }

    private void UpdateTimeline()
    {
        var timeline = new SystemMediaTransportControlsTimelineProperties
        {
            Position = _position,
            EndTime = _duration,
            MinSeekTime = TimeSpan.Zero,
            MaxSeekTime = _duration
        };
        _controls.UpdateTimelineProperties(timeline);
    }

    private void OnButtonPressed(SystemMediaTransportControls sender,
        SystemMediaTransportControlsButtonPressedEventArgs args)
    {
        System.Windows.Application.Current?.Dispatcher.Invoke(() =>
        {
            switch (args.Button)
            {
                case SystemMediaTransportControlsButton.Play:
                    SetPlaybackStatus(MediaPlaybackStatus.Playing);
                    break;
                case SystemMediaTransportControlsButton.Pause:
                    SetPlaybackStatus(MediaPlaybackStatus.Paused);
                    break;
                case SystemMediaTransportControlsButton.Stop:
                    SetPlaybackStatus(MediaPlaybackStatus.Stopped);
                    break;
                case SystemMediaTransportControlsButton.Next:
                    _position = TimeSpan.Zero;
                    UpdateTimeline();
                    break;
                case SystemMediaTransportControlsButton.Previous:
                    _position = TimeSpan.Zero;
                    UpdateTimeline();
                    break;
            }
        });
    }

    public void Dispose()
    {
        _positionTimer?.Stop();
        _positionTimer?.Dispose();
        _controls.ButtonPressed -= OnButtonPressed;
        ClearMediaInfo();
    }
}
