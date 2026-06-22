using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using Windows.Media;
using Forms = System.Windows.Forms;
using Win32 = Microsoft.Win32;

namespace VirtualPlayer;

public partial class MainWindow : Window
{
    private SmtcManager? _smtc;
    private bool _suppressPositionUpdate;
    private Forms.NotifyIcon? _trayIcon;
    private bool _reallyExit;

    private record PresetData(
        string Title, string Artist, string Album,
        string AlbumArtist, string Genres, string Thumbnail,
        string Position, string Duration);

    public MainWindow()
    {
        InitializeComponent();
        SetDefaults();
        ApplyLocale();
        LocaleManager.LocaleChanged += ApplyLocale;
    }

    // ═══ Locale ═══

    private void ApplyLocale()
    {
        var L = LocaleManager.Get; // shorthand

        Title = L("WinTitle");
        LblHeader.Text = L("Header");
        LblSectionMedia.Text = L("SectionMedia");
        LblTitle.Text = L("LblTitle");
        LblArtist.Text = L("LblArtist");
        LblAlbum.Text = L("LblAlbum");
        LblAlbumArtist.Text = L("LblAlbumArtist");
        LblGenres.Text = L("LblGenres");
        LblSectionThumb.Text = L("SectionThumb");
        BtnBrowse.Content = L("BrowseBtn");
        LblSectionPlayback.Text = L("SectionPlayback");
        LblSectionTimeline.Text = L("SectionTimeline");
        LblPosition.Text = L("LblPosition");
        LblDuration.Text = L("LblDuration");
        BtnApply.Content = L("BtnApply");
        BtnSave.Content = L("BtnSave");
        BtnLoad.Content = L("BtnLoad");
        BtnClear.Content = L("BtnClear");
        LblStatusPrefix.Text = L("LblStatus");

        BtnLang.Content = L("LangBtn");
        BtnLang.ToolTip = L("LangTooltip");
    }

    private void ToggleLang_Click(object sender, RoutedEventArgs e)
        => LocaleManager.Toggle();

    // ═══ Lifecycle ═══

    private void SetDefaults()
    {
        TxtTitle.Text = "My Song";
        TxtArtist.Text = "My Artist";
        TxtAlbum.Text = "My Album";
        TxtAlbumArtist.Text = "";
        TxtGenres.Text = "Pop";
        TxtPosition.Text = "0:00";
        TxtDuration.Text = "3:30";
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        _smtc = new SmtcManager(hwnd);
        _smtc.Initialize();
        _smtc.PositionChanged += OnSmtcPositionChanged;

        SetupTrayIcon();

        TxtTitle.Focus();
        TxtTitle.SelectAll();

        SetStatus(LocaleManager.Get("StatusLoaded"), true);
    }

    private void Window_StateChanged(object sender, EventArgs e)
    {
        if (WindowState == WindowState.Minimized)
        {
            Hide();
            SetTrayTooltip(LocaleManager.Get("MinimizedToTray"));
        }
    }

    private void Window_Closing(object sender, System.ComponentModel.CancelEventArgs e)
    {
        if (!_reallyExit)
        {
            e.Cancel = true;
            WindowState = WindowState.Minimized;
            return;
        }
        _trayIcon?.Dispose();
        _smtc?.Dispose();
    }

    // ═══ Tray Icon ═══

    private void SetupTrayIcon()
    {
        _trayIcon = new Forms.NotifyIcon
        {
            Icon = new System.Drawing.Icon(
                System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,
                    "Assets", "icon.ico")),
            Text = LocaleManager.Get("TrayTooltip"),
            Visible = true
        };
        _trayIcon.BalloonTipText = LocaleManager.Get("TrayTooltip");
        _trayIcon.BalloonTipTitle = "Virtual Media Player";

        // Build context menu
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add(LocaleManager.Get("TrayShow"), null, (_, _) => ShowWindow());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(LocaleManager.Get("TrayPlay"), null, (_, _) => TrayPlay());
        menu.Items.Add(LocaleManager.Get("TrayPause"), null, (_, _) => TrayPause());
        menu.Items.Add(LocaleManager.Get("TrayStop"), null, (_, _) => TrayStop());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(LocaleManager.Get("TrayExit"), null, (_, _) =>
        {
            _reallyExit = true;
            Close();
        });

        _trayIcon.ContextMenuStrip = menu;
        _trayIcon.DoubleClick += (_, _) => ShowWindow();

        // Rebuild menu when locale changes
        LocaleManager.LocaleChanged += RebuildTrayMenu;
    }

    private void TrayPlay()
    {
        Dispatcher.Invoke(() => Play_Click(this, new RoutedEventArgs()));
    }
    private void TrayPause()
    {
        Dispatcher.Invoke(() => Pause_Click(this, new RoutedEventArgs()));
    }
    private void TrayStop()
    {
        Dispatcher.Invoke(() => Stop_Click(this, new RoutedEventArgs()));
    }

    private void RebuildTrayMenu()
    {
        if (_trayIcon?.ContextMenuStrip is not Forms.ContextMenuStrip strip) return;
        var items = strip.Items;
        items[0].Text = LocaleManager.Get("TrayShow");
        items[2].Text = LocaleManager.Get("TrayPlay");
        items[3].Text = LocaleManager.Get("TrayPause");
        items[4].Text = LocaleManager.Get("TrayStop");
        items[6].Text = LocaleManager.Get("TrayExit");
        _trayIcon.Text = LocaleManager.Get("TrayTooltip");
    }

    private void ShowWindow()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
    }

    private void SetTrayTooltip(string status)
    {
        if (_trayIcon == null) return;
        var title = TxtTitle.Text;
        var artist = TxtArtist.Text;
        _trayIcon.Text = string.IsNullOrWhiteSpace(title)
            ? status
            : $"{title} — {artist}\n{status}";
    }

    // ═══ Button Handlers ═══

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (_smtc == null) return;
        var (pos, dur) = ParseTimeline();
        _smtc.SetTimeline(pos, dur);
        _smtc.SetMediaInfo(TxtTitle.Text, TxtArtist.Text, TxtAlbum.Text,
            TxtAlbumArtist.Text, TxtGenres.Text,
            string.IsNullOrWhiteSpace(TxtThumbnail.Text) ? null : TxtThumbnail.Text);
        UpdateProgressDisplay(pos, dur);
        SetStatus(LocaleManager.Fmt("StatusApplied", TxtTitle.Text, TxtArtist.Text), true);
    }

    private void Play_Click(object sender, RoutedEventArgs e)
    {
        if (_smtc == null) return;
        Apply_Click(sender, e);
        var (pos, dur) = ParseTimeline();
        if (_smtc.Position >= _smtc.Duration) pos = TimeSpan.Zero;
        _smtc.SetTimeline(pos, dur);
        _smtc.SetPlaybackStatus(MediaPlaybackStatus.Playing);
        SetStatus(LocaleManager.Get("StatusPlaying"), false);
    }

    private void Pause_Click(object sender, RoutedEventArgs e)
    {
        if (_smtc == null) return;
        _smtc.SetPlaybackStatus(MediaPlaybackStatus.Paused);
        SetStatus(LocaleManager.Get("StatusPaused"), false);
    }

    private void Stop_Click(object sender, RoutedEventArgs e)
    {
        if (_smtc == null) return;
        _smtc.SetPlaybackStatus(MediaPlaybackStatus.Stopped);
        _smtc.SetTimeline(TimeSpan.Zero, _smtc.Duration);
        SetStatus(LocaleManager.Get("StatusStopped"), false);
    }

    private void Prev_Click(object sender, RoutedEventArgs e)
    {
        if (_smtc == null) return;
        _smtc.SetTimeline(TimeSpan.Zero, _smtc.Duration);
        UpdateProgressDisplay(TimeSpan.Zero, _smtc.Duration);
        SetStatus(LocaleManager.Get("StatusPrev"), false);
    }

    private void Next_Click(object sender, RoutedEventArgs e)
    {
        if (_smtc == null) return;
        _smtc.SetTimeline(TimeSpan.Zero, _smtc.Duration);
        UpdateProgressDisplay(TimeSpan.Zero, _smtc.Duration);
        SetStatus(LocaleManager.Get("StatusNext"), false);
    }

    private void Clear_Click(object sender, RoutedEventArgs e)
    {
        _smtc?.ClearMediaInfo();
        ProgressBar.Value = 0;
        TxtTimeDisplay.Text = "00:00 / 00:00";
        SetStatus(LocaleManager.Get("StatusCleared"), false);
    }

    private void BrowseThumbnail_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Win32.OpenFileDialog
        {
            Title = LocaleManager.Get("DlgImageTitle"),
            Filter = LocaleManager.Get("DlgImageFilter")
        };
        if (dlg.ShowDialog() == true)
            TxtThumbnail.Text = dlg.FileName;
    }

    // ═══ Presets ═══

    private void SavePreset_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Win32.SaveFileDialog
        {
            Title = LocaleManager.Get("DlgSavePreset"),
            Filter = LocaleManager.Get("DlgPresetFilter"),
            DefaultExt = ".json"
        };
        if (dlg.ShowDialog() != true) return;

        var preset = new PresetData(
            TxtTitle.Text, TxtArtist.Text, TxtAlbum.Text,
            TxtAlbumArtist.Text, TxtGenres.Text, TxtThumbnail.Text,
            TxtPosition.Text, TxtDuration.Text);
        var json = JsonSerializer.Serialize(preset, new JsonSerializerOptions { WriteIndented = true });
        System.IO.File.WriteAllText(dlg.FileName, json);
        SetStatus(LocaleManager.Fmt("StatusPresetSaved",
            System.IO.Path.GetFileName(dlg.FileName)), true);
    }

    private void LoadPreset_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new Win32.OpenFileDialog
        {
            Title = LocaleManager.Get("DlgLoadPreset"),
            Filter = LocaleManager.Get("DlgPresetFilter")
        };
        if (dlg.ShowDialog() != true) return;

        try
        {
            var json = System.IO.File.ReadAllText(dlg.FileName);
            var preset = JsonSerializer.Deserialize<PresetData>(json);
            if (preset == null) return;

            TxtTitle.Text = preset.Title;
            TxtArtist.Text = preset.Artist;
            TxtAlbum.Text = preset.Album;
            TxtAlbumArtist.Text = preset.AlbumArtist;
            TxtGenres.Text = preset.Genres;
            TxtThumbnail.Text = preset.Thumbnail;
            TxtPosition.Text = preset.Position;
            TxtDuration.Text = preset.Duration;

            SetStatus(LocaleManager.Fmt("StatusPresetLoaded", preset.Title, preset.Artist), true);
        }
        catch (Exception ex)
        {
            SetStatus(LocaleManager.Fmt("StatusPresetFailed", ex.Message), false);
        }
    }

    // ═══ SMTC Callback ═══

    private void OnSmtcPositionChanged(TimeSpan position)
    {
        Dispatcher.Invoke(() =>
        {
            _suppressPositionUpdate = true;
            TxtPosition.Text = $"{position.Minutes}:{position.Seconds:D2}";
            _suppressPositionUpdate = false;
            UpdateProgressDisplay(position, _smtc!.Duration);
        });
    }

    // ═══ Input ═══

    private void OnInputChanged(object sender, TextChangedEventArgs e)
    {
        if (_smtc == null) return;
        if (_suppressPositionUpdate && sender == TxtPosition) return;
        if (sender == TxtPosition || sender == TxtDuration)
        {
            var (pos, dur) = ParseTimeline();
            UpdateProgressDisplay(pos, dur);
        }
    }

    // ═══ Helpers ═══

    private (TimeSpan pos, TimeSpan dur) ParseTimeline()
    {
        var pos = ParseTime(TxtPosition.Text) ?? TimeSpan.Zero;
        var dur = ParseTime(TxtDuration.Text) ?? TimeSpan.FromMinutes(3);
        if (dur <= TimeSpan.Zero) dur = TimeSpan.FromMinutes(3);
        if (pos > dur) pos = dur;
        return (pos, dur);
    }

    private static TimeSpan? ParseTime(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var parts = text.Trim().Split(':');
        if (parts.Length == 2 &&
            int.TryParse(parts[0], out var min) &&
            int.TryParse(parts[1], out var sec))
            return new TimeSpan(0, min, sec);
        if (int.TryParse(text.Trim(), out var totalSec))
            return TimeSpan.FromSeconds(totalSec);
        return null;
    }

    private static string FormatTime(TimeSpan t)
        => $"{(int)t.TotalMinutes}:{t.Seconds:D2}";

    private void UpdateProgressDisplay(TimeSpan pos, TimeSpan dur)
    {
        TxtTimeDisplay.Text = $"{FormatTime(pos)} / {FormatTime(dur)}";
        ProgressBar.Value = dur.TotalSeconds > 0
            ? pos.TotalSeconds / dur.TotalSeconds * 100 : 0;
    }

    private void SetStatus(string message, bool isSuccess)
    {
        TxtStatus.Text = message;
        TxtStatus.Foreground = isSuccess
            ? new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x2E, 0x7D, 0x32))
            : new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromRgb(0x66, 0x66, 0x80));
        SetTrayTooltip(message);
    }
}
