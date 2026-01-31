using System;
using System.Reflection;
using SDG.Unturned;
using Steamworks;

namespace WuzzGunBlocker.Utils
{
    public static class VehicleHelper
    {
        /// <summary>
        /// Returns true if the player is currently in any vehicle seat (driver or passenger).
        /// </summary>
        public static bool IsInVehicle(Player player)
        {
            if (player == null) return false;

            try
            {
                if (player.movement == null) return false;

                var vehicle = player.movement.getVehicle();
                if (vehicle == null) return false;

                // In many Unturned versions "not seated" is represented by byte.MaxValue (255).
                // getSeat() is commonly a byte, so avoid comparing to -1.
                byte seat = player.movement.getSeat();
                return seat != byte.MaxValue;
            }
            catch
            {
                // Fallback: if any exception occurs, assume not in vehicle to avoid false positives.
                return false;
            }
        }

        /// <summary>
        /// Best-effort character/player name resolution for logging/debug messages.
        /// Safe across versions; never throws.
        /// </summary>
        public static string GetCharacterName(Player player)
        {
            try
            {
                if (player == null) return "Unknown";

                var owner = player.channel != null ? player.channel.owner : null;
                if (owner != null)
                {
                    var pid = owner.playerID;
                    if (pid != null && !string.IsNullOrEmpty(pid.characterName))
                        return pid.characterName;
                }

                return "Unknown";
            }
            catch
            {
                return "Unknown";
            }
        }

        /// <summary>
        /// Best-effort vehicle debug string for logs. Safe across versions; never throws.
        /// </summary>
        public static string GetVehicleDebugString(Player player)
        {
            try
            {
                if (player == null) return "player=null";

                var movement = player.movement;
                if (movement == null) return "movement=null";

                var vehicle = movement.getVehicle();
                if (vehicle == null) return "vehicle=null";

                byte seat = 255;
                try { seat = movement.getSeat(); } catch { /* ignore */ }

                ushort assetId = 0;
                string assetName = "";

                // Try common: vehicle.asset.id / vehicle.asset.name
                try
                {
                    var assetProp = vehicle.GetType().GetProperty("asset", BindingFlags.Public | BindingFlags.Instance);
                    var assetObj = assetProp != null ? assetProp.GetValue(vehicle, null) : null;

                    if (assetObj != null)
                    {
                        var idProp = assetObj.GetType().GetProperty("id", BindingFlags.Public | BindingFlags.Instance);
                        if (idProp != null)
                        {
                            object idVal = idProp.GetValue(assetObj, null);
                            if (idVal is ushort u) assetId = u;
                        }

                        var nameProp = assetObj.GetType().GetProperty("name", BindingFlags.Public | BindingFlags.Instance);
                        if (nameProp != null)
                        {
                            object nVal = nameProp.GetValue(assetObj, null);
                            if (nVal is string s) assetName = s;
                        }
                    }
                }
                catch
                {
                    // ignore
                }

                // Fallback: look for "id" directly on vehicle
                if (assetId == 0)
                {
                    try
                    {
                        var idProp = vehicle.GetType().GetProperty("id", BindingFlags.Public | BindingFlags.Instance);
                        if (idProp != null)
                        {
                            object idVal = idProp.GetValue(vehicle, null);
                            if (idVal is ushort u) assetId = u;
                        }
                    }
                    catch
                    {
                        // ignore
                    }
                }

                return $"seat={seat} assetId={assetId} assetName={assetName}";
            }
            catch
            {
                return "vehicle=unknown";
            }
        }

        /// <summary>
        /// Best-effort steam id for logging. Returns 0 if unavailable.
        /// </summary>
        public static ulong GetSteamId64(Player player)
        {
            try
            {
                if (player == null) return 0UL;
                var owner = player.channel != null ? player.channel.owner : null;
                if (owner == null) return 0UL;

                CSteamID sid = owner.playerID.steamID;
                return sid.m_SteamID;
            }
            catch
            {
                return 0UL;
            }
        }
    }
}
