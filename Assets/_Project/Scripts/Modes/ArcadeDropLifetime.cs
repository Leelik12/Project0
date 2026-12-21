using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Retire only old unattended arena drops. A hand, socket or holster keeps its item.
public sealed class ArcadeDropLifetime : MonoBehaviour
{
    private IEnumerator Start()
    {
        var grab = GetComponentInChildren<XRGrabInteractable>();
        var grace = new WaitForSeconds(45f);
        while (true)
        {
            yield return grace;
            if ((grab != null && grab.isSelected) || transform.parent != null) continue;
            Destroy(gameObject);
            yield break;
        }
    }
}
