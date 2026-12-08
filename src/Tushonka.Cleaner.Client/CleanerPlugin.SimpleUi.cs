using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using BepInEx.Configuration;
using Comfort.Common;
using EFT.UI;
using Newtonsoft.Json;
using Tushonka.Cleaner.Client.Performance;
using Tushonka.Cleaner.SceneCleanup;
using UnityEngine;

namespace Tushonka.Cleaner.Client
{
    public partial class CleanerPlugin
    {
        private const string LanguageAuto = "자동 · Auto";
        private static readonly string[] ServerLabels = { "권장 · Recommended", "끄기 · Off", "직접 설정 · Custom" };
        private static readonly string[] ServerIds = { "recommended", "off", "custom" };
        private ConfigEntry<bool> _onboardingDone;
        private ConfigEntry<string> _serverLevel;
        private ConfigEntry<SceneCleanupLevel> _graphicsLevel;
        private bool _syncingSimpleUi;
        internal const string GraphicsCompareUrl = "https://danyhappy564-cmyk.github.io/Tushonka-Cleaner/#graphics";
        private bool _showWelcome, _chooseFeatures, _chooseServer;
        private string _lastGameLanguage;
        private long _raidFreedGc, _raidFreedAssets;
        private int _raidGeneration;
        private GUIStyle _welcomeTitle, _welcomeText, _welcomeButton, _welcomeBox;
        private Rect _welcomeRect;
        private Texture2D _welcomeFill;
        private GUI.WindowFunction _welcomeDrawer;

        private void InitializeSimpleUi()
        {
            _onboardingDone = Config.Bind(InternalSection, "Onboarding completed", false,
                new ConfigDescription("First setup completed.", null, new ConfigurationManagerAttributes { Browsable = false }));
            _serverLevel = Bind(ModeSection, ModeCategory, "Server level", "서버 단계", ServerLabels[1],
                "서버 최적화 단계를 고릅니다. / Choose the server optimization level.", new AcceptableValueList<string>(ServerLabels), 96);
            Bind(ModeSection, ModeCategory, "Quick setup", "빠른 설정", "",
                "권장을 고르거나 기능마다 단계를 고릅니다. / Pick Recommended or set each feature.", null, 98, DrawQuickSetup);
            Bind(ModeSection, ModeCategory, "Open web", "웹 설정 열기", "",
                "자세한 설정은 웹에서 합니다. / Open web settings for the details.", null, 94, DrawOpenWeb);
            _graphicsLevel = Config.Bind("Graphics", "Level", SceneCleanupLevel.Off,
                new ConfigDescription("그래픽 단계. 취향을 많이 타서 권장이 없습니다. 맵별 비교: "+GraphicsCompareUrl+" / Graphics level. No recommended level. Per-map comparison: "+GraphicsCompareUrl, null, new ConfigurationManagerAttributes()));
            _graphicsLevel.SettingChanged += (_, __) =>
            {
                if (!_conflicts.Graphics) _sceneCleanup.SetLevel(_graphicsLevel.Value);
            };
            _serverLevel.SettingChanged += (_, __) =>
            {
                if (!_syncingSimpleUi)
                {
                    int i = Array.IndexOf(ServerLabels, _serverLevel.Value);
                    if (i >= 0 && i < 2) SetServerLevel(ServerIds[i]);
                }
            };

            // 서버 첫 응답보다 먼저 지정합니다. 응답이 이 값을 덮어쓰지 않도록 메뉴에도 상태를 전달합니다.
            ServerSettingsMenu.Instance?.SetSetupPending(!_onboardingDone.Value);
            if (!_onboardingDone.Value)
            {
                _preset.Value = PresetAuto;
                ApplyPreset(PresetAuto);
                _graphicsLevel.Value = SceneCleanupLevel.Off;
                SetServerLevel("off");
            }
            foreach (var key in Config.Keys.ToArray())
            {
                var entry = Config[key];
                var attributes = entry.Description.Tags?.OfType<ConfigurationManagerAttributes>().FirstOrDefault();
                if (attributes != null) attributes.Browsable = key.Section == ModeSection || entry == _diagHotkey || entry == _graphicsLevel;
            }
            ApplyLanguage();
            RefreshSimpleUi();
        }

        private void PrepareGraphicsUi()
        {
            void Flag(string section, string key) => Config.Bind(section, key, true,
                new ConfigDescription("그래픽 세부 설정 / Graphics details", null, new ConfigurationManagerAttributes { Browsable = false }));
            foreach (var key in new[] { "Litter", "Rubble", "Casings", "Food", "Puddles", "Glass", "Decals" }) Flag("Graphics.Categories", key);
            foreach (var key in new[] { "ReduceParticles", "SoftParticles", "SoftVegetation", "RealtimeReflections", "Shadows", "PixelLights", "Lod", "Grass", "ShellCap", "OtherMuzzleShadows" }) Flag("Graphics.Tuning", key);
            Config.Bind("Graphics.Tuning", "LodMaxPercent", LodDistanceDefaults.Default, new ConfigDescription("먼 물체 거리 많이 가림(%, 기본 100, 줄인다면 85 권장 — 67부터 가까운 물체가 각지게 보임) / Distant objects, Max (%, default 100, try 85 if lowering — at 67 nearby props look blocky)", new AcceptableValueRange<int>(50, 100), new ConfigurationManagerAttributes { Browsable = false }));
            Config.Bind("Graphics.Tuning", "LodBalancedPercent", LodDistanceDefaults.Default, new ConfigDescription("먼 물체 거리 조금 더 가림(%, 기본 100, 줄인다면 85 권장 — 67부터 가까운 물체가 각지게 보임) / Distant objects, A bit more (%, default 100, try 85 if lowering — at 67 nearby props look blocky)", new AcceptableValueRange<int>(50, 100), new ConfigurationManagerAttributes { Browsable = false }));
            Config.Bind("Graphics.Advanced", "StartDelaySeconds", 10f, new ConfigDescription("검사 대기 시간(초) / Start delay (s)", new AcceptableValueRange<float>(0, 120), new ConfigurationManagerAttributes { Browsable = false }));
            Config.Bind("Graphics.Advanced", "FrameBudgetMs", 2f, new ConfigDescription("프레임당 작업 시간(ms) / Work per frame (ms)", new AcceptableValueRange<float>(.1f, 4), new ConfigurationManagerAttributes { Browsable = false }));
            Config.Bind("Graphics.Advanced", "HideDistanceMeters", 80f, new ConfigDescription("가리는 거리(m) / Hide distance (m)", new AcceptableValueRange<float>(20, 300), new ConfigurationManagerAttributes { Browsable = false }));
            Config.Bind("Graphics.Advanced", "MaxVisibilityChangesPerFrame", 24, new ConfigDescription("한 프레임에 바꾸는 개수 / Changes per frame", new AcceptableValueRange<int>(1, 64), new ConfigurationManagerAttributes { Browsable = false }));
            _graphicsLevel = Config.Bind("Graphics", "Level", SceneCleanupLevel.Off,
                new ConfigDescription("작은 장식을 가리는 정도를 고릅니다. / Choose how much small clutter to hide.", null,
                    new ConfigurationManagerAttributes { Browsable = true, Category = ModeCategory, DispName = "그래픽 단계", Order = 95,
                        ObjToStr = GraphicsLabel }));
        }

        private static string GraphicsLabel(object value) => value.ToString() switch
        {
            "LightTouch" => Loc.L("간단하게만 가림", "Light touch"), "Balanced" => Loc.L("조금 더 가림", "Hide a bit more"),
            "Max" => Loc.L("많이 가림", "Hide more clutter"), _ => Loc.L("끔", "Off"),
        };

        private void SetServerLevel(string level)
        {
            if (_conflicts.Performance) return;
            ServerSettingsMenu.Instance?.ApplyStage(ServerLevelPolicy.Get(level));
            RefreshSimpleUi();
        }

        private void QuickSetup(bool on)
        {
            _preset.Value = on ? PresetAuto : PresetOff;
            ApplyPreset(_preset.Value);
            if (on) { _gcGrowthGb.Value = 1.5f; _gcSliceMs.Value = 2f; }
            SetServerLevel(on ? "recommended" : "off");
            // 그래픽은 취향을 많이 타서 권장 단계를 두지 않습니다. 끌 때만 함께 끕니다.
            if (!on) _graphicsLevel.Value = SceneCleanupLevel.Off;
        }

        private void RefreshSimpleUi()
        {
            if (_serverLevel == null) return;
            _syncingSimpleUi = true;
            try
            {
                string id = ServerSettingsMenu.Instance?.CurrentStage ?? "off";
                _serverLevel.Value = ServerLabels[Array.IndexOf(ServerIds, id)];
            }
            finally { _syncingSimpleUi = false; }
        }

        private void DrawQuickSetup(ConfigEntryBase entry)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.L("권장", "Recommended"))) QuickSetup(true);
            if (GUILayout.Button(Loc.L("끄기", "Off"))) QuickSetup(false);
            GUILayout.EndHorizontal();
        }
        private void DrawOpenWeb(ConfigEntryBase entry)
        {
            if (GUILayout.Button(Loc.L("웹 설정 열기", "Open web settings"))) OpenWebPage();
        }

        private string BuildUiState() => JsonConvert.SerializeObject(new
        {
            memoryMode = _preset.Value == PresetAuto ? "game" : _preset.Value == PresetQuick ? "check" : _preset.Value == PresetDeep ? "analysis" :
                _preset.Value == PresetLeak ? "leak" : _preset.Value == PresetOff ? "off" : "custom",
            serverLevel = ServerSettingsMenu.Instance?.CurrentStage ?? "off",
            graphicsLevel = GraphicsLevelPolicy.FromStored(_graphicsLevel?.Value.ToString() ?? "Off"),
            language = _language.Value == LanguageKorean ? "ko" : _language.Value == LanguageEnglish ? "en" : "auto",
            resolvedLanguage = Loc.En ? "en" : "ko",
            serverReady = CompoundingPerfReady, serverConnected = _performance.Connected,
            serverStatus = _performance.Status, serverResult = _performance.LastResult,
            serverStatusKo = _performance.StatusIn(false), serverStatusEn = _performance.StatusIn(true),
            memoryAvailable = _ramEnabled, graphicsAvailable = !_conflicts.Graphics,
            onboardingDone = _onboardingDone?.Value ?? false,
            daOwners = DarkarchonOwnerNotes(),
            detectedMods = DetectedMods(),
        });

        /// <summary>
        /// 웹 '감지한 다른 모드' 칸: 깔려 있는 darkarchon 원작·그래픽 모드와 그 때문에 투숀카가 어떻게 하는지입니다.
        /// 원작의 문구는 실제로 원작이 맡게 된 기능 번호로 만듭니다(옛 버전이면 일부만 맡을 수 있음).
        /// </summary>
        private static List<Dictionary<string, string>> DetectedMods()
        {
            var list = new List<Dictionary<string, string>>();
            foreach (var mod in DarkarchonCompat.KnownMods)
            {
                if (!BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue(mod.Guid, out var info)) continue;
                string ko = mod.Ko, en = mod.En, kind = mod.Effect == KnownModEffect.Lock ? "lock" : mod.Effect == KnownModEffect.Handover ? "handover" : "ok";
                if (mod.Effect == KnownModEffect.Handover && mod.Guid == EngineFixesCompat.OriginalGuid)
                {
                    // EngineFixes 원작은 E1~E7 전부를 맡습니다(darkarchon 기능 목록과 무관). 문구는 KnownMods 그대로.
                }
                else if (mod.Effect == KnownModEffect.Handover)
                {
                    var ids = DarkarchonCompat.Features.Where(f => f.OriginalGuid == mod.Guid && Darkarchon.DarkarchonGate.Owner(f.Id) == FeatureOwner.Original).Select(f => f.Id).ToList();
                    string joined = string.Join("·", ids);
                    ko = ids.Count > 0 ? $"겹치는 기능({joined})은 이 모드가 맡고, 투숀카 스위치는 잠깁니다." : "이 버전과 겹치는 기능이 없어 투숀카 기능을 그대로 씁니다.";
                    en = ids.Count > 0 ? $"It handles the overlapping features ({joined}); the Tushonka switches are locked." : "No overlap with this version, so the Tushonka features stay on.";
                    if (ids.Count == 0) kind = "ok";
                }
                else if (mod.Effect == KnownModEffect.Lock)
                {
                    // 막는 기능을 원작 darkarchon 모드가 이미 맡고 있으면 투숀카 쪽은 끌 것이 없습니다.
                    var blocked = DarkarchonCompat.Features.Where(f => f.BlockerGuids.Contains(mod.Guid)).ToList();
                    if (blocked.Count > 0 && blocked.All(f => Darkarchon.DarkarchonGate.Owner(f.Id) == FeatureOwner.Original))
                    {
                        string joined = string.Join("·", blocked.Select(f => f.Id));
                        ko = $"겹치는 투숀카 기능({joined})은 지금 원작 darkarchon 모드가 맡고 있어, 이 모드 때문에 따로 끄는 것은 없습니다.";
                        en = $"The overlapping Tushonka features ({joined}) are handled by the original darkarchon mod, so nothing extra is turned off.";
                        kind = "ok";
                    }
                }
                list.Add(new Dictionary<string, string>
                {
                    ["name"] = mod.Name, ["version"] = info.Metadata.Version.ToString(), ["kind"] = kind, ["ko"] = ko, ["en"] = en,
                });
            }
            return list;
        }

        // 웹 키(advanced.js) → darkarchon 기능 번호. 원작이나 겹치는 그래픽 모드가 맡는 기능만 안내문을 보냅니다.
        private static readonly (string Web, string Id)[] DarkarchonWebKeys =
        {
            ("c2", "P1"), ("p2", "P2"), ("p3", "P3"), ("p4", "P4"), ("p5", "P5"), ("l1", "L1"),
            ("f1", "F1"), ("f2", "F2"), ("f3", "F3"), ("f4", "F4"), ("f5", "F5"), ("o1", "O1"),
        };

        private static Dictionary<string, Dictionary<string, string>> DarkarchonOwnerNotes()
        {
            var notes = new Dictionary<string, Dictionary<string, string>>();
            foreach (var (web, id) in DarkarchonWebKeys)
            {
                if (Darkarchon.DarkarchonGate.Ours(id)) continue;
                notes[web] = new Dictionary<string, string>
                {
                    ["ko"] = Darkarchon.DarkarchonGate.OwnerText(id, true),
                    ["en"] = Darkarchon.DarkarchonGate.OwnerText(id, false),
                };
            }
            return notes;
        }

        private string ApplyUiSetting(string key, string value)
        {
            switch (key)
            {
                case "memoryMode":
                    if (!_ramEnabled) throw new InvalidOperationException(Loc.En ? LegacyConflicts.LegacyWarningEn : LegacyConflicts.LegacyWarningKo);
                    string mode = value switch { "game" => PresetAuto, "check" => PresetQuick, "analysis" => PresetDeep, "leak" => PresetLeak, "off" => PresetOff, _ => throw new ArgumentException("Unknown mode") };
                    _preset.Value = mode; ApplyPreset(mode); break;
                case "serverLevel": SetServerLevel(value); break;
                case "graphicsLevel":
                    if (_conflicts.Graphics) throw new InvalidOperationException(Loc.En ? LegacyConflicts.LegacyWarningEn : LegacyConflicts.LegacyWarningKo);
                    _graphicsLevel.Value = (SceneCleanupLevel)Enum.Parse(typeof(SceneCleanupLevel), GraphicsLevelPolicy.ToStored(value)); break;
                case "quick": QuickSetup(value == "recommended"); break;
                // 빠른 설정의 '기능 고르기' 체크박스(memory/on 등). 켜면 그 기능만 권장값으로, 끄면 그 기능만 끕니다(1.1.0부터 웹만 있고 받는 쪽이 없었음).
                case "feature":
                {
                    string[] parts = (value ?? "").Split('/');
                    bool on = parts.Length == 2 && parts[1] == "on";
                    if (parts.Length != 2 || (parts[1] != "on" && parts[1] != "off")) throw new ArgumentException("Unknown feature value");
                    if (parts[0] == "memory")
                    {
                        if (!_ramEnabled) throw new InvalidOperationException(Loc.En ? LegacyConflicts.LegacyWarningEn : LegacyConflicts.LegacyWarningKo);
                        _preset.Value = on ? PresetAuto : PresetOff; ApplyPreset(_preset.Value);
                        if (on) { _gcGrowthGb.Value = 1.5f; _gcSliceMs.Value = 2f; }
                    }
                    else if (parts[0] == "server") SetServerLevel(on ? "recommended" : "off");
                    else throw new ArgumentException("Unknown feature");
                    break;
                }
                default: throw new ArgumentException("Unknown setting");
            }
            return "{\"ok\":true,\"state\":" + BuildUiState() + "}";
        }

        private static string ReadGameLanguage()
        {
            try
            {
                // EFT는 게임 설정을 SettingsManager 싱글턴에 보관합니다. 접근은 주 스레드에서만 합니다.
                var assembly = typeof(EFT.GameWorld).Assembly;
                Type type = assembly.GetType("EFT.Settings.SettingsManager");
                if (type == null) return null;
                object current = typeof(Singleton<>).MakeGenericType(type).GetProperty("Instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
                foreach (string name in new[] { "Game", "Settings", "Language", "Value" })
                {
                    if (current == null) return null;
                    if (current is string text) return text;
                    var t = current.GetType();
                    current = t.GetProperty(name)?.GetValue(current) ?? t.GetField(name)?.GetValue(current);
                }
                return current?.ToString();
            }
            catch { return null; }
        }

        private void TickSimpleUi()
        {
            string game = ReadGameLanguage();
            if (game != _lastGameLanguage) { _lastGameLanguage = game; ApplyLanguage(); }
            RefreshSimpleUi();
            if (_onboardingDone.Value || _showWelcome || _inGame) return;
            if (MonoBehaviourSingleton<MenuUI>.Instantiated && MonoBehaviourSingleton<MenuUI>.Instance.isActiveAndEnabled)
                _showWelcome = true;
        }

        private void CompleteWelcome(bool recommended, bool later)
        {
            if (recommended) QuickSetup(true);
            else if (!later)
            {
                SetServerLevel(_chooseServer ? "recommended" : "off");

            }
            _onboardingDone.Value = true;
            ServerSettingsMenu.Instance?.SetSetupPending(false);
            Config.Save();
            _showWelcome = false;
        }

        private void DrawWelcome()
        {
            if (!_showWelcome || _inGame) return;
            if (_welcomeTitle == null)
            {
                _welcomeTitle = new GUIStyle(GUI.skin.label) { fontSize = 25, fontStyle = FontStyle.Bold, wordWrap = true };
                _welcomeText = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true };
                _welcomeButton = new GUIStyle(GUI.skin.button) { fontSize = 17, fixedHeight = 42 };
                _welcomeFill = new Texture2D(1, 1);
                _welcomeFill.SetPixel(0, 0, new Color(0.09f, 0.1f, 0.11f, 1f));
                _welcomeFill.Apply();
                _welcomeBox = new GUIStyle(GUI.skin.window) { padding = new RectOffset(24, 24, 32, 24) };
                _welcomeBox.normal.background = _welcomeFill;
                _welcomeBox.onNormal.background = _welcomeFill;
            }
            float width = Math.Min(820, Screen.width - 32), height = Math.Min(680, Screen.height - 24);
            _welcomeRect = new Rect((Screen.width - width) / 2, (Screen.height - height) / 2, width, height);
            if (_welcomeDrawer == null) _welcomeDrawer = DrawWelcomeContent;
            GUI.ModalWindow(697703, _welcomeRect, _welcomeDrawer, "Tushonka Cleaner", _welcomeBox);
        }

        private void DrawWelcomeContent(int id)
        {
            GUILayout.Label(Loc.L("처음 한 번만 안내합니다.", "A one-time setup."), _welcomeText);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(Loc.L("언어: 자동", "Language: Auto"))) _language.Value = LanguageAuto;
            if (GUILayout.Button("한국어")) _language.Value = LanguageKorean;
            if (GUILayout.Button("English")) _language.Value = LanguageEnglish;
            GUILayout.EndHorizontal();
            GUILayout.Label(Loc.L("Tushonka Cleaner를 설정합니다.", "Set up Tushonka Cleaner."), _welcomeTitle);
            GUILayout.Label(Loc.L("권장을 누르면 메모리와 서버를 켭니다. 그래픽은 취향을 많이 타서 직접 고릅니다.", "Recommended turns on memory and server. Graphics are a matter of taste, so you choose them yourself."), _welcomeText);
            GUILayout.Space(10);
            GUILayout.Label(Loc.L("01  메모리 및 VGA — 게임 중 메모리를 정리하고 부족할 때 알립니다.", "01  Memory & VRAM — Clean up memory while you play and warn when it runs low."), _welcomeText);
            GUILayout.Label(Loc.L("02  서버 — 안전한 서버 최적화를 함께 켭니다.", "02  Server — Enable the safe server optimizations."), _welcomeText);
            GUILayout.Label(Loc.L("03  그래픽 — 권장 단계가 없습니다. 맵별 성능과 화면을 보고 F12나 웹에서 고릅니다.", "03  Graphics — No recommended level. See per-map performance and visuals, then pick in F12 or on the web."), _welcomeText);
            if (GUILayout.Button(Loc.L("그래픽 성능 비교 페이지 열기", "Open the graphics comparison page"), _welcomeButton)) Application.OpenURL(GraphicsCompareUrl);
            GUILayout.Space(10);
            GUILayout.Label(Loc.L("자세한 설정은 웹에서 엽니다.", "Fine-tune your setup on the web."), _welcomeText);
            GUILayout.Label(_web?.Url ?? $"http://127.0.0.1:{_webPort.Value}/", _welcomeText);
            if (GUILayout.Button(Loc.L("웹 설정 열기", "Open web settings"), _welcomeButton)) OpenWebPage();
            if (_chooseFeatures)
            {
                _chooseServer = GUILayout.Toggle(_chooseServer, Loc.L("서버", "Server"), _welcomeText);
                if (GUILayout.Button(Loc.L("선택한 기능만 켜기", "Enable my choices"), _welcomeButton)) CompleteWelcome(false, false);
                if (GUILayout.Button(Loc.L("돌아가기", "Back"))) _chooseFeatures = false;
            }
            else
            {
                if (GUILayout.Button(Loc.L("메모리·서버 권장으로 켜기", "Enable memory and server"), _welcomeButton)) CompleteWelcome(true, false);
                if (GUILayout.Button(Loc.L("직접 고르기", "Let me choose"), _welcomeButton)) _chooseFeatures = true;
                if (GUILayout.Button(Loc.L("나중에", "Not now"), _welcomeButton)) CompleteWelcome(false, true);
            }
            GUILayout.Label(Loc.L("나중에를 눌러도 다시 묻지 않습니다. 이후 F12에서 웹 설정을 엽니다.", "Not now dismisses this prompt for good. Open web settings from F12 later."), _welcomeText);
        }
    }
}
