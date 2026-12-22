using System;
using Comfort.Common;
using EFT;
using UnityEngine;

namespace Tushonka.Cleaner.Client
{
    /// <summary>
    /// Tells whether "now" is a good moment for work that can hitch the game (the final GC phase,
    /// UnloadUnusedAssets): the player has not shot, been hit or aimed recently.
    /// Also reports when the inventory is open, which is the best moment of all - nobody notices a
    /// hitch while looking at a grid.
    ///
    /// Read once per second from the main player (no patches). Only shots come from a game event, because a
    /// single shot between two reads would be missed.
    /// </summary>
    internal sealed class CombatTracker
    {
        private readonly Il2CppSystem.Action _onShot;
        private Player _player;
        private Player.FirearmController _firearm;
        private float _lastActivity = float.NegativeInfinity;
        private float _health = -1f;

        public CombatTracker()
        {
            _onShot = (Action)MarkActivity;
        }

        public bool InventoryOpen { get; private set; }

        /// <summary>Seconds since the player last shot, got hit or aimed.</summary>
        public float SecondsSinceCombat => Time.realtimeSinceStartup - _lastActivity;

        /// <summary>Raised on the main thread when the inventory opens.</summary>
        public event Action InventoryOpened;

        /// <summary>Call once per second. Re-binds to a new main player (raid start) and samples aiming, health and the inventory.</summary>
        public void Poll()
        {
            GameWorld world = Singleton<GameWorld>.Instance;
            Player player = world != null ? world.MainPlayer : null;
            if (!Il2.Same(player, _player))
            {
                Bind(player);
            }

            if (_player == null)
            {
                return;
            }

            SetFirearm(Il2.As<Player.FirearmController>(_player.HandsController));
            if (_firearm != null && _firearm.IsAiming)
            {
                MarkActivity();
            }

            float health = _player.HealthController?.GetBodyPartHealth(EBodyPart.Common, false).Current ?? -1f;
            if (health >= 0f && _health - health >= 1f)
            {
                MarkActivity();
            }

            _health = health;
            bool open = _player.IsInventoryOpened;
            bool opened = open && !InventoryOpen;
            InventoryOpen = open;
            if (opened)
            {
                InventoryOpened?.Invoke();
            }
        }

        public bool IsQuiet(float quietSeconds)
        {
            return InventoryOpen || SecondsSinceCombat >= quietSeconds;
        }

        public void Unbind()
        {
            Bind(null);
        }

        private void Bind(Player player)
        {
            SetFirearm(null);
            _player = player;
            _health = -1f;
            InventoryOpen = false;
            _lastActivity = float.NegativeInfinity;
        }

        private void SetFirearm(Player.FirearmController firearm)
        {
            if (Il2.Same(firearm, _firearm))
            {
                return;
            }

            if (_firearm != null) // false once Unity destroyed it: then there is nothing left to unsubscribe from
            {
                _firearm.remove_OnShot(_onShot);
            }

            _firearm = firearm;
            if (_firearm != null)
            {
                _firearm.add_OnShot(_onShot);
            }
        }

        private void MarkActivity()
        {
            _lastActivity = Time.realtimeSinceStartup;
        }
    }
}
