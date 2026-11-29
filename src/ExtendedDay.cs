using System.Runtime.CompilerServices;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Spawner;

namespace OneMoreDawn
{
    internal sealed class ExtendedDay
    {
        private static readonly ConditionalWeakTable<DaytimeManager, ExtendedDay> Scenes = new();
        internal BossSequence<Boss> Bosses;
        internal bool HordeStopped;
        internal bool CombatEnded;
        internal bool SettlementStarted;
        internal bool PreparingBossWave;

        internal static bool Campaign =>
            MainManager.Instance != null && !MainManager.Instance.IsChallenge() &&
            RaceManager.Instance != null &&
            (RaceManager.Instance.GetRace() == Races.Human || RaceManager.Instance.GetRace() == Races.Undead);

        internal static bool Later(int day) => day > Progression.Finale && Campaign;
        internal static bool Weekly(int day) => Later(day) && Progression.WeeklyBosses(day) > 0;
        internal static int Today => DaytimeManager.Instance != null ? DaytimeManager.Instance.CurrentDay() : 0;

        internal static ExtendedDay Get(DaytimeManager clock) => Scenes.GetOrCreateValue(clock);

        internal static ExtendedDay Find(DaytimeManager clock)
        {
            if (clock != null && clock.CurrentDay() >= Progression.Finale && Campaign &&
                Scenes.TryGetValue(clock, out var state))
                return state;
            return null;
        }

        internal static ExtendedDay Current => Find(DaytimeManager.Instance);
        internal static bool Managed => Later(Today) || Current?.Bosses != null;
        internal static bool Stopped => Current?.HordeStopped == true;

        internal static bool Pending(DaytimeManager clock)
        {
            int day = clock.CurrentDay();
            var sequence = Find(clock)?.Bosses;
            if (sequence != null && !sequence.Complete)
                return true;
            if (!Later(day))
                return false;
            if (Weekly(day))
                return sequence == null || Waves.HasBossReinforcements(sequence);

            var wave = MonsterSpawner.Instance;
            return wave && wave.GetMonstersToSpawn() > 0;
        }

        internal static bool CanSettle()
        {
            var clock = DaytimeManager.Instance;
            var combat = CombatManager.Instance;
            return GameManager.Instance.IsGameRunning() && !GameManager.Instance.IsGameOver() &&
                !Pending(clock) && combat.IsCombatOver() && combat.CurrentMonstersAmount() == 0 &&
                !WorldManager.Instance.HasChestToCollect() && !ProvokedSpawner.Instance.IsProvoked() &&
                CityManager.Instance.GetTavern() != null;
        }
    }
}
