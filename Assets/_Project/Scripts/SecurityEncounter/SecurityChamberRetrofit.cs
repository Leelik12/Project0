using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Site dressing for one repurposed lounge: stripped induction cabinet, re-routed wiring and printed service notices.
public static partial class SecurityChamber
{
    private static Color Paper => new(.90f,.83f,.68f);

    private static void BuildRetrofitWall(Transform root, Materials m)
    {
        Transform bay=Make(root,"K-04 · Independent splice station",new(-18.51f,-4.65f,24.83f),Quaternion.Euler(0,90,0));
        Machined(bay,"Fire-resistant back board",Vector3.zero,new(3.88f,1.98f,.15f),m.Dark);
        Machined(bay,"Bolt-on shelf",new(-.13f,-.89f,-.14f),new(3.60f,.10f,.22f),m.Titanium);
        Machined(bay,"Riveted top lip",new(.02f,.93f,-.13f),new(3.92f,.12f,.18f),m.Titanium);

        // Central original transformer stripped down to its magnetic core.
        Machined(bay,"Casing F4 / battered enamel",new(-.38f,.06f,-.113f),new(1.48f,1.63f,.19f),m.Copper);
        Machined(bay,"Split central face",new(-.38f,.061f,-.219f),new(1.31f,1.34f,.06f),m.Gunmetal);
        Machined(bay,"Fireproof core recess",new(-.38f,.091f,-.257f),new(1.16f,1.135f,.04f),m.Dark);
        Vector3 core=new(-.38f,.10f,-.283f);
        FaceRing(bay,"Exposed induction winding housing",core,.426f,.566f,0f,360f,48,m.Titanium);
        FaceRing(bay,"Caution-red sleeve edge",core+new Vector3(0,0,-.004f),.388f,.429f,0f,360f,48,m.Copper);
        FaceRing(bay,"Carbon hub",core+new Vector3(0,0,-.010f),0f,.377f,0f,360f,40,m.Gunmetal);
        FaceRing(bay,"Ferrite coil inner lip",core+new Vector3(0,0,-.013f),.131f,.172f,0f,360f,32,m.AmberStatus);
        for(int i=0;i<10;i++)
        {
            FaceRing(bay,"Reused ceramic coil",core+new Vector3(0,0,-.014f),.235f,.352f,i*36f+3.8f,25f,5,i%3==0?m.Nickel:m.Copper);
            float a=(i*36f+9f)*Mathf.Deg2Rad;
            Quad(bay,"Winding pin",core+new Vector3(Mathf.Cos(a)*.514f,Mathf.Sin(a)*.514f,-.015f),new(.051f,.048f,.031f),m.Nickel);
        }
        Quad(bay,"Restart latch",new(-.41f,-.635f,-.271f),new(.32f,.11f,.06f),m.Titanium);
        Quad(bay,"Warm ready diode",new(-.48f,-.633f,-.306f),new(.04f,.039f,.012f),m.AmberStatus);
        Quad(bay,"Repaired seam",new(-1.064f,-.30f,-.226f),new(.042f,.53f,.027f),m.Nickel);

        // Handmade bypass on the right, with exposed terminal sleeves and bolted clamps.
        Machined(bay,"Mismatched graphite enclosure",new(1.05f,-.19f,-.09f),new(1.13f,1.44f,.15f),m.Gunmetal);
        Quad(bay,"Breaker backsplash",new(1.08f,-.18f,-.173f),new(.97f,1.28f,.032f),m.Dark);
        Machined(bay,"Tool-worn nickel heat sink",new(1.25f,.245f,-.220f),new(.51f,.54f,.115f),m.Nickel);
        for(int i=0;i<6;i++) Quad(bay,"Heat sink blade",new(1.25f,.43f-i*.068f,-.281f),new(.46f,.022f,.036f),m.Dark);
        Machined(bay,"Split overload meter",new(1.18f,-.38f,-.215f),new(.50f,.28f,.074f),m.Titanium);
        Quad(bay,"Smoked overload glass",new(1.18f,-.382f,-.256f),new(.43f,.201f,.014f),m.Dark);
        for(int i=0;i<5;i++)
            Quad(bay,"Current scale notch",new(1.019f+i*.077f,-.415f,-.266f),new(.027f,.035f+i*.019f,.009f),i==4?m.Copper:m.AmberStatus);
        for(int i=0;i<3;i++)
        {
            float x=.575f+i*.175f;
            Quad(bay,"Salvaged terminal",new(x,-.71f,-.219f),new(.145f,.12f,.153f),m.Nickel);
            Quad(bay,"Terminal serial mark",new(x,-.71f,-.303f),new(.085f,.046f,.008f),i==0?m.Violet:m.Frost);
        }
        Cable(bay,"Oxide-coated bypass A",m.Oxide,.044f,
            new(.20f,.75f,-.211f),new(.42f,.78f,-.254f),new(.56f,.62f,-.305f),new(.52f,.40f,-.333f),new(.50f,-.21f,-.332f),new(.55f,-.54f,-.34f),new(.575f,-.71f,-.30f));
        Cable(bay,"Salvaged rubber power return",m.Dark,.040f,
            new(.313f,.702f,-.241f),new(.63f,.72f,-.28f),new(.65f,.52f,-.33f),new(.635f,.33f,-.351f),new(.64f,-.38f,-.358f),new(.72f,-.58f,-.350f),new(.75f,-.71f,-.29f));
        Cable(bay,"Independent telemetry pair",m.Copper,.018f,
            new(.44f,.64f,-.23f),new(.75f,.64f,-.27f),new(.79f,.51f,-.28f),new(.75f,.29f,-.285f),new(.77f,-.07f,-.31f),new(.84f,-.37f,-.31f),new(.925f,-.71f,-.30f));
        Quad(bay,"Field-made cable tie",new(.58f,-.25f,-.353f),new(.24f,.043f,.078f),m.Nickel);

        Machined(bay,"Redone serial plate",new(-.56f,.816f,-.227f),new(1.10f,.166f,.036f),m.Nickel);
        Text(bay,"КАТУШКА 04",new(-.56f,.822f,-.249f),Quaternion.identity,.83f,new Vector2(1.06f,.135f),new Color(.078f,.044f,.030f));
        Quad(bay,"Hand-cut warning stencil",new(1.047f,.688f,-.186f),new(1.07f,.232f,.038f),m.Oxide);
        Text(bay,"НЕ В СЕТИ / РЕМОНТ",new(1.047f,.688f,-.208f),Quaternion.identity,.62f,new Vector2(1.0f,.18f),Paper);

        Machined(bay,"Jury-rigged duct left",new(-1.52f,-.01f,-.18f),new(.40f,1.46f,.225f),m.Oxide);
        for(int i=0;i<4;i++) Quad(bay,"Inspection bay grille",new(-1.52f,.39f-i*.122f,-.304f),new(.289f,.036f,.024f),m.Dark);
        Quad(bay,"Service tablet plate",new(-1.50f,-.49f,-.304f),new(.365f,.255f,.047f),m.Nickel);
        Text(bay,"ОБХОД",new(-1.50f,-.49f,-.333f),Quaternion.identity,.52f,new Vector2(.339f,.16f),Ink);

        Compact(bay);
    }

    private static void BuildOldLoungePatch(Transform root, Materials m)
    {
        var wall=Make(root,"Old lounge / converted night workshop",new(-23.56f,-4.59f,29.44f),Quaternion.identity);
        Machined(wall,"Scavenged brown cladding",Vector3.zero,new(2.42f,1.13f,.073f),m.Oxide);
        Machined(wall,"Saw-cut ivory sheet",new(-.22f,.156f,-.051f),new(1.65f,.336f,.039f),m.Nickel);
        Quad(wall,"Old lounge signage line",new(-.22f,-.062f,-.06f),new(1.61f,.041f,.029f),m.Dark);
        Text(wall,"БЫВШИЙ ЛАУНЖ",new(-.22f,.157f,-.076f),Quaternion.identity,.95f,new Vector2(1.54f,.23f),Ink);
        Quad(wall,"Second life stencil",new(-.26f,-.243f,-.055f),new(1.58f,.249f,.041f),m.Gunmetal);
        Text(wall,"РЕМСМЕНА / 04",new(-.26f,-.241f,-.079f),Quaternion.identity,.82f,new Vector2(1.46f,.193f),Paper);
        Quad(wall,"Tag receptacle",new(.93f,.208f,-.084f),new(.286f,.436f,.118f),m.Gunmetal);
        for(int i=0;i<3;i++) Quad(wall,"Stamped inventory tab",new(.93f,.332f-i*.107f,-.152f),new(.192f,.051f,.014f),i==1?m.Copper:m.Nickel);
        Cable(wall,"Fabric braid under former lounge sign",m.Dark,.029f,new(-1.15f,-.372f,-.076f),new(-.53f,-.433f,-.103f),new(.3f,-.429f,-.110f),new(.91f,-.401f,-.103f),new(1.13f,-.28f,-.078f));
        Compact(wall);
    }

    private static void RetrofitEntry(Transform gate,Materials m)
    {
        Quad(gate,"Service lintel chalk-strip",new(-.205f,2.185f,.47f),new(.018f,.043f,.905f),m.Nickel);
        for(int i=0;i<5;i++)
        {
            var warn=Quad(gate,"Faded hazard braid",new(-.206f,2.185f,-.88f+.083f*i),new(.022f,.031f,.050f),m.Copper);
            warn.localRotation=Quaternion.Euler(24,0,0);
        }
        // All hardware remains on the existing wall plane, not in the usable opening.
        Quad(gate,"Rerouted door pipe tray",new(-.126f,1.98f,-1.16f),new(.115f,.24f,.24f),m.Gunmetal);
        Cable(gate,"Bypass from overhead tray",m.Oxide,.024f,
            new(-.155f,2.269f,-1.72f),new(-.163f,2.23f,-1.49f),new(-.165f,2.15f,-1.28f),new(-.171f,2.050f,-1.20f),new(-.178f,1.995f,-1.16f));
    }

    private static void FaceRing(Transform parent,string name,Vector3 position,float inner,float outer,float start,float width,int div,Material material)
    {
        MeshPart(parent,name,position,Quarter(inner,outer,start,width,div),material);
        parent.GetChild(parent.childCount-1).localRotation=Quaternion.Euler(-90,0,0);
    }

    private static void Cable(Transform parent,string name,Material material,float radius,params Vector3[] joints)
    {
        const int steps=5;
        const int sideCount=8;
        var samples=new List<Vector3>((joints.Length-1)*steps+1);
        for(int i=0;i<joints.Length-1;i++)
            for(int t=0;t<steps;t++)
            {
                var a=joints[Mathf.Max(0,i-1)];
                var b=joints[i];
                var c=joints[i+1];
                var d=joints[Mathf.Min(joints.Length-1,i+2)];
                float u=(float)t/steps;
                samples.Add(.5f*((2f*b)+(-a+c)*u+(2f*a-5f*b+4f*c-d)*u*u+(-a+3f*b-3f*c+d)*u*u*u));
            }
        samples.Add(joints[joints.Length-1]);
        var points=new Vector3[samples.Count*sideCount];
        var uv=new Vector2[points.Length];
        var tri=new int[(samples.Count-1)*sideCount*6];
        for(int i=0;i<samples.Count;i++)
        {
            Vector3 tangent=(samples[Mathf.Min(samples.Count-1,i+1)]-samples[Mathf.Max(0,i-1)]).normalized;
            Vector3 side=Vector3.Cross(tangent,Mathf.Abs(tangent.z)<.92f ? Vector3.forward : Vector3.up).normalized;
            Vector3 radial=Vector3.Cross(tangent,side).normalized;
            for(int j=0;j<sideCount;j++)
            {
                float a=j*Mathf.PI*2f/sideCount;
                points[i*sideCount+j]=samples[i]+radius*(Mathf.Cos(a)*side+Mathf.Sin(a)*radial);
                uv[i*sideCount+j]=new((float)j/sideCount,(float)i/(samples.Count-1)*1.95f);
                if(i==samples.Count-1) continue;
                int k=(i*sideCount+j)*6,b=i*sideCount+j,d=i*sideCount+(j+1)%sideCount;
                tri[k]=b;tri[k+1]=d;tri[k+2]=b+sideCount;
                tri[k+3]=d;tri[k+4]=d+sideCount;tri[k+5]=b+sideCount;
            }
        }
        var mesh=new Mesh{name="Braided wall conduit",hideFlags=HideFlags.DontSave};
        mesh.vertices=points;mesh.uv=uv;mesh.triangles=tri;mesh.RecalculateNormals();mesh.RecalculateTangents();
        MeshPart(parent,name,Vector3.zero,mesh,material);
    }

    // Only opaque, leaf-level dressing is combined. Text, window laminate and all existing colliders are untouched.
    private static void Compact(Transform owner)
    {
        var byMaterial=new Dictionary<Material,List<MeshFilter>>();
        foreach(var f in owner.GetComponentsInChildren<MeshFilter>(true))
        {
            if(f.transform.childCount>0 || f.sharedMesh==null || !f.sharedMesh.isReadable || f.GetComponent<TMP_Text>()!=null) continue;
            var r=f.GetComponent<MeshRenderer>();
            if(r==null || r.sharedMaterial==null || r.sharedMaterial.renderQueue>=3000) continue;
            if(!byMaterial.TryGetValue(r.sharedMaterial,out var items)) byMaterial[r.sharedMaterial]=items=new List<MeshFilter>();
            items.Add(f);
        }
        foreach(var set in byMaterial)
        {
            var filters=set.Value;
            if(filters.Count<3) continue;
            var inputs=new CombineInstance[filters.Count];
            for(int i=0;i<filters.Count;i++)
                inputs[i]=new CombineInstance{mesh=filters[i].sharedMesh,subMeshIndex=0,transform=owner.worldToLocalMatrix*filters[i].transform.localToWorldMatrix};
            var mesh=new Mesh{name="K04 fitted opaque sections",hideFlags=HideFlags.DontSave};
            mesh.CombineMeshes(inputs,true,true,false);
            MeshPart(owner,"Combined metal finish",Vector3.zero,mesh,set.Key);
            foreach(var source in filters)
            {
                source.gameObject.SetActive(false);
                if(Application.isPlaying) Object.Destroy(source.gameObject); else Object.DestroyImmediate(source.gameObject);
            }
        }
    }
}
