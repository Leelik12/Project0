using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Three scene-local shared material variants, not a material instance per corpse/per frame.
/// Only the last fraction of the existing cleanup timer uses the scan; ragdoll and loot are untouched.</summary>
public sealed class ZeroCorpseDecay : MonoBehaviour
{
    public const float Duration=0.64f;
    private static ZeroCorpseDecay palette;
    private readonly Material[] shared=new Material[3];
    private Shader shader;
    private static readonly int Progress=Shader.PropertyToID("_Progress"), HeightRange=Shader.PropertyToID("_HeightRange");
    private static readonly int BaseMap=Shader.PropertyToID("_BaseMap"),BaseColor=Shader.PropertyToID("_BaseColor"),BaseST=Shader.PropertyToID("_BaseMap_ST"),Cutoff=Shader.PropertyToID("_Cutoff");

    private struct Slot
    {
        public SkinnedMeshRenderer skin;
        public int index;
        public MaterialPropertyBlock properties;
    }
    private static ZeroCorpseDecay GetPalette()
    {
        if(palette)return palette;
        var source=Resources.Load<Shader>("ZeroDissolve");
        if(!source || !source.isSupported)return null;
        palette=new GameObject("Signal decay palette").AddComponent<ZeroCorpseDecay>();
        palette.shader=source;
        return palette;
    }
    private Material ForCull(int c)
    {
        c=Mathf.Clamp(c,0,2);
        if(!shared[c]){shared[c]=new Material(shader){name="Signal decay / cull "+c};shared[c].SetFloat("_Cull",c);}
        return shared[c];
    }

    public static IEnumerator Finish(GameObject body,float remaining)
    {
        var cache=GetPalette();
        if(!cache){yield return new WaitForSeconds(remaining);yield break;}
        var slots=new List<Slot>();
        cache.Prepare(body,slots);
        if(slots.Count==0){yield return new WaitForSeconds(remaining);yield break;}
        float elapsed=0;
        while(elapsed<remaining)
        {
            yield return null;
            elapsed+=Time.deltaTime;
            float t=Mathf.Clamp01(elapsed/remaining);
            foreach(var slot in slots) if(slot.skin)
            {
                slot.properties.SetFloat(Progress,t);
                slot.skin.SetPropertyBlock(slot.properties,slot.index);
            }
        }
    }

    private void Prepare(GameObject body,List<Slot> target)
    {
        var skins=body.GetComponentsInChildren<SkinnedMeshRenderer>();
        bool hasBounds=false; var bounds=new Bounds();
        foreach(var skin in skins)
        {
            if(!skin.enabled || !skin.sharedMesh)continue;
            if(!hasBounds){bounds=skin.bounds;hasBounds=true;}else bounds.Encapsulate(skin.bounds);
        }
        if(!hasBounds)return;
        var range=new Vector4(bounds.min.y,1f/Mathf.Max(0.06f,bounds.size.y),0,0);
        foreach(var skin in skins)
        {
            if(!skin.enabled || !skin.sharedMesh)continue;
            var materials=skin.sharedMaterials;
            for(int i=0;i<materials.Length;i++)
            {
                var old=materials[i];if(!old)continue;
                var b=new MaterialPropertyBlock();skin.GetPropertyBlock(b,i);
                var map=old.HasProperty(BaseMap)?"_BaseMap":old.HasProperty("_MainTex")?"_MainTex":null;
                if(map!=null)
                {
                    var tex=old.GetTexture(map);
                    if(tex && !b.HasTexture(BaseMap))b.SetTexture(BaseMap,tex);
                    var scale=old.GetTextureScale(map);var offset=old.GetTextureOffset(map);
                    if(!b.HasVector(BaseST))b.SetVector(BaseST,new Vector4(scale.x,scale.y,offset.x,offset.y));
                }
                var tint=old.HasProperty(BaseColor)?"_BaseColor":old.HasProperty("_Color")?"_Color":null;
                if(tint!=null && !b.HasColor(BaseColor))b.SetColor(BaseColor,old.GetColor(tint));
                if(old.IsKeywordEnabled("_ALPHATEST_ON")&&old.HasProperty(Cutoff))b.SetFloat(Cutoff,old.GetFloat(Cutoff));
                b.SetVector(HeightRange,range);b.SetFloat(Progress,0);
                materials[i]=ForCull(old.HasProperty("_Cull")?Mathf.RoundToInt(old.GetFloat("_Cull")):2);
                skin.SetPropertyBlock(b,i);target.Add(new Slot {skin=skin,index=i,properties=b});
            }
            skin.sharedMaterials=materials;
        }
    }

    private void OnDestroy() {foreach(var m in shared)if(m)Destroy(m);if(palette==this)palette=null;}
}
