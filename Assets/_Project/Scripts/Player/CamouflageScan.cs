using TMPro;
using UnityEngine;

// One bounded, world-space sweep on camo activation. Only visible targets are
// labelled and the labels turn off immediately when camo ends. No post effect.
public sealed class CamouflageScan : MonoBehaviour
{
    private Camera view;
    private Transform target;
    private const float Range = 24f;
    private const int MaxMarkers = 6;
    private static readonly Color Mark = new(.42f,1f,.88f,.95f);

    public static void Show(Camera camera)
    {
        if (camera == null) return;
        Vector3 eye=camera.transform.position;
        int count=0;
        foreach (var enemy in EnemyManager.AllEnemies)
        {
            if (enemy == null || !enemy.isActiveAndEnabled) continue;
            Vector3 head=enemy.transform.position+Vector3.up*1.65f;
            Vector3 offset=head-eye;
            if (offset.sqrMagnitude>Range*Range || Vector3.Dot(offset,camera.transform.forward)<=0) continue;
            if (Physics.Linecast(eye,head,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) &&
                hit.collider.GetComponentInParent<EnemyStateManager>()!=enemy) continue;
            var marker=new GameObject("Camo / Target lock",typeof(TextMeshPro),typeof(CamouflageScan));
            var scan=marker.GetComponent<CamouflageScan>();
            scan.view=camera;
            scan.target=enemy.transform;
            marker.transform.SetPositionAndRotation(head,camera.transform.rotation);
            var text=marker.GetComponent<TextMeshPro>();
            text.fontSize=2.2f;
            text.alignment=TextAlignmentOptions.Center;
            text.color=Mark;
            text.text="+";
            if (++count>=MaxMarkers) break;
        }
    }

    private void LateUpdate()
    {
        if (target==null || view==null || !PlayerStealth.IsInvisible || !ImplantLoadout.OpticsSynergy)
        {
            Destroy(gameObject); return;
        }
        transform.SetPositionAndRotation(target.position+Vector3.up*2.15f,view.transform.rotation);
    }
}
