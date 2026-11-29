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
        internal static Action<UICalendar, int, GameObject> RebindPage { get; private set; }
        internal static bool CanBrowse { get; private set; } = true;

        internal static void BindVisitorCalendar(Harmony harmony)
        {
            if (!Chainloader.PluginInfos.TryGetValue(VisitorId, out var partner) || partner.Instance == null)
                return;

            var assembly = partner.Instance.GetType().Assembly;
            var api = assembly.GetType("VisitorCalendar.CalendarPageApi");
            var rebind = api?.GetMethod("SetPage", BindingFlags.Static | BindingFlags.Public, null,
                new[] { typeof(UICalendar), typeof(int), typeof(GameObject) }, null);
            RebindPage = rebind?.ReturnType == typeof(void)
                ? (Action<UICalendar, int, GameObject>)Delegate.CreateDelegate(
                    typeof(Action<UICalendar, int, GameObject>), rebind, false)
                : null;
            CanBrowse = RebindPage != null;
            if (!CanBrowse)
                Plugin.Log.LogInfo("Calendar paging requires Visitor Calendar 0.1.5 or later when Visitor Calendar is installed.");

            var view = assembly.GetType("VisitorCalendar.CalendarView");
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
        private static void RenderExtendedPage(UICalendar __instance, Transform ___calendarDays, GameObject ___lastDay,
            TextMeshProUGUI ___textCycle, LocalizedString ___stringDayX, LocalizedString ___stringBoss)
        {
            int today = ExtendedDay.Today;
            if (!ExtendedDay.Later(today))
                return;

            var page = __instance.GetComponent<CalendarNavigation>() ??
                __instance.gameObject.AddComponent<CalendarNavigation>();
            page.Open(__instance, ___calendarDays, ___lastDay, today, CanBrowse);

            long bossDay = (long)today + (7 - today % 7) % 7;
            ___textCycle.text += $"  ·  {___stringDayX.GetLocalizedString(today.ToString())}";
            if (bossDay <= int.MaxValue)
            {
                int bosses = Settings.BossCount((int)bossDay);
                ___textCycle.text += $"  ·  {___stringBoss.GetLocalizedString()} ×{bosses}" +
                    $" ({___stringDayX.GetLocalizedString(bossDay.ToString())})";
            }
        }

        [HarmonyPatch(typeof(UICalendar), "OnEnable", new Type[0])]
        [HarmonyPostfix]
        [HarmonyAfter(VisitorId, "sfk.weeklycontracts")]
        private static void FocusToday(UICalendar __instance)
        {
            __instance.GetComponent<CalendarNavigation>()?.Ready();
        }

        [HarmonyPatch(typeof(UICalendar), nameof(UICalendar.OnEnterDay), typeof(int))]
        [HarmonyPrefix]
        [HarmonyBefore(VisitorId)]
        private static void MapNativeHover(UICalendar __instance, ref int __0)
        {
            var page = __instance.GetComponent<CalendarNavigation>();
            if (page != null)
                __0 = CalendarPage.DayForCell(page.FirstDay, __0);
        }

        [HarmonyPatch(typeof(UICalendar), nameof(UICalendar.OnEnterDay), typeof(int))]
        [HarmonyPrefix]
        [HarmonyAfter(VisitorId)]
        private static bool ShowExtendedTooltip(UICalendar __instance, bool __runOriginal, int __0, Transform ___calendarDays,
            LocalizedString ___stringDayX, LocalizedString ___stringBoss)
        {
            if (!__runOriginal)
                return false;

            var page = __instance.GetComponent<CalendarNavigation>();
            if (page == null || __0 >= 1 && __0 <= 28)
                return true;

            int index = __0 - page.FirstDay;
            if (index < 0 || index >= ___calendarDays.childCount)
                return false;

            string text = ___stringDayX.GetLocalizedString(__0.ToString());
            int bosses = Settings.BossCount(__0);
            if (bosses > 0)
                text += $"\n{___stringBoss.GetLocalizedString()} ×{bosses}";
            TooltipManager.Instance.SetAnchor(TooltipManager.AnchorPresets.Top);
            TooltipManager.Instance.Display(text, ___calendarDays.GetChild(index).position);
            return false;
        }
    }
}
