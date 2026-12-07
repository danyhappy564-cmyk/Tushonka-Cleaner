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
- **Idea Source:** Tyrian (Xenoxia8953)
  - **Original Repository:** Tyrian-DeClutterer
  - **Original Link:** https://github.com/Xenoxia8953/Tyrian-DeClutterer
  - **Note:** The idea of hiding small decorations came from this mod. No code was used.
- **Original Author:** darkarchon (rootdarkarchon)
  - **Original Repository:** FuckThesePhysics, FuckThisLoadingScreen, FuckTheseFX, FuckTheseOptics
  - **Original Link:** https://github.com/rootdarkarchon
  - **License:** MIT (included with permission, 1.2.0)
- **Original Author:** ODT (odt1)
  - **Original Repository:** SPT-EngineFixes 0.26.0
  - **Original Link:** https://github.com/odt1/SPT-EngineFixes
  - **License:** MIT (1.3.0)
  - **Note:** As its README says, many of its ideas started from morphox's Smoothie (https://sp-mod.com/mod/3132/smoothie).
- **License of This Build:** GPL-3.0. See [NOTICE.md](NOTICE.md) and [LICENSE](LICENSE).
- **This Port By:** R_F (danyhappy564-cmyk) — unofficial, AI-assisted port. Not affiliated with or endorsed by the original authors.

1. **Reflection & Take-Downs:** I deeply reflect on the ECOT incident. As an AI-assisted "vibe coder," I will immediately delete files if the original authors ask.
2. **No Re-Distribution:** These ported builds are unverified, temporary fixes. Please do NOT re-upload or share them anywhere else.
3. **Do Not Pester Original Authors:** Never report bugs or pester original modders regarding issues from my unofficial ports.
4. **Full Credit & Respect:** I will always credit original creators on GitHub and prioritize their decisions above all else.
5. **Support Original Creators:** Instead of using my ports, please visit the original authors' Forge pages to leave kind words or tips.

---

## Changelog

The full changelog (19 entries) is in the [`changelog/`](changelog/) folder, 10 per file (higher number = newer, latest: [`CHANGELOG-002.md`](changelog/CHANGELOG-002.md)). Per-release summaries: [Releases](../../releases).

## Features

- Preserves the five RAM cleaner modes, custom settings, web pages, reports and diagnostics.
- From CompoundingPerf only the features with a measured or confirmed effect remain: S9 (response compression), S12 (bot gear bug fix) and C1 (pause hidden menu videos). Since 1.2.0, C2 (landed airdrop physics) uses darkarchon's FuckThesePhysics code. 1.1.0 removed what had no effect or carried risk; per-feature numbers are at the top of the two documents below.
- Old mods (RAM Cleaner, CompoundingPerf, DeClutter) are moved to `Tushonka-Cleaner-OldMods` in the game folder when the server starts. Nothing is deleted, so you can restore them. Overlapping features stay off on that first run, so restart the server once. Matching legacy RAM configuration sections and keys are imported once when the new cfg does not exist.
- **Do not use this mod together with Smoothie.** Both change the same game systems, which can cause overlapping effects or errors. If both are installed, a warning appears in the server console and on the menu screen, and none of the 1.3.0 E1-E7 features turn on. Smoothie files are left untouched.
- The graphics feature hides small decorations that do not affect play and adjusts graphics values. It is off by default and has no recommended level. Hide more clutter is the level that raises FPS by a large amount. It was written from scratch without other mods' code; the supporting material is in `tests/SceneCleanup/`.

- **darkarchon's (rootdarkarchon) FuckThis series is included with his permission (1.2.0).** Huge, heartfelt thanks to him. His code, built from his own measurements, is brought over unchanged.
  - FuckThesePhysics 1.3.0: landed airdrops, parked BTRs and planted tripwires no longer keep the whole map's physics running; skipped head collision for disabled colliders; 50 Hz first-person weapon motion interpolation (F12 section 10, C2).
  - FuckThisLoadingScreen 1.1.1: raid loading improvements and texture streaming fixes (sections 11 and 12).
  - Only the performance part of FuckTheseFX 1.11.0: Streets glass culling fix, auto exposure / distant shadow / bloom input resolution, skipping screen effects that change nothing (section 13). The distant shadow fix is a quality fix (0-6% FPS when on depending on the map, measured for 1.3.0), so it is off by default. Features that change image quality are not included. Bloom input scaling and effect skipping turn off while Hollywood FX/Graphics is installed. The distant shadow fix turns off while TraceSix is installed (TraceSix uses the full-size distant shadow mask). Features turned off this way have their F12 and web switches locked with the reason shown.
  - From FuckTheseOptics 0.4.3, only turning off a leftover scope camera (section 13). Since 1.2.1 it pauses while PiP-Disabler is on (that mod manages the scope camera itself; running both made the scope view fail to follow when turning).
  - **You can keep the original mods installed.** When an original is installed it handles the overlapping features, Tushonka does not install them at all and locks their F12 and web switches. FuckThisCulling and FuckThisJIT can be used alongside too. If you turn on FuckThisCulling's native CullingManager state mirror or its timing/logging options, Tushonka's "Speed up visibility and light range checks" steps aside automatically while they are on.
  - **Other graphics mods work alongside.** The code of Amands's Graphics, CloudSix, FogSix, POMSix, AOSix, ReflectSix, TraceSix and Project Refresh was checked. The only overlap is TraceSix with the distant shadow fix, so only that feature turns off. Streets glass culling also recognises the window shader Project Refresh swaps in. The **Other mods detected** box in the web settings (Quick setup, Server and Graphics tabs) lists the installed originals and graphics mods and which features they turn off or take over.
- **ODT's (odt1) SPT-EngineFixes is included (since 1.3.0, updated to 0.26.0 in 1.3.1, MIT).** The original code is brought over with only the namespace changed, and the native DLL is rebuilt from the unchanged original C code. It lives in the E1-E7 sections of F12 and the web page (sections 20-26).
  - E1 engine core (native), E2 visibility, lighting and shadows, E3 graphics and raid bug fixes, E4 physics and movement, E5 memory and stutter, E6 menu, stash and traders, E7 troubleshooting.
  - The 8 settings that touch the engine or the whole map were measured one by one. 6 of them made no map more than 1% slower and showed no errors or stalls in a 42-minute automated bot raid, so they are on by default. **Cap raid physics simulation at 60 Hz** passed the checks, but its gain stayed within measurement noise, so it is off by default as in the original (you can try it above 90 FPS). Only **Keep GC paused during raids** depends on how much RAM you have, so it stays **(experimental)** and off. Everything else follows the original defaults.
  - **You can keep the original EngineFixes installed.** When it is installed, no E feature is installed here; the original handles them and the F12 and web switches are locked. Where the original has the same work switched on (airdrop physics, disabled colliders, texture streaming, idle distant shadows, effect skipping), the matching older Tushonka feature steps aside too, so nothing is patched twice.
  - Where Tushonka already has the same feature (menu video pause, airdrop physics, disabled colliders, idle distant shadows, effect skipping, GC handling and so on), the existing Tushonka feature handles it and the E switch is locked.
  - **From 1.3.1, texture streaming is handled by E3 (the original EngineFixes code) and Tushonka's L2 texture streaming stays off.** Turn E3 "Use EngineFixes texture streaming" OFF to let L2 handle it as in 1.3.0 (restart the game). Either way it only does something with MIP Streaming ON in the game graphics settings.
  - When another mod patches the same game code, only that part turns off: tarkin's Ladders → vaulting scan fix, Bright Lasers → the laser part. With Manimal Icebreaker installed, the finer collision grid only steps aside on the Icebreaker map (that mod lays out its own grid there) and stays on everywhere else. The reason is shown next to the F12 and web switches and in the **Other mods detected** box.
- Since 1.3.0 distant objects keep their original distance (100%) at every level. The 1.2.x values (85% and 67%) made props such as barrels vanish or look blocky without a scope, so they were reverted. You can lower it yourself to 50-100% in the web advanced settings; **85% is the suggested value**: on Customs, Streets and Woods nothing looked different down to 80%, while at 67% a barrel about 15 m away switched to a blocky model. The frame-rate gain is about 0-4% depending on the map.
- Since 1.2.0 the Hide more clutter level no longer changes the shadow cascade count, after reports of a shadow boundary ring around the player.

The web settings page looks the same with the game closed and open, and settings can be changed with the game closed.

Archived feature descriptions: [memory](docs/ram-cleaner.md), [server](docs/server-optimizations.md). Their legacy installation and build paths do not apply to this package.

## Measured results

Per-map FPS tables, GIFs, comparison images and the per-feature audit are on the [project site](https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/?lang=en). Graphics come down to taste, so there is no recommended level. Compare on the site, then choose.

## Build and tests

Requires the .NET 10 SDK and game reference assemblies. Builds never deploy to the game folder.

```powershell
dotnet build Tushonka.Cleaner.sln -c Release -p:DeployPlugin=false -p:SkipDeploy=true
dotnet test tests/Tushonka.Cleaner.Tests/Tushonka.Cleaner.Tests.csproj -c Release -p:SkipPackage=true -p:DeployPlugin=false -p:SkipDeploy=true
```

Use `-p:SptRoot="path"` to override the game directory. Release builds are configured to create `release/Tushonka-Cleaner-1.3.0.zip` containing the files below. To rebuild the native DLL use `native/EngineFixes/build.ps1` (needs zig).

```text
BepInEx/plugins/Tushonka-Cleaner/Tushonka.Cleaner.dll
BepInEx/plugins/Tushonka-Cleaner/EngineFixesNative.dll
BepInEx/plugins/Tushonka-Cleaner/AssetsTools.NET.dll
BepInEx/plugins/Tushonka-Cleaner/AssetsTools.NET-LICENSE.txt
BepInEx/plugins/Tushonka-Cleaner/Assets/distantshadows
BepInEx/plugins/Tushonka-Cleaner/scene-rules.json
BepInEx/plugins/Tushonka-Cleaner/tushonka-exclude.example.txt
SPT_Runtime/user/mods/Tushonka-Cleaner/Tushonka.Cleaner.Server.dll
SPT_Runtime/user/mods/Tushonka-Cleaner/config.default.json
LICENSE
NOTICE.md
```

Client configuration: `BepInEx/config/com.zzap.tushonka.cleaner.cfg`. Live web page: `http://127.0.0.1:6977/`. Server pages: `/tushonka-cleaner/` and `/tushonka-cleaner/performance`.

