using UnityEngine;

public sealed class SecurityBillboard : MonoBehaviour
{
    private Camera view;
    private void LateUpdate()
    {
        if (view == null) view = Camera.main;
        if (view == null) return;
        Vector3 flat = transform.position - view.transform.position;
        flat.y = 0f;
        if (flat.sqrMagnitude > .001f) transform.rotation = Quaternion.LookRotation(flat,Vector3.up);
    }
}
