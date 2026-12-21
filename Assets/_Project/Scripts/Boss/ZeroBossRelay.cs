using UnityEngine;

/// <summary>Temporary floating shield relay. Its only gameplay function is the visible ward modifier.</summary>
public sealed class ZeroBossRelay : MonoBehaviour
{
    private ZeroBossReinforcement parent;
    private EnemyHealth health;
    private Transform view;
    private Vector3 origin;
    private float elapsed,limit;
    private bool off;
    private int approachSlot=-1;

    public void Setup(ZeroBossReinforcement owner,EnemyHealth hp,Transform graphic,Vector3 ground,float seconds,int slot=-1)
    {
        parent=owner;health=hp;view=graphic;origin=ground;limit=seconds;approachSlot=slot;
    }

    private void Update()
    {
        if(off)return;
        if(!parent || !health || health.IsDead || elapsed>=limit){PowerDown();return;}
        elapsed+=Time.deltaTime;
        float rise=Mathf.SmoothStep(0,1.35f,Mathf.Clamp01(elapsed/.55f));
        transform.position=origin+Vector3.up*(.20f+rise+Mathf.Sin(elapsed*2.4f)*.10f);
        view.localRotation=Quaternion.Euler(12,elapsed*66,11);
    }

    public void PowerDown(bool signal=true)
    {
        if(off)return;
        off=true;
        if(TryGetComponent<SphereCollider>(out var collision))collision.enabled=false;
        if(parent)parent.RelayOffline(approachSlot);
        // On scene unload the effect pool may be gone. Never resurrect it from OnDestroy.
        if(signal && gameObject.activeInHierarchy && parent && parent.gameObject.activeInHierarchy) ZeroImpactFx.Pulse(transform.position,Vector3.up);
        Destroy(gameObject);
    }

    private void OnDestroy() {if(!off && parent)parent.RelayOffline(approachSlot);}
}
