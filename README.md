# Switch 金手指管理器（SwitchCheatManager）

**语言 / Language：** [中文](#zh) · [English](#en)

<a id="top"></a>

## 截图 / Screenshots

### 主界面 / Main window

![主界面 / Main window](docs/screenshots/main.png)

### 游戏详情 / Game details

![游戏详情 / Game details](docs/screenshots/game-dialog.png)

<a id="zh"></a>
## 中文说明

一个用于整理、检索 Switch 金手指合集，并把金手指文件一键复制到 Atmosphere（大气层）TF 卡的 Windows 桌面工具。

- 语言 / 框架：C# / .NET 8 / WinForms
- 平台：Windows x64
- 发布形式：自包含单文件 exe（无需安装 .NET 运行时，内置全部封面）
- 许可证：[MIT](LICENSE)

### 功能

- 自动扫描 `titles` 目录，按 TitleID 聚合多个来源、多个版本的金手指包
- 卡片式游戏列表：封面、中文名 / 英文名、类型、包数、金手指条数、版本、来源、NEW 标记
- 搜索：中文名、英文名、TitleID、类型、版本、来源、包目录名（空格分隔多关键词，AND 匹配）
- 筛选：游戏类型、合集来源、最新添加、多包游戏
- 排序：游戏名、包数、金手指条数、最新添加
- 游戏详情：查看所有金手指包，打开包目录，复制单个包或全部复制到 TF 卡
- 冲突处理：目标已有同名文件时可选覆盖 / 跳过 / 取消，并可勾选“本次运行都按这个选择”
- 自动识别 Switch TF 卡：检测带 `atmosphere\contents` 的盘符
- 资料补全：从 `blawar/titledb` 下载游戏资料库并缓存，自动补英文名、类型和封面
- 手动编辑游戏资料，保存到 `meta.json`
- 运行日志面板，可收起 / 展开 / 清空
- 高 DPI 适配（PerMonitorV2，界面尺寸按 DPI 缩放）

### 仓库内容

本仓库包含完整可用的数据与资源：

- 源码与项目文件
- `titles/`：完整的金手指合集（9464 个文件）
- `cover-img/`：全部 2168 张游戏封面（统一压缩为 256×256 JPEG，便于 GitHub 存储，程序显示尺寸足够）
- 编译好的 exe 也内置了这 2168 张封面：优先读取外部 `cover-img`，外部文件不存在时自动使用内置封面
- `meta.json`：游戏名称 / 类型 / 封面索引
- `titledb.json`：离线游戏资料库缓存
- `state.json`：首次出现时间记录
- `封面图片对照表.csv`：封面与游戏对应关系表
- `使用说明.txt`：程序内“使用说明”按钮会优先打开它
- `Switch金手指总目录.html`：浏览器版总目录（只读浏览用）

> 编译好的 exe 超过 GitHub 普通文件 100 MB 限制，放在 Releases 中；Release 同时提供完整可运行包（exe + 数据 + 封面）。Release 中的独立 exe 资产名为 `SwitchCheatManager.exe`（内容与 `Switch金手指管理器.exe` 相同；GitHub 会过滤非 ASCII 资产名），完整包 zip 内保留中文文件名。

### 使用

1. 将 `Switch金手指管理器.exe` 放在金手指合集目录中（与 `titles`、`cover-img`、`meta.json` 同级）。
2. 插入 Switch TF 卡，在顶部“TF 卡”下拉框选择盘符；程序会自动识别带 `atmosphere\contents` 的卡。
3. 搜索或通过类型 / 合集标签筛选游戏，点击卡片打开详情。
4. 在详情中选择金手指包，点击“复制”或“全部复制到 TF 卡”。
5. 遇到同名文件时选择覆盖 / 跳过 / 取消。
6. 新游戏：把金手指文件夹放进 `titles\<TitleID>\` 后点击“刷新”，会出现在“最新添加”。
7. 新游戏缺少名称 / 封面时，点击“补全新游戏资料”或等待自动补全。

### 数据目录结构

程序会在以下位置寻找包含 `titles` 子目录的数据目录：

1. 启动参数传入的 hint（命令行自检时使用）
2. exe 所在目录
3. exe 同目录下的 `金手指合集` 子目录

典型结构：

```text
金手指合集/
├─ titles/
│  └─ <TitleID>/
│     ├─ <合集来源>/
│     │  └─ <金手指包>/
│     │     ├─ cheats/*.txt
│     │     └─ *.lua
│     └─ ...（也兼容直接放在 titles\<TitleID>\ 下的 txt）
├─ cover-img/
│  └─ <TitleID>.jpg
├─ meta.json
├─ state.json
├─ titledb.json
└─ 封面图片对照表.csv
```

- `meta.json`：游戏资料索引，格式 `{ "build": "...", "games": { "<TitleID>": { "zh": "...", "en": "...", "c": "...", "i": "..." } } }`
- `state.json`：记录每个 TitleID 首次出现时间，用于“最新添加”
- `titledb.json`：本地游戏资料缓存，格式 `{ "<TitleID>": ["名称", "封面地址", "类型"] }`
- `封面图片对照表.csv`：每次扫描后自动生成，方便在 Excel 中查询封面与游戏对应关系

### 复制规则

- 只复制金手指包中的 `.txt` 和 `.lua` 文件
- 目标路径：`<TF卡>:\atmosphere\contents\<TitleID>\cheats\`
- 源路径开头的 `cheats\` 会被去掉，保留其余子目录结构
- 不删除目标目录中已有的其他文件
- 同名文件按用户选择覆盖或跳过；勾选“本次运行都按这个选择”后，本次运行内不再重复询问

### 命令行参数

主要用于自检和调试：

```text
Switch金手指管理器.exe --selftest <baseDir> <cardRoot> <tid> <outFile>
Switch金手指管理器.exe --fill <baseDir> <outFile> [coverLimit]
Switch金手指管理器.exe --dialog <tid>
```

- `--selftest`：扫描数据目录，把指定 TitleID 的所有包复制到 `<cardRoot>`，结果写入 `<outFile>`
- `--fill`：使用本地 `titledb.json` 补全缺失的名称 / 分类 / 封面，结果写入 `<outFile>`；`coverLimit` 为 0 时不下载封面，负数表示不限制
- `--dialog <tid>`：启动后自动打开指定游戏的详情窗口

### 构建

需要 Windows + .NET 8 SDK。

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

发布产物为 `publish\Switch金手指管理器.exe`（自包含单文件，内置全部封面，约 186 MB）。

### 项目结构

| 文件 | 作用 |
|---|---|
| `SwitchCheatManager.csproj` | 项目配置（.NET 8 WinForms，x64，程序集名 `Switch金手指管理器`） |
| `Program.cs` | 入口，处理 `--selftest` / `--fill` / `--dialog` 参数 |
| `MainForm.cs` | 主窗口：工具栏、筛选标签、日志、复制 / 编辑 / 同步入口 |
| `GameListView.cs` | 自绘卡片网格：封面、名称、标签、滚动、悬停 / 选中 |
| `GameDialog.cs` | 游戏详情弹窗、金手指包行、编辑资料弹窗 |
| `Repository.cs` | 扫描 `titles`、读写 `meta.json` / `state.json`、统计条数、生成 CSV |
| `CopyCore.cs` | 复制逻辑、路径规范化、冲突提示框 |
| `TdbSync.cs` | 下载 / 缓存 titledb、补全名称 / 分类 / 封面 |
| `Models.cs` | `Game`、`Pack` 数据模型 |
| `Theme.cs` | 颜色、字体、DPI 缩放、圆角绘制工具 |
| `SelfTest.cs` | 命令行自检实现 |
| `app.manifest` | 应用清单 |
| `build_tdb.py` | 开发辅助：从 `US.en.json` 生成 `titledb.json` |
| `gen_meta.py` | 开发辅助：从 `merged3.json` 生成 `meta.json` |

### 开发辅助脚本

`build_tdb.py` 和 `gen_meta.py` 是数据整理脚本，已改为命令行参数，不包含任何个人路径：

```powershell
python build_tdb.py <US.en.json> <titledb.json>
python gen_meta.py <merged3.json> <meta.json>
```

### 注意事项

- 首次“补全新游戏资料”需要下载约 90 MB 的 `US.en.json`，默认从 GitHub 获取，失败时会尝试 `ghproxy.net` 镜像。
- 自动补全封面是同步下载，未知游戏较多时界面可能短暂卡顿。
- 复制前请确认已选择正确的 TF 卡盘符；程序不会删除卡上已有文件。
- 金手指是否生效还取决于大气层版本、游戏版本与金手指包版本是否匹配，以及 cheat 功能是否开启。
- 仓库中的封面为 256×256 压缩版；如需原始 1024×1024 高清封面，可自行替换 `cover-img` 中的文件。

[↑ 返回顶部](#top)

<a id="en"></a>
## English

A Windows desktop tool for organizing and searching a Nintendo Switch cheat collection, and copying cheat files to an Atmosphere SD card with one click.

- Language / framework: C# / .NET 8 / WinForms
- Platform: Windows x64
- Distribution: self-contained single-file executable (no .NET runtime required, all covers embedded)
- License: [MIT](LICENSE)

### Features

- Scans the `titles` directory and groups cheat packs by TitleID across multiple sources and versions
- Card-based game list with cover, Chinese / English name, genre, pack count, cheat count, version, source, and NEW badge
- Search by Chinese name, English name, TitleID, genre, version, source, or pack folder name (space-separated terms, AND matching)
- Filters: genre, collection source, recently added, multi-pack games
- Sorting: game name, pack count, cheat count, recently added
- Game details: view all cheat packs, open a pack folder, copy one pack or all packs to the SD card
- Conflict handling: overwrite / skip / cancel when a file already exists, with an option to remember the choice for the current run
- Automatic Switch SD card detection: looks for a drive containing `atmosphere\contents`
- Metadata sync: downloads and caches the `blawar/titledb` database, then fills in English names, genres, and covers
- Manual metadata editing, saved to `meta.json`
- Collapsible run log panel
- High-DPI support (PerMonitorV2, UI dimensions scale with DPI)

### Repository contents

This repository includes the complete data and assets:

- Source code and project files
- `titles/`: the full cheat collection (9,464 files)
- `cover-img/`: all 2,168 game covers (resized to 256×256 JPEG for reasonable GitHub storage; sufficient for the UI)
- The compiled exe also embeds all 2,168 covers: external `cover-img` files are preferred, and embedded covers are used as a fallback
- `meta.json`: game name / genre / cover index
- `titledb.json`: offline game database cache
- `state.json`: first-seen timestamps
- `封面图片对照表.csv`: cover-to-game mapping table
- `使用说明.txt`: the in-app Help button opens this file first
- `Switch金手指总目录.html`: browser-based catalog (read-only browsing)

> The compiled executable exceeds GitHub's 100 MB regular file limit, so it is attached to Releases. The Release also provides a complete ready-to-run package (exe + data + covers). The standalone Release asset is named `SwitchCheatManager.exe` (same binary as `Switch金手指管理器.exe`; GitHub filters non-ASCII asset names), while the zip keeps the original Chinese filename.

### Usage

1. Place `Switch金手指管理器.exe` in the collection folder (next to `titles`, `cover-img`, and `meta.json`).
2. Insert the Switch SD card and select its drive in the top "TF 卡" dropdown; the tool automatically detects a card containing `atmosphere\contents`.
3. Search or filter by genre / collection, then click a game card to open its details.
4. Select a cheat pack and click "复制" (Copy) or "全部复制到 TF 卡" (Copy all to SD card).
5. Choose overwrite / skip / cancel when a file already exists.
6. Adding a new game: put its folder under `titles\<TitleID>\`, click "刷新" (Refresh), and it appears under "最新添加" (Recently added).
7. If a new game lacks a name or cover, click "补全新游戏资料" (Sync metadata) or wait for automatic completion.

### Data directory layout

The tool looks for a data directory containing a `titles` subfolder in this order:

1. The hint passed on the command line (used by self-test)
2. The directory containing the executable
3. A `金手指合集` subfolder next to the executable

Typical layout:

```text
金手指合集/
├─ titles/
│  └─ <TitleID>/
│     ├─ <collection source>/
│     │  └─ <cheat pack>/
│     │     ├─ cheats/*.txt
│     │     └─ *.lua
│     └─ ... (txt files directly under titles\<TitleID>\ are also supported)
├─ cover-img/
│  └─ <TitleID>.jpg
├─ meta.json
├─ state.json
├─ titledb.json
└─ 封面图片对照表.csv
```

- `meta.json`: game metadata index, format `{ "build": "...", "games": { "<TitleID>": { "zh": "...", "en": "...", "c": "...", "i": "..." } } }`
- `state.json`: first-seen timestamp for each TitleID, used by "Recently added"
- `titledb.json`: local game database cache, format `{ "<TitleID>": ["name", "cover URL", "genre"] }`
- `封面图片对照表.csv`: generated after each scan, useful for looking up cover-to-game mappings in Excel

### Copy rules

- Only `.txt` and `.lua` files from a cheat pack are copied
- Destination: `<SD card>:\atmosphere\contents\<TitleID>\cheats\`
- A leading `cheats\` segment in the source path is stripped; the remaining subdirectory structure is preserved
- Existing files in the destination are never deleted
- Existing files with the same name are overwritten or skipped according to the user's choice; "remember for this run" avoids repeated prompts

### Command-line arguments

Mainly for self-test and debugging:

```text
Switch金手指管理器.exe --selftest <baseDir> <cardRoot> <tid> <outFile>
Switch金手指管理器.exe --fill <baseDir> <outFile> [coverLimit]
Switch金手指管理器.exe --dialog <tid>
```

- `--selftest`: scans the data directory, copies all packs for the given TitleID to `<cardRoot>`, and writes the report to `<outFile>`
- `--fill`: fills missing names / genres / covers from the local `titledb.json` and writes the report to `<outFile>`; `coverLimit` 0 disables cover downloads, negative means unlimited
- `--dialog <tid>`: opens the details dialog for the given game on startup

### Build

Requires Windows + .NET 8 SDK.

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

The output is `publish\Switch金手指管理器.exe` (self-contained single file with all covers embedded, about 186 MB).

### Project structure

| File | Purpose |
|---|---|
| `SwitchCheatManager.csproj` | Project configuration (.NET 8 WinForms, x64, assembly name `Switch金手指管理器`) |
| `Program.cs` | Entry point; handles `--selftest` / `--fill` / `--dialog` |
| `MainForm.cs` | Main window: toolbar, filter chips, log, copy / edit / sync actions |
| `GameListView.cs` | Custom-drawn card grid: covers, names, badges, scrolling, hover / selection |
| `GameDialog.cs` | Game details dialog, pack rows, metadata editor |
| `Repository.cs` | Scans `titles`, reads / writes `meta.json` / `state.json`, counts cheats, generates CSV |
| `CopyCore.cs` | Copy logic, path normalization, conflict dialog |
| `TdbSync.cs` | Downloads / caches titledb, fills names / genres / covers |
| `Models.cs` | `Game` and `Pack` data models |
| `Theme.cs` | Colors, fonts, DPI scaling, rounded drawing helpers |
| `SelfTest.cs` | Command-line self-test implementation |
| `app.manifest` | Application manifest |
| `build_tdb.py` | Dev helper: builds `titledb.json` from `US.en.json` |
| `gen_meta.py` | Dev helper: builds `meta.json` from `merged3.json` |

### Development helper scripts

`build_tdb.py` and `gen_meta.py` are data preparation scripts. They take command-line arguments and contain no personal paths:

```powershell
python build_tdb.py <US.en.json> <titledb.json>
python gen_meta.py <merged3.json> <meta.json>
```

### Notes

- The first metadata sync downloads about 90 MB of `US.en.json` from GitHub, with a `ghproxy.net` mirror as fallback.
- Cover downloads during automatic metadata completion are synchronous; the UI may pause briefly when many unknown games are processed.
- Make sure the correct SD card drive is selected before copying; the tool never deletes existing files on the card.
- Whether cheats take effect also depends on the Atmosphere version, game version, matching cheat pack version, and whether cheat support is enabled.
- Covers in this repository are 256×256 compressed versions. Replace files in `cover-img` if you need the original 1024×1024 covers.

[↑ Back to top](#top)
