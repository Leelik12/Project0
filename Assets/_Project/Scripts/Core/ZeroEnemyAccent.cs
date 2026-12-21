using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>A segmented signal cuff attached to the forearm. One shared mesh/material, no light and no Update.</summary>
public sealed class ZeroEnemyAccent : MonoBehaviour
{
    private static Mesh mesh;
    private static Material material;
    private static int users;
    private GameObject cuff;

    public static void Attach(Animator animator)
    {
        if(!animator || !animator.isHuman || !animator.avatar || !animator.avatar.isValid || animator.GetComponent<ZeroEnemyAccent>())return;
        ZeroCyberModules.Attach(animator);
        var fore=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
        var hand=animator.GetBoneTransform(HumanBodyBones.LeftHand);
        if(!fore || !hand)return;
        var local=fore.InverseTransformPoint(hand.position);
        if(local.sqrMagnitude<0.000001f)return;
        if(!material)
        {
            var shader=Resources.Load<Shader>("ZeroFxSprite"); if(!shader || !shader.isSupported)return;
            material=new Material(shader){name="Enemy telemetry band",enableInstancing=false};
            material.SetFloat("_Form",0); material.SetFloat("_Dst",(int)BlendMode.One);
        }
        if(!mesh)mesh=BuildMesh();
        var owner=animator.gameObject.AddComponent<ZeroEnemyAccent>(); users++;
        var go=new GameObject("Telemetry cuff");owner.cuff=go;go.layer=fore.gameObject.layer;
        go.transform.SetParent(fore,false);go.transform.localPosition=local*.78f;
        go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,local.normalized);
        go.transform.localScale=Vector3.one*(local.magnitude*.21f);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
    }

    public static void PowerOff(Animator animator)
    {
        if(!animator || !animator.TryGetComponent<ZeroEnemyAccent>(out var signal) || !signal.cuff)return;
        signal.cuff.SetActive(false);
    }

    private static Mesh BuildMesh()
    {
        var vertices=new List<Vector3>();var indices=new List<int>();var uv=new List<Vector2>();var colors=new List<Color32>();
        for(int ring=0;ring<2;ring++)
        for(int i=0;i<15;i++)
        {
            if(i%5==4)continue; // Three gaps break the perfect toy-like halo.
            float a=i*Mathf.PI*2/15,b=(i+1)*Mathf.PI*2/15,y=ring*.31f-.20f,w=ring==0?.14f:.057f;
            int k=vertices.Count;
            vertices.Add(new Vector3(Mathf.Cos(a),y,Mathf.Sin(a)));vertices.Add(new Vector3(Mathf.Cos(b),y,Mathf.Sin(b)));
            vertices.Add(new Vector3(Mathf.Cos(b),y+w,Mathf.Sin(b)));vertices.Add(new Vector3(Mathf.Cos(a),y+w,Mathf.Sin(a)));
            for(int n=0;n<4;n++){uv.Add(new Vector2(.5f,.5f));colors.Add(ring==0?new Color32(38,192,209,196):new Color32(143,240,240,160));}
            indices.Add(k);indices.Add(k+1);indices.Add(k+2);indices.Add(k);indices.Add(k+2);indices.Add(k+3);
        }
        var m=new Mesh(){name="Segmented forearm telemetry"};m.SetVertices(vertices);m.SetUVs(0,uv);m.SetColors(colors);m.SetTriangles(indices,0);m.RecalculateBounds();m.UploadMeshData(true);return m;
    }
    private void OnDestroy()
    {
        if(--users>0)return;
        if(material)Destroy(material);if(mesh)Destroy(mesh);material=null;mesh=null;
    }
}
