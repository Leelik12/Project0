using TMPro;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>Independent persistent gain for the Music group. Other mixer groups are untouched.</summary>
public sealed class MusicVolumeControl : MonoBehaviour
{
    public const string Parameter = "MusicVolume";
    const string Pref = "Project0.Audio.Music01";
    Slider slider;
    AudioMixer mixer;
    bool changed;
    public static float Saved => Mathf.Clamp01(JsonPrefs.GetFloat(Pref, 1f));
    public static float Decibels(float level) =>
        level <= .0001f ? -80f : Mathf.Log10(Mathf.Clamp01(level)) * 20f;

    public static void ApplySaved(AudioMixerGroup group)
    {
        if (group != null) group.audioMixer.SetFloat(Parameter, Decibels(Saved));
    }
    public static void Install(SettingsMenuEnv env)
    {
        if (env == null || env.volumeSlider == null || env.audioMixer == null) return;
        var panel = env.volumeSlider.transform.parent;
        if (panel == null || panel.Find("MusicVolumeSlider") != null) return;
        var envLabel = panel.Find("EnvironmentVolumeText") as RectTransform;
        var envSlider = env.volumeSlider.transform as RectTransform;
        if (envLabel == null || envSlider == null) return;

        // Reserve three rows between the header and difficulty options of the existing world-space canvas.
        SetY(panel.Find("GunVolumeText") as RectTransform, 213f);
        SetY(panel.Find("GunVolumeSlider") as RectTransform, 188f);
        SetY(envLabel, 73f); SetY(envSlider, 48f);
        var label = Instantiate(envLabel, panel, false);
        label.name = "MusicVolumeText";
        var text = label.GetComponent<TMP_Text>();
        if (text != null) { text.text = UiText.Widen("Громкость музыки"); text.raycastTarget = false; }
        SetY(label, -67f);
        var copy = Instantiate(env.volumeSlider, panel, false);
        copy.name = "MusicVolumeSlider";
        SetY(copy.transform as RectTransform, -92f);
        copy.onValueChanged = new Slider.SliderEvent();
        copy.SetValueWithoutNotify(Saved);
        var bind = copy.gameObject.AddComponent<MusicVolumeControl>();
        bind.slider = copy; bind.mixer = env.audioMixer;
        copy.onValueChanged.AddListener(bind.SetVolume);
    }
    static void SetY(RectTransform rect, float y)
    {
        if (rect != null) rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y);
    }
    void SetVolume(float value)
    {
        float level = Mathf.Clamp01(value);
        JsonPrefs.SetFloat(Pref, level);
        changed = true;
        if (mixer != null) mixer.SetFloat(Parameter, Decibels(level));
    }
    void OnDisable()
    {
        if (changed) { JsonPrefs.Save(); changed = false; }
    }
    void OnDestroy()
    {
        if (slider != null) slider.onValueChanged.RemoveListener(SetVolume);
    }
}
