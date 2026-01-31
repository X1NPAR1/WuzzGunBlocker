using System;
using System.Reflection;
using Rocket.Unturned.Player;
using SDG.Unturned;
using UnityEngine;
using WuzzGunBlocker.Utils;

namespace WuzzGunBlocker.Services
{
    /// <summary>
    /// Chat-only warning sender (no UI Effect).
    ///
    /// Avatar:
    /// - We use ChatManager.serverSendMessage iconURL when available to show an icon next to the message.
    ///
    /// Colors:
    /// - If the build supports rich text (via serverSendMessage richText=true), we can color prefix and message differently.
    /// - If not, we fall back to best-effort (single color or two-line fallback).
    /// </summary>
    public sealed class WarningNotifier
    {
        private readonly WuzzGunBlocker _plugin;

        public WarningNotifier(WuzzGunBlocker plugin)
        {
            _plugin = plugin ?? throw new ArgumentNullException(nameof(plugin));
        }

        public void SendBlockedWarning(Player player)
        {
            if (player == null) return;

            try
            {
                string prefix = string.IsNullOrWhiteSpace(_plugin.Configuration.Instance.Prefix)
                    ? "XNP"
                    : _plugin.Configuration.Instance.Prefix.Trim();

                string msg = string.IsNullOrWhiteSpace(_plugin.Configuration.Instance.WarningMessage)
                    ? "Araç içerisinde ateş edemezsin! Önce araçtan inmen gerekiyor."
                    : _plugin.Configuration.Instance.WarningMessage;

                // Parse colors (Unity Color used for the "whole message" fallback).
                Color prefixColor = ColorParser.ToUnityColor(_plugin.Configuration.Instance.PrefixColor, Color.cyan);
                Color warningColor = ColorParser.ToUnityColor(_plugin.Configuration.Instance.WarningColor, Color.white);

                // Normalize hex strings for rich text (if configured as hex).
                string prefixHex = ColorParser.NormalizeHex(_plugin.Configuration.Instance.PrefixColor, "");
                string warningHex = ColorParser.NormalizeHex(_plugin.Configuration.Instance.WarningColor, "");

                bool canRichText = !string.IsNullOrEmpty(prefixHex) && !string.IsNullOrEmpty(warningHex);

                bool wantsDualColor = canRichText
                                      && !string.Equals(prefixHex, warningHex, StringComparison.OrdinalIgnoreCase);

                string iconUrl = string.IsNullOrWhiteSpace(_plugin.Configuration.Instance.AvatarUrl)
                    ? null
                    : _plugin.Configuration.Instance.AvatarUrl.Trim();

                // Resolve SteamPlayer without relying on Rocket wrappers (some wrappers expose SteamPlayer as a method in older builds).
                SteamPlayer steamPlayer = null;
                try
                {
                    if (player.channel != null)
                        steamPlayer = player.channel.owner;
                }
                catch
                {
                    steamPlayer = null;
                }

                // 1) Preferred: serverSendMessage with icon URL.
                if (steamPlayer != null)
                {
                    if (wantsDualColor)
                    {
                        // RichText path: prefix and message have different colors.
                        string richText = "<color=" + prefixHex + ">" + prefix + "</color>"
                                          + "<color=#FFFFFF> | </color>"
                                          + "<color=" + warningHex + ">" + msg + "</color>";

                        // Color argument is still required by the signature; use warningColor.
                        if (TryServerSendMessage(steamPlayer, richText, warningColor, iconUrl, true))
                            return;

                        // If rich text isn't supported, fall back to two-line message to preserve colors.
                        if (TryTwoLineFallback(player, prefix, msg, prefixColor, warningColor, iconUrl))
                            return;
                    }
                    else
                    {
                        // Single-color path (but keep the separator white when possible).
                        if (canRichText)
                        {
                            string richTextSingle = "<color=" + prefixHex + ">" + prefix + "</color>"
                                                   + "<color=#FFFFFF> | </color>"
                                                   + "<color=" + warningHex + ">" + msg + "</color>";
                            if (TryServerSendMessage(steamPlayer, richTextSingle, warningColor, iconUrl, true))
                                return;
                        }

                        string text = prefix + " | " + msg;
                        if (TryServerSendMessage(steamPlayer, text, warningColor, iconUrl, false))
                            return;
                    }
                }

                // 2) Rocket chat fallback (no icon).
                UnturnedPlayer u = UnturnedPlayer.FromPlayer(player);
                if (u != null)
                {
                    if (wantsDualColor)
                    {
                        // Best-effort: two messages with different colors (Rocket chat does not reliably support rich text everywhere).
                        Rocket.Unturned.Chat.UnturnedChat.Say(u, prefix + " |", prefixColor);
                        Rocket.Unturned.Chat.UnturnedChat.Say(u, msg, warningColor);
                    }
                    else
                    {
                        Rocket.Unturned.Chat.UnturnedChat.Say(u, prefix + " | " + msg, warningColor);
                    }
                }
                else
                {
                    // Last resort: broadcast to server.
                    Rocket.Unturned.Chat.UnturnedChat.Say(prefix + " | " + msg, warningColor);
                }
            }
            catch (Exception ex)
            {
                Rocket.Core.Logging.Logger.LogError("[WuzzGunBlocker] Failed to send warning: " + ex);
            }
        }

        private static bool TryTwoLineFallback(Player player, string prefix, string msg, Color prefixColor, Color warningColor, string iconUrl)
        {
            try
            {
                SteamPlayer steamPlayer = null;
                if (player != null && player.channel != null)
                    steamPlayer = player.channel.owner;

                if (steamPlayer == null) return false;

                // First line: prefix (colored)
                if (!TryServerSendMessage(steamPlayer, prefix + " |", prefixColor, iconUrl, false))
                    return false;

                // Second line: message (colored)
                if (!TryServerSendMessage(steamPlayer, msg, warningColor, iconUrl, false))
                    return false;

                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Uses SDG.Unturned.ChatManager.serverSendMessage via reflection for maximum version compatibility.
        /// Typical signatures (vary by build), examples:
        ///  - serverSendMessage(string text, Color color, SteamPlayer from, SteamPlayer to, EChatMode mode, string iconURL, bool richText)
        ///  - serverSendMessage(string text, Color color, SteamPlayer from, SteamPlayer to, EChatMode mode, string iconURL, bool richText, bool isVisibleToAll)
        /// </summary>
        private static bool TryServerSendMessage(SteamPlayer toPlayer, string text, Color color, string iconUrl, bool richText)
        {
            if (toPlayer == null) return false;

            try
            {
                MethodInfo[] methods = typeof(ChatManager).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
                for (int i = 0; i < methods.Length; i++)
                {
                    MethodInfo m = methods[i];
                    if (!string.Equals(m.Name, "serverSendMessage", StringComparison.Ordinal))
                        continue;

                    ParameterInfo[] p = m.GetParameters();

                    // We only support SteamPlayer-based overloads here (no ITransportConnection; UI removed).
                    if (p.Length < 7) continue;
                    if (p[0].ParameterType != typeof(string)) continue;
                    if (p[1].ParameterType != typeof(Color)) continue;
                    if (p[2].ParameterType != typeof(SteamPlayer)) continue;
                    if (p[3].ParameterType != typeof(SteamPlayer)) continue;
                    if (p[4].ParameterType != typeof(EChatMode)) continue;
                    if (p[5].ParameterType != typeof(string)) continue;
                    if (p[6].ParameterType != typeof(bool)) continue;

                    object[] args;
                    if (p.Length == 7)
                    {
                        args = new object[] { text, color, null, toPlayer, EChatMode.SAY, iconUrl, richText };
                    }
                    else if (p.Length == 8 && p[7].ParameterType == typeof(bool))
                    {
                        // Last bool is typically "isVisibleToAll". Keep it true for consistency.
                        args = new object[] { text, color, null, toPlayer, EChatMode.SAY, iconUrl, richText, true };
                    }
                    else
                    {
                        continue;
                    }

                    m.Invoke(null, args);
                    return true;
                }
            }
            catch
            {
                // ignore and fallback
            }

            return false;
        }
    }
}
