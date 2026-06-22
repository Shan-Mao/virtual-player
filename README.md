# 🎵 Virtual Media Player — SMTC Injection Tool

向 Windows 系统投送自定义媒体信息，让第三方软件（Discord、OBS、任务栏媒体控件等）读取到你设定的播放内容。

## 截图

白色扁平界面，支持中英文切换，系统托盘驻留。

## 功能

- **自定义 SMTC 信息** — 自由填写标题、艺术家、专辑、风格、封面图
- **播放控制** — 播放 / 暂停 / 停止，时间轴进度模拟
- **系统托盘** — 最小化到托盘，右键菜单快捷控制
- **中英文切换** — 界面一键切换语言，默认中文
- **预设保存/加载** — JSON 格式保存常用配置
- **隐藏式滚动条** — 鼠标悬停时显示，默认融入背景

## 构建

```bash
# 要求 .NET 8 SDK
git clone <repo-url>
cd VirtualPlayer
dotnet publish -c Release -r win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -o ../VirtualPlayer-v1.0
```

输出在 `VirtualPlayer-v1.0\VirtualPlayer.exe`。

## 项目结构

```
virtual player/
├── .gitignore
├── README.md
├── VirtualPlayer/              # 源代码
│   ├── VirtualPlayer.csproj    # 项目文件
│   ├── App.xaml / .cs          # 应用入口
│   ├── MainWindow.xaml / .cs   # 主窗口 UI + 逻辑
│   ├── SmtcManager.cs          # SMTC 投送核心
│   ├── LocaleManager.cs        # 中英文双语管理
│   ├── AssemblyInfo.cs
│   └── Assets/                 # 图标资源
│       ├── icon.ico
│       └── icon.png
└── VirtualPlayer-v1.0/         # 构建输出（已忽略）
    └── VirtualPlayer.exe
```

## 使用

1. 填写歌曲信息（标题 / 艺术家 / 专辑 / 风格）
2. 点击 **推送** 按钮
3. 点击 **▶ 播放**
4. 按键盘音量键查看 Windows 媒体浮窗中的效果

Discord、OBS 等软件即可读取到你注入的播放内容。

## 技术

- C# / .NET 8 / WPF
- `Windows.Media.SystemMediaTransportControls`（通过 `MediaPlayer` 获取）
- 单文件自包含发布，无需安装运行时

## 许可

MIT
