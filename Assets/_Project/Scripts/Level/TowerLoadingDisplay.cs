using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class TowerLoadingDisplay : MonoBehaviour
{
    private static readonly string[] Tips =
    {
        "Запасной магазин удобнее держать на поясе",
        "В магазине можно сохранить эдди на следующий этаж",
        "Испытание этажа открывает бонусную карточку",
        "Готовность имплантов видна на запястье"
    };
    private static readonly Color Ink = new(.93f, .95f, 1f);
    private static readonly Color Accent = new(.96f, .30f, .40f);
    private RectTransform fill;
    private TMP_Text counter;
    private int displayed = -1;

    public static TowerLoadingDisplay Create(int sceneIndex)
    {
        Camera camera = Camera.main;
        if (camera == null) return null;
        var go = new GameObject("Tower transit", typeof(RectTransform), typeof(Canvas));
        var display = go.AddComponent<TowerLoadingDisplay>();
        display.Build(camera, sceneIndex);
        return display;
    }

    private void Build(Camera camera, int sceneIndex)
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = camera;
        canvas.sortingOrder = 20;
        var root = (RectTransform)transform;
        root.sizeDelta = new Vector2(740, 330);
        root.localScale = Vector3.one * .0014f;
        Vector3 flat = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
        if (flat.sqrMagnitude < .01f) flat = Vector3.forward;
        root.SetPositionAndRotation(camera.transform.position + flat.normalized * 1.65f + Vector3.down * .07f,
            Quaternion.LookRotation(flat.normalized, Vector3.up));

        AddBox("Background", root, Vector2.zero, root.sizeDelta, new Color(.028f, .035f, .057f, .96f));
        AddBox("Line", root, new Vector2(-335, 84), new Vector2(6, 48), Accent);
        var font = Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        Text("Sector", "МЕГАБАШНЯ / ТРАНЗИТ", root, new Vector2(0, 100), 29, Accent, font);
        string title = sceneIndex == GameState.UpgradeShopScene
            ? "К РИППЕРДОКУ"
            : $"ЭТАЖ {GameState.FloorForScene(sceneIndex):00} / {CampaignRoute.Destination(sceneIndex)}";
        Text("Destination", title, root, new Vector2(0, 52), 43, Ink, font);
        Text("Hint", Tips[(sceneIndex + Tips.Length) % Tips.Length], root, new Vector2(0, -37), 23, Ink, font);
        var track = AddBox("Track", root, new Vector2(0, -91), new Vector2(620, 7), new Color(.2f, .22f, .3f));
        fill = AddBox("Progress", track, Vector2.zero, new Vector2(0, 7), Accent);
        fill.anchorMin = fill.anchorMax = new Vector2(0, .5f);
        fill.pivot = new Vector2(0, .5f);
        counter = Text("Percent", "", root, new Vector2(0, -125), 23, Accent, font);
        SetProgress(0f);
    }

    public void SetProgress(float progress)
    {
        progress = Mathf.Clamp01(progress);
        var percent = Mathf.RoundToInt(progress * 100f);
        if (percent == displayed) return;
        displayed = percent;
        fill.sizeDelta = new Vector2(progress * 620f, 7f);
        counter.text = $"{percent}%";
    }

    private static RectTransform AddBox(string name, RectTransform parent, Vector2 position, Vector2 size, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        var image = go.GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    private static TMP_Text Text(string name, string content, RectTransform parent, Vector2 at, float size,
        Color color, TMP_FontAsset font)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        var rect = (RectTransform)go.transform;
        rect.SetParent(parent, false);
        rect.anchoredPosition = at;
        rect.sizeDelta = new Vector2(680, 66);
        var text = go.GetComponent<TMP_Text>();
        if (font != null) text.font = font;
        text.alignment = TextAlignmentOptions.Center;
        text.fontSize = size;
        text.color = color;
        text.raycastTarget = false;
        text.text = UiText.Widen(content);
        return text;
    }
}
