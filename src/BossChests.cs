using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Clickable;
using SuperFantasyKingdom.Spawner;

namespace OneMoreDawn
{
    [HarmonyPatch]
    internal static class BossChests
    {
        private sealed class Chest
        {
            internal bool Collected;
        }

        private static readonly ConditionalWeakTable<DropBossChest, Chest> WeeklyChests = new();
        private static MethodInfo preparePool;
        private static MethodInfo countRelics;

        internal static void Bind()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            preparePool = typeof(DropBossChest).GetMethod("PreparePool", flags, null, Type.EmptyTypes, null);
            countRelics = typeof(DropBossChest).GetMethod("GetAmountOfUnits", flags, null, Type.EmptyTypes, null);
            if (preparePool?.ReturnType != typeof(void) || countRelics?.ReturnType != typeof(int))
                throw new InvalidOperationException("The native boss chest pool methods changed.");
        }

        [HarmonyPatch(typeof(BossSpawner), "End", new Type[0])]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> TrackWeeklyChests(IEnumerable<CodeInstruction> code)
        {
            return NativeIL.InsertAfter(code, instruction =>
                instruction.operand is MethodInfo method && method.DeclaringType == typeof(UnityEngine.Object) &&
                method.Name == nameof(UnityEngine.Object.Instantiate) && method.IsGenericMethod &&
                method.GetGenericArguments()[0] == typeof(DropBossChest),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(BossChests), nameof(TrackChest))));
        }

        private static DropBossChest TrackChest(DropBossChest chest)
        {
            if (ExtendedDay.Weekly(ExtendedDay.Today))
                WeeklyChests.GetOrCreateValue(chest);
            return chest;
        }

        [HarmonyPatch(typeof(DropBossChest), "AfterDialogue", typeof(bool))]
        [HarmonyPrefix]
        private static bool ResolveEmptyChest(DropBossChest __instance)
        {
            if (!WeeklyChests.TryGetValue(__instance, out var chest))
                return true;
            if (chest.Collected)
                return false;

            // The native picker draws before it checks the size of the pool.
            // Preparing the pool only reads eligibility, so the usual
            // picker can prepare it again when there is a reward available.
            preparePool.Invoke(__instance, null);
            if ((int)countRelics.Invoke(__instance, null) > 0)
                return true;

            chest.Collected = true;
            __instance.SetNotActive();
            UnityEngine.Object.Destroy(__instance.gameObject);
            WorldManager.Instance.OpenedChestToCollect();
            AlertManager.Instance.DisplayMessage("Boss chest", "No eligible relics remain.");
            return false;
        }
    }
}
