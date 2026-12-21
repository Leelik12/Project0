using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// Local eye-height atmosphere for an authored segment of the lower Atrium, not a room-wide post effect.
public static class AtriumAlleyAtmosphere
{
    private const string Path = "Assets/_Project/Art/Atrium/";
    public const string RootName = "FX / мокрая мостовая и конденсат";
    private const float WetLevel=.026f;
    private static readonly Vector3 VaporLamp = new(2.19f,2.14f,11.94f);
    private static readonly Vector3 Amber = new(-.922f,2.79f,10.675f);
    private static readonly Vector3 Mint = new(1.412f,3.015f,11.665f);

    public static void Build(Transform alley)
    {
        if(alley==null) return;
        var shader=AssetDatabase.LoadAssetAtPath<Shader>(Path+"AtriumAlleySurface.shader");
        if(shader==null) { Debug.LogWarning("Atrium alley FX shader does not exist yet."); return; }
        var previous=alley.Find(RootName);
        if(previous!=null) Object.DestroyImmediate(previous.gameObject);
        var fx=new GameObject(RootName).transform;
        fx.SetParent(alley,false);

        var mesh=new Pieces();
        // Uneven puddles elongated along the actual slope; dry land remains between them.
        mesh.Patch(new(-1.045f,WetLevel,10.18f),new(.40f,.69f),.19f,11,.85f);
        // Cover the sign mirror lines at standing eye height; retain a dry seam between the colors.
        mesh.Patch(new(-.30f,WetLevel+.004f,9.79f),new(.43f,.90f),.08f,42,.86f);
        mesh.Patch(new(.59f,WetLevel+.005f,10.13f),new(.39f,1.04f),-.08f,67,.80f);
        mesh.Patch(new(-.10f,WetLevel+.001f,11.31f),new(.38f,.46f),-.22f,52,.88f);
        mesh.Patch(new(-.74f,WetLevel+.003f,11.86f),new(.57f,.75f),.25f,71,.76f);
        mesh.Patch(new(.79f,WetLevel+.004f,12.87f),new(.38f,.76f),-.19f,90,.93f);
        mesh.Patch(new(-.20f,WetLevel+.002f,13.50f),new(.56f,.59f),.24f,15,.71f);
        mesh.Patch(new(1.66f,WetLevel+.006f,14.24f),new(.52f,.42f),-.26f,37,.63f);
        var wet=Finish(shader,"Alley_WetFilm",0f,3003,alley);
        Stage(fx,"Reflective seams and standing water",mesh,"Alley_WetFilm",wet);

        var shadow=new Pieces();
        shadow.Shadow(new(-1.34f,.023f,11.54f),new(.23f,.69f),.73f);
        shadow.Shadow(new(1.25f,.024f,12.23f),new(.25f,.74f),.75f);
        shadow.Shadow(new(1.69f,.026f,14.39f),new(.56f,.36f),.53f);
        Stage(fx,"Contact shadows under shop fittings",shadow,"Alley_GroundContact",Finish(shader,"Alley_GroundContact",2f,3001,alley));

        const float condenserX=1.38f;
        const float condenserZ=13.08f;
        var vapor=new Pieces();
        Vector3 leak=new(condenserX,.29f,condenserZ);
        vapor.Plume(leak,Vector3.right*.29f,.95f,.48f,.12f);
        vapor.Plume(leak+new Vector3(-.052f,.041f,-.044f),(Vector3.right*.62f+Vector3.forward*.78f)*.29f,1.14f,.39f,.66f);
        Stage(fx,"Thin condenser leak at wall",vapor,"Alley_Condensation",Finish(shader,"Alley_Condensation",1f,3012,alley));
    }

    private static Material Finish(Shader shader,string name,float mode,int queue,Transform alley)
    {
        string path=Path+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null) { m=new Material(shader){name=name}; AssetDatabase.CreateAsset(m,path); }
        m.shader=shader;
        m.SetFloat("_Mode",mode);
        m.SetVector("_Amber",alley.TransformPoint(Amber));
        m.SetVector("_Mint",alley.TransformPoint(Mint));
        m.SetVector("_VaporLamp",alley.TransformPoint(VaporLamp));
        m.SetColor("_DryTint",new Color(.066f,.073f,.074f,1));
        m.renderQueue=queue;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void Stage(Transform parent,string label,Pieces pieces,string key,Material material)
    {
        string path=Path+key+".asset";
        var fresh=pieces.Mesh(key);
        var asset=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(asset==null) { asset=fresh; AssetDatabase.CreateAsset(asset,path); }
        else { EditorUtility.CopySerialized(fresh,asset); Object.DestroyImmediate(fresh); EditorUtility.SetDirty(asset); }
        var go=new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
        go.transform.SetParent(parent,false);
        go.GetComponent<MeshFilter>().sharedMesh=asset;
        var r=go.GetComponent<MeshRenderer>();
        r.sharedMaterial=material;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false; // the contact layer handles the silhouettes at this scale
        r.allowOcclusionWhenDynamic=false;
    }

    private sealed class Pieces
    {
        private readonly List<Vector3> vertices=new();
        private readonly List<Vector2> uv=new();
        private readonly List<Color> color=new();
        private readonly List<int> indices=new();

        private void Add(Vector3 position,Vector2 surface,Color properties)
        { vertices.Add(position);uv.Add(surface);color.Add(properties); }

        public void Patch(Vector3 center,Vector2 extents,float tilt,int seed,float opacity)
        {
            const int n=38;
            float axisCos=Mathf.Cos(tilt), axisSin=Mathf.Sin(tilt);
            int start=vertices.Count;
            Add(center,new Vector2(.5f,.5f),new Color(0,0,0,opacity));
            for(int ring=0;ring<2;ring++)
                for(int k=0;k<n;k++)
                {
                    float a=2f*Mathf.PI*k/n;
                    float irregular=1f+.10f*Mathf.Sin(3*a+seed*.917f)+.065f*Mathf.Cos(7*a-seed*.175f)+.045f*Mathf.Sin(13*a+seed);
                    float radius=irregular*(ring==0?.79f:1f);
                    float x=Mathf.Cos(a)*extents.x*radius;
                    float z=Mathf.Sin(a)*extents.y*radius;
                    Add(center+new Vector3(x*axisCos-z*axisSin,0,x*axisSin+z*axisCos),
                        new Vector2(.5f+Mathf.Cos(a)*.5f,.5f+Mathf.Sin(a)*.5f),
                        new Color(0,0,0,ring==0?opacity:0f));
                }
            for(int k=0;k<n;k++)
            {
                int next=(k+1)%n, j=start+1+k,h=start+1+next;
                Tri(start,h,j);
                Tri(j,h,j+n);
                Tri(j+n,h,h+n);
            }
        }

        public void Shadow(Vector3 p,Vector2 e,float alpha)
        {
            int i=vertices.Count;
            Color c=new(0,0,0,alpha);
            Add(p+new Vector3(-e.x,0,-e.y),new(0,0),c); Add(p+new Vector3(-e.x,0,e.y),new(0,1),c);
            Add(p+new Vector3(e.x,0,-e.y),new(1,0),c); Add(p+new Vector3(e.x,0,e.y),new(1,1),c);
            Tri(i,i+1,i+2); Tri(i+1,i+3,i+2);
        }

        public void Plume(Vector3 p,Vector3 direction,float height,float density,float phase)
        {
            const int steps=8;
            int start=vertices.Count;
            for(int i=0;i<=steps;i++)
            {
                float t=(float)i/steps;
                Vector3 middle=p+Vector3.up*(t*height)+new Vector3(-.24f*t*t,0,.19f*t*t);
                float width=.23f+.77f*Mathf.Pow(t,.72f);
                Color c=new(0,0,phase,density);
                Add(middle-direction*width,new(0,t),c);
                Add(middle+direction*width,new(1,t),c);
                if(i==steps) continue;
                int j=start+i*2;
                Tri(j,j+2,j+1); Tri(j+1,j+2,j+3);
            }
        }

        private void Tri(int a,int b,int c) {indices.Add(a);indices.Add(b);indices.Add(c);}
        public Mesh Mesh(string name)
        {
            var mesh=new Mesh{name=name};
            mesh.SetVertices(vertices);mesh.SetColors(color);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
