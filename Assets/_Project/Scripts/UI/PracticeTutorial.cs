using System;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[Flags]
public enum PracticeStep { None = 0, Grab = 1, Fire = 2, Reload = 4, Belt = 8, All = Grab | Fire | Reload | Belt }

/// <summary>Four game actions in any order. Never gates a door, pauses combat, or reads raw input.</summary>
public sealed class PracticeTutorial : MonoBehaviour
{
    private const string ProgressKey = "TD.Tutorial.Practice.v1";
    private const string DisabledKey = "TD.Tutorial.Disabled.v1";
    private static PracticeTutorial active;
    public static PracticeStep Progress => (PracticeStep)JsonPrefs.GetInt(ProgressKey, 0) & PracticeStep.All;
    public static bool Hidden => JsonPrefs.GetInt(DisabledKey, 0) == 1;

    private PracticeStep completed;
    private int observedShots;
    private TMP_Text board;
    private TMP_Text wrist;
    private GameObject wristCard;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        active = null;
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
    }

    private static void OnScene(Scene scene, LoadSceneMode mode)
    {
        var owner = PlayerHealth.Current;
        if (owner == null || owner.gameObject.scene != scene || scene.buildIndex < GameState.UpgradeShopScene ||
            Hidden || Progress == PracticeStep.All || owner.TryGetComponent<PracticeTutorial>(out _)) return;
        owner.gameObject.AddComponent<PracticeTutorial>();
    }

    public static void SetHidden(bool hidden) => JsonPrefs.SetInt(DisabledKey, hidden ? 1 : 0);
    public static void ResetPractice()
    {
        JsonPrefs.DeleteKey(ProgressKey);
        SetHidden(false);
    }

    public static PracticeStep Record(PracticeStep previous, PracticeStep action) =>
        (previous | action) & PracticeStep.All;

    // Called only after an insert actually succeeds or after a magazine reaches a belt slot.
    public static void MagazineInserted(VRGun gun)
    {
        if (active != null && gun != null && VRGun.Held == gun) active.Mark(PracticeStep.Reload);
    }
    public static void MagazineStored() { if (active != null) active.Mark(PracticeStep.Belt); }

    private int ShotCount => RangeLane.Current != null ? RangeLane.Current.Shots : GameState.ShotsFired;

    private void Awake()
    {
        active = this;
        completed = Progress;
        observedShots = ShotCount;
    }

    private void Start()
    {
        var hud = GetComponentInChildren<WristHud>(true);
        var canvas = hud != null ? hud.GetComponentInChildren<Canvas>(true) : null;
        if (canvas != null) wrist = MakeWristCard(canvas.transform);
        var camera = GetComponentInChildren<Camera>();
        if (camera != null && (gameObject.scene.buildIndex == GameState.FirstFloorScene || RangeLane.Current != null))
            board = MakeStartCard(camera);
        Refresh();
    }

    private void LateUpdate()
    {
        if (VRGun.Held != null) Mark(PracticeStep.Grab);
        int shots = ShotCount;
        if (shots > observedShots) Mark(PracticeStep.Fire);
        observedShots = shots; // a range scoreboard can be reset independently of this lesson
    }

    private void Mark(PracticeStep step)
    {
        var updated = Record(completed, step);
        if (updated == completed) return;
        completed = updated;
        JsonPrefs.SetInt(ProgressKey, (int)completed);
        Refresh();
        if (completed != PracticeStep.All) return;
        enabled = false;
        Destroy(this, 5f);
    }

    private static TMP_FontAsset Font() => Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");

    private TMP_Text MakeWristCard(Transform canvas)
    {
        wristCard = new GameObject("Practice hint", typeof(RectTransform), typeof(Image));
        wristCard.transform.SetParent(canvas, false);
        var rect = (RectTransform)wristCard.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
        rect.pivot = new Vector2(.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -3f);
        rect.sizeDelta = new Vector2(200f, 50f);
        var bg = wristCard.GetComponent<Image>();
        bg.color = new Color(.035f, .075f, .09f, .96f);
        bg.raycastTarget = false;
        var go = new GameObject("Hint", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(rect, false);
        var r = (RectTransform)go.transform;
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(5f, 2f); r.offsetMax = new Vector2(-5f, -2f);
        var txt = go.GetComponent<TextMeshProUGUI>();
        if (Font() is TMP_FontAsset font) txt.font = font;
        txt.fontSize = 11f; txt.raycastTarget = false; txt.alignment = TextAlignmentOptions.MidlineLeft;
        return txt;
    }

    private TMP_Text MakeStartCard(Camera cam)
    {
        var go = new GameObject("Practice / arrival brief");
        SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        Vector3 flat = Vector3.ProjectOnPlane(cam.transform.forward, Vector3.up);
        if (flat.sqrMagnitude < .01f) flat = transform.forward;
        var rot = Quaternion.LookRotation(flat.normalized, Vector3.up);
        float eye = Mathf.Clamp(cam.transform.position.y - transform.position.y, 1f, 2.2f);
        go.transform.SetPositionAndRotation(new Vector3(cam.transform.position.x, transform.position.y + eye - .08f,
            cam.transform.position.z) + rot * new Vector3(-.72f, 0, 1.65f), rot);
        var txt = go.AddComponent<TextMeshPro>();
        if (Font() is TMP_FontAsset font) txt.font = font;
        txt.rectTransform.sizeDelta = new Vector2(1.02f, .5f);
        txt.fontSize = .26f; txt.alignment = TextAlignmentOptions.Center; txt.raycastTarget = false;
        return txt;
    }

    private void Refresh()
    {
        int count = 0;
        foreach (PracticeStep s in Steps) if ((completed & s) != 0) count++;
        string hint = (completed & PracticeStep.Grab) == 0 ? "Возьми пушку: сожми боковую кнопку контроллера." :
            (completed & PracticeStep.Fire) == 0 ? "Держи пушку и нажми курок этой же руки." :
            (completed & PracticeStep.Belt) == 0 ? "Отпусти запасной магазин у свободной ячейки пояса." :
            (completed & PracticeStep.Reload) == 0 ? "У пустой пушки поднеси магазин. Затем сожми свободную руку у кольца и отведи её." :
            "Все четыре действия освоены.";
        if (wrist != null) wrist.text = $"<color=#63F0D8>ПРАКТИКА   {count}/4</color>\n{hint}";
        if (board != null) board.text = $"<color=#63F0D8>ПРАКТИКА  /  {count} ИЗ 4</color>\n{hint}\n<size=82%>Подсказка также на запястье. Проход свободен.</size>";
    }

    private static readonly PracticeStep[] Steps = { PracticeStep.Grab, PracticeStep.Fire, PracticeStep.Reload, PracticeStep.Belt };

    private void OnDestroy()
    {
        if (active == this) active = null;
        if (board != null) Destroy(board.gameObject);
        if (wristCard != null) Destroy(wristCard);
    }
}
