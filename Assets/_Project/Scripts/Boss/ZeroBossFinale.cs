using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Shows a defeated sci-fi vehicle from the player's existing tracked point of view. Never writes to XR transforms.</summary>
public static class ZeroBossFinale
{
    private static readonly RaycastHit[] groundHits=new RaycastHit[12];
    private static Canvas curtain;
    public static void CancelCurtain() {if(curtain)Object.Destroy(curtain.gameObject);curtain=null;}

    public static IEnumerator Play(Transform display,GameObject art,Transform viewer,AudioSource loop,float duration)
    {
        float total=Mathf.Max(.20f,duration);
        float descent=Mathf.Min(2.85f,total*.66f);
        if(art)foreach(var collider in art.GetComponentsInChildren<Collider>())collider.enabled=false;
        var start=display ? display.position : Vector3.zero;
        var startRotation=display ? display.rotation : Quaternion.identity;
        var target=LandingPoint(start,viewer?viewer.position:start-Vector3.forward*10f);
        var targetRotation=startRotation*Quaternion.Euler(13,9,-18);
        float loopVolume=loop?loop.volume:1;
        float elapsed=0, nextSparks=.18f;
        bool struck=false;
        var fade=CreateExitCurtain(viewer);
        while(elapsed<total)
        {
            elapsed+=Time.deltaTime;
            float t=Mathf.Clamp01(elapsed/descent);
            if(display)
            {
                display.position=Vector3.LerpUnclamped(start,target,t*t);
                display.rotation=Quaternion.Slerp(startRotation,targetRotation,Mathf.SmoothStep(0,1,t));
                if(t<1 && elapsed>=nextSparks)
                {
                    nextSparks+=.38f;
                    ZeroImpactFx.FinalSignal(display.position-display.up*.65f,false);
                }
            }
            if(loop && elapsed<=descent)loop.volume=loopVolume*(1-t*.85f);
            if(!struck && t>=1)
            {
                struck=true;
                if(display)
                {
                    ZeroImpactFx.FinalSignal(display.position,true);
                    AudioTakeover.Sting(display.position);
                }
                if(loop){loop.Stop();loop.volume=loopVolume;}
            }
            if(fade)
            {
                bool paused=PlayerHealth.Current && PlayerHealth.Current.IsPaused;
                fade.color=new Color(.01f,.025f,.036f,paused?0:CurtainAlpha(elapsed,total));
            }
            if(elapsed<total)yield return null;
        }
        if(loop){loop.Stop();loop.volume=loopVolume;}
        if(art)Object.Destroy(art);
        // Keep the curtain across async scene load; it's owned by the outgoing scene.
    }

    public static float CurtainAlpha(float elapsed,float duration)
    {
        float length=Mathf.Min(.68f,Mathf.Max(.1f,duration*.3f));
        return Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-duration+length)/length));
    }

    private static Vector3 LandingPoint(Vector3 start,Vector3 viewer)
    {
        var away=Vector3.ProjectOnPlane(start-viewer,Vector3.up).normalized;
        if(away==Vector3.zero)away=Vector3.forward;
        // A set-piece is not a physics projectile. Fall outward, away from the playable space.
        var column=start+away*3f;
        int hits=Physics.RaycastNonAlloc(column+Vector3.up*.4f,Vector3.down,groundHits,17,
            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        float best=18f;
        for(int i=0;i<hits;i++)if(groundHits[i].normal.y>.65f)best=Mathf.Min(best,groundHits[i].distance);
        column.y=best<18f?start.y+1.6f-best:start.y-6f;
        column.y=Mathf.Min(column.y,start.y-2.6f);
        return column;
    }

    private static Image CreateExitCurtain(Transform viewer)
    {
        var camera=viewer?viewer.GetComponentInChildren<Camera>():null;
        if(!camera)camera=Camera.main;
        if(!camera)return null;
        var go=new GameObject("Finale fade",typeof(RectTransform),typeof(Canvas));
        var canvas=go.GetComponent<Canvas>();curtain=canvas;canvas.renderMode=RenderMode.ScreenSpaceCamera;
        canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.06f;canvas.sortingOrder=2500;
        var child=new GameObject("Black",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        var rect=(RectTransform)child.transform;rect.SetParent(go.transform,false);rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;
        rect.offsetMin=rect.offsetMax=Vector2.zero;
        var image=child.GetComponent<Image>();image.color=Color.clear;image.raycastTarget=false;
        return image;
    }
}
