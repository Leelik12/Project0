using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class RunHistoryPanel
{
    private readonly GameObject overlay;
    private readonly TMP_Text records;

    public static RunHistoryPanel Attach(GameObject menu, GameObject buttonTemplate)
    {
        if (menu == null || buttonTemplate == null || !buttonTemplate.TryGetComponent<Button>(out _)) return null;
        return new RunHistoryPanel(menu, buttonTemplate);
    }

    private RunHistoryPanel(GameObject menu, GameObject template)
    {
        var open = MakeButton(template, menu.transform, "История", new Vector2(0, 5), new Vector2(370, 115));
        var go = new GameObject("Run History Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.SetActive(false);
        go.transform.SetParent(menu.transform, false);
        var bounds = (RectTransform)go.transform;
        bounds.anchorMin = Vector2.zero;
        bounds.anchorMax = Vector2.one;
        bounds.offsetMin = bounds.offsetMax = Vector2.zero;
        go.GetComponent<Image>().color = new Color(0.026f, 0.034f, 0.055f, 1f);
        overlay = go;
        var font = template.GetComponentInChildren<TMP_Text>(true)?.font;
        var accent = new Color(0.98f, 0.28f, 0.37f, 1f);
        SetText("Title", "Архив забегов", font, go.transform, new Vector2(-190, 385), new Vector2(1160, 105), 76, accent);
        records = SetText("Run Records", "", font, go.transform, new Vector2(0, -68), new Vector2(1470, 735), 43, new Color(.90f, .93f, 1f));
        records.lineSpacing = 11;
        var close = MakeButton(template, go.transform, "Назад", new Vector2(650, 400), new Vector2(330, 115));
        close.onClick.AddListener(Close);
        open.onClick.AddListener(Open);
    }

    internal static Button MakeButton(GameObject template, Transform parent, string label, Vector2 position, Vector2 size)
    {
        var copy = UnityEngine.Object.Instantiate(template, parent, false);
        copy.name = label;
        var rect = (RectTransform)copy.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = copy.GetComponentInChildren<TMP_Text>(true);
        if (text != null) text.text = UiText.Widen(label);
        var button = copy.GetComponent<Button>();
        button.interactable = true;
        button.onClick = new Button.ButtonClickedEvent();
        copy.SetActive(true);
        return button;
    }

    internal static TMP_Text SetText(string name, string content, TMP_FontAsset font, Transform parent,
        Vector2 position, Vector2 size, float fontSize, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var text = go.GetComponent<TMP_Text>();
        if (font != null) text.font = font;
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = TextAlignmentOptions.TopLeft;
        text.raycastTarget = false;
        text.text = UiText.Widen(content);
        return text;
    }

    public void Open()
    {
        var entries = RunHistory.Recent(GameState.RunHistoryJson);
        var text = new StringBuilder($"Рекорд: {RunHistory.Best(GameState.RunHistoryJson)}\n\n");
        if (entries.Count == 0) text.Append("Заверши забег, чтобы увидеть его здесь.");
        for (int i = 0; i < entries.Count; i++)
        {
            var run = entries[i];
            int seconds = float.IsNaN(run.Seconds) ? 0 : (int)Mathf.Clamp(run.Seconds, 0f, 86400f);
            var outcome = run.Won ? "Победа" : "Поражение";
            var difficulty = run.Hard ? "Сложно" : "Легко";
            if (run.Hardcore) difficulty += " / ХК";
            text.AppendLine($"{i + 1:00}. {outcome} / {run.Floor}/{GameState.FloorCount} / {run.Score} очк. / {seconds / 60:00}:{seconds % 60:00} / {difficulty}");
        }
        records.text = UiText.Widen(text.ToString().TrimEnd());
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
    }

    public void Close() => overlay.SetActive(false);
}
