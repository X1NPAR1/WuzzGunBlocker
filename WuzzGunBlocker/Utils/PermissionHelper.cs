using System;
using System.Reflection;
using Rocket.Core;
using Rocket.Unturned.Player;
using SDG.Unturned;

namespace WuzzGunBlocker.Utils
{
    public static class PermissionHelper
    {
        public static bool HasPermission(Player player, string permission)
        {
            if (player == null || string.IsNullOrWhiteSpace(permission))
                return false;

            try
            {
                UnturnedPlayer u = UnturnedPlayer.FromPlayer(player);

                // 1) Some Rocket builds expose UnturnedPlayer.HasPermission(string)
                MethodInfo hasPerm = u != null ? u.GetType().GetMethod("HasPermission", new[] { typeof(string) }) : null;
                if (hasPerm != null)
                {
                    object result = hasPerm.Invoke(u, new object[] { permission });
                    if (result is bool b) return b;
                }

                // 2) Fallback: Rocket.Core.R.Permissions (signature differs between versions)
                if (R.Permissions != null)
                {
                    object provider = R.Permissions;

                    // HasPermission(IRocketPlayer, string)
                    MethodInfo m1 = provider.GetType().GetMethod("HasPermission", new[] { typeof(Rocket.API.IRocketPlayer), typeof(string) });
                    if (m1 != null && u != null)
                    {
                        object r1 = m1.Invoke(provider, new object[] { u, permission });
                        if (r1 is bool b1) return b1;
                    }

                    // HasPermission(string, string) (steamid / player id)
                    MethodInfo m2 = provider.GetType().GetMethod("HasPermission", new[] { typeof(string), typeof(string) });
                    if (m2 != null)
                    {
                        string id = VehicleHelper.GetSteamId64(player).ToString();
                        object r2 = m2.Invoke(provider, new object[] { id, permission });
                        if (r2 is bool b2) return b2;
                    }
                }
            }
            catch
            {
                // If Rocket wrapper fails for any reason, be safe: treat as no permission.
                return false;
            }

            return false;
        }
    }
}
