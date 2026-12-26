using ScheduleOne.UI.Phone.Messages;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OnMyTerms;

internal sealed class LocationField
{
    private const int VisibleRows = 6;
    private const float RowHeight = 56;
    private const float HeaderBottom = 252;
    private RectTransform? timeWheel;
    private Vector2 originalWheelPosition;
    private RectTransform? root;
    private TMP_FontAsset font = null!;
    private ColorBlock colors;
    private readonly List<Button> controls = new();
    private EventTrigger.Entry? wheel;

    internal void Show(DealWindowSelector selector, List<Locations.Option> options, string original, Action<string?> select)
    {
        var sample = selector.CurrentTimeLabel;
        font = sample.font;
        colors = selector.MorningButton.Button.colors;
        var common = sample.transform.parent;
        while (common != null && !selector.MorningButton.transform.IsChildOf(common))
            common = common.parent;
        if (common == null || !common.IsChildOf(selector.transform))
            throw new InvalidOperationException("No shared scheduling panel.");
        var parent = common.GetComponent<RectTransform>();
        if (parent == null || parent.rect.width < 480 || parent.rect.height < 700 || parent.rect.height > 800)
            throw new InvalidOperationException("Unexpected scheduling panel dimensions.");

        // Center the whole dial (including the clock arm) below the location button.
        var dial = selector.CurrentTimeArm.parent.GetComponent<RectTransform>();
        if (dial == null || dial.parent != parent || selector.MorningButton.transform.parent != dial ||
            selector.LateNightButton.transform.parent != dial || dial.anchorMin != new Vector2(.5f, .5f) ||
            dial.anchorMax != dial.anchorMin || dial.pivot != dial.anchorMin ||
            parent.rect.height - HeaderBottom - dial.rect.height < 20)
            throw new InvalidOperationException("Unexpected time wheel layout.");

        originalWheelPosition = dial.anchoredPosition;
        timeWheel = dial;
        dial.anchoredPosition = new Vector2(originalWheelPosition.x, -HeaderBottom / 2);
        float width = parent.rect.width;
        root = Box(parent, "Meeting Location", width, parent.rect.height, 0, 0);
        float top = parent.rect.height / 2;
        var header = Box(root, "Meeting point", width - 210, 94, 85, top - 210);
        var title = Label(header, "Meeting Location", 24, 32, 30);
        title.color = new Color(.28f, .30f, .33f, 1);
        string originalName = "Customer's Choice";
        foreach (var option in options)
            if (option.Id == original) originalName = option.Label;

        // Render only the visible buttons. No clipping mask or off-screen content
        // transform is needed on the phone's canvas.
        int count = Math.Min(VisibleRows, options.Count);
        int last = options.Count - count;
        int first = 0;
        float height = Math.Max(dial.rect.height + 8, (count + 2) * RowHeight);
        var panel = Box(root, "Locations", width - 20, height, 0, dial.anchoredPosition.y);
        panel.gameObject.AddComponent<Image>().color = new Color(.10f, .13f, .17f, 1);
        var field = Row(header, originalName + "  ▼", -15, () =>
        {
            panel.gameObject.SetActive(!panel.gameObject.activeSelf);
            Core.Trace($"Location list open={panel.gameObject.activeSelf}, {options.Count} locations");
        });

        void Pick(string? id, string label)
        {
            panel.gameObject.SetActive(false);
            field.text = label + "  ▼";
            select(id);
        }

        float firstY = (count + 1) * RowHeight / 2;
        Row(panel, "Customer's Choice — " + originalName, firstY, () => Pick(null, originalName));
        var labels = new List<TextMeshProUGUI>();
        for (int i = 0; i < count; i++)
        {
            int slot = i;
            labels.Add(Row(panel, options[i].Label, firstY - (i + 1) * RowHeight, () =>
            {
                var item = options[first + slot];
                Pick(item.Id, item.Label);
            }));
        }

        var footer = Box(panel, "Navigation", panel.rect.width, RowHeight, 0, -firstY);
        float third = footer.rect.width / 3;
        var range = Label(footer, "", 23, RowHeight, 0);
        void Scroll(int delta)
        {
            first = Math.Max(0, Math.Min(last, first + delta));
            for (int i = 0; i < count; i++) labels[i].text = options[first + i].Label;
            range.text = $"{first + 1}–{first + count} / {options.Count}";
        }
        if (last > 0)
        {
            var back = Box(footer, "Previous", third, RowHeight, -third, 0);
            var next = Box(footer, "Next", third, RowHeight, third, 0);
            Row(back, "Previous", 0, () => Scroll(-count));
            Row(next, "Next", 0, () => Scroll(count));
            wheel = new EventTrigger.Entry { eventID = EventTriggerType.Scroll };
            wheel.callback.AddListener(new UnityAction<BaseEventData>(data =>
            {
                try
                {
                    var delta = ((PointerEventData)data).scrollDelta.y;
                    if (delta != 0) Scroll(delta > 0 ? -1 : 1);
                }
                catch (Exception error) { Core.Warn("Use Previous and Next to browse locations", error); }
            }));
            panel.gameObject.AddComponent<EventTrigger>().triggers.Add(wheel);
        }
        Scroll(0);
        panel.gameObject.SetActive(false);
    }

    private static RectTransform Box(RectTransform parent, string name, float width, float height, float x, float y)
    {
        var rect = new GameObject(name).AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(x, y);
        return rect;
    }

    private TextMeshProUGUI Label(RectTransform parent, string value, int size, float height, float y)
    {
        var rect = Box(parent, "Label", parent.rect.width - 12, height, 0, y);
        var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        text.raycastTarget = false;
        text.font = font;
        text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true;
        text.fontSizeMin = 14;
        text.fontSizeMax = size;
        text.richText = false;
        text.color = Color.white;
        text.text = value;
        return text;
    }

    private TextMeshProUGUI Row(RectTransform parent, string label, float y, Action click)
    {
        var rect = Box(parent, "Location", parent.rect.width - 4, RowHeight - 2, 0, y);
        var image = rect.gameObject.AddComponent<Image>();
        image.color = new Color(.19f, .26f, .32f, 1);
        var button = rect.gameObject.AddComponent<Button>();
        controls.Add(button);
        button.targetGraphic = image;
        button.colors = colors;
        button.onClick.AddListener(new UnityAction(() =>
        {
            try { click(); }
            catch (Exception error) { Core.Warn("Location control failed", error); Deals.Close(); }
        }));
        return Label(rect, label, 26, rect.rect.height, 0);
    }

    internal void Dispose()
    {
        if (timeWheel != null) timeWheel.anchoredPosition = originalWheelPosition;
        timeWheel = null;
        if (root == null) return;
        root.gameObject.SetActive(false);
        wheel?.callback.RemoveAllListeners();
        foreach (var button in controls)
            if (button != null) button.onClick.RemoveAllListeners();
        controls.Clear();
        UnityEngine.Object.Destroy(root.gameObject);
        root = null;
    }
}
