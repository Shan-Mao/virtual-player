namespace VirtualPlayer;

/// <summary>
/// Simple string-localisation manager. Stores every UI label in two
/// languages and exposes the current set via a static indexer.
/// </summary>
public static class LocaleManager
{
    public enum Lang { EN, ZH }

    public static Lang Current { get; private set; } = Lang.ZH;

    public static event Action? LocaleChanged;

    // ── Dictionary ────────────────────────────────────────────
    private static readonly Dictionary<string, string[]> _strings = new()
    {
        ["WinTitle"]          = ["Virtual Media Player",    "虚拟媒体播放器"],
        ["Header"]            = ["Virtual Media Player",    "虚拟媒体播放器"],
        ["SectionMedia"]      = ["MEDIA INFO",              "媒体信息"],
        ["LblTitle"]          = ["Title",                   "标题"],
        ["LblArtist"]         = ["Artist",                  "艺术家"],
        ["LblAlbum"]          = ["Album",                   "专辑"],
        ["LblAlbumArtist"]    = ["Album Artist",            "专辑艺术家"],
        ["LblGenres"]         = ["Genres",                  "风格（逗号分隔）"],
        ["SectionThumb"]      = ["THUMBNAIL",               "封面图片"],
        ["BrowseBtn"]         = ["📂 Browse",               "📂 浏览"],
        ["SectionPlayback"]   = ["PLAYBACK",                "播放控制"],
        ["SectionTimeline"]   = ["TIMELINE",                "时间轴"],
        ["LblPosition"]       = ["Position (mm:ss)",        "位置（分:秒）"],
        ["LblDuration"]       = ["Duration (mm:ss)",        "时长（分:秒）"],
        ["BtnApply"]          = ["▶  APPLY TO SMTC",        "▶  推送到 SMTC"],
        ["BtnSave"]           = ["💾 Save Preset",          "💾 保存预设"],
        ["BtnLoad"]           = ["📂 Load Preset",          "📂 加载预设"],
        ["BtnClear"]          = ["🗑 Clear SMTC",           "🗑 清除 SMTC"],
        ["LblStatus"]         = ["Status: ",                "状态："],
        ["StatusReady"]       = ["Ready — enter content and press Apply",  "就绪 — 输入内容后点击推送"],
        ["StatusLoaded"]      = ["Loaded — SMTC initialized","已加载 — SMTC 已初始化"],
        ["StatusApplied"]     = ["Applied — {0} by {1}",    "已推送 — {0} by {1}"],
        ["StatusPlaying"]     = ["▶ Playing",               "▶ 播放中"],
        ["StatusPaused"]      = ["⏸ Paused",                "⏸ 已暂停"],
        ["StatusStopped"]     = ["⏹ Stopped",               "⏹ 已停止"],
        ["StatusPrev"]        = ["⏮ Previous — position reset", "⏮ 上一首 — 已重置"],
        ["StatusNext"]        = ["⏭ Next — position reset",     "⏭ 下一首 — 已重置"],
        ["StatusCleared"]     = ["SMTC cleared",            "SMTC 已清除"],
        ["StatusPresetSaved"] = ["Preset saved to {0}",     "预设已保存至 {0}"],
        ["StatusPresetLoaded"]= ["Preset loaded — {0} by {1}", "预设已加载 — {0} by {1}"],
        ["StatusPresetFailed"]= ["Failed to load preset: {0}", "预设加载失败：{0}"],
        ["DlgPresetFilter"]   = ["JSON Preset|*.json|All Files|*.*", "JSON 预设|*.json|所有文件|*.*"],
        ["DlgSavePreset"]     = ["Save Preset",             "保存预设"],
        ["DlgLoadPreset"]     = ["Load Preset",             "加载预设"],
        ["DlgImageTitle"]     = ["Select Album Art",        "选择专辑封面"],
        ["DlgImageFilter"]    = ["Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All Files|*.*",
                                 "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*"],
        ["TooltipPrev"]       = ["Previous",                "上一首"],
        ["TooltipPlay"]       = ["Play",                    "播放"],
        ["TooltipPause"]      = ["Pause",                   "暂停"],
        ["TooltipStop"]       = ["Stop",                    "停止"],
        ["TooltipNext"]       = ["Next",                    "下一首"],
        ["LangBtn"]           = ["中",                       "EN"],
        ["LangTooltip"]       = ["Switch to Chinese",       "切换为英文"],
        ["TrayShow"]          = ["Show",                    "显示主窗口"],
        ["TrayPlay"]          = ["Play",                    "播放"],
        ["TrayPause"]         = ["Pause",                   "暂停"],
        ["TrayStop"]          = ["Stop",                    "停止"],
        ["TrayExit"]          = ["Exit",                    "退出"],
        ["TrayTooltip"]       = ["Virtual Media Player",    "虚拟媒体播放器"],
        ["MinimizedToTray"]   = ["Minimized to tray",       "已最小化到托盘"],
    };

    // ── Public API ────────────────────────────────────────────
    public static string Get(string key)
    {
        if (_strings.TryGetValue(key, out var vals))
            return vals[(int)Current];
        return $"??{key}";
    }

    public static string Fmt(string key, params object[] args)
        => string.Format(Get(key), args);

    public static void Toggle()
    {
        Current = Current == Lang.EN ? Lang.ZH : Lang.EN;
        LocaleChanged?.Invoke();
    }
}
