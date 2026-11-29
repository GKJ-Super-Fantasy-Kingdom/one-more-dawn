using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Spawner;

namespace OneMoreDawn
{
    [HarmonyPatch]
    internal static class Waves
    {
        [HarmonyPatch(typeof(MonsterSpawner), "SetMonstersToSpawn", new Type[0])]
        [HarmonyPrefix]
        private static void PinRoster(MonsterSpawner __instance, ref int ___m_CurrentWave, ref int ___m_Difficulty)
        {
            if (!ExtendedDay.Later(ExtendedDay.Today))
                return;
            ___m_CurrentWave = RosterCeiling(__instance);
            ___m_Difficulty = ___m_CurrentWave + 1;
        }

        [HarmonyPatch(typeof(MonsterSpawner), "SetMonstersToSpawn", new Type[0])]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> ExtendBaseQuota(IEnumerable<CodeInstruction> code)
        {
            // Change only the table lookup. The game still calculates Bonfire,
            // Curse, spawn countdown, and all three quota fields.
            var minimum = AccessTools.Field(typeof(MonsterSpawner.Wave), nameof(MonsterSpawner.Wave.minimum));
            return NativeIL.InsertAfter(code, instruction => instruction.LoadsField(minimum),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Waves), nameof(BaseQuota))));
        }

        private static int BaseQuota(int minimum)
        {
            int day = ExtendedDay.Today;
            if (!ExtendedDay.Later(day))
                return minimum;
            int growth = Settings.WaveGrowth;
            int growthIncrease = Settings.WaveGrowthIncrease;
            int interval = Settings.WaveGrowthIncreaseInterval;
            return ExtendedDay.Current?.PreparingBossWave == true
                ? Progression.ExtendedWaveBase(day, minimum, growth, growthIncrease, interval)
                : Progression.WaveMinimum(day, minimum, growth, growthIncrease, interval);
        }

        internal static void StartBossReinforcements(ExtendedDay state)
        {
            state.PreparingBossWave = true;
            try
            {
                Native.SetWaveQuota.Invoke(MonsterSpawner.Instance, null);
            }
            finally
            {
                state.PreparingBossWave = false;
            }
        }

        [HarmonyPatch(typeof(MonsterSpawner), "SetMonstersToSpawn", new Type[0])]
        [HarmonyPostfix]
        private static void SetReinforcementQuota(ref int ___m_MaxMonstersToSpawn, ref int ___m_MinMonstersToSpawn,
            ref int ___m_MonstersToSpawn, ref float ___m_SpawnCountdown, ref float ___m_SpawnTimer)
        {
            if (ExtendedDay.Current?.PreparingBossWave != true)
                return;

            int percent = Settings.ReinforcementsPercent;
            ___m_MaxMonstersToSpawn = Progression.ReinforcementQuota(___m_MaxMonstersToSpawn, percent);
            ___m_MinMonstersToSpawn = Progression.ReinforcementQuota(___m_MinMonstersToSpawn, percent);
            ___m_MonstersToSpawn = ___m_MinMonstersToSpawn;
            ___m_SpawnCountdown *= percent / 100f;
            ___m_SpawnTimer = 0f;
        }

        internal static bool HasBossReinforcements(BossSequence<Boss> sequence)
        {
            var wave = MonsterSpawner.Instance;
            return sequence?.ReinforcementsStarted == true && wave != null && wave.GetMonstersToSpawn() > 0;
        }

        [HarmonyPatch(typeof(MonsterSpawner), "FixedUpdate", new Type[0])]
        [HarmonyPrefix]
        private static bool StopOrdinarySpawner(MonsterSpawner __instance)
        {
            int day = ExtendedDay.Today;
            if (ExtendedDay.Stopped)
                return false;
            return !ExtendedDay.Later(day) ||
                (!GameManager.Instance.IsGameOver() && __instance.GetMonstersToSpawn() > 0);
        }

        [HarmonyPatch(typeof(MonsterSpawner), "FixedUpdate", new Type[0])]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> ClampRandomTier(IEnumerable<CodeInstruction> instructions)
        {
            // Native random values include 1, which can select one tier above
            // the current wave. Bound the prefab lookup before the array read.
            var code = new List<CodeInstruction>(instructions);
            int index = NativeIL.SingleSite(code, instruction => instruction.opcode == OpCodes.Ldelem_Ref);
            var loadSpawner = new CodeInstruction(OpCodes.Ldarg_0);
            loadSpawner.MoveLabelsFrom(code[index]);
            code.Insert(index, loadSpawner);
            code.Insert(index + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Waves), nameof(SafeTier))));
            return code;
        }

        private static int SafeTier(int index, MonsterSpawner spawner) =>
            ExtendedDay.Later(ExtendedDay.Today) ? Math.Min(index, RosterCeiling(spawner)) : index;

        [HarmonyPatch(typeof(DaytimeManager), nameof(DaytimeManager.CanMonstersSpawn), new Type[0])]
        [HarmonyPostfix]
        private static void FinishQuotaAfterSunset(DaytimeManager __instance, ref bool __result)
        {
            int day = __instance.CurrentDay();
            if (ExtendedDay.Find(__instance)?.HordeStopped == true)
            {
                __result = false;
                return;
            }

            var wave = MonsterSpawner.Instance;
            if (ExtendedDay.Weekly(day))
            {
                if (HasBossReinforcements(ExtendedDay.Current?.Bosses))
                {
                    var boss = BossSpawner.Instance;
                    __result = (__instance.IsSpawnTime() || __instance.IsEvening()) && !GameManager.Instance.IsGameOver() &&
                        boss != null && !boss.IsInAnimation() && !boss.IsBossDying();
                }
                return;
            }

            // The 75 ms native minimum spacing can outlast daylight. Finish
            // the already-budgeted wave in evening overtime using native ticks.
            if (!__result && ExtendedDay.Later(day) && __instance.IsEvening() &&
                wave != null && wave.GetMonstersToSpawn() > 0 && !GameManager.Instance.IsGameOver())
                __result = true;
        }

        private static int RosterCeiling(MonsterSpawner spawner) =>
            Math.Min(Progression.LastOrdinaryWave, spawner.waves.Length - 1);

        [HarmonyPatch(typeof(VillainSpawner), "Update", new Type[0])]
        [HarmonyPrefix]
        private static bool StopFinaleVillains(ref float ___m_WaitTimer)
        {
            if (!ExtendedDay.Stopped)
                return true;
            if (___m_WaitTimer > 0f)
                ___m_WaitTimer = -1f;
            return false;
        }
    }
}
