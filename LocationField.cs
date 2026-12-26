using ScheduleOne.UI.Phone.Messages;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Events;

namespace OnMyTerms;

internal sealed class LocationField
{
    private const float RowHeight = 54;
    private RectTransform? root;
    private Component sample = null!;
    private ColorBlock colors;
    private readonly List<Button> controls = new();

    internal void Show(DealWindowSelector selector, List<Locations.Option> options, string original, Action<string?> select)
    {
        sample = selector.CurrentTimeLabel;
        colors = selector.MorningButton.Button.colors;
        // The time label is nested under CurrentTime on the localized prefab.
        // Find the first shared panel with the wheel without relying on object names.
        var common = sample.transform.parent;
        while (common != null && !selector.MorningButton.transform.IsChildOf(common))
            common = common.parent;
        if (common == null || !common.IsChildOf(selector.transform))
            throw new InvalidOperationException("No shared scheduling panel.");
        var parent = common.GetComponent<RectTransform>();
        if (parent == null || parent.rect.width < 400 || parent.rect.height < 700 || parent.rect.height > 800)
            throw new InvalidOperationException("Unexpected scheduling panel dimensions.");

        // The wheel ends 45 units above the content edge. Use the lower phone margin.
        root = Box(parent, "Meeting Location", parent.rect.width - 20, 84, -24);
        root.anchorMin = root.anchorMax = new Vector2(.5f, 0);
        root.anchoredPosition = new Vector2(0, -22);
        Label(root, "Meeting Location", 23, 30, 27);
        var panel = Box(root, "Locations", root.rect.width, RowHeight * 8, 256);
        panel.gameObject.AddComponent<Image>().color = new Color(.10f, .13f, .17f, 1);
        panel.gameObject.AddComponent<RectMask2D>();
        var scroll = panel.gameObject.AddComponent<ScrollRect>();
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42;
        scroll.viewport = panel;
        var content = Box(panel, "Options", panel.rect.width, RowHeight * (options.Count + 1), 0);
        content.anchorMin = content.anchorMax = content.pivot = new Vector2(.5f, 1);
        content.anchoredPosition = Vector2.zero;
        scroll.content = content;
        string defaultLabel = "Customer's Choice";
        foreach (var option in options)
            if (option.Id == original) defaultLabel += " — " + option.Label;
        var field = Row(root, defaultLabel + "  ▼", -15, () => panel.gameObject.SetActive(!panel.gameObject.activeSelf));
        void Pick(string? id, string label)
        {
            panel.gameObject.SetActive(false);
            field(label + "  ▼");
            select(id);
        }
        Row(content, defaultLabel, (content.rect.height - RowHeight) / 2, () => Pick(null, defaultLabel));
        int index = 1;
        foreach (var option in options)
        {
            var item = option;
            Row(content, item.Label, (content.rect.height - RowHeight) / 2 - RowHeight * index++,
                () => Pick(item.Id, item.Label));
        }
        panel.gameObject.SetActive(false);
    }

    private static RectTransform Box(RectTransform parent, string name, float width, float height, float y)
    {
        var obj = new GameObject(name);
        var rect = obj.AddComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = new Vector2(width, height);
        rect.anchoredPosition = new Vector2(0, y);
        return rect;
    }

    private Action<string> Label(RectTransform parent, string value, int size, float height = 0, float y = 0)
    {
        var rect = Box(parent, "Label", parent.rect.width - 16, height == 0 ? parent.rect.height : height, y);
        var modern = sample.GetComponent<TextMeshProUGUI>();
        if (modern != null)
        {
            var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
            tmp.raycastTarget = false;
            tmp.font = modern.font;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 14;
            tmp.fontSizeMax = size;
            tmp.richText = false;
            tmp.text = value;
            return next => tmp.text = next;
        }
        var legacy = sample.GetComponent<Text>();
        var text = rect.gameObject.AddComponent<Text>();
        text.raycastTarget = false;
        text.font = legacy.font;
        text.fontStyle = legacy.fontStyle;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = Color.white;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = size;
        text.fontSize = size;
        text.supportRichText = false;
        text.text = value;
        return next => text.text = next;
    }

    private Action<string> Row(RectTransform parent, string label, float y, Action click)
    {
        var rect = Box(parent, "Location", parent.rect.width - 4, RowHeight - 2, y);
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
        return Label(rect, label, 26);
    }

    internal void Dispose()
    {
        if (root == null) return;
        root.gameObject.SetActive(false);
        foreach (var button in controls)
            if (button != null) button.onClick.RemoveAllListeners();
        controls.Clear();
        UnityEngine.Object.Destroy(root.gameObject);
        root = null;
    }
}
