using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Second page on the existing tracked-device settings canvas, not a head-locked HUD.</summary>
public sealed class VRComfortPanel : MonoBehaviour
{
    private readonly List<GameObject> suppressed = new();
    private readonly List<(TMP_Text label, Func<string> value)> labels = new();
    private RectTransform page;
    private Button template;
    private Action apply;

    public static void Build(GameObject check, Action apply)
    {
        if (check == null || check.transform.parent == null) return;
        var root = check.transform.parent;
        if (root.TryGetComponent<VRComfortPanel>(out _)) return;
        var button = root.Find("SnapTurnButton")?.GetComponent<Button>();
        if (button == null) return;
        var panel = root.gameObject.AddComponent<VRComfortPanel>();
        panel.Setup(button, apply);
    }

    private void Setup(Button source, Action applyChanges)
    {
        template = source;
        apply = applyChanges;
        var go = new GameObject("VR comfort detail", typeof(RectTransform));
        page = (RectTransform)go.transform;
        page.SetParent(transform, false);
        page.anchorMin = Vector2.zero; page.anchorMax = Vector2.one;
        page.offsetMin = page.offsetMax = Vector2.zero;
        go.SetActive(false);

        AddButton(transform, -630, -365, 470, 115, () => "Комфорт VR", Open, false);
        AddButton(page, 0, 400, 900, 108, () => "Комфорт VR  /  Назад", Close, false);
        AddButton(page, 0, 256, 1220, 96, () => $"Шаг поворота: {VRComfortProfile.SnapAngle}°",
            VRComfortProfile.NextAngle);
        AddButton(page, 0, 143, 1220, 96, () => $"Скорость ходьбы: {VRComfortProfile.WalkPercent}%",
            VRComfortProfile.NextSpeed);
        AddButton(page, 0, 30, 1220, 96, () => VRComfortProfile.LeftHanded
            ? "Левша: ходьба справа, поворот слева" : "Правша: ходьба слева, поворот справа", VRComfortProfile.SwapHands);
        AddButton(page, 0, -83, 1220, 96, () => VRComfortProfile.SeatCentimetres == 0 ? "Высота: стоя"
            : $"Высота: сидя  +{VRComfortProfile.SeatCentimetres} см", VRComfortProfile.NextHeight);
        AddButton(page, 0, -196, 1220, 96, () => PracticeTutorial.Hidden ? "Подсказки: выкл." : "Подсказки: вкл.",
            () => PracticeTutorial.SetHidden(!PracticeTutorial.Hidden));
        AddButton(page, 0, -309, 1220, 96, () => PracticeTutorial.Progress == PracticeStep.None ?
            "Обучение: с первого действия" : "Пройти обучение заново", PracticeTutorial.ResetPractice);
        AddButton(page, 0, -422, 1220, 96, () => VRComfortProfile.HitStopEnabled ?
            "Микрозамедление боя: вкл." : "Микрозамедление боя: выкл.", VRComfortProfile.ToggleHitStop);
    }

    private void AddButton(Transform parent, float x, float y, float w, float h,
        Func<string> caption, Action clicked, bool setting = true)
    {
        var b = Instantiate(template, parent, false);
        b.name = "VR / " + caption();
        var r = (RectTransform)b.transform;
        r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f);
        r.sizeDelta = new Vector2(w, h);
        r.anchoredPosition = new Vector2(x, y);
        var label = b.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
        {
            label.enableAutoSizing = true;
            label.fontSizeMin = 29; label.fontSizeMax = 52;
            label.text = caption();
            if (setting) labels.Add((label, caption));
        }
        // Never inherit the template's persistent SnapTurn() listener.
        b.onClick = new Button.ButtonClickedEvent();
        b.onClick.AddListener(() =>
        {
            clicked();
            if (!setting) return;
            apply?.Invoke();
            Refresh();
            JsonPrefs.Save();
        });
        b.interactable = true;
        b.gameObject.SetActive(true);
    }

    private void Open()
    {
        suppressed.Clear();
        foreach (Transform child in transform)
        {
            if (child == page || !child.gameObject.activeSelf || child.name == "Panel") continue;
            suppressed.Add(child.gameObject);
            child.gameObject.SetActive(false);
        }
        Refresh();
        page.gameObject.SetActive(true);
        page.SetAsLastSibling();
    }

    private void Refresh()
    {
        foreach (var row in labels) row.label.text = row.value();
    }

    private void Close()
    {
        if (page == null) return;
        page.gameObject.SetActive(false);
        foreach (var sibling in suppressed) if (sibling != null) sibling.SetActive(true);
        suppressed.Clear();
    }

    private void OnDisable()
    {
        if (page != null && page.gameObject.activeSelf) Close();
    }
}
