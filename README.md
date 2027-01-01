# Switch Cheat Manager (SwitchCheatManager)

[![release](https://img.shields.io/github/v/release/yiayiz/SwitchCheatManager?label=release)](https://github.com/yiayiz/SwitchCheatManager/releases) [![license](https://img.shields.io/github/license/yiayiz/SwitchCheatManager?label=license)](LICENSE) [![downloads](https://img.shields.io/github/downloads/yiayiz/SwitchCheatManager/total?label=downloads)](https://github.com/yiayiz/SwitchCheatManager/releases) ![platform](https://img.shields.io/badge/platform-Windows%20x64-blue) ![language](https://img.shields.io/badge/language-C%23%20%2F%20.NET%208-blue) [![code size](https://img.shields.io/github/languages/code-size/yiayiz/SwitchCheatManager?label=code%20size)](https://github.com/yiayiz/SwitchCheatManager) [![last commit](https://img.shields.io/github/last-commit/yiayiz/SwitchCheatManager?label=last%20commit)](https://github.com/yiayiz/SwitchCheatManager/commits/main)

**English** | [中文](README.zh-CN.md)

A Windows desktop tool for organizing and searching a Nintendo Switch cheat collection, and copying cheat files to an Atmosphere SD card with one click.

- Language / framework: C# / .NET 8 / WinForms
- Platform: Windows x64
- Distribution: self-contained single-file executable (no .NET runtime required, all covers embedded)
- License: [MIT](LICENSE)

## Screenshots

### Main window

![Main window](docs/screenshots/main.png)

### Game details

![Game details](docs/screenshots/game-dialog.png)

## Features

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

## Repository contents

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

## Usage

1. Place `Switch金手指管理器.exe` in the collection folder (next to `titles`, `cover-img`, and `meta.json`).
2. Insert the Switch SD card and select its drive in the top "TF 卡" dropdown; the tool automatically detects a card containing `atmosphere\contents`.
3. Search or filter by genre / collection, then click a game card to open its details.
4. Select a cheat pack and click "复制" (Copy) or "全部复制到 TF 卡" (Copy all to SD card).
5. Choose overwrite / skip / cancel when a file already exists.
6. Adding a new game: put its folder under `titles\<TitleID>\`, click "刷新" (Refresh), and it appears under "最新添加" (Recently added).
7. If a new game lacks a name or cover, click "补全新游戏资料" (Sync metadata) or wait for automatic completion.

## Data directory layout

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

## Copy rules

- Only `.txt` and `.lua` files from a cheat pack are copied
- Destination: `<SD card>:\atmosphere\contents\<TitleID>\cheats\`
- A leading `cheats\` segment in the source path is stripped; the remaining subdirectory structure is preserved
- Existing files in the destination are never deleted
- Existing files with the same name are overwritten or skipped according to the user's choice; "remember for this run" avoids repeated prompts

## Command-line arguments

Mainly for self-test and debugging:

```text
Switch金手指管理器.exe --selftest <baseDir> <cardRoot> <tid> <outFile>
Switch金手指管理器.exe --fill <baseDir> <outFile> [coverLimit]
Switch金手指管理器.exe --dialog <tid>
```

- `--selftest`: scans the data directory, copies all packs for the given TitleID to `<cardRoot>`, and writes the report to `<outFile>`
- `--fill`: fills missing names / genres / covers from the local `titledb.json` and writes the report to `<outFile>`; `coverLimit` 0 disables cover downloads, negative means unlimited
- `--dialog <tid>`: opens the details dialog for the given game on startup

## Build

Requires Windows + .NET 8 SDK.

```powershell
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish
```

The output is `publish\Switch金手指管理器.exe` (self-contained single file with all covers embedded, about 186 MB).

## Project structure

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

## Development helper scripts

`build_tdb.py` and `gen_meta.py` are data preparation scripts. They take command-line arguments and contain no personal paths:

```powershell
python build_tdb.py <US.en.json> <titledb.json>
python gen_meta.py <merged3.json> <meta.json>
```

## Version history

| Version | Notes | Download |
| --- | --- | --- |
| [v1.0.0](https://github.com/yiayiz/SwitchCheatManager/releases/tag/v1.0.0) (latest) | First release: card-based game list, search / filter / sort, copy cheat packs to the Atmosphere SD card, conflict handling, metadata sync, manual metadata editing, log panel | [SwitchCheatManager-v1.0.0-win-x64.zip](https://github.com/yiayiz/SwitchCheatManager/releases/download/v1.0.0/SwitchCheatManager-v1.0.0-win-x64.zip) (full package) · [SwitchCheatManager.exe](https://github.com/yiayiz/SwitchCheatManager/releases/download/v1.0.0/SwitchCheatManager.exe) (standalone exe) |

## Notes

- The first metadata sync downloads about 90 MB of `US.en.json` from GitHub, with a `ghproxy.net` mirror as fallback.
- Cover downloads during automatic metadata completion are synchronous; the UI may pause briefly when many unknown games are processed.
- Make sure the correct SD card drive is selected before copying; the tool never deletes existing files on the card.
- Whether cheats take effect also depends on the Atmosphere version, game version, matching cheat pack version, and whether cheat support is enabled.
- Covers in this repository are 256×256 compressed versions. Replace files in `cover-img` if you need the original 1024×1024 covers.
