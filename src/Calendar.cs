using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.Localization;

namespace OneMoreDawn
{
    [HarmonyPatch]
    internal static class Calendar
    {
        private const string VisitorId = "sfk.visitorcalendar";

        internal static void BindVisitorCalendar(Harmony harmony)
        {
            if (!Chainloader.PluginInfos.TryGetValue(VisitorId, out var partner) || partner.Instance == null)
                return;

            var view = partner.Instance.GetType().Assembly.GetType("VisitorCalendar.CalendarView");
            var bindDay = view == null ? null : view.GetMethod("BindDay",
                BindingFlags.Instance | BindingFlags.NonPublic, null, new[] { typeof(int), typeof(Transform) }, null);
            if (bindDay?.ReturnType != typeof(void))
            {
                Plugin.Log.LogWarning("Visitor Calendar's day binder has changed. Extended appointment rendering is unavailable.");
                return;
            }

            try
            {
                harmony.Patch(bindDay, prefix: new HarmonyMethod(typeof(Calendar), nameof(MapVisitorCell)));
            }
            catch (Exception error)
            {
                Plugin.Log.LogWarning("Could not connect Visitor Calendar to extended dates: " + error.Message);
            }
        }

        private static bool MapVisitorCell(ref int __0)
        {
            int today = ExtendedDay.Today;
            if (!ExtendedDay.Later(today))
                return true;
            __0 = CalendarPage.DayForCell(today, __0);
            return __0 != 0;
        }

        [HarmonyPatch(typeof(UICalendar), "OnEnable", new Type[0])]
        [HarmonyPostfix]
        [HarmonyBefore(VisitorId)]
        private static void RenderExtendedPage(Transform ___calendarDays, GameObject ___lastDay,
            TextMeshProUGUI ___textCycle, LocalizedString ___stringDayX, LocalizedString ___stringBoss)
        {
            int today = ExtendedDay.Today;
            if (!ExtendedDay.Later(today))
                return;

            ___lastDay.SetActive(false);
            int slots = Math.Min(___calendarDays.childCount, CalendarPage.Length);
            for (int index = 0; index < slots; index++)
            {
                var cell = ___calendarDays.GetChild(index);
                int day = CalendarPage.DayForCell(today, index + 1);
                if (day == 0)
                {
                    cell.gameObject.SetActive(false);
                    continue;
                }

                var label = cell.Find("Day").GetComponent<TextMeshProUGUI>();
                label.text = day.ToString();
                label.color = day == today ? Color.yellow :
                    Progression.WeeklyBosses(day) > 0 ? Color.red : Color.white;
                // The native images refer to early appointments. Visitor Calendar
                // can add its own portraits after these cells receive their dates.
                cell.Find("Image")?.gameObject.SetActive(false);
            }

            long bossDay = (long)today + (7 - today % 7) % 7;
            ___textCycle.text += $"  ·  {___stringDayX.GetLocalizedString(today.ToString())}";
            if (bossDay <= int.MaxValue)
            {
                int bosses = Progression.WeeklyBosses((int)bossDay);
                ___textCycle.text += $"  ·  {___stringBoss.GetLocalizedString()} ×{bosses}" +
                    $" ({___stringDayX.GetLocalizedString(bossDay.ToString())})";
            }
        }

        [HarmonyPatch(typeof(UICalendar), "OnEnable", new Type[0])]
        [HarmonyPostfix]
        [HarmonyAfter(VisitorId)]
        private static void FocusToday(Transform ___calendarDays)
        {
            int today = ExtendedDay.Today;
            if (!ExtendedDay.Later(today))
                return;
            int index = today - CalendarPage.FirstDay(today);
            if (index < ___calendarDays.childCount)
                GamepadManager.Instance.SetGameObjectToSelect(___calendarDays.GetChild(index).gameObject, force: true);
        }

        [HarmonyPatch(typeof(UICalendar), nameof(UICalendar.OnEnterDay), typeof(int))]
        [HarmonyPrefix]
        [HarmonyBefore(VisitorId)]
        private static void MapNativeHover(ref int __0)
        {
            int today = ExtendedDay.Today;
            if (ExtendedDay.Later(today))
                __0 = CalendarPage.DayForCell(today, __0);
        }

        [HarmonyPatch(typeof(UICalendar), nameof(UICalendar.OnEnterDay), typeof(int))]
        [HarmonyPrefix]
        [HarmonyAfter(VisitorId)]
        private static bool ShowExtendedTooltip(bool __runOriginal, int __0, Transform ___calendarDays,
            LocalizedString ___stringDayX, LocalizedString ___stringBoss)
        {
            if (!__runOriginal)
                return false;

            int today = ExtendedDay.Today;
            if (!ExtendedDay.Later(today))
                return true;

            int index = __0 - CalendarPage.FirstDay(today);
            if (index < 0 || index >= ___calendarDays.childCount)
                return false;

            string text = ___stringDayX.GetLocalizedString(__0.ToString());
            int bosses = Progression.WeeklyBosses(__0);
            if (bosses > 0)
                text += $"\n{___stringBoss.GetLocalizedString()} ×{bosses}";
            TooltipManager.Instance.SetAnchor(TooltipManager.AnchorPresets.Top);
            TooltipManager.Instance.Display(text, ___calendarDays.GetChild(index).position);
            return false;
        }
    }
}
