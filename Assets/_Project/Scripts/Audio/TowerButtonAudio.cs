using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent, RequireComponent(typeof(Button))]
public sealed class TowerButtonAudio : MonoBehaviour, IPointerEnterHandler
{
    Button button;
    void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(TowerSoundscape.Click);
    }
    void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(TowerSoundscape.Click);
    }
    public void OnPointerEnter(PointerEventData e)
    {
        if (button != null && button.IsActive() && button.IsInteractable()) TowerSoundscape.Hover();
    }
}
