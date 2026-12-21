using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Accepts the marked inspection cassette, not equipped objects or a thrown magazine.</summary>
public sealed class EntryCassetteSocket : XRSocketInteractor
{
    [SerializeField] private XRGrabInteractable cassette;
    [SerializeField] private GameObject readinessGuide;
    public void SetCassette(XRGrabInteractable item) => cassette = item;
    public GameObject ReadinessGuide => readinessGuide;

    public void SetReadinessGuide(GameObject visual)
    {
        if (!visual || visual == gameObject || !visual.transform.IsChildOf(transform)) return;
        readinessGuide = visual;
        PresentGuide(false);
    }

    public void PresentGuide(bool ready)
    {
        if (readinessGuide && readinessGuide.activeSelf != ready) readinessGuide.SetActive(ready);
    }

    public bool Accepts(IXRSelectInteractable item) => cassette != null && ReferenceEquals(cassette, item);
    public override bool CanHover(IXRHoverInteractable interactable) =>
        cassette != null && ReferenceEquals(cassette, interactable) && base.CanHover(interactable);
    public override bool CanSelect(IXRSelectInteractable interactable) =>
        Accepts(interactable) && base.CanSelect(interactable);
}
