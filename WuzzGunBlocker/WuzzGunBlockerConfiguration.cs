using Rocket.API;

namespace WuzzGunBlocker
{
    public sealed class WuzzGunBlockerConfiguration : IRocketPluginConfiguration
    {
        // NOTE: Chat messages in Unturned cannot show images.
        // AvatarUrl is kept only for future UI integrations; it is NOT used in the current (chat-only) notifier.
        public string AvatarUrl { get; set; } = "https://example.com/avatar.png";

        public string Prefix { get; set; } = "WuzzRP";
        public string PrefixColor { get; set; } = "#FFFFFF";

        public string WarningMessage { get; set; } = "Araç içerisinde ateş edemezsin! Önce araçtan inmen gerekiyor.";
        public string WarningColor { get; set; } = "#FF0000";

        public float CooldownSeconds { get; set; } = 10f;

        /// <summary>
        /// How often (seconds) the plugin checks seated players and dequips guns.
        /// Lower values block faster but use slightly more CPU.
        /// Recommended: 0.10
        /// </summary>
        public float EnforceIntervalSeconds { get; set; } = 0.10f;
        public void LoadDefaults()
        {
            // Properties already have defaults.
        }
    }
}
