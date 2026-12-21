using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>End-of-run audio: anchor the collapsing rotor, then open into a short musical resolution.</summary>
public sealed class AudioTakeover : MonoBehaviour
{
    public const string ImpactId = "RotorBreak";
    public const string ResolutionId = "TowerResolution";
    static AudioTakeover instance;
    AudioSource impact, resolution;
    bool played;
    float startUnscaled;

    public static float ScoreGain
    {
        get
        {
            if (instance == null || !instance.played) return 1f;
            float age = Time.unscaledTime - instance.startUnscaled;
            if (age <= .4f) return Mathf.Lerp(1f, .29f, Mathf.Clamp01(age / .4f));
            return Mathf.Lerp(.29f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((age - 2.4f) / 1.25f)));
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var root = new GameObject("Victory audio");
        DontDestroyOnLoad(root);
        root.AddComponent<AudioTakeover>();
    }
    void Awake()
    {
        instance = this;
        var musicSettings = Resources.Load<MusicSettings>("MusicSettings");
        var music = musicSettings != null ? musicSettings.mixerGroup : null;
        var environment = music != null ? music.audioMixer.FindMatchingGroups("Master/Environment") : null;
        impact = Make("Rotor collapse", environment != null && environment.Length > 0 ? environment[0] : null, .84f, .43f);
        resolution = Make("Afterimage", music, 0f, .66f);
        SceneManager.activeSceneChanged += Reset;
    }
    AudioSource Make(string id, AudioMixerGroup group, float spatial, float volume)
    {
        var anchor = new GameObject(id);
        anchor.transform.SetParent(transform, false);
        var source = anchor.AddComponent<AudioSource>();
        source.playOnAwake = false; source.ignoreListenerPause = true;
        source.spatialBlend = spatial; source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 9f; source.maxDistance = 120f;
        source.priority = 52; source.volume = volume;
        source.outputAudioMixerGroup = group;
        return source;
    }
    void Reset(Scene previous, Scene next)
    {
        impact.Stop();
        // Keep the 2D musical tail over the actual results scene, not over a quit/retry.
        if (played && previous.name == "BossFight" && next.name == "LobbyScene" && GameState.GameOver) return;
        resolution.Stop(); played = false;
    }
    public static void Sting(Vector3 position)
    {
        if (instance == null || instance.played) return;
        instance.played = true;
        instance.startUnscaled = Time.unscaledTime;
        instance.impact.transform.position = position;
        var a = instance.impact;
        var b = instance.resolution;
        if (a.clip == null) a.clip = Resources.Load<AudioClip>(EnemyRadio.Bank + ImpactId);
        if (b.clip == null) b.clip = Resources.Load<AudioClip>(EnemyRadio.Bank + ResolutionId);
        double start = AudioSettings.dspTime + .075;
        if (a.clip != null) a.PlayScheduled(start);
        if (b.clip != null) b.PlayScheduled(start + .21);
    }
    void OnDestroy()
    {
        SceneManager.activeSceneChanged -= Reset;
        if (instance == this) instance = null;
    }
}
