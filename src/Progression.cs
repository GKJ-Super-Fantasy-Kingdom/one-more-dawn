using System;
using System.Runtime.CompilerServices;

namespace OneMoreDawn
{
    internal static class Progression
    {
        internal const int Finale = 29;
        internal const int LastOrdinaryWave = 23;
        internal const int DefaultWaveGrowth = 8;
        internal const int DefaultWaveGrowthIncrease = 1;
        internal const int DefaultWaveGrowthIncreaseInterval = 1;
        internal const int MaxBaseWave = 1_000_000;

        internal static int WeeklyBosses(int day, int maximum = 0)
        {
            if (day <= Finale || day % 7 != 0)
                return 0;
            int scheduled = 1 + (day - 1) / 28;
            return maximum > 0 ? Math.Min(scheduled, maximum) : scheduled;
        }

        internal static int ExtendedWaveBase(int day, int nativeMinimum, int growth,
            int growthIncrease = DefaultWaveGrowthIncrease, int interval = DefaultWaveGrowthIncreaseInterval)
        {
            long ordinaryWaves = (long)day - Finale - (day / 7 - Finale / 7);
            long groups = ordinaryWaves / interval;
            long tail = ordinaryWaves % interval;
            // Complete groups contribute 0, 1, 2, ... increases per wave.
            long steps = interval * groups * (groups - 1) / 2 + groups * tail;
            long added = ordinaryWaves * growth + Math.Min(MaxBaseWave, steps) * growthIncrease;
            return (int)Math.Min(MaxBaseWave, nativeMinimum + added);
        }

        internal static int WaveMinimum(int day, int nativeMinimum, int growth = DefaultWaveGrowth,
            int growthIncrease = DefaultWaveGrowthIncrease, int interval = DefaultWaveGrowthIncreaseInterval) =>
            day <= Finale ? nativeMinimum :
            WeeklyBosses(day) > 0 ? 0 : ExtendedWaveBase(day, nativeMinimum, growth, growthIncrease, interval);

        internal static int ReinforcementQuota(int quota, int percent) =>
            (int)((Math.Max(0, quota) * (long)percent + 99) / 100);

        internal static int AdjustBossLevel(int nativeLevel, int adjustment) =>
            adjustment == 0 ? nativeLevel : (int)Math.Clamp((long)nativeLevel + adjustment, 1, int.MaxValue);

        internal static int BossTier(int weekIndex, int slot) => ((weekIndex - 4) % 4 + slot % 4) % 4;
    }

    internal sealed class BossSequence<T> where T : class
    {
        private readonly int total;
        private readonly ConditionalWeakTable<T, object> finishedBosses = new();
        private T active;
        private bool starting;

        internal BossSequence(int total) => this.total = total;
        internal int Finished { get; private set; }
        internal bool Defeated { get; private set; }
        internal int Total => total;
        internal bool ReinforcementsStarted { get; private set; }
        internal bool Complete => Finished == total;
        internal bool Ready => !Complete && !starting && active == null;

        internal bool TryBegin()
        {
            if (!Ready)
                return false;
            starting = true;
            return true;
        }

        internal void Spawned(T boss)
        {
            if (!starting || boss == null)
                throw new InvalidOperationException("A boss arrived outside its reserved slot.");
            active = boss;
            starting = false;
            ReinforcementsStarted = false;
        }

        internal bool Owns(T boss) => active != null && ReferenceEquals(active, boss);

        internal bool WasFinished(T boss) => boss != null && finishedBosses.TryGetValue(boss, out _);

        internal bool TryStartReinforcements(T boss)
        {
            if (ReinforcementsStarted || Defeated || !Owns(boss))
                return false;
            ReinforcementsStarted = true;
            return true;
        }

        internal bool TryDefeat(T boss)
        {
            if (Defeated || !Owns(boss))
                return false;
            Defeated = true;
            return true;
        }

        internal bool FinishRewards(T boss)
        {
            if (!Defeated || !Owns(boss))
                return false;
            finishedBosses.GetOrCreateValue(boss);
            Finished++;
            active = null;
            Defeated = false;
            return true;
        }
    }
}
