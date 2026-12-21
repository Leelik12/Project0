using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class ArcadeModeMenu : MonoBehaviour
{
    private GameObject overlay, template;
    private TMP_FontAsset font;
    private TMP_Text arenaRecord, trialRecord, result;
    private Button previous, next;
    private int floor = 1;
    private static readonly string[] Names = {"Первый этаж", "Подвал", "Высотка", "Малый босс", "Крыша"};

    public static void Attach(GameObject menu, GameObject buttonTemplate)
    {
        if (menu == null || buttonTemplate == null || !buttonTemplate.TryGetComponent<Button>(out _) ||
            menu.TryGetComponent<ArcadeModeMenu>(out _)) return;
        menu.AddComponent<ArcadeModeMenu>().Build(buttonTemplate);
    }

    private void Build(GameObject source)
    {
        template = source;
        var sample = source.GetComponentInChildren<TMP_Text>(true);
        font = sample != null ? sample.font : null;
        ButtonAt("Режимы", transform, 500, 177, 370, 110).onClick.AddListener(Open);

        overlay = new GameObject("Arcade selection", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        overlay.SetActive(false);
        overlay.transform.SetParent(transform, false);
        var r = (RectTransform)overlay.transform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        overlay.GetComponent<Image>().color = new Color(.028f,.037f,.062f,1f);
        var cyan = new Color(.48f,.89f,1f);
        var cream = new Color(.95f,.95f,.98f);

        Label("ИСПЫТАНИЯ", 0, 398, 1100, 100, 72, cyan);
        Label("Снаряжение стартовое. Сохранение кампании не меняется.", 0, 317, 1580, 66, 42, cream);
        Label("ВОЛНЫ", -435, 193, 715, 85, 60, cream);
        Label("Выживай на первом этаже.\nМежду волнами: +12 здоровья.", -435, 68, 740, 152, 42, cream);
        arenaRecord = Label("", -435, -100, 735, 80, 46, cyan);
        ButtonAt("В бой", overlay.transform, -435, -232, 510, 118).onClick.AddListener(() => ArcadeModes.Begin(ArcadeKind.Waves, 1));

        Label("НА ВРЕМЯ", 435, 193, 755, 85, 60, cream);
        Label("Зачисти выбранный этаж.\nНа крыше победи босса.", 435, 77, 740, 145, 42, cream);
        previous = ButtonAt("<", overlay.transform, 104, -92, 100, 100);
        next = ButtonAt(">", overlay.transform, 780, -92, 100, 100);
        previous.onClick.AddListener(() => SelectFloor(-1));
        next.onClick.AddListener(() => SelectFloor(1));
        trialRecord = Label("", 442, -92, 555, 130, 41, cyan);
        ButtonAt("На старт", overlay.transform, 435, -232, 520, 118).onClick.AddListener(() => ArcadeModes.Begin(ArcadeKind.FloorTrial, floor));
        result = Label("", 0, -343, 1670, 76, 43, cream);
        ButtonAt("Назад", overlay.transform, 0, -446, 360, 100).onClick.AddListener(() => overlay.SetActive(false));
    }

    private void Start()
    {
        if (!ArcadeModes.ShowResultInMenu || overlay == null) return;
        ArcadeModes.ShowResultInMenu = false;
        Open();
    }

    private void OnDisable() { if (overlay != null) overlay.SetActive(false); }

    private void SelectFloor(int delta) { floor = Mathf.Clamp(floor + delta, 1, GameState.FloorCount); Refresh(); }
    private void Open()
    {
        if (overlay == null) return;
        if (ArcadeModes.Floor >= 1 && ArcadeModes.Floor <= GameState.FloorCount) floor = ArcadeModes.Floor;
        Refresh();
        overlay.SetActive(true);
        overlay.transform.SetAsLastSibling();
    }

    private void Refresh()
    {
        int wave = ArcadeModes.Best(ArcadeKind.Waves, 1, GameState.Difficulty);
        int cs = ArcadeModes.Best(ArcadeKind.FloorTrial, floor, GameState.Difficulty);
        arenaRecord.text = UiText.Widen($"Рекорд волн: {wave}");
        trialRecord.text = UiText.Widen($"{floor}. {Names[floor - 1]}\n" + (cs > 0 ? ArcadeModes.Clock(cs) : "Нет рекорда"));
        result.text = UiText.Widen(ArcadeModes.LastResult);
        previous.interactable = floor > 1;
        next.interactable = floor < GameState.FloorCount;
    }

    private TMP_Text Label(string s, int x, int y, int w, int h, float size, Color color)
    {
        var go = new GameObject("Arcade label", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(overlay.transform, false);
        Place((RectTransform)go.transform, x,y,w,h);
        var text = go.GetComponent<TMP_Text>();
        if (font != null) text.font = font;
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.color = color;
        text.enableAutoSizing = true;
        text.fontSizeMax = size;
        text.fontSizeMin = .68f * size;
        text.text = UiText.Widen(s);
        return text;
    }

    private Button ButtonAt(string label, Transform parent, int x, int y, int w, int h)
    {
        var copy = Instantiate(template, parent, false);
        copy.name = "Arcade / " + label;
        Place((RectTransform)copy.transform, x,y,w,h);
        var b = copy.GetComponent<Button>();
        b.onClick = new Button.ButtonClickedEvent(); // discard serialized Continue() listener
        b.interactable = true;
        var t = copy.GetComponentInChildren<TMP_Text>(true);
        if (t != null) { t.text = UiText.Widen(label); t.enableAutoSizing = true; t.fontSizeMin = 34; t.fontSizeMax = 66; }
        copy.SetActive(true);
        return b;
    }

    private static void Place(RectTransform r, int x, int y, int w, int h)
    {
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f,.5f);
        r.anchoredPosition = new Vector2(x,y);
        r.sizeDelta = new Vector2(w,h);
    }
}
