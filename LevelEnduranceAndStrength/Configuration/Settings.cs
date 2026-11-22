using BepInEx.Configuration;

namespace LevelEnduranceAndStrength.Configuration
{
    internal static class Settings
    {
        private const string EnduranceSection = "Endurance";
        private const string StrengthSection = "Strength";

        internal static ConfigEntry<float> EnduranceStart;
        internal static ConfigEntry<float> EnduranceEnd;
        internal static ConfigEntry<float> StrengthStart;
        internal static ConfigEntry<float> StrengthEnd;

        internal static void Init(ConfigFile config)
        {
            EnduranceStart = config.Bind(EnduranceSection, "Start", 0.5f,
                new ConfigDescription("Endurance gain rate at start of yellow.",
                    new AcceptableValueRange<float>(0f, 1f), Order(0)));

            EnduranceEnd = config.Bind(EnduranceSection, "End", 0.5f,
                new ConfigDescription("Endurance gain rate at end of yellow.",
                    new AcceptableValueRange<float>(0f, 1f), Order(1)));

            StrengthStart = config.Bind(StrengthSection, "Start", 0.5f,
                new ConfigDescription("Strength gain rate at start of yellow.",
                    new AcceptableValueRange<float>(0f, 1f), Order(0)));

            StrengthEnd = config.Bind(StrengthSection, "End", 0.5f,
                new ConfigDescription("Strength gain rate at end of yellow.",
                    new AcceptableValueRange<float>(0f, 1f), Order(1)));
        }

        private static ConfigurationManagerAttributes Order(int position)
        {
            return new ConfigurationManagerAttributes { Order = short.MaxValue - position };
        }
    }
}
