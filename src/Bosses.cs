using System;
using System.Collections.Generic;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Spawner;

namespace OneMoreDawn
{
    [HarmonyPatch]
    internal static class Bosses
    {
        [HarmonyPatch(typeof(DaytimeManager), nameof(DaytimeManager.IsBossDay), new Type[0])]
        [HarmonyPostfix]
        private static void ExtendBossDays(DaytimeManager __instance, ref bool __result) =>
            __result |= ExtendedDay.Weekly(__instance.CurrentDay());

        [HarmonyPatch(typeof(DaytimeManager), nameof(DaytimeManager.IsNormalBossDay), new Type[0])]
        [HarmonyPostfix]
        private static void ExtendNormalBossDays(DaytimeManager __instance, ref bool __result) =>
            ExtendBossDays(__instance, ref __result);

        [HarmonyPatch(typeof(DaytimeManager), nameof(DaytimeManager.IsSpecialDay), new Type[0])]
        [HarmonyPostfix]
        private static void ExtendSpecialDays(DaytimeManager __instance, ref bool __result) =>
            ExtendBossDays(__instance, ref __result);

        [HarmonyPatch(typeof(BossSpawner), "OnDayStart", typeof(int))]
        [HarmonyPrefix]
        private static bool ReserveWeeklySlot(int __0)
        {
            var clock = DaytimeManager.Instance;
            if (__0 != clock.CurrentDay() || !ExtendedDay.Weekly(__0))
                return true;
            var state = ExtendedDay.Get(clock);
            state.Bosses ??= new BossSequence<Boss>(Settings.BossCount(__0));
            return state.Bosses.TryBegin();
        }

        [HarmonyPatch(typeof(BossSpawner), "SpawnBoss", typeof(int))]
        [HarmonyPrefix]
        private static void SelectScheduledTier(ref int __0)
        {
            int day = ExtendedDay.Today;
            if (ExtendedDay.Weekly(day))
                __0 = Progression.BossTier((day - 1) / 7, ExtendedDay.Current.Bosses.Finished);
        }

        [HarmonyPatch(typeof(BossSpawner), "SpawnBoss", typeof(int))]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> TuneNativeBossLevel(IEnumerable<CodeInstruction> code) =>
            NativeIL.ReplaceCall(code, AccessTools.Method(typeof(Entity), nameof(Entity.Init), new[] { typeof(int), typeof(bool) }),
                AccessTools.Method(typeof(Bosses), nameof(InitializeBoss)));

        private static void InitializeBoss(Entity boss, int level, bool exists) =>
            boss.Init(ExtendedDay.Weekly(ExtendedDay.Today)
                ? Progression.AdjustBossLevel(level, Settings.BossLevelOffset)
                : level, exists);

        [HarmonyPatch(typeof(BossSpawner), nameof(BossSpawner.GetBoss), typeof(int))]
        [HarmonyPrefix]
        private static void ForecastWeeklyTier(ref int __0)
        {
            if (__0 >= 4 && ExtendedDay.Later(ExtendedDay.Today))
                __0 = Progression.BossTier(__0, 0);
        }

        [HarmonyPatch(typeof(CombatManager), nameof(CombatManager.BossSpawned), typeof(Boss))]
        [HarmonyPrefix]
        private static void TrackActualBoss(Boss __0)
        {
            int day = ExtendedDay.Today;
            if (day == Progression.Finale && ExtendedDay.Campaign && __0.IsFinalBoss())
            {
                var state = ExtendedDay.Get(DaytimeManager.Instance);
                if (state.Bosses != null)
                    return;
                state.Bosses = new BossSequence<Boss>(1);
                state.Bosses.TryBegin();
                state.Bosses.Spawned(__0);
            }
            else if (ExtendedDay.Weekly(day))
            {
                var sequence = ExtendedDay.Current.Bosses;
                sequence.Spawned(__0);
                Plugin.Log.LogInfo($"Day {day}: boss {sequence.Finished + 1}/{sequence.Total} is {__0.GetEntityIdentifier()}.");
            }
        }

        [HarmonyPatch(typeof(BossSpawner), "End", new Type[0])]
        [HarmonyPostfix]
        private static void StartReinforcementsAfterIntro(Boss ___m_Boss)
        {
            if (Settings.ReinforcementsPercent == 0 || !ExtendedDay.Weekly(ExtendedDay.Today) ||
                GameManager.Instance.IsGameOver())
                return;
            var state = ExtendedDay.Current;
            if (state?.Bosses?.TryStartReinforcements(___m_Boss) == true)
                Waves.StartBossReinforcements(state);
        }

        [HarmonyPatch(typeof(CombatManager), nameof(CombatManager.BossDeath), typeof(Boss))]
        [HarmonyPrefix]
        private static bool StopFinaleOrReserveChest(Boss __0)
        {
            var state = ExtendedDay.Current;
            if (state?.Bosses == null)
                return true;
            if (state.Bosses.WasFinished(__0))
                return false;
            if (!state.Bosses.Owns(__0))
                return true;
            if (!state.Bosses.TryDefeat(__0))
                return false;

            if (ExtendedDay.Today == Progression.Finale)
            {
                state.HordeStopped = true;
                Native.Remaining.SetValue(MonsterSpawner.Instance, 0);
                Plugin.Log.LogInfo("Day 29: Ultimate Boss defeated. The horde has stopped.");
            }
            else
            {
                // BossSpawner.End drops a chest on all non-finale days.
                // Its original death handler only increments this count before Day 29.
                WorldManager.Instance.FoundChestToCollect();
            }
            return true;
        }

        [HarmonyPatch(typeof(CombatManager), nameof(CombatManager.BossDeathAfter), typeof(Boss))]
        [HarmonyPostfix]
        private static void FinishRewardPath(Boss __0)
        {
            var state = ExtendedDay.Current;
            if (state?.Bosses?.FinishRewards(__0) != true || !state.HordeStopped ||
                GameManager.Instance.IsGameOver())
                return;

            var clock = DaytimeManager.Instance;
            Native.Overtime.SetValue(clock, false);
            clock.SkipTime();
        }

        [HarmonyPatch(typeof(DaytimeManager), "Update", new Type[0])]
        [HarmonyPrefix]
        private static void StartNextBoss(DaytimeManager __instance)
        {
            int day = __instance.CurrentDay();
            var sequence = ExtendedDay.Find(__instance)?.Bosses;
            if (!ExtendedDay.Weekly(day) || sequence?.Ready != true || Waves.HasBossReinforcements(sequence) ||
                GameManager.Instance.IsGameOver() || WorldManager.Instance.HasChestToCollect() ||
                CombatManager.Instance.CurrentMonstersAmount() > 0 || BossSpawner.Instance.IsBossDying() ||
                BossSpawner.Instance.IsInAnimation() || !(__instance.IsDay() || __instance.IsSunset() || __instance.IsEvening()))
                return;
            Native.StartBoss.Invoke(BossSpawner.Instance, new object[] { day });
        }
    }
}
