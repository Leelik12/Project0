using UnityEngine;

/// <summary>A bounded, noninteractive armor plate peel-off. No rigidbody or extra collision work.</summary>
public sealed class ZeroLooseModule : MonoBehaviour
{
    private Vector3 origin,direction;
    private Quaternion rotation;
    private float elapsed;

    public void Begin(Vector3 away)
    {
        transform.SetParent(null,true);
        origin=transform.position;rotation=transform.rotation;direction=away;
    }

    private void Update()
    {
        elapsed+=Time.deltaTime;
        float t=Mathf.Clamp01(elapsed/.46f);
        transform.position=origin+direction*(t*.23f)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.11f-t*t*.22f);
        transform.rotation=rotation*Quaternion.Euler(t*73,t*140,t*45);
        if(t>=1)Destroy(gameObject);
        else if(t>.55f)transform.localScale*=Mathf.Exp(-Time.deltaTime*6f);
    }
}
