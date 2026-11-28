using System;
using System.Runtime.CompilerServices;

namespace OneMoreDawn
{
    internal static class Progression
    {
        internal const int Finale = 29;
        internal const int LastOrdinaryWave = 23;

        internal static int WeeklyBosses(int day) =>
            day > Finale && day % 7 == 0 ? 1 + (day - 1) / 28 : 0;

        internal static int WaveMinimum(int day, int nativeMinimum)
        {
            if (day <= Finale)
                return nativeMinimum;
            if (WeeklyBosses(day) > 0)
                return 0;

            long ordinaryDays = (long)day - Finale - (day / 7 - Finale / 7);
            return (int)Math.Min(1_000_000, nativeMinimum + ordinaryDays * 8);
        }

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
        }

        internal bool Owns(T boss) => active != null && ReferenceEquals(active, boss);

        internal bool WasFinished(T boss) => boss != null && finishedBosses.TryGetValue(boss, out _);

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
