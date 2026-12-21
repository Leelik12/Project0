using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>One positional communications channel for all enemies. Called by real sight, reload, threat and kill events.</summary>
public sealed class EnemyRadio : MonoBehaviour
{
    public enum Cue { Spotted, Reload, Grenade, AllyDown }
    public const string Bank = "TowerRadio/";
    public const int VariantCount = 3;
    const float VoiceRange = 24f;
    const float WitnessRange = 10f;
    const float AirGap = .24f;
    static EnemyRadio instance;

    readonly AudioClip[,] clips = new AudioClip[4, VariantCount];
    readonly int[] lastVariant = {-1, -1, -1, -1};
    readonly float[] nextByCue = new float[4];
    readonly Dictionary<int, float> nextSpeaker = new();
    AudioSource radio;
    Transform speaker;
    Cue playing;
    float freeAt;
    bool paused, resume;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (instance != null) return;
        var root = new GameObject("Enemy radio");
        DontDestroyOnLoad(root);
        root.AddComponent<EnemyRadio>();
    }
    void Awake()
    {
        instance = this;
        radio = gameObject.AddComponent<AudioSource>();
        var settings = Resources.Load<MusicSettings>("MusicSettings");
        var groups = settings != null && settings.mixerGroup != null
            ? settings.mixerGroup.audioMixer.FindMatchingGroups("Master/Environment") : null;
        if (groups != null && groups.Length != 0) radio.outputAudioMixerGroup = groups[0];

        radio.playOnAwake = false; radio.spatialBlend = 1f; radio.dopplerLevel = 0f;
        radio.rolloffMode = AudioRolloffMode.Linear;
        radio.minDistance = 3f; radio.maxDistance = VoiceRange;
        radio.priority = 77;
        GameEvents.EnemyKilled += WitnessDeath;
        GameEvents.PauseChanged += Pause;
        SceneManager.activeSceneChanged += ResetFloor;
    }
    void OnDestroy()
    {
        GameEvents.EnemyKilled -= WitnessDeath;
        GameEvents.PauseChanged -= Pause;
        SceneManager.activeSceneChanged -= ResetFloor;
        if (instance == this) instance = null;
    }
    void ResetFloor(Scene previous, Scene next)
    {
        radio.Stop(); speaker = null; freeAt = 0f; paused = resume = false;
        nextSpeaker.Clear();
        System.Array.Clear(nextByCue, 0, nextByCue.Length);
    }
    void Pause(bool value)
    {
        if (paused == value) return;
        paused = value;
        if (paused)
        {
            resume = radio.isPlaying;
            if (resume) radio.Pause();
        }
        else if (resume) { radio.UnPause(); resume = false; }
    }

    public static string ClipId(Cue cue, int variant) => cue.ToString() + "_" + (variant + 1);

    // Reproducibly skips the last-played variant without allocation or unbounded rerolls.
    public static int VariantFromRoll(int last, int roll)
    {
        bool previous = last >= 0 && last < VariantCount;
        int n = previous ? VariantCount - 1 : VariantCount;
        int pick = Mathf.Clamp(roll, 0, n - 1);
        return previous && pick >= last ? pick + 1 : pick;
    }
    public static bool Interrupts(Cue incoming, Cue active) => incoming == Cue.Grenade && active != Cue.Grenade;

    public static void VoiceSpotted(EnemyStateManager who) { if (instance != null) instance.Play(who, Cue.Spotted); }
    public static void VoiceReload(EnemyStateManager who) { if (instance != null) instance.Play(who, Cue.Reload); }
    public static void VoiceGrenade(EnemyStateManager who) { if (instance != null) instance.Play(who, Cue.Grenade); }

    void WitnessDeath(EnemyHealth enemy)
    {
        if (paused || enemy == null || Time.time < freeAt || Time.time < nextByCue[(int)Cue.AllyDown]) return;
        var enemies = EnemyManager.AllEnemies;
        EnemyStateManager witness = null;
        float best = WitnessRange * WitnessRange;
        var fallen = enemy.GetComponentInParent<EnemyStateManager>();
        Vector3 lost = enemy.transform.position;
        for (int i = 0; i < enemies.Count; i++)
        {
            var other = enemies[i];
            if (other == null || !other.isActiveAndEnabled || other == fallen || other.gameObject == enemy.gameObject
                || other.gameObject.scene != enemy.gameObject.scene
                || (other.CurrentState != other.AgroState && other.CurrentState != other.AttackState)) continue;
            float sq = (other.transform.position - lost).sqrMagnitude;
            if (sq < best && CanSpeak(other, Time.time, Cue.AllyDown))
            {
                best = sq; witness = other;
            }
        }
        Play(witness, Cue.AllyDown);
    }
    bool CanSpeak(EnemyStateManager who, float now, Cue cue)
    {
        if (who == null || !who.isActiveAndEnabled || who.IsStunned || who.CurrentState == who.DeathState)
            return false;
        if (cue != Cue.Grenade && nextSpeaker.TryGetValue(who.GetInstanceID(), out float next) && now < next)
            return false;
        var listener = who.playerHead != null ? who.playerHead : who.player;
        return listener != null && (who.transform.position - listener.position).sqrMagnitude <= VoiceRange * VoiceRange;
    }
    void Play(EnemyStateManager who, Cue cue)
    {
        if (paused || Time.timeScale <= .001f) return;
        var now = Time.time;
        int idx = (int)cue;
        if (now < nextByCue[idx] || (now < freeAt && !Interrupts(cue, playing)) || !CanSpeak(who, now, cue))
            return;

        int previous = lastVariant[idx];
        int variant = VariantFromRoll(previous, Random.Range(0, previous < 0 ? VariantCount : VariantCount - 1));
        var clip = clips[idx, variant];
        if (clip == null) clips[idx, variant] = clip = Resources.Load<AudioClip>(Bank + ClipId(cue, variant));
        if (clip == null) return;
        lastVariant[idx] = variant;
        nextByCue[idx] = now + (cue == Cue.Spotted ? 4.5f : cue == Cue.Reload ? 7f : cue == Cue.AllyDown ? 6f : 2.4f);
        nextSpeaker[who.GetInstanceID()] = now + 5.5f;
        speaker = who.transform;
        UpdatePosition();
        radio.Stop();
        radio.clip = clip;
        radio.pitch = 1f + ((who.GetInstanceID() & 31) - 15) * .003f;
        radio.volume = cue == Cue.Grenade ? .77f : .65f;
        radio.Play();
        playing = cue;
        freeAt = now + clip.length / radio.pitch + AirGap;
    }
    void UpdatePosition()
    {
        if (speaker != null) transform.position = speaker.position + Vector3.up * 1.55f;
    }
    void LateUpdate()
    {
        if (radio.isPlaying) UpdatePosition();
    }
}
