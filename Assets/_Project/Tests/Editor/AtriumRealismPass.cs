using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Close-range hard surfaces. Smooth beveled meshes preserve the authored colliders.</summary>
public static class AtriumRealismPass
{
    private const string Shared = "Assets/_Project/Art/CyberStreet/";
    private static Material ceramic, steel, anodized, brushed, graphite, badge, primer, frosted;
    private static readonly Color SatinMetal = new(.46f,.48f,.47f);

    public static void Build(Transform shell, Transform art, Transform actors, string folder)
    {
        ceramic = AssetDatabase.LoadAssetAtPath<Material>(Shared+"CS_GlossGrime.mat") ??
                  Make(folder,"CastStone",new(.40f,.38f,.34f),.10f,.54f);
        steel = AssetDatabase.LoadAssetAtPath<Material>(Shared+"CS_SteelPetrol.mat") ??
                Make(folder,"Enamel",new(.26f,.36f,.34f),.28f,.49f);
        anodized = Make(folder,"SatinRail",SatinMetal,.47f,.36f);
        brushed = AssetDatabase.LoadAssetAtPath<Material>(Shared+"CS_PatchDeck.mat") ??
                  Make(folder,"BrushedTop",new(.43f,.39f,.32f),.39f,.42f);
        graphite = Make(folder,"Graphite",new(.090f,.091f,.081f),.09f,.47f);
        badge = Make(folder,"AmberStatus",new(.87f,.67f,.33f),.12f,.40f);
        primer = AssetDatabase.LoadAssetAtPath<Material>(Shared+"CS_SteelOcher.mat") ??
                 Make(folder,"RedPrimer",new(.43f,.23f,.16f),.14f,.38f);
        frosted = Make(folder,"FrostedSensor",new(.52f,.61f,.57f),.12f,.25f);

        var root = new GameObject("07 / Чистовые сборки крупным планом").transform;
        root.SetParent(art,false);
        var meshes = new Meshes();
        var original= shell.GetComponentsInChildren<MeshRenderer>(true)
            .Concat(art.GetComponentsInChildren<MeshRenderer>(true))
            .Concat(actors.GetComponentsInChildren<MeshRenderer>(true)).ToArray();
        foreach(var r in original)
        {
            if(!r.enabled)continue;
            var t=r.transform;
            var size=t.lossyScale;
            if(t.name is "Поручень" or "Рампа / поручень")
            {
                r.enabled=false;
                meshes.Round(anodized,t.position,size,t.rotation,.024f);
                Sleeve(t,meshes,size);
            }
            else if(t.name is "Ребро восточного фасада" or "Ребро западного фасада" or "Балка в опоре галереи")
            {
                r.enabled=false;
                meshes.Round(steel,t.position,size,t.rotation,.043f);
                var edge=t.position+t.right*(t.position.x>0?-.205f:.205f);
                meshes.Round(anodized,edge,new(.030f,size.y*.86f,.093f),t.rotation,.008f);
            }
            else if(t.name=="Укрытие / литой корпус")
            {
                r.enabled=false;
                meshes.Round(steel,t.position,size,t.rotation,.060f);
                var ring=t.position+Vector3.down*(size.y*.380f);
                meshes.Round(graphite,ring,new(size.x+.006f,.095f,size.z+.006f),t.rotation,.027f);
                meshes.Round(brushed,t.position+Vector3.up*(size.y*.36f)+Vector3.back*(size.z*.505f),
                    new(size.x*.82f,.16f,.028f),t.rotation,.010f);
            }
            else if(t.name=="Укрытие / защитная отбортовка")
            {
                r.enabled=false;
                meshes.Round(anodized,t.position,size,t.rotation,.028f);
            }
            else if(t.name=="Сервис / полка снабжения")
            {
                r.enabled=false;
                meshes.Round(brushed,t.position,size,t.rotation,.023f);
                meshes.Round(anodized,t.position+Vector3.left*.272f,new(.045f,.06f,size.z*.95f),t.rotation,.013f);
            }
            else if(t.name=="Стартовая полка L"||t.name=="Стартовая полка R")
            {
                r.enabled=false;
                Console(meshes,t.position-Vector3.up*(size.y*.5f),size,t.name.EndsWith("R"));
            }
            else if(t.name=="Восток / подоконный профиль"||t.name=="Восток / фрамуга")
            {
                r.enabled=false;
                meshes.Round(anodized,t.position,size,t.rotation,.016f);
                meshes.Round(graphite,t.position+Vector3.down*.038f,new(size.x*.68f,.016f,size.z),t.rotation,.005f);
            }
        }

        meshes.Save(root,folder);
        Debug.Log($"ATRIUM_REAL foregound groups={meshes.Count}, bevels={meshes.CountBevels}; authored collision unchanged.");
    }

    private static void Sleeve(Transform from,Meshes meshes,Vector3 size)
    {
        // A slightly wider oxide-dark coupling at longer handrail joins.
        bool xSpan=size.x>size.z;
        float length=xSpan?size.x:size.z;
        var axis=xSpan?from.right:from.forward;
        if(length<.5f)return;
        int n=Mathf.Clamp(Mathf.FloorToInt(length/2.1f),1,16);
        for(int i=1;i<=n;i++)
        {
            var p=from.position+axis*((i/(n+1f)-.5f)*length);
            var d=xSpan?new Vector3(.048f,size.y+.014f,size.z+.018f):new Vector3(size.x+.018f,size.y+.014f,.048f);
            meshes.Round(graphite,p,d,from.rotation,.012f,1);
        }
    }

    private static void Console(Meshes m,Vector3 p,Vector3 size,bool right)
    {
        Quaternion q=Quaternion.identity;
        var skirting=new Vector3(size.x+.020f,.17f,size.z+.018f);
        m.Round(graphite,p+new Vector3(0,.085f,0),skirting,q,.042f);
        m.Round(steel,p+new Vector3(0,.56f,0),new(.683f,.83f,1.293f),q,.067f,3);
        // Scaled cap within the existing grab surface. A retained asset does not slide off.
        m.Round(anodized,p+new Vector3(0,.953f,0),new(.724f,.072f,1.343f),q,.024f);
        m.Round(brushed,p+new Vector3(0,.992f,0),new(.621f,.013f,1.224f),q,.004f);
        m.Round(ceramic,p+new Vector3(0,.565f,-.656f),new(.563f,.57f,.061f),q,.027f);
        m.Round(graphite,p+new Vector3(0,.63f,-.694f),new(.414f,.159f,.023f),q,.011f);
        m.Round(right?frosted:badge,p+new Vector3(0,.664f,-.709f),new(.343f,.028f,.012f),q,.004f);
        m.Round(primer,p+new Vector3(.154f,.396f,-.698f),new(.190f,.084f,.018f),q,.006f);
        // Recessed side cooling ribs and compact welded bracket, visible from the ramp.
        foreach(int j in new[]{-1,1})
        {
            m.Round(steel,p+new Vector3(j*.357f,.415f,.125f),new(.038f,.322f,.527f),q,.014f);
            for(int i=0;i<5;i++)
                m.Round(graphite,p+new Vector3(j*.380f,.440f+i*.042f,.125f),new(.013f,.020f,.398f),q,.004f,2);
        }
        foreach(int x in new[]{-1,1})
        foreach(float z in new[]{-.548f,.548f})
            m.Round(graphite,p+new Vector3(x*.285f,.997f,z),new(.023f,.009f,.023f),q,.004f,2);
    }


    private static Material Make(string folder,string key,Color color,float metal,float smooth)
    {
        var path=folder+"/AT_real_"+key+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null)
        {
            m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="AT_real_"+key};
            AssetDatabase.CreateAsset(m,path);
        }
        m.SetColor("_BaseColor",color);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
        EditorUtility.SetDirty(m);
        return m;
    }

    private sealed class Meshes
    {
        private readonly Dictionary<Material,Part> parts=new();
        public int Count=>parts.Count;
        public int CountBevels {get; private set;}

        public void Round(Material mat,Vector3 position,Vector3 size,Quaternion rotation,float bevel,int segments=2)
        {
            if(!parts.TryGetValue(mat,out var p))parts[mat]=p=new Part();
            float metresPerTile=mat.name switch { "CS_SteelPetrol"=>2.5f,"CS_SteelOcher"=>1.35f,_=>2f };
            Vector3 h=size*.5f;
            float radius=Mathf.Min(bevel,Mathf.Min(h.x,Mathf.Min(h.y,h.z))*.78f);
            if(radius<=.0001f)return;
            Vector3 inner=h-Vector3.one*radius;
            Face(Vector3.forward,Vector3.right,Vector3.up,h.z,h.x,h.y);
            Face(Vector3.back,Vector3.left,Vector3.up,h.z,h.x,h.y);
            Face(Vector3.right,Vector3.back,Vector3.up,h.x,h.z,h.y);
            Face(Vector3.left,Vector3.forward,Vector3.up,h.x,h.z,h.y);
            Face(Vector3.up,Vector3.right,Vector3.back,h.y,h.x,h.z);
            Face(Vector3.down,Vector3.right,Vector3.forward,h.y,h.x,h.z);
            CountBevels++;

            void Face(Vector3 n,Vector3 u,Vector3 v,float hn,float hu,float hv)
            {
                int start=p.Pos.Count;
                var xs=Measure(hu,radius,segments);var ys=Measure(hv,radius,segments);
                for(int y=0;y<ys.Length;y++)
                for(int x=0;x<xs.Length;x++)
                {
                    Vector3 a=n*hn+u*xs[x]+v*ys[y];
                    Vector3 core=new(Mathf.Clamp(a.x,-inner.x,inner.x),Mathf.Clamp(a.y,-inner.y,inner.y),Mathf.Clamp(a.z,-inner.z,inner.z));
                    Vector3 normal=(a-core).normalized;
                    p.Pos.Add(position+rotation*(core+normal*radius));
                    p.Normals.Add(rotation*normal);
                    p.Uv.Add(new Vector2((xs[x]+hu)/metresPerTile,(ys[y]+hv)/metresPerTile));
                }
                for(int y=0;y<ys.Length-1;y++)
                for(int x=0;x<xs.Length-1;x++)
                {
                    int i=start+y*xs.Length+x,l=i+xs.Length;
                    p.Tris.Add(i);p.Tris.Add(i+1);p.Tris.Add(l+1);
                    p.Tris.Add(i);p.Tris.Add(l+1);p.Tris.Add(l);
                }
            }
        }

        private static float[] Measure(float h,float radius,int steps)
        {
            var values=new float[2*(steps+1)];
            for(int i=0;i<=steps;i++)
            {
                values[i]=-h+radius*((float)i/steps);
                values[values.Length-1-i]=-values[i];
            }
            return values;
        }

        public void Save(Transform root,string folder)
        {
            foreach(var pair in parts)
            {
                var name="AT_RealHardSurface_"+pair.Key.name.Replace(" ","_");
                var path=folder+"/"+name+".asset";
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(m==null){m=new Mesh(){name=name};AssetDatabase.CreateAsset(m,path);}
                m.Clear();
                if(pair.Value.Pos.Count>ushort.MaxValue)m.indexFormat=IndexFormat.UInt32;
                m.SetVertices(pair.Value.Pos);m.SetNormals(pair.Value.Normals);m.SetUVs(0,pair.Value.Uv);
                m.SetTriangles(pair.Value.Tris,0);
                m.RecalculateTangents();m.RecalculateBounds();
                EditorUtility.SetDirty(m);
                var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(root,false);
                go.GetComponent<MeshFilter>().sharedMesh=m;
                var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=pair.Key;
                r.lightProbeUsage=LightProbeUsage.Off;
                r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
                r.shadowCastingMode=ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);
            }
        }

        private sealed class Part
        {
            public readonly List<Vector3> Pos=new(), Normals=new();
            public readonly List<Vector2> Uv=new();
            public readonly List<int> Tris=new();
        }
    }
}
