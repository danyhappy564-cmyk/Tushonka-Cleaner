using System;
using System.Collections.Generic;
using System.Diagnostics;
using BepInEx.Logging;
using Comfort.Common;
using EFT;
using EFT.HandBook;
using EFT.InventoryLogic;
using EFT.Quests;
using EFT.Trading;
using EFT.UI;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Utils;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// Lets go of what the game itself keeps from every raid (measured 2026-12-24 with heap snapshots, about 290 MB a raid):
    /// the profiles made for bots, and the backend session's previous set of parts - handbook (one sample of every item),
    /// item templates, quest texts, traders, the player's stash. The game makes a new set after each raid, but old event
    /// subscriptions, tasks and the log configuration still point at the old one.
    ///
    /// Bot profiles are emptied. Session parts are pointed at the current set instead, so an old handler that still runs
    /// sees current data and not a null. A part the game did not replace is never touched. Parts of earlier raids that are
    /// still held somewhere are pointed at the newest set again after every raid; otherwise each would keep the set after it.
    ///
    /// The destroyed raid scene is the other half (nine raids on three maps kept nine whole maps, about 370 MB plus the
    /// textures and meshes they use): loggers and event lists that live forever still reach a dead player or bot, and one of
    /// those reaches everything. The map, bots, bot zones and cover data are emptied, but only once Unity has destroyed them.
    /// </summary>
    internal sealed class OldRaidParts
    {
        private const float BotScanSeconds = 5f;

        private static readonly HashSet<string> KeepOnBots = new HashSet<string> { "Id", "AccountId", "Info" };
        private static readonly HashSet<string> KeepNothing = new HashSet<string>();
        private static readonly HashSet<string> PlayerLinks = new HashSet<string> { "<GameWorld>k__BackingField", "<AIData>k__BackingField", "_triggerColliderSearcher" };

        private readonly ManualLogSource _log;
        private readonly Dictionary<IntPtr, Profile> _bots = new Dictionary<IntPtr, Profile>();
        private readonly List<Profile> _profiles = new List<Profile>();
        private readonly List<QuestTemplate> _quests = new List<QuestTemplate>();
        private readonly List<QuestBook> _books = new List<QuestBook>();
        private readonly List<Trader> _traders = new List<Trader>();
        private readonly Dictionary<IntPtr, UnityEngine.Object> _scene = new Dictionary<IntPtr, UnityEngine.Object>();
        private readonly Dictionary<IntPtr, Player> _players = new Dictionary<IntPtr, Player>();
        private ABotProfileCreator _creator;
        private Handbook _handbook;
        private Audio.ClientAudioSettings _audio;
        private ItemTemplate _templates;
        private bool _sessionTaken;
        private IntPtr _mapTaken;
        private float _nextBotScan;

        // Replaced parts of every raid so far (weak handles into the game heap), and what replaces each kind now.
        private readonly List<(nint Handle, string Part)> _past = new List<(nint, string)>();
        private readonly Dictionary<string, IntPtr> _now = new Dictionary<string, IntPtr>();

        public OldRaidParts(ManualLogSource log)
        {
            _log = log;
        }

        public bool Pending => _sessionTaken || _creator != null || _bots.Count > 0 || _scene.Count > 0;

        /// <summary>The main menu itself is open: result, healing and transfer screens are done with last raid's data.</summary>
        public static bool MenuOpen()
        {
            try
            {
                return MonoBehaviourSingleton<CommonUI>.Instantiated &&
                       MonoBehaviourSingleton<CommonUI>.Instance.MenuScreen?.isActiveAndEnabled == true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        /// <summary>Once a second during a raid: remember what will have to go.</summary>
        public void Sample(GameWorld world, float now)
        {
            Player main = world.MainPlayer;
            if (main == null)
            {
                return;
            }

            if (!_sessionTaken)
            {
                _sessionTaken = true;
                Try("session", () => TakeSession(main));
            }

            if (now < _nextBotScan)
            {
                return;
            }

            _nextBotScan = now + BotScanSeconds;
            Try("bots", () =>
            {
                if (_creator == null && Singleton<IBotGame>.Instantiated)
                {
                    BotCreatorClient creator = Spt50.Il2.As<BotCreatorClient>(Singleton<IBotGame>.Instance.BotsController?.BotSpawner?._botCreator);
                    _creator = Spt50.Il2.As<ABotProfileCreator>(creator?._creatorProfile);
                }

                foreach (Player player in world.AllPlayersEverExisted.ToManagedList())
                {
                    if (player != null) _players[player.Pointer] = player;
                    if (player != null && player.IsAI && player.Profile != null)
                    {
                        _bots[player.Profile.Pointer] = player.Profile;
                    }
                }
            });
            Try("scene", () => TakeScene(world));
        }

        private void TakeScene(GameWorld world)
        {
            Remember(world);
            foreach (Player player in _players.Values)
            {
                if (player != null && player.IsAI) Remember(player.AIData?.BotOwner);
            }

            // Zones and cover data belong to the map: once a map is enough (a transit brings the next one).
            if (_mapTaken == world.Pointer || !Singleton<IBotGame>.Instantiated) return;
            IBotGame game = Singleton<IBotGame>.Instance;
            Remember(Spt50.Il2.As<LocalGame>(game));
            BotsController bots = game.BotsController;
            if (bots == null) return;
            AICoversData covers = bots.CoversData;
            Remember(covers);
            if (covers != null && covers.AIPlaceInfoHolder?.Places != null)
            {
                foreach (AIPlaceInfo place in covers.AIPlaceInfoHolder.Places.ToManagedList()) Remember(place);
            }

            if (covers == null || bots.BotSpawner?._allBotZones == null) return;
            foreach (BotZone zone in bots.BotSpawner._allBotZones) Remember(zone);
            _mapTaken = world.Pointer;
        }

        private void Remember(UnityEngine.Object part)
        {
            if (part != null) _scene[part.Pointer] = part;
        }

        /// <summary>
        /// Empties what is left of the destroyed raid scene. Players keep everything but their way to the map and the bot brain:
        /// a forgotten subscription may still call one, and an exception there would stop the subscribers after it.
        /// </summary>
        private int EmptyScene()
        {
            int count = 0;
            foreach (KeyValuePair<IntPtr, Player> player in _players)
            {
                if (player.Value != null) continue; // Unity still has it
                Try("flare subscription", () => player.Value._unsubscribeOnEndSession?.Invoke());
                Rewire(player.Key, IntPtr.Zero, KeepNothing, PlayerLinks);
                count++;
            }

            foreach (KeyValuePair<IntPtr, UnityEngine.Object> part in _scene)
            {
                if (part.Value != null) continue;
                Rewire(part.Key, IntPtr.Zero, KeepNothing);
                count++;
            }

            return count;
        }

        private void TakeSession(Player main)
        {
            IEftSession session = PatchConstants.BackEndSession;
            Profile profile = session?.Profile;
            if (profile == null)
            {
                return;
            }

            _profiles.Add(profile);
            if (main.Profile.Id == profile.Id && main.Profile.Pointer != profile.Pointer)
            {
                _profiles.Add(main.Profile);
            }

            _handbook = session.RagFair?._handbook;
            _audio = CurrentAudio();
            _templates = TemplateRoot(profile);
            _traders.AddRange(session.Traders.ToManagedList());
            AddQuests(main.QuestController, _quests);
            if (main.QuestController?.Quests != null) _books.Add(main.QuestController.Quests);
            QuestBook menu = MenuBook();
            if (menu != null) _books.Add(menu);
        }

        /// <summary>In the menu, before the after-raid GC.</summary>
        public void Release()
        {
            var watch = Stopwatch.StartNew();
            int before = _past.Count, bots = 0, profiles = 0, traders = 0, templates = 0, quests = 0, books = 0;
            int sceneParts = _players.Count + _scene.Count;
            bool handbook = false;
            IEftSession session = null;
            Try("current session", () => session = PatchConstants.BackEndSession);
            Profile current = null;
            Try("current profile", () => current = session?.Profile);

            if (current != null)
            {
                Try("bot profiles", () => bots = EmptyBots(session, current));
                Try("templates", () => templates = CutTemplates(current));
                Try("quests", () => quests = CutQuests());
                Try("quest lists", () => books = EmptyBooks());
                Try("handbook", () => handbook = Follow("handbook", _handbook, session.RagFair?._handbook));
                Try("audio settings", () => Follow("audio", _audio, CurrentAudio()));
                Try("traders", () =>
                {
                    foreach (Trader trader in session.Traders.ToManagedList())
                    {
                        foreach (Trader old in _traders)
                        {
                            if (old.Id == trader.Id && Follow("trader " + trader.Id, old, trader)) traders++;
                        }
                    }
                });
                Try("profiles", () =>
                {
                    foreach (Profile old in _profiles)
                    {
                        if (old.Id != current.Id || old.Pointer == current.Pointer) continue;
                        Follow("inventory", old.Inventory, current.Inventory);
                        if (Follow("profile", old, current)) profiles++;
                    }
                });
            }

            int scene = 0;
            Try("raid scene", () => scene = EmptyScene());
            int earlier = 0;
            Try("earlier raids", () => earlier = FollowPast(before));
            Forget();
            Try("mod callbacks", () => ModCallbacks.Release(_log));
            // The wrappers above are strong handles into the game heap until .NET collects them; the game's own GC runs right after this.
            GC.Collect();
            GC.WaitForPendingFinalizers();
            _log.LogInfo($"[old raid parts] bot profiles {bots}, own profiles {profiles}, traders {traders}, item templates {templates}, " +
                         $"quests {quests}, quest lists {books}, handbook {(handbook ? "yes" : "no")}, raid scene {scene} of {sceneParts}, parts of earlier raids {earlier}, {watch.ElapsedMilliseconds} ms");
        }

        public void Forget()
        {
            _bots.Clear();
            _scene.Clear();
            _players.Clear();
            _profiles.Clear();
            _quests.Clear();
            _books.Clear();
            _traders.Clear();
            _creator = null;
            _handbook = null;
            _audio = null;
            _templates = null;
            _sessionTaken = false;
            _mapTaken = IntPtr.Zero;
            _nextBotScan = 0f;
        }

        private int EmptyBots(IEftSession session, Profile current)
        {
            var keep = new HashSet<IntPtr> { current.Pointer };
            if (session.ProfileOfPet != null) keep.Add(session.ProfileOfPet.Pointer);
            foreach (Profile own in _profiles) keep.Add(own.Pointer);

            Il2CppSystem.Collections.Generic.List<Profile> unused = _creator?._simpleProfiles;
            if (unused != null)
            {
                foreach (Profile profile in unused.ToManagedList())
                {
                    if (profile != null) _bots[profile.Pointer] = profile;
                }

                unused.Clear();
            }

            int count = 0;
            foreach (KeyValuePair<IntPtr, Profile> bot in _bots)
            {
                if (keep.Contains(bot.Key)) continue;
                Rewire(bot.Key, IntPtr.Zero, KeepOnBots);
                count++;
            }

            return count;
        }

        /// <summary>One item of an old set reaches all of it: item -> template -> parent -> children.</summary>
        private int CutTemplates(Profile current)
        {
            ItemTemplate now = TemplateRoot(current);
            if (_templates == null || now == null || _templates.Pointer == now.Pointer)
            {
                return 0;
            }

            var none = new Il2CppSystem.Collections.Generic.List<ItemTemplate>();
            var todo = new Stack<ItemTemplate>();
            todo.Push(_templates);
            int count = 0;
            while (todo.Count > 0 && count < 100000)
            {
                ItemTemplate template = todo.Pop();
                Il2CppSystem.Collections.Generic.List<ItemTemplate> children = template._children;
                template._children = none;
                count++;
                if (children == null || children.Pointer == none.Pointer) continue;
                foreach (ItemTemplate child in children.ToManagedList())
                {
                    if (child != null) todo.Push(child);
                }
            }

            return count;
        }

        /// <summary>
        /// Quest definitions (texts in every language, conditions, rewards) never change while the game runs, so an old one
        /// can share those of the current quest with the same id. Quest progress is a different object and stays alone.
        /// </summary>
        private int CutQuests()
        {
            var now = new List<QuestTemplate>();
            AddQuests(ItemUiContext.Instance?.QuestController, now);
            var byId = new Dictionary<string, QuestTemplate>();
            foreach (QuestTemplate template in now)
            {
                if (template.Id != null) byId[template.Id] = template;
            }

            int count = 0;
            foreach (QuestTemplate old in _quests)
            {
                if (old.Id != null && byId.TryGetValue(old.Id, out QuestTemplate current) && Follow("quest " + old.Id, old, current)) count++;
            }

            return count;
        }

        /// <summary>The menu's quest list: the hideout keeps one controller for as long as the game runs, only its list is replaced.</summary>
        private static QuestBook MenuBook() =>
            TarkovApplication.Exist(out TarkovApplication app) ? app._hideout?._questController?.Quests : null;

        /// <summary>
        /// Hideout offers still listen for level changes with the quest list they were made with. A replaced list gets empty
        /// contents of its own: sharing the current ones would let the old listeners count the player's quests twice.
        /// </summary>
        private int EmptyBooks()
        {
            QuestBook now = MenuBook(), shown = ItemUiContext.Instance?.QuestController?.Quests;
            if (now == null) return 0;
            int count = 0;
            foreach (QuestBook old in _books)
            {
                if (old.Pointer == now.Pointer || old.Pointer == shown?.Pointer) continue;
                old.List = new Il2CppSystem.Collections.Generic.List<Quest>();
                old._questsData = new Il2CppSystem.Collections.Generic.List<QuestStatusData>();
                old.ConditionCounters = new Il2CppSystem.Collections.Generic.Dictionary<MongoID, TaskConditionCounter>();
                count++;
            }

            return count;
        }

        private static void AddQuests(QuestController controller, List<QuestTemplate> to)
        {
            QuestBook book = controller?.Quests;
            if (book == null) return;
            foreach (Quest quest in book.ToManagedList())
            {
                if (quest?.Template != null) to.Add(quest.Template);
            }
        }

        private static Audio.ClientAudioSettings CurrentAudio() =>
            Singleton<ClientSettingsConfig>.Instantiated ? Singleton<ClientSettingsConfig>.Instance.AudioSettings : null;

        private static ItemTemplate TemplateRoot(Profile profile)
        {
            ItemTemplate template = profile?.Inventory?.Equipment?.Template;
            for (int i = 0; i < 64 && template?.Parent != null; i++) template = template.Parent;
            return template;
        }

        /// <summary>Points every reference of a replaced object at what its replacement has.</summary>
        private bool Follow(string part, Il2CppObjectBase old, Il2CppObjectBase current)
        {
            if (old == null || current == null)
            {
                return false;
            }

            _now[part] = current.Pointer;
            if (!Follow(old.Pointer, current.Pointer))
            {
                return false;
            }

            _past.Add((IL2CPP.il2cpp_gchandle_new_weakref(old.Pointer, false), part));
            return true;
        }

        private static bool Follow(IntPtr old, IntPtr current)
        {
            if (old == current || IL2CPP.il2cpp_object_get_class(old) != IL2CPP.il2cpp_object_get_class(current))
            {
                return false;
            }

            Rewire(old, current, KeepNothing);
            return true;
        }

        /// <summary>How many replaced parts of earlier raids are still held by something.</summary>
        private int FollowPast(int count)
        {
            int held = 0;
            for (int i = count - 1; i >= 0; i--)
            {
                (nint handle, string part) = _past[i];
                IntPtr old = IL2CPP.il2cpp_gchandle_get_target(handle);
                if (old == IntPtr.Zero)
                {
                    IL2CPP.il2cpp_gchandle_free(handle);
                    _past.RemoveAt(i);
                    continue;
                }

                held++;
                if (_now.TryGetValue(part, out IntPtr current)) Follow(old, current);
            }

            _now.Clear();
            return held;
        }

        /// <summary>
        /// Sets each reference field of <paramref name="old"/> to the same field of <paramref name="current"/>, or to null without one.
        /// Event fields always become null: their subscribers are the old session's objects.
        /// </summary>
        private static unsafe void Rewire(IntPtr old, IntPtr current, HashSet<string> keep, HashSet<string> only = null)
        {
            foreach ((int offset, string name, bool isEvent) in ReferenceFields(IL2CPP.il2cpp_object_get_class(old)))
            {
                if (keep.Contains(name) || (only != null && !only.Contains(name))) continue;
                IntPtr value = current == IntPtr.Zero || isEvent ? IntPtr.Zero : *(IntPtr*)(current + offset);
                IL2CPP.il2cpp_gc_wbarrier_set_field(old, old + offset, value);
            }
        }

        private static readonly Dictionary<IntPtr, List<(int, string, bool)>> FieldCache = new Dictionary<IntPtr, List<(int, string, bool)>>();

        private static List<(int Offset, string Name, bool IsEvent)> ReferenceFields(IntPtr type)
        {
            if (FieldCache.TryGetValue(type, out List<(int, string, bool)> fields))
            {
                return fields;
            }

            fields = new List<(int, string, bool)>();
            for (IntPtr at = type; at != IntPtr.Zero; at = IL2CPP.il2cpp_class_get_parent(at))
            {
                IntPtr iterator = IntPtr.Zero;
                IntPtr field;
                while ((field = IL2CPP.il2cpp_class_get_fields(at, ref iterator)) != IntPtr.Zero)
                {
                    const int staticOrLiteral = 0x10 | 0x40;
                    if ((IL2CPP.il2cpp_field_get_flags(field) & staticOrLiteral) != 0) continue;
                    IntPtr fieldType = IL2CPP.il2cpp_field_get_type(field);
                    int kind = IL2CPP.il2cpp_type_get_type(fieldType);
                    IntPtr fieldClass = IL2CPP.il2cpp_class_from_type(fieldType);
                    // string, class, array, generic instance, object, single-dimension array
                    if (kind != 0x0e && kind != 0x12 && kind != 0x14 && kind != 0x15 && kind != 0x1c && kind != 0x1d) continue;
                    if (IL2CPP.il2cpp_class_is_valuetype(fieldClass)) continue;
                    fields.Add(((int)IL2CPP.il2cpp_field_get_offset(field), Text(IL2CPP.il2cpp_field_get_name(field)), IsDelegate(fieldClass)));
                }
            }

            FieldCache[type] = fields;
            return fields;
        }

        private static bool IsDelegate(IntPtr type)
        {
            IntPtr parent = IL2CPP.il2cpp_class_get_parent(type);
            return parent != IntPtr.Zero && Text(IL2CPP.il2cpp_class_get_name(parent)) == "MulticastDelegate";
        }

        private static string Text(IntPtr utf8) => System.Runtime.InteropServices.Marshal.PtrToStringUTF8(utf8);

        private void Try(string what, Action action)
        {
            try
            {
                action();
            }
            catch (Exception ex)
            {
                _log.LogWarning($"[old raid parts] {what}: {ex.GetType().Name} {ex.Message}");
            }
        }
    }
}
