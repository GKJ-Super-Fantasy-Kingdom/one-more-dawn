using BepInEx.Configuration;

namespace OneMoreDawn
{
    internal static class Settings
    {
        private const int DefaultReinforcementWavePercent = 50;
        internal static int WaveGrowth { get; private set; } = Progression.DefaultWaveGrowth;
        internal static int WaveGrowthIncrease { get; private set; } = Progression.DefaultWaveGrowthIncrease;
        internal static int WaveGrowthIncreaseInterval { get; private set; } = Progression.DefaultWaveGrowthIncreaseInterval;
        internal static int BossLevelOffset { get; private set; }
        internal static int BossCountCap { get; private set; }
        internal static int ReinforcementsPercent { get; private set; } = DefaultReinforcementWavePercent;

        internal static void Bind(ConfigFile config)
        {
            WaveGrowth = config.Bind("Waves", "WaveGrowthPerDay", Progression.DefaultWaveGrowth,
                new ConfigDescription("Extra enemies added to the base quota on Day 30, before Curse and Bonfires. This is the starting increase for later ordinary waves.",
                    new AcceptableValueRange<int>(0, Progression.MaxBaseWave))).Value;
            WaveGrowthIncrease = config.Bind("Waves", "WaveGrowthIncreasePerDay", Progression.DefaultWaveGrowthIncrease,
                new ConfigDescription("How much to raise the wave growth at each interval. Set to 0 for a constant increase.",
                    new AcceptableValueRange<int>(0, Progression.MaxBaseWave))).Value;
            WaveGrowthIncreaseInterval = config.Bind("Waves", "WaveGrowthIncreaseInterval", Progression.DefaultWaveGrowthIncreaseInterval,
                new ConfigDescription("Ordinary nights between increases to wave growth. An interval of 2 applies each growth amount to two ordinary waves. Boss nights are skipped.",
                    new AcceptableValueRange<int>(1, int.MaxValue))).Value;
            BossLevelOffset = config.Bind("Bosses", "BossLevelAdjustment", 0,
                new ConfigDescription("Levels added to each post-Day-29 weekly boss. Negative values make bosses weaker. The minimum level is 1.",
                    new AcceptableValueRange<int>(-1000, 1000))).Value;
            BossCountCap = config.Bind("Bosses", "MaximumBossesPerNight", 0,
                new ConfigDescription("Maximum bosses on each post-Day-29 boss night. Set to 0 for the original uncapped schedule.",
                    new AcceptableValueRange<int>(0, int.MaxValue))).Value;
            bool reinforcements = config.Bind("Bosses", "EnableBossReinforcements", true,
                "Give each boss after Day 29 its own wave of enemies, starting after the boss intro.").Value;
            int percent = config.Bind("Bosses", "BossReinforcementWavePercent", DefaultReinforcementWavePercent,
                new ConfigDescription("Percentage of a normal wave, after Curse and Bonfires, spawned for each boss when reinforcements are enabled.",
                    new AcceptableValueRange<int>(0, 100))).Value;
            ReinforcementsPercent = reinforcements ? percent : 0;
        }

        internal static int BossCount(int day) => Progression.WeeklyBosses(day, BossCountCap);
    }
}
