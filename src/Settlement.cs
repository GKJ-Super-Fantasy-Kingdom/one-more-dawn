using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Spawner;

namespace OneMoreDawn
{
    [HarmonyPatch]
    internal static class Settlement
    {
        [HarmonyPatch(typeof(DaytimeManager), nameof(DaytimeManager.GetDayLimit), new Type[0])]
        [HarmonyPostfix]
        private static void AllowCheckpointDay(DaytimeManager __instance, ref int __result)
        {
            if (ExtendedDay.Later(__instance.CurrentDay()) ||
                ExtendedDay.Find(__instance)?.Bosses?.Complete == true)
                __result = int.MaxValue;
        }

        [HarmonyPatch(typeof(DaytimeManager), "Update", new Type[0])]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> DelayCombatEnd(IEnumerable<CodeInstruction> code) =>
            GuardMonsters(code, nameof(BeforeCombatEnd));

        [HarmonyPatch(typeof(DaytimeManager), "SwitchState", new Type[0])]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> ReleaseFinaleAndWaitForClearance(IEnumerable<CodeInstruction> instructions)
        {
            var code = GuardMonsters(instructions, nameof(BeforeNight));
            var currentDay = AccessTools.Method(typeof(DaytimeManager), nameof(DaytimeManager.CurrentDay));
            int day = NativeIL.SingleSite(code, instruction => instruction.Calls(currentDay));
            var finale = code[day + 1];
            if (!finale.LoadsConstant(Progression.Finale))
                throw new InvalidOperationException("Expected the native Day 29 overtime comparison.");
            finale.opcode = OpCodes.Call;
            finale.operand = AccessTools.Method(typeof(Settlement), nameof(DayThatHoldsTheClock));
            return code;
        }

        private static List<CodeInstruction> GuardMonsters(IEnumerable<CodeInstruction> code, string callback)
        {
            var count = AccessTools.Method(typeof(CombatManager), nameof(CombatManager.CurrentMonstersAmount));
            return NativeIL.InsertAfter(code, instruction => instruction.Calls(count),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Settlement), callback)));
        }

        private static int DayThatHoldsTheClock() =>
            ExtendedDay.Stopped && ExtendedDay.Current.Bosses.Complete ? -1 : Progression.Finale;

        private static int BeforeCombatEnd(int actual) =>
            actual == 0 && ExtendedDay.Pending(DaytimeManager.Instance) ? 1 : actual;

        private static int BeforeNight(int actual) =>
            actual == 0 && ExtendedDay.Managed &&
            (ExtendedDay.Pending(DaytimeManager.Instance) || !CombatManager.Instance.IsCombatOver()) ? 1 : actual;

        [HarmonyPatch(typeof(CombatManager), nameof(CombatManager.CombatEnd), new Type[0])]
        [HarmonyPrefix]
        private static bool ClaimCombatEnd()
        {
            if (!ExtendedDay.Managed || GameManager.Instance.IsGameOver())
                return true;
            var state = ExtendedDay.Get(DaytimeManager.Instance);
            if (state.CombatEnded || ExtendedDay.Pending(DaytimeManager.Instance))
                return false;
            state.CombatEnded = true;
            return true;
        }

        [HarmonyPatch(typeof(GameManager), nameof(GameManager.EndDay), typeof(bool))]
        [HarmonyPrefix]
        private static bool AllowTavernRequest() =>
            !ExtendedDay.Managed || (ExtendedDay.Current?.SettlementStarted != true && ExtendedDay.CanSettle());

        [HarmonyPatch(typeof(GameManager), nameof(GameManager.ChangeState), typeof(GameState))]
        [HarmonyPrefix]
        private static bool ClaimSettlement(GameState __0)
        {
            if (__0 == GameState.Win && (ExtendedDay.Stopped || ExtendedDay.Later(ExtendedDay.Today)))
                return false;
            if (__0 != GameState.Survived || !ExtendedDay.Managed)
                return true;
            var state = ExtendedDay.Get(DaytimeManager.Instance);
            if (state.SettlementStarted || !ExtendedDay.CanSettle())
                return false;
            state.SettlementStarted = true;
            return true;
        }

        [HarmonyPatch(typeof(GameManager), nameof(GameManager.TriggerEnd), new Type[0])]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> PreserveDefeat(IEnumerable<CodeInstruction> code) =>
            NativeIL.ReplaceCall(code, AccessTools.Method(typeof(BossSpawner), nameof(BossSpawner.IsBossDead)),
                AccessTools.Method(typeof(Settlement), nameof(CountsAsFinaleWin)));

        [HarmonyPatch(typeof(GameManager), "SaveAndUnload", new Type[0])]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> PreserveDefeatOnSave(IEnumerable<CodeInstruction> code) =>
            PreserveDefeat(code);

        private static bool CountsAsFinaleWin(BossSpawner spawner) =>
            !ExtendedDay.Stopped && spawner.IsBossDead();

        [HarmonyPatch(typeof(GameManager), nameof(GameManager.MaybeOpenCongratsOverlay), new Type[0])]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> GiveUpSummary(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var overlay = AccessTools.Method(typeof(OverlayManager), nameof(OverlayManager.OpenGameOver), new[] { typeof(bool) });
            int site = NativeIL.SingleSite(code, instruction => instruction.Calls(overlay));
            code.Insert(site, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Settlement), nameof(ShowDefeat))));
            return code;
        }

        private static bool ShowDefeat(bool nativeValue) => nativeValue || ExtendedDay.Stopped;
    }
}
