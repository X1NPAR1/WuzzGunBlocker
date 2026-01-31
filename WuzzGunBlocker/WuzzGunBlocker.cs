using System;
using System.Collections;
using Rocket.Core.Logging;
using Rocket.Core.Plugins;
using Rocket.Unturned.Player;
using SDG.Unturned;
using UnityEngine;
using WuzzGunBlocker.Services;
using WuzzGunBlocker.Utils;

namespace WuzzGunBlocker
{
    /// <summary>
    /// Blocks gun usage while inside vehicles unless player has bypass permission.
    /// Implementation note:
    /// - Harmony / IL patching is not supported on some Unturned server runtimes (AOT / restricted Reflection.Emit).
    /// - Therefore this plugin enforces the rule by automatically dequipping guns while the player is seated in a vehicle.
    /// - Result: player cannot keep a gun equipped in a vehicle, so firing is practically impossible.
    /// </summary>
    public sealed class WuzzGunBlocker : RocketPlugin<WuzzGunBlockerConfiguration>
    {
        public const string BypassPermission = "wuzzgunblocker.bypass";

        private CooldownManager _cooldowns;
        private WarningNotifier _notifier;

        private Coroutine _enforceCoroutine;

        protected override void Load()
        {
            Rocket.Core.Logging.Logger.Log("[WuzzGunBlocker] Konfigürasyon yükleniyor...");

            try
            {
                var cfg = Configuration.Instance;
                Rocket.Core.Logging.Logger.Log($"[WuzzGunBlocker] Prefix={cfg.Prefix} PrefixColor={cfg.PrefixColor} WarningColor={cfg.WarningColor} CooldownSeconds={cfg.CooldownSeconds} EnforceIntervalSeconds={cfg.EnforceIntervalSeconds}");
            }
            catch (Exception ex)
            {
                Rocket.Core.Logging.Logger.LogError($"[WuzzGunBlocker] Konfigürasyon okunamadı: {ex}");
            }

            _cooldowns = new CooldownManager();
            _notifier = new WarningNotifier(this);

            // Start enforcement loop.
            _enforceCoroutine = StartCoroutine(EnforceLoop());

            Rocket.Core.Logging.Logger.Log("[WuzzGunBlocker] Yüklendi. XINPARI tarafından WuzzRolePlay için yapılmıştır.");
        }

        protected override void Unload()
        {
            try
            {
                if (_enforceCoroutine != null)
                {
                    StopCoroutine(_enforceCoroutine);
                    _enforceCoroutine = null;
                }
            }
            catch
            {
                // ignore
            }

            Rocket.Core.Logging.Logger.Log("[WuzzGunBlocker] Kapatıldı.");
        }

        /// <summary>
        /// Main loop that prevents players from holding guns while seated in vehicles.
        /// </summary>
        private IEnumerator EnforceLoop()
        {
            while (true)
            {
                float wait = 0.1f;
                try
                {
                    wait = Mathf.Clamp(Configuration.Instance.EnforceIntervalSeconds, 0.05f, 1.0f);
                }
                catch
                {
                    // ignore, keep default
                }

                try
                {
                    // Provider.clients is the authoritative online player list.
                    // Each SteamPlayer has .player (SDG.Unturned.Player).
                    var clients = Provider.clients;
                    if (clients != null)
                    {
                        for (int i = 0; i < clients.Count; i++)
                        {
                            var sp = clients[i];
                            if (sp == null) continue;

                            Player p = sp.player;
                            if (p == null) continue;

                            // Must be seated in a vehicle.
                            if (!VehicleHelper.IsInVehicle(p))
                                continue;

                            // Bypass permission.
                            if (PermissionHelper.HasPermission(p, BypassPermission))
                                continue;

                            // If holding a gun, force dequip.
                            var equipment = p.equipment;
                            if (equipment == null) continue;

                            var useable = equipment.useable;
                            if (!(useable is UseableGun))
                                continue;

                            // Dequip to prevent firing.
                            bool dequipped = false;
                            try
                            {
                                equipment.dequip();
                                dequipped = true;
                            }
                            catch
                            {
                                // Some builds may throw if dequip is not valid; ignore.
                            }

                            if (!dequipped)
                                continue;

                            // Warn with cooldown.
                            ulong sid = VehicleHelper.GetSteamId64(p);
                            float cd = 2f;
                            try { cd = Mathf.Max(0f, Configuration.Instance.CooldownSeconds); } catch { /* ignore */ }

                            if (_cooldowns.TryConsume(sid, cd))
                            {
                                _notifier.SendBlockedWarning(p);
                            }
}
                    }
                }
                catch (Exception ex)
                {
                    Rocket.Core.Logging.Logger.LogError($"[WuzzGunBlocker] EnforceLoop hatası: {ex}");
                }

                yield return new WaitForSecondsRealtime(wait);
            }
        }

        /// <summary>
        /// Public helper: returns an UnturnedPlayer wrapper if needed by other services.
        /// </summary>
        public static UnturnedPlayer ToUnturnedPlayer(Player p)
        {
            try { return UnturnedPlayer.FromPlayer(p); }
            catch { return null; }
        }
    }
}
