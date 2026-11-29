using System;
using SuperFantasyKingdom;
using SuperFantasyKingdom.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace OneMoreDawn
{
    internal sealed class CalendarNavigation : MonoBehaviour
    {
        private const int WeekLength = 7;
        private UICalendar calendar;
        private Transform grid;
        private bool[] nativeArt;
        private int today;
        private RectTransform footer;
        private TextMeshProUGUI range;
        private Button previous, next;

        internal int FirstDay { get; private set; }

        internal void Open(UICalendar overlay, Transform cells, GameObject finalDay, int day, bool canBrowse)
        {
            calendar = overlay;
            grid = cells;
            today = day;
            if (nativeArt == null)
            {
                nativeArt = new bool[Math.Min(grid.childCount, CalendarPage.Length)];
                for (int i = 0; i < nativeArt.Length; i++)
                    nativeArt[i] = grid.GetChild(i).Find("Image")?.gameObject.activeSelf == true;
            }

            finalDay.SetActive(false);
            FirstDay = CalendarPage.FirstDay(today);
            if (canBrowse && footer == null)
                CreateFooter();
            DrawPage();
        }

        internal void Ready()
        {
            Calendar.RebindPage?.Invoke(calendar, FirstDay, footer != null ? footer.gameObject : null);
            Focus(grid.GetChild(today - FirstDay).gameObject);
        }

        private void ChangePage(int direction, Button pressed)
        {
            int target = CalendarPage.Shift(FirstDay, direction);
            if (target == FirstDay)
                return;

            TooltipManager.Instance.Hide();
            FirstDay = target;
            DrawPage();
            Calendar.RebindPage?.Invoke(calendar, FirstDay, footer.gameObject);
            var selected = pressed.IsInteractable() ? pressed : direction < 0 ? next : previous;
            Focus(selected.gameObject);
        }

        private void DrawPage()
        {
            for (int i = 0; i < nativeArt.Length; i++)
            {
                var cell = grid.GetChild(i);
                int day = CalendarPage.DayForCell(FirstDay, i + 1);
                cell.gameObject.SetActive(day != 0);
                if (day == 0)
                    continue;

                var label = cell.Find("Day").GetComponent<TextMeshProUGUI>();
                label.text = day.ToString();
                label.color = day == today ? Color.yellow : day % 7 == 0 ? Color.red : Color.white;
                cell.Find("Image")?.gameObject.SetActive(FirstDay == 1 && nativeArt[i]);
            }

            if (footer == null)
                return;

            range.text = $"{FirstDay} - {CalendarPage.LastDay(FirstDay)}";
            previous.interactable = CalendarPage.Shift(FirstDay, -1) != FirstDay;
            next.interactable = CalendarPage.Shift(FirstDay, 1) != FirstDay;
            LinkFocus(CalendarPage.LastDay(FirstDay) - FirstDay + 1);
        }

        private void LinkFocus(int count)
        {
            Selectable Cell(int index) => grid.GetChild(index).GetComponent<Selectable>();

            Button leftPage = previous.interactable ? previous : next;
            Button rightPage = next.interactable ? next : previous;
            for (int i = 0; i < count; i++)
            {
                var cell = Cell(i);
                var nav = cell.navigation;
                int column = i % WeekLength;
                nav.selectOnUp = i >= WeekLength ? Cell(i - WeekLength) :
                    nav.mode == Navigation.Mode.Explicit ? nav.selectOnUp : null;
                nav.mode = Navigation.Mode.Explicit;
                nav.selectOnLeft = column > 0 ? Cell(i - 1) : null;
                nav.selectOnRight = column < WeekLength - 1 && i + 1 < count ? Cell(i + 1) : null;
                nav.selectOnDown = i + WeekLength < count ? Cell(i + WeekLength) :
                    column < WeekLength / 2 ? leftPage : rightPage;
                cell.navigation = nav;
            }

            int bottom = count - 1 - (count - 1) % WeekLength;
            previous.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = Cell(bottom),
                selectOnRight = next.interactable ? next : null
            };
            next.navigation = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = Cell(count - 1),
                selectOnLeft = previous.interactable ? previous : null
            };
        }

        private void CreateFooter()
        {
            var template = Resources.Load<GameObject>("UI/OverlayMessage")?.transform.Find("Buttons/BuyButton")?.GetComponent<Button>();
            if (!template)
            {
                Plugin.Log.LogWarning("Calendar paging could not find the native menu button.");
                return;
            }

            var row = new GameObject("Calendar pages", typeof(RectTransform), typeof(LayoutElement));
            footer = (RectTransform)row.transform;
            footer.SetParent(grid.parent, false);
            footer.SetSiblingIndex(grid.GetSiblingIndex() + 1);
            footer.sizeDelta = new Vector2(436f, 40f);
            var layout = row.GetComponent<LayoutElement>();
            layout.preferredWidth = footer.sizeDelta.x;
            layout.preferredHeight = footer.sizeDelta.y;

            previous = MakeButton(template, "Previous", -153f);
            next = MakeButton(template, "Next", 153f);
            previous.onClick.AddListener(() => ChangePage(-1, previous));
            next.onClick.AddListener(() => ChangePage(1, next));

            var label = new GameObject("Date range", typeof(RectTransform), typeof(TextMeshProUGUI));
            var rect = (RectTransform)label.transform;
            rect.SetParent(footer, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(174f, 32f);
            range = label.GetComponent<TextMeshProUGUI>();
            range.font = grid.GetChild(0).Find("Day").GetComponent<TextMeshProUGUI>().font;
            range.alignment = TextAlignmentOptions.Center;
            range.enableAutoSizing = true;
            range.fontSizeMin = 14f;
            range.fontSizeMax = 27f;
            range.raycastTarget = false;
        }

        private Button MakeButton(Button template, string title, float x)
        {
            var button = Instantiate(template, footer, false);
            button.name = title;
            foreach (Transform child in button.transform)
                child.gameObject.SetActive(child.name == "Text");
            var rect = (RectTransform)button.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(118f, 32f);
            rect.anchoredPosition = new Vector2(x, 0);
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            var localize = label.GetComponent<LocalizeStringEvent>();
            if (localize)
                localize.enabled = false;
            label.text = title;
            button.onClick = new Button.ButtonClickedEvent();
            button.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            return button;
        }

        private static void Focus(GameObject target)
        {
            GamepadManager.Instance.SetGameObjectToSelect(target, force: true);
            if (target.activeInHierarchy && EventSystem.current?.currentSelectedGameObject != target)
                EventSystem.current?.SetSelectedGameObject(target);
        }
    }
}
