using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Opt-in off-hand action with cyan (charge) or amber (thermal purge) feedback.</summary>
public sealed class CyberChargeNode : MonoBehaviour
{
    private VRGun gun;
    private XRGrabInteractable gunGrab;
    private Transform rig;
    private Transform left;
    private Transform right;
    private XRBaseInteractor[] leftHands, rightHands;
    private Material cyan, amber;
    private LineRenderer node;
    private int handSide;
    private readonly CommandPulse gesture = new();

    public static void Bind(VRGun gun, XRGrabInteractable grab)
    {
        if (grab == null) return;
        var panel = gun.gameObject.AddComponent<CyberChargeNode>();
        panel.gun = gun;
        panel.gunGrab = grab;
    }

    private void LocateHands(Transform newRig)
    {
        rig = newRig;
        left = right = null;
        if (rig == null) return;
        foreach (var t in rig.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "Left Controller") left = t;
            if (t.name == "Right Controller") right = t;
            if (left != null && right != null) break;
        }
        leftHands = left != null ? left.GetComponentsInChildren<XRBaseInteractor>(true) : null;
        rightHands = right != null ? right.GetComponentsInChildren<XRBaseInteractor>(true) : null;
    }

    private static bool IsBusy(XRBaseInteractor[] hands)
    {
        if (hands == null) return true;
        foreach (var interactor in hands)
            if (interactor != null && interactor.hasSelection) return true;
        return false;
    }

    private void LateUpdate()
    {
        var player = PlayerHealth.Current;
        bool demand = player != null && !player.IsPaused && player.currentHealth > 0f &&
            gunGrab.isSelected && (gun.NeedsCharge || gun.CanPurgeHeat);
        if (!demand)
        {
            if (node != null && node.enabled) node.enabled = false;
            gesture.Reset();
            handSide = 0;
            return;
        }
        if (rig != player.transform) LocateHands(player.transform);
        if (left == null || right == null)
        {
            gun.BypassChargeNode();
            return;
        }

        int side = 0;
        foreach (var interactor in gunGrab.interactorsSelecting)
        {
            var t = interactor.transform;
            if (t.IsChildOf(left)) side |= 1;
            if (t.IsChildOf(right)) side |= 2;
        }
        if (side == 0 || side == 3)
        {
            if (node != null) node.enabled = false;
            gesture.Reset();
            handSide = 0;
            return;
        }

        // Face the ring toward the holding hand instead of changing its grip or aim.
        if (node == null)
        {
            cyan = CyberToolVisuals.CreateMaterial(CyberToolVisuals.Aqua);
            amber = CyberToolVisuals.CreateMaterial(CyberToolVisuals.Amber);
            if (cyan == null || amber == null)
            {
                enabled = false; // a placement tool without visible cues is not usable
                gun.BypassChargeNode();
                return;
            }
            node = CyberToolVisuals.Ring(transform, cyan, .045f, .004f, 10);
        }

        var free = side == 1 ? right : left;
        bool occupied = IsBusy(side == 1 ? rightHands : leftHands);
        var center = gun.firePoint != null
            ? gun.firePoint.position - gun.firePoint.forward * .15f + gun.firePoint.up * .085f
            : transform.position + transform.up * .085f;
        node.enabled = true;
        var material = gun.NeedsCharge ? cyan : amber;
        if (node.sharedMaterial != material) node.sharedMaterial = material;
        var camera = Camera.main;
        var normal = camera != null ? center - camera.transform.position : transform.forward;
        if (normal.sqrMagnitude > .0001f) node.transform.SetPositionAndRotation(center, Quaternion.LookRotation(normal));
        if (side != handSide) gesture.Reset();
        handSide = side;
        var grip = side == 1 ? gun.RightGrip.action : gun.LeftGrip.action;
        bool pressed = grip != null && grip.ReadValue<float>() > .75f;
        if (!gesture.Tick(pressed, !occupied && free.gameObject.activeInHierarchy, rig.InverseTransformPoint(free.position),
            rig.InverseTransformPoint(center), Mathf.Min(.1f, Time.unscaledDeltaTime))) return;

        if (gun.NeedsCharge) gun.CompleteCharge();
        else if (!gun.PurgeHeat()) return;
        ZeroImpactFx.Pulse(center, free.forward);
        Haptics.Pulse(gunGrab, .38f, .09f);
    }

    private void OnDestroy()
    {
        if (cyan != null) Destroy(cyan);
        if (amber != null) Destroy(amber);
    }
}
