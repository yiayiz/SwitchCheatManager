# Switch 金手指管理器（SwitchCheatManager）

[![release](https://img.shields.io/github/v/release/yiayiz/SwitchCheatManager?label=release)](https://github.com/yiayiz/SwitchCheatManager/releases) [![license](https://img.shields.io/github/license/yiayiz/SwitchCheatManager?label=license)](LICENSE) [![downloads](https://img.shields.io/github/downloads/yiayiz/SwitchCheatManager/total?label=downloads)](https://github.com/yiayiz/SwitchCheatManager/releases) ![platform](https://img.shields.io/badge/platform-Windows%20x64-blue) ![language](https://img.shields.io/badge/language-C%23%20%2F%20.NET%208-blue) [![code size](https://img.shields.io/github/languages/code-size/yiayiz/SwitchCheatManager?label=code%20size)](https://github.com/yiayiz/SwitchCheatManager) [![last commit](https://img.shields.io/github/last-commit/yiayiz/SwitchCheatManager?label=last%20commit)](https://github.com/yiayiz/SwitchCheatManager/commits/main)

**中文** | [English](README.md)

一个用于整理、检索 Switch 金手指合集，并把金手指文件一键复制到 Atmosphere（大气层）TF 卡的 Windows 桌面工具。

- 语言 / 框架：C# / .NET 8 / WinForms
- 平台：Windows x64
- 发布形式：自包含单文件 exe（无需安装 .NET 运行时，内置全部封面）
- 许可证：[MIT](LICENSE)

## 截图

### 主界面

![主界面](docs/screenshots/main.png)

### 游戏详情

![游戏详情](docs/screenshots/game-dialog.png)

## 功能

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

## 仓库内容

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

## 使用

1. 将 `Switch金手指管理器.exe` 放在金手指合集目录中（与 `titles`、`cover-img`、`meta.json` 同级）。
2. 插入 Switch TF 卡，在顶部“TF 卡”下拉框选择盘符；程序会自动识别带 `atmosphere\contents` 的卡。
3. 搜索或通过类型 / 合集标签筛选游戏，点击卡片打开详情。
4. 在详情中选择金手指包，点击“复制”或“全部复制到 TF 卡”。
5. 遇到同名文件时选择覆盖 / 跳过 / 取消。
6. 新游戏：把金手指文件夹放进 `titles\<TitleID>\` 后点击“刷新”，会出现在“最新添加”。
7. 新游戏缺少名称 / 封面时，点击“补全新游戏资料”或等待自动补全。

## 数据目录结构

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

## 复制规则

- 只复制金手指包中的 `.txt` 和 `.lua` 文件
- 目标路径：`<TF卡>:\atmosphere\contents\<TitleID>\cheats\`
- 源路径开头的 `cheats\` 会被去掉，保留其余子目录结构
- 不删除目标目录中已有的其他文件
- 同名文件按用户选择覆盖或跳过；勾选“本次运行都按这个选择”后，本次运行内不再重复询问

## 命令行参数

主要用于自检和调试：

```text
Switch金手指管理器.exe --selftest <baseDir> <cardRoot> <tid> <outFile>
Switch金手指管理器.exe --fill <baseDir> <outFile> [coverLimit]
Switch金手指管理器.exe --dialog <tid>
```

- `--selftest`：扫描数据目录，把指定 TitleID 的所有包复制到 `<cardRoot>`，结果写入 `<outFile>`
- `--fill`：使用本地 `titledb.json` 补全缺失的名称 / 分类 / 封面，结果写入 `<outFile>`；`coverLimit` 为 0 时不下载封面，负数表示不限制
- `--dialog <tid>`：启动后自动打开指定游戏的详情窗口

## 构建

需要 Windows + .NET 8 SDK。

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

发布产物为 `publish\Switch金手指管理器.exe`（自包含单文件，内置全部封面，约 186 MB）。

## 项目结构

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

## 开发辅助脚本

`build_tdb.py` 和 `gen_meta.py` 是数据整理脚本，已改为命令行参数，不包含任何个人路径：

```powershell
python build_tdb.py <US.en.json> <titledb.json>
python gen_meta.py <merged3.json> <meta.json>
```

## 版本历史

| 版本 | 说明 | 下载 |
| --- | --- | --- |
| [v1.0.0](https://github.com/yiayiz/SwitchCheatManager/releases/tag/v1.0.0)（最新） | 首个版本：卡片式游戏列表、搜索 / 筛选 / 排序、金手指包复制到 Atmosphere TF 卡、冲突处理、资料补全、手动编辑资料、日志面板 | [SwitchCheatManager-v1.0.0-win-x64.zip](https://github.com/yiayiz/SwitchCheatManager/releases/download/v1.0.0/SwitchCheatManager-v1.0.0-win-x64.zip)（完整包）· [SwitchCheatManager.exe](https://github.com/yiayiz/SwitchCheatManager/releases/download/v1.0.0/SwitchCheatManager.exe)（独立 exe） |

## 注意事项

- 首次“补全新游戏资料”需要下载约 90 MB 的 `US.en.json`，默认从 GitHub 获取，失败时会尝试 `ghproxy.net` 镜像。
- 自动补全封面是同步下载，未知游戏较多时界面可能短暂卡顿。
- 复制前请确认已选择正确的 TF 卡盘符；程序不会删除卡上已有文件。
- 金手指是否生效还取决于大气层版本、游戏版本与金手指包版本是否匹配，以及 cheat 功能是否开启。
- 仓库中的封面为 256×256 压缩版；如需原始 1024×1024 高清封面，可自行替换 `cover-img` 中的文件。
