using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.Clickable;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.UI;

namespace OneMoreDawn
{
    [HarmonyPatch]
    internal static class Presentation
    {
        [HarmonyPatch(typeof(UIDaytimeClock), "OnSunsetStart", typeof(int))]
        [HarmonyPostfix]
        private static void RestoreClock(int __0, Image[] ___jewels, Transform ___hand, Image ___castle)
        {
            if (__0 != Progression.Finale || !ExtendedDay.Stopped)
                return;
            ___jewels[0].transform.parent.gameObject.SetActive(true);
            ___hand.gameObject.SetActive(true);
            ___castle.gameObject.SetActive(true);
        }

        [HarmonyPatch(typeof(UIDaytimeClockDayX), "OnDayStart", typeof(int))]
        [HarmonyPrefix]
        private static bool KeepFinaleTimerOnDay29(int __0, ref float ___m_Counter, TextMeshProUGUI ___counter)
        {
            if (!ExtendedDay.Later(__0))
                return true;
            StopFinaleTimer(ref ___m_Counter, ___counter);
            return false;
        }

        [HarmonyPatch(typeof(UIDaytimeClockDayX), "Update", new Type[0])]
        [HarmonyPrefix]
        private static bool StopFinaleTimerAfterBoss(ref float ___m_Counter, TextMeshProUGUI ___counter)
        {
            if (!ExtendedDay.Stopped)
                return true;
            StopFinaleTimer(ref ___m_Counter, ___counter);
            return false;
        }

        private static void StopFinaleTimer(ref float remaining, TextMeshProUGUI counter)
        {
            remaining = -1f;
            if (counter.gameObject.activeSelf)
                counter.gameObject.SetActive(false);
        }

        [HarmonyPatch(typeof(UICalendar), "OnEnable", new Type[0])]
        [HarmonyPostfix]
        [HarmonyAfter("sfk.visitorcalendar")]
        private static void ExtendedCalendar(TextMeshProUGUI ___textCycle, GameObject ___lastDay,
            LocalizedString ___stringDayX, LocalizedString ___stringBoss)
        {
            int day = ExtendedDay.Today;
            if (!ExtendedDay.Later(day))
                return;

            long bossDay = (long)day + (7 - day % 7) % 7;
            int bosses = 1 + (int)((bossDay - 1) / 28);
            ___textCycle.text += $"  ·  {___stringDayX.GetLocalizedString(day.ToString())}" +
                $"  ·  {___stringBoss.GetLocalizedString()} ×{bosses} ({___stringDayX.GetLocalizedString(bossDay.ToString())})";
            ___lastDay.transform.GetChild(0).Find("Day").GetComponent<TextMeshProUGUI>().color = Color.white;
        }

        [HarmonyPatch(typeof(UIDeathCaption), "OnGameOver", new Type[0])]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> ShowHeroDefeat(IEnumerable<CodeInstruction> instructions)
        {
            var code = new List<CodeInstruction>(instructions);
            var day = AccessTools.Method(typeof(DaytimeManager), nameof(DaytimeManager.CurrentDay));
            var site = code[NativeIL.SingleSite(code, instruction => instruction.Calls(day)) + 1];
            if (!site.LoadsConstant(Progression.Finale))
                throw new InvalidOperationException("Expected the native Day 29 death caption check.");
            site.opcode = OpCodes.Call;
            site.operand = AccessTools.Method(typeof(Presentation), nameof(UseFinaleCaptionOn));
            return code;
        }

        private static int UseFinaleCaptionOn() => ExtendedDay.Stopped ? -1 : Progression.Finale;

        [HarmonyPatch(typeof(Oracle), "OnLoad", typeof(int))]
        [HarmonyTranspiler]
        private static IEnumerable<CodeInstruction> ClampOraclePosition(IEnumerable<CodeInstruction> code)
        {
            var week = AccessTools.Method(typeof(DaytimeManager), nameof(DaytimeManager.CurrentWeek));
            return NativeIL.InsertAfter(code, instruction => instruction.Calls(week),
                new CodeInstruction(OpCodes.Ldarg_0),
                new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Presentation), nameof(OraclePosition))));
        }

        private static int OraclePosition(int week, Oracle oracle) =>
            ExtendedDay.Later(ExtendedDay.Today) ? Math.Min(week, ((Vector3[])Native.OraclePositions.GetValue(oracle)).Length - 1) : week;

        [HarmonyPatch(typeof(Oracle), "OnSetData", typeof(List<int>), typeof(bool))]
        [HarmonyPostfix]
        private static void RefreshOracleForWeek(bool __1, ref bool ___m_ThisWeek)
        {
            int day = ExtendedDay.Today;
            if (__1 && ExtendedDay.Later(day) && (day - 1) % 7 == 0)
                ___m_ThisWeek = false;
        }
    }
}
