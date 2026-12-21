using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>Stow a released, full magazine in a free belt slot. Grabbing always wins over the belt.</summary>
[DefaultExecutionOrder(80)]
[RequireComponent(typeof(BoxCollider))]
public class BeltStorageXR : MonoBehaviour
{
    [SerializeField] private List<Transform> slotPoints = new();
    [SerializeField] private bool showSlotHints = true;
    [SerializeField] private Material slotHintMaterial;
    [SerializeField] private float magnetSpeed = 10f;

    private struct Slot
    {
        public XRGrabInteractable grab;
        public Rigidbody body;
        public RigidbodyConstraints previousConstraints;
        public bool settled;
    }

    private BoxCollider triggerBox;
    private Slot[] slots;
    private GameObject[] hints;
    private Material runtimeMaterial;
    private readonly HashSet<XRGrabInteractable> candidates = new();

    private void Awake()
    {
        triggerBox = GetComponent<BoxCollider>();
        slots = new Slot[slotPoints.Count];
        hints = new GameObject[slots.Length];
        if (!showSlotHints) return;
        var material = slotHintMaterial;
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) return;
            material = runtimeMaterial = new Material(shader) { color = new Color(0, 1, 1, .6f) };
        }
        for (int i = 0; i < slots.Length; ++i)
        {
            if (slotPoints[i] == null) continue;
            var hint = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            hint.name = "SlotHint";
            hint.transform.SetParent(slotPoints[i], false);
            hint.transform.localScale = Vector3.one * .05f;
            var collider = hint.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            hint.GetComponent<Renderer>().sharedMaterial = material;
            hints[i] = hint;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        var grab = other.GetComponentInParent<XRGrabInteractable>();
        if (grab == null || !grab.CompareTag("Ammo")) return;
        candidates.RemoveWhere(x => x == null);
        if (!candidates.Add(grab)) return;
        grab.selectExited.AddListener(OnReleased);
    }

    private void OnTriggerExit(Collider other)
    {
        var grab = other.GetComponentInParent<XRGrabInteractable>();
        if (grab == null || !candidates.Contains(grab) || Overlaps(grab)) return;
        Unwatch(grab);
    }

    private bool Overlaps(XRGrabInteractable grab)
    {
        // Release is rare. Check actual colliders rather than accepting a stale enter event;
        // the centre can be outside the belt while the magazine still overlaps the volume.
        var centre = transform.TransformPoint(triggerBox.center);
        var half = Vector3.Scale(triggerBox.size, transform.lossyScale) * .5f;
        foreach (var hit in Physics.OverlapBox(centre, half, transform.rotation, ~0, QueryTriggerInteraction.Collide))
            if (hit.GetComponentInParent<XRGrabInteractable>() == grab) return true;
        return false;
    }

    private void OnReleased(SelectExitEventArgs args)
    {
        if (args.isCanceled || !(args.interactableObject is XRGrabInteractable grab) || grab.isSelected || !Overlaps(grab)) return;
        int free = -1;
        for (int i = 0; i < slots.Length; ++i)
        {
            if (slots[i].grab == grab) return;
            if (free < 0 && slots[i].grab == null && slotPoints[i] != null) free = i;
        }
        if (free < 0) return;

        ref Slot slot = ref slots[free];
        slot = new Slot { grab = grab, body = grab.GetComponent<Rigidbody>() };
        if (slot.body != null)
        {
            // XRI snapshots isKinematic/useGravity/transform.parent on Grab(). Overwriting those
            // here can leave a retrieved magazine permanently kinematic or snap it back after Drop().
            slot.previousConstraints = slot.body.constraints;
            if (!slot.body.isKinematic)
            {
                slot.body.linearVelocity = Vector3.zero;
                slot.body.angularVelocity = Vector3.zero;
            }
            slot.body.constraints = RigidbodyConstraints.FreezeAll;
        }
        grab.selectEntered.AddListener(OnTaken);
    }

    private void OnTaken(SelectEnterEventArgs args)
    {
        for (int i = 0; i < slots.Length; ++i)
            if (slots[i].grab == (args.interactableObject as XRGrabInteractable)) { ReleaseSlot(i); break; }
    }

    private void ReleaseSlot(int i)
    {
        ref Slot slot = ref slots[i];
        if (slot.grab != null) slot.grab.selectEntered.RemoveListener(OnTaken);
        if (slot.body != null) slot.body.constraints = slot.previousConstraints;
        slot = default;
        if (hints[i] != null) hints[i].SetActive(true);
    }

    // After BeltFollower.LateUpdate. Never parents to a moving XR controller, and leaves
    // selected item poses entirely to XRI even when the player grabs mid-magnet.
    private void LateUpdate()
    {
        for (int i = 0; i < slots.Length; ++i)
        {
            ref Slot s = ref slots[i];
            if (s.grab == null)
            {
                if (s.settled) ReleaseSlot(i);
                continue;
            }
            if (!s.grab.isActiveAndEnabled || s.grab.isSelected || slotPoints[i] == null)
            {
                ReleaseSlot(i);
                continue;
            }
            var item = s.grab.transform;
            var anchor = slotPoints[i];
            if (!s.settled)
            {
                var pos = Vector3.MoveTowards(item.position, anchor.position, Mathf.Max(.1f, magnetSpeed) * Time.deltaTime);
                item.SetPositionAndRotation(pos, Quaternion.Slerp(item.rotation, anchor.rotation, Time.deltaTime * magnetSpeed));
                if ((pos - anchor.position).sqrMagnitude > .0001f) continue;
                s.settled = true;
                if (hints[i] != null) hints[i].SetActive(false);
                PracticeTutorial.MagazineStored();
            }
            item.SetPositionAndRotation(anchor.position, anchor.rotation);
        }
    }

    private void Unwatch(XRGrabInteractable grab)
    {
        if (grab != null) grab.selectExited.RemoveListener(OnReleased);
        candidates.Remove(grab);
    }

    private void OnDisable()
    {
        foreach (var grab in candidates) if (grab != null) grab.selectExited.RemoveListener(OnReleased);
        candidates.Clear();
        if (slots == null) return;
        for (int i = 0; i < slots.Length; ++i) ReleaseSlot(i);
    }

    private void OnDestroy() { if (runtimeMaterial != null) Destroy(runtimeMaterial); }
}
