using System;
using System.Collections.Generic;
using UnityEngine;

namespace WuzzGunBlocker.Services
{
    public sealed class CooldownManager
    {
        private readonly Dictionary<ulong, float> _lastAt = new Dictionary<ulong, float>(256);
        private readonly object _lock = new object();

        /// <summary>
        /// Returns true if the cooldown is consumed and caller should proceed with sending warning.
        /// </summary>
        public bool TryConsume(ulong steamId64, float cooldownSeconds)
        {
            if (steamId64 == 0UL) return true; // unknown id, don't spam-protect
            if (cooldownSeconds <= 0f) return true;

            float now = Time.realtimeSinceStartup;

            lock (_lock)
            {
                if (_lastAt.TryGetValue(steamId64, out float last))
                {
                    if (now - last < cooldownSeconds)
                        return false;
                }

                _lastAt[steamId64] = now;
                return true;
            }
        }
    }
}
