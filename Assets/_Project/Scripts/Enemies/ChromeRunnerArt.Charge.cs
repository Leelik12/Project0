using UnityEngine;
using B=UnityEngine.HumanBodyBones;
public static partial class ChromeRunnerArt
{
    static Mesh chargeMesh;
    static Material[] chargeMaterials;
    // This replaces the visible skin on the existing decorative game prop only.
    // Keep its parent active and its gameplay flags, hit boxes and fuse entirely unchanged.
    public static bool DressCharge(Transform legacyVisual)
    {
        if(!legacyVisual || !legacyVisual.parent)return false;
        if(legacyVisual.Find("REDLINE status cassette"))return true;
        var old=legacyVisual.GetComponentsInChildren<MeshRenderer>(true);
        MeshRenderer physical=null;
        foreach(var r in old){if(r.enabled&&r.GetComponent<MeshFilter>()?.sharedMesh){physical=r;break;}}
        if(!physical)return false;
        var chest=legacyVisual.parent;
        Vector3 p=physical.bounds.center;
        foreach(var r in old)if(r.enabled)p=(p+r.bounds.center)*.5f;
        Vector3 lateral=chest.right;
        Vector3 up=chest.up;
        Vector3 forward=chest.forward;
        if(Vector3.Dot(p-chest.position,forward)<0){lateral=-lateral;forward=-forward;}
        // Make its new lower profile naturally seat against the original chest socket.
        float lateralOffset=Vector3.Dot(p-chest.position,lateral);
        var host=new GameObject("REDLINE status cassette");host.layer=physical.gameObject.layer;
        host.transform.SetParent(legacyVisual,false);
        host.transform.SetPositionAndRotation(p-lateral*.62f*lateralOffset+up*.012f-forward*.021f,Quaternion.LookRotation(forward,up));
        for(int i=0;i<mats.Length;i++)if(!mats[i])mats[i]=MakeMaterial(i);
        if(!chargeMesh)
        {
            var f=new Form(host.transform,null);
            chargeMesh=f.CreateStatusCassette(out chargeMaterials);
        }
        host.AddComponent<MeshFilter>().sharedMesh=chargeMesh;
        host.AddComponent<MeshRenderer>().sharedMaterials=chargeMaterials;
        foreach(var r in old) r.enabled=false;
        return true;
    }

    sealed partial class Form
    {
        public Mesh CreateStatusCassette(out Material[] materials)
        {
            // Measures are stylised renderer coordinates only, not a physical assembly.
            // Rounded profile, separated cage, and a glass red stylised read-out.
            Loft(Ch,Leather,new[]{V(0,-.076f,-.044f),V(0,-.067f,-.033f),V(0,.07f,-.031f),V(0,.077f,-.039f)},
                 new[]{.078f,.121f,.115f,.084f},new[]{.006f,.02f,.014f,.005f},22,-180,360,.32f);
            Loft(Ch,Steel,new[]{V(0,-.069f,-.008f),V(0,-.057f,-.003f),V(0,.048f,.006f),V(0,.061f,.004f),V(-.006f,.066f,-.005f)},
                 new[]{.098f,.127f,.125f,.111f,.076f},new[]{.022f,.036f,.038f,.032f,.012f},28,-180,360,.35f);
            // Left hand armor lower and taller asym endplate, framing the floating red status readout.
            for(int s=-1;s<=1;s+=2){
                var x=s*.104f;
                Sleeve(Ch,s<0?Ceramic:Alloy,V(x,-.063f,.026f),V(x*.91f,.057f,.032f),WarpQ,
                     Mul(new[]{.27f,.53f,.73f,1f,.96f,.72f,.41f},.027f),
                     Mul(new[]{.42f,.77f,.94f,1f,.89f,.63f,.44f},.021f),22,-180,360,.57f);
                for(int j=0;j<3;j++)
                {
                    float y=-.037f+j*.030f;var c=V(x*1.03f,y,.047f);Barrel(Ch,Steel,c,c+V(0,0,.006f),.006f,0,10);
                }
            }
            // Fin silhouette and three cut-off prismatic slits. Designer ornament only.
            for(int i=0;i<5;i++){
                float y=-.043f+i*.0065f;
                Sleeve(Ch,i%2==0?Alloy:Steel,V(-.076f,y,.038f),V(.071f,y+.014f,.043f),
                    new[]{0f,.12f,.25f,.76f,.93f,1f},new[]{.0025f,.0033f,.0033f,.0033f,.0032f,.002f},
                    new[]{.006f,.015f,.018f,.018f,.014f,.006f},10,-180,360,.44f);
            }
            Sleeve(Ch,Rubber,V(-.076f,.017f,.04f),V(.076f,.036f,.048f),WarpQ,
                Mul(new[]{.55f,.80f,.99f,1f,.95f,.8f,.55f},.023f),Mul(new[]{.55f,.80f,.99f,1f,.95f,.8f,.55f},.011f),20,-180,360,.49f);
            Cord(Ch,Optic,.005f,V(-.073f,.024f,.052f),V(-.041f,.029f,.054f),V(-.022f,.019f,.055f),V(.007f,.020f,.055f),V(.041f,.045f,.055f),V(.073f,.047f,.052f));
            Cord(Ch,Optic,.0027f,V(-.066f,.035f,.055f),V(-.037f,.043f,.055f),V(-.015f,.035f,.057f));
            Cord(Ch,Leather,.007f,V(-.108f,-.043f,.001f),V(-.123f,-.063f,-.021f),V(-.128f,-.05f,-.050f),V(-.114f,-.025f,-.067f));
            Cord(Ch,Leather,.006f,V(.105f,-.026f,.003f),V(.116f,-.044f,-.021f),V(.128f,-.033f,-.050f));
            var m=Finish();
            m.name="Redline status cassette mesh";
            var usedTris=new System.Collections.Generic.List<System.Collections.Generic.List<int>>(8);
            var usedMats=new System.Collections.Generic.List<Material>(8);
            for(int i=0;i<tris.Length;i++)if(tris[i].Count>0){usedTris.Add(tris[i]);usedMats.Add(mats[i]);}
            m.subMeshCount=usedTris.Count;
            for(int i=0;i<usedTris.Count;i++)m.SetTriangles(usedTris[i],i,false);
            materials=usedMats.ToArray();
            return m;
        }
    }
}

