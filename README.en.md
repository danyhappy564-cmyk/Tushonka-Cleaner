<p align="center">
  <a href="README.md"><img alt="한국어" src="https://img.shields.io/badge/%ED%95%9C%EA%B5%AD%EC%96%B4-%ED%95%9C%EA%B5%AD%EC%96%B4%EB%A1%9C%20%EB%B3%B4%EA%B8%B0-6e7681?style=for-the-badge"></a>
  <a href="README.en.md"><img alt="English (this page)" src="https://img.shields.io/badge/English-This%20page-1f6feb?style=for-the-badge"></a>
</p>

<p align="center">
  <a href="https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/?lang=en"><img src="site/img/og-en.jpg" alt="Tushonka Cleaner project site" width="820"></a>
</p>

<h2 align="center">📖 <a href="https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/?lang=en">Everything is explained on the project site →</a></h2>
<p align="center">Per-map performance · how to read the top-left window · feature audit · install and cautions, with GIFs, on one page.</p>

<p align="center">
  <a href="https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/?lang=en"><img alt="Open the project site" src="https://img.shields.io/badge/Project%20site-Open-913e27?style=for-the-badge"></a>
  <a href="https://github.com/danyhappy564-cmyk/Tushonka-Cleaner/releases/latest"><img alt="Download the latest release" src="https://img.shields.io/badge/Latest%20release-Download-2ea043?style=for-the-badge&logo=github&logoColor=white"></a>
</p>

---

### ⚠️ IMPORTANT NOTICE / DISCLAIMER

- **Original Author:** CactusPie
  - **Original Repository:** SPT-RamCleanerInterval
  - **Original Link:** https://github.com/CactusPie/SPT-RamCleanerInterval
  - **License:** GPL-3.0
- **Original Author:** matsix
  - **Original Repository:** SPTVRAMCleaner
  - **Original Link:** https://github.com/matsixx/SPTVRAMCleaner
  - **License:** GPL-3.0
- **Original Author:** EchoStarz
  - **Original Repository:** CompoundingPerf
  - **Original Link:** https://forge.sp-tarkov.com/mod/2415/compoundingperf
  - **License:** MIT
- **License of This Build:** GPL-3.0. See [NOTICE.md](NOTICE.md) and [LICENSE](LICENSE).
- **This Port By:** R_F (danyhappy564-cmyk) — unofficial, AI-assisted port. Not affiliated with or endorsed by the original authors.

1. **Reflection & Take-Downs:** I deeply reflect on the ECOT incident. As an AI-assisted "vibe coder," I will immediately delete files if the original authors ask.
2. **No Re-Distribution:** These ported builds are unverified, temporary fixes. Please do NOT re-upload or share them anywhere else.
3. **Do Not Pester Original Authors:** Never report bugs or pester original modders regarding issues from my unofficial ports.
4. **Full Credit & Respect:** I will always credit original creators on GitHub and prioritize their decisions above all else.
5. **Support Original Creators:** Instead of using my ports, please visit the original authors' Forge pages to leave kind words or tips.

---

## Changelog

The full changelog (29 entries) is in the [`changelog/`](changelog/) folder, 10 per file (higher number = newer, latest: [`CHANGELOG-003.md`](changelog/CHANGELOG-003.md)). Per-release summaries: [Releases](../../releases).

## Features

For SPT 5.0 (5.0.0) only. When the game slows down, stutters or crashes, this mod **shows you why**.

- **Live view**: FPS and stutters, game, mod and graphics-card memory, SPT server health, and how much room is left before a crash, on one page. Game memory and mod memory are measured separately.
- **Find the cause**: what caused each stutter (memory cleanup, bot spawns, waiting for the server, a mod), the cost of each mod (ms per frame) and the memory it creates, and a ranking of the mods suspected of piling up memory raid after raid.
- **History**: a report after every raid. The moment you changed a setting is marked with a vertical line in the charts.
- **Cleanup**: unloads unused textures, models and memory when you return to the menu, and warns when memory runs low. It also lets go of old raid data that the game keeps after every raid, so memory piles up less over several raids. The game cleans memory by itself during raids, so automatic cleanup is off by default.
- **Server response compression**: spends less time compressing large responses. The item list went from 262 ms to 176 ms and became 16% larger (measured on one PC).
- **Hide grass**: stops drawing grass in raids. Off by default, and you can switch it during a raid.
- **Lighter drawing**: does less work per frame without changing the picture. On by default, and each part can be turned off.
  - Lighter glow: draws the blurred pictures behind the glow effect at a smaller size.
  - Group objects by material: draws objects grouped by material instead of sorting them by distance.
  - Switch off unlit lights: turns off far lights that no longer light anything, and turns them back on as you get closer.

  On one PC (RTX 4080, 2560×1440) with no frame limit, the time per frame went down by about 13% on Streets and 5% on Interchange. It varies by spot and PC. If you already reach your frame limit, the number stays the same.

There are five memory modes: Everyday, Quick view, Deep analysis, Leak tracking and Off. Switch between them in game with Ctrl+F9.

### Settings of other performance mods

If you **install** SPT EngineFixes by ODT, or FuckTheseFX or FuckTheseOptics by darkarchon, its settings show up in its tab on the admin page, where you can change them. A mod you have not installed only shows "Not installed" and a link to its author's page. None of their code or files are included here. Get them from their authors' pages. Mods without a 5.0 version can be used once one is released.

When a mod that does the same job as Lighter drawing is loaded, only the overlapping part turns itself off and leaves the work to that mod: all three parts for EngineFixes, the glow for FuckTheseFX, and the lights for FuckThisCulling.

### Changes from 1.x

- All EngineFixes and FuckThis series code that 1.x included is gone. Install the originals if you need those features.
- The graphics features that change the picture, such as hiding small decorations and changing object distance, are gone. Only hiding grass remains. Lighter drawing in 2.1.0 is new.
- The memory mode "Automatic cleanup" is now called "Everyday".

The same admin page opens with the game closed, and you can change settings there too.

The [memory](docs/ram-cleaner.md) and [server](docs/server-optimizations.md) documents are records from 1.x.

## Build and tests

Requires the .NET 10 SDK and game reference assemblies. Builds never deploy to the game folder.

```powershell
dotnet build Tushonka.Cleaner.sln -c Release -p:DeployPlugin=false -p:SkipDeploy=true
dotnet test tests/Tushonka.Cleaner.Tests/Tushonka.Cleaner.Tests.csproj -c Release -p:SkipPackage=true -p:DeployPlugin=false -p:SkipDeploy=true
```

Use `-p:SptRoot="path"` to override the game directory. Release builds are configured to create `release/Tushonka-Cleaner-2.1.0.zip` containing the files below.

```text
BepInEx/plugins/Tushonka-Cleaner/Tushonka.Cleaner.dll
SPT_Runtime/user/mods/Tushonka-Cleaner/Tushonka.Cleaner.Server.dll
SPT_Runtime/user/mods/Tushonka-Cleaner/config.default.json
LICENSE
NOTICE.md
```

Client configuration: `BepInEx/config/com.zzap.tushonka.cleaner.cfg`. Live web page: `http://127.0.0.1:6977/`. With the game closed, the same page opens at the SPT server's `/tushonka-cleaner/`.

