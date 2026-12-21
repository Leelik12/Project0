using UnityEngine;
using UnityEngine.UI;

public class DamageVignette : MonoBehaviour
{
    private const float MinAlpha = .35f, MaxAlpha = .85f, FadeTime = .6f;
    private static readonly Texture2D[] textures = new Texture2D[5];
    private static AudioClip heartbeatClip;
    private RawImage flash, critical;
    private Canvas canvas;
    private AudioSource heartbeat;
    private float alpha, lowHealth, beatClock;
    private bool paused;

    public static DamageVignette Create(Transform owner)
    {
        var go = new GameObject("DamageVignette");
        go.transform.SetParent(owner, false);
        return go.AddComponent<DamageVignette>();
    }

    private void Awake()
    {
        canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceCamera;
        canvas.sortingOrder = 1000;
        critical = MakeImage("Critical health");
        critical.texture = TextureFor(0);
        flash = MakeImage("Damage direction");
    }

    private RawImage MakeImage(string imageName)
    {
        var go = new GameObject(imageName, typeof(RectTransform), typeof(CanvasRenderer));
        go.transform.SetParent(transform, false);
        var rect = (RectTransform)go.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = go.AddComponent<RawImage>();
        image.raycastTarget = false;
        image.enabled = false;
        return image;
    }

    public void Flash(float strength, Vector3? source = null)
    {
        if (!AttachToCamera() || strength <= 0f) return;
        var cameraTransform = canvas.worldCamera.transform;
        int direction = source.HasValue ? Direction(cameraTransform.forward, source.Value - cameraTransform.position) : 0;
        flash.texture = TextureFor(direction);
        alpha = Mathf.Max(alpha, Mathf.Clamp(MinAlpha + strength * 2f, MinAlpha, MaxAlpha));
        flash.enabled = true;
        flash.color = new Color(.8f, .045f, .068f, alpha);
    }

    // 0 = full rim, 1 = forward, 2 = right, 3 = rear, 4 = left. Looking up/down
    // must not flip the cue; the front/back mapping is relative to head yaw.
    public static int Direction(Vector3 forward, Vector3 offset)
    {
        forward.y = offset.y = 0f;
        if (forward.sqrMagnitude < .00001f || offset.sqrMagnitude < .001f) return 0;
        forward.Normalize();
        var right = Vector3.Cross(Vector3.up, forward);
        float z = Vector3.Dot(forward, offset), x = Vector3.Dot(right, offset);
        return Mathf.Abs(z) >= Mathf.Abs(x) ? (z >= 0f ? 1 : 3) : (x >= 0f ? 2 : 4);
    }

    public void SetHealth(float fraction, bool inMenu)
    {
        paused = inMenu;
        lowHealth = fraction > 0f ? Mathf.InverseLerp(.25f, .04f, fraction) : 0f;
        if ((paused || lowHealth <= 0f) && heartbeat != null && heartbeat.isPlaying) heartbeat.Stop();
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        if (alpha > 0f)
        {
            alpha = Mathf.Max(0f, alpha - dt * MaxAlpha / FadeTime);
            flash.enabled = alpha > 0f;
            flash.color = new Color(.8f, .045f, .068f, alpha);
        }

        bool on = !paused && lowHealth > 0f && AttachToCamera();
        if (critical.enabled != on) critical.enabled = on;
        if (!on) { beatClock = 0f; return; }

        // Quiet cool-grey rim at low health. Directional hit red, center, UI and implant grades remain independent.
        critical.color = new Color(.25f, .255f, .27f, Mathf.Lerp(.05f, .23f, lowHealth));
        beatClock -= dt;
        if (beatClock > 0f) return;
        beatClock = Mathf.Lerp(.95f, .70f, lowHealth);
        if (heartbeat == null)
        {
            heartbeat = gameObject.AddComponent<AudioSource>();
            heartbeat.playOnAwake = false;
            heartbeat.spatialBlend = 0f;
            heartbeat.outputAudioMixerGroup = GameFeedbackSettings.Instance.feedbackMixerGroup;
        }
        if (heartbeatClip == null) heartbeatClip = MakeHeartbeat();
        heartbeat.PlayOneShot(heartbeatClip, Mathf.Lerp(.12f, .24f, lowHealth));
    }

    private bool AttachToCamera()
    {
        if (canvas.worldCamera != null) return true;
        var cam = GetComponentInParent<PlayerHealth>()?.GetComponentInChildren<Camera>() ?? Camera.main;
        if (cam == null) return false;
        canvas.worldCamera = cam;
        canvas.planeDistance = cam.nearClipPlane + .05f;
        return true;
    }

    private static Texture2D TextureFor(int direction)
    {
        if (textures[direction] != null) return textures[direction];
        const int size = 96;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
        { wrapMode = TextureWrapMode.Clamp, name = "Damage rim " + direction };
        var pixels = new Color32[size * size];
        var axis = direction switch { 1 => Vector2.up, 2 => Vector2.right, 3 => Vector2.down, 4 => Vector2.left, _ => Vector2.zero };
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            var point = new Vector2(x, y) * (2f / (size - 1)) - Vector2.one;
            float rim = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.48f, 1.08f, point.magnitude));
            if (direction != 0)
                rim *= Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.27f, .93f, Vector2.Dot(point.normalized, axis)));
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(rim * 255f));
        }

        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        return textures[direction] = texture;
    }

    private static AudioClip MakeHeartbeat()
    {
        const int rate = 22050;
        var samples = new float[rate / 3];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float Pulse(float at, float frequency)
            {
                float a = t - at;
                if (a <= 0f) return 0f;
                return Mathf.Sin(a * frequency * 2f * Mathf.PI) * Mathf.Min(1f, a * 160f) * Mathf.Exp(-a * 29f);
            }
            samples[i] = .72f * Pulse(.01f, 51f) + .43f * Pulse(.12f, 45f);
        }
        var clip = AudioClip.Create("Critical health heartbeat", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
    }
}
