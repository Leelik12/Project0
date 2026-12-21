using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public enum CarryPocket { Compact, Long }

/// <summary>Owner-scoped fictional tools. Nothing is attached to a tracked controller or camera.</summary>
[DefaultExecutionOrder(95)]
public sealed class CyberRigTools : MonoBehaviour
{
    private static CyberRigTools current;
    private const float HipReach = .16f;
    private const float ShoulderReach = .20f;
    private const float RecoveryTime = 3.5f;
    private PlayerHealth player;
    private Transform head;
    private Material cyan, amber;
    private ThrowChip disc;
    private readonly Pocket[] pockets = { new(), new() };
    private Transform dock;
    private float recallTime;
    private const string FontPath = "Fonts/TechnoDeath UI SDF";

    private sealed class Pocket
    {
        public Transform Anchor;
        public VRGun Gun;
        public XRGrabInteractable Grab;
        public Rigidbody Body;
        public RigidbodyConstraints OriginalConstraints;
        public Vector3 LocalGrip;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Setup()
    {
        current = null;
        SceneManager.sceneLoaded -= Spawn;
        SceneManager.sceneLoaded += Spawn;
    }

    private static void Spawn(Scene scene, LoadSceneMode mode)
    {
        var owner = PlayerHealth.Current;
        if (owner == null || owner.gameObject.scene != scene || owner.TryGetComponent<CyberRigTools>(out _)) return;
        var camera = owner.GetComponentInChildren<Camera>(true);
        if (camera == null) return;
        var tools = owner.gameObject.AddComponent<CyberRigTools>();
        tools.player = owner;
        tools.head = camera.transform;
        current = tools;
    }

    private void Start()
    {
        cyan = CyberToolVisuals.CreateMaterial(CyberToolVisuals.Aqua);
        amber = CyberToolVisuals.CreateMaterial(CyberToolVisuals.Amber);
        pockets[0].Anchor = CreateMarker("Кобура / малый слот", cyan, .06f, 16);
        pockets[1].Anchor = CreateMarker("За плечом / длинный слот", cyan, .075f, 16);
        dock = CreateMarker("Диск / возврат", amber, .068f, 7);
        UpdateAnchors();
        disc = ThrowChip.Create(this, amber, cyan);
        disc.Dock(dock.position, dock.rotation);
        gameObject.AddComponent<CyberParry>().Bind(player);
    }

    private Transform CreateMarker(string text, Material material, float radius, int sides)
    {
        var root = new GameObject(text).transform;
        root.SetParent(transform, true);
        if (material == null) return root;
        CyberToolVisuals.Ring(root, material, radius, .004f, sides);
        var label = new GameObject(text, typeof(TMPro.TextMeshPro)).GetComponent<TMPro.TextMeshPro>();
        label.transform.SetParent(root, false);
        label.transform.localPosition = Vector3.down * (radius + .020f);
        var font = Resources.Load<TMPro.TMP_FontAsset>(FontPath);
        if (font != null) label.font = font;
        label.fontSize = .20f;
        label.color = Color.white;
        label.rectTransform.sizeDelta = new Vector2(.27f, .05f);
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.raycastTarget = false;
        label.text = sides == 7 ? "ДИСК / БРОСОК" : (radius == .06f ? "МАЛЫЙ" : "ДЛИННЫЙ");
        return root;
    }

    public static CarryPocket PocketFor(string item)
    {
        // The current small visuals include the sci-fi sidearm named "Gun Variant".
        if (item != null && (item.IndexOf("pistol", StringComparison.OrdinalIgnoreCase) >= 0 ||
            item.StartsWith("Gun Variant", StringComparison.OrdinalIgnoreCase) ||
            item.IndexOf("sidearm", StringComparison.OrdinalIgnoreCase) >= 0)) return CarryPocket.Compact;
        return CarryPocket.Long;
    }

    public static bool FitsPocket(Vector3 release, Vector3 anchor, CarryPocket pocket)
    {
        float reach = pocket == CarryPocket.Compact ? HipReach : ShoulderReach;
        return (release - anchor).sqrMagnitude <= reach * reach;
    }

    public static void Holster(VRGun gun, XRGrabInteractable grab, Transform releasedHand)
    {
        if (current == null || grab == null || releasedHand == null || grab.isSelected || current.player.IsPaused ||
            current.player.currentHealth <= 0f || !releasedHand.IsChildOf(current.transform)) return;
        current.TryStore(gun, grab, releasedHand.position);
    }

    public static void Unholster(VRGun gun)
    {
        if (current == null) return;
        foreach (var pocket in current.pockets)
            if (pocket.Gun == gun) Release(pocket);
    }

    private void TryStore(VRGun gun, XRGrabInteractable grab, Vector3 hand)
    {
        var kind = PocketFor(gun.name);
        var p = pockets[(int)kind];
        if (p.Gun != null || p.Anchor == null || !FitsPocket(hand, p.Anchor.position, kind)) return;
        p.Gun = gun;
        p.Grab = grab;
        p.LocalGrip = grab.attachTransform != null ? gun.transform.InverseTransformPoint(grab.attachTransform.position) : Vector3.zero;
        p.Body = gun.GetComponent<Rigidbody>();
        if (p.Body != null)
        {
            if (!p.Body.isKinematic) { p.Body.linearVelocity = Vector3.zero; p.Body.angularVelocity = Vector3.zero; }
            p.OriginalConstraints = p.Body.constraints;
            p.Body.constraints = RigidbodyConstraints.FreezeAll;
        }
        Place(p);
    }

    private void UpdateAnchors()
    {
        var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
        if (forward.sqrMagnitude < .04f) forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        if (forward.sqrMagnitude < .01f) forward = Vector3.forward;
        var orientation = Quaternion.LookRotation(forward, Vector3.up);
        float side = VRComfortProfile.LeftHanded ? -1f : 1f;
        var hip = head.position + orientation * new Vector3(side * .31f, -.55f, .045f);
        var shoulder = head.position + orientation * new Vector3(-side * .23f, -.19f, -.24f);
        var chip = head.position + orientation * new Vector3(-side * .29f, -.48f, .22f);
        pockets[0].Anchor.SetPositionAndRotation(hip, orientation * Quaternion.Euler(30, 0, 0));
        pockets[1].Anchor.SetPositionAndRotation(shoulder, orientation * Quaternion.Euler(-5, 0, 0));
        dock.SetPositionAndRotation(chip, orientation * Quaternion.Euler(45, 0, 0));
    }

    private static void Place(Pocket p)
    {
        // No reparenting, snap throwbacks or changes to isKinematic captured by XRI.
        p.Grab.transform.rotation = p.Anchor.rotation * Quaternion.Euler(80f, 0f, 0f);
        p.Grab.transform.position += p.Anchor.position - p.Grab.transform.TransformPoint(p.LocalGrip);
    }

    private static void Release(Pocket p)
    {
        if (p.Body != null) p.Body.constraints = p.OriginalConstraints;
        p.Gun = null; p.Grab = null; p.Body = null;
    }

    private void LateUpdate()
    {
        if (head == null || dock == null || player.IsPaused || player.currentHealth <= 0f) return;
        UpdateAnchors();
        foreach (var p in pockets)
        {
            if (p.Gun == null) continue;
            if (p.Grab == null || !p.Grab.isActiveAndEnabled || p.Grab.isSelected) { Release(p); continue; }
            Place(p);
        }
        if (disc != null && !disc.IsHeld && recallTime > 0f && Time.time >= recallTime)
        {
            var position = dock.position;
            disc.Dock(position, dock.rotation);
            ZeroImpactFx.Pulse(position, dock.forward);
            recallTime = 0f;
        }
        else if (disc != null && disc.IsDocked) disc.FollowDock(dock.position, dock.rotation);
    }

    public bool CanUse => player != null && !player.IsPaused && player.currentHealth > 0f;
    public void ReturnLater(float seconds = RecoveryTime) => recallTime = Time.time + seconds;
    public void CancelReturn() => recallTime = 0f;

    private void OnDestroy()
    {
        if (current == this) current = null;
        foreach (var p in pockets) Release(p);
        if (disc != null) Destroy(disc.gameObject);
        if (cyan != null) Destroy(cyan);
        if (amber != null) Destroy(amber);
    }
}
