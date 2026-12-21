using UnityEngine;

public static partial class SecurityChamber
{
    // Geometry footprint is unchanged. The bevel simply catches a narrow modeled highlight,
    // with physically scaled scan UVs instead of stretching one tile across every thin edge.
    private static void Machined(Transform parent,string name,Vector3 position,Vector3 size,Material material,float radius=.017f)
    {
        const int steps=6;
        const int faceVertices=steps*steps;
        var vertices=new Vector3[6*faceVertices];
        var normals=new Vector3[vertices.Length];
        var uv=new Vector2[vertices.Length];
        var triangles=new int[6*(steps-1)*(steps-1)*6];
        Vector3 half=size*.5f;
        radius=Mathf.Min(radius,half.x*.65f,half.y*.65f,half.z*.65f);
        Vector3 core=half-Vector3.one*radius;
        Vector3[] faceNormals={Vector3.forward,Vector3.back,Vector3.right,Vector3.left,Vector3.up,Vector3.down};
        int ti=0;
        for(int face=0;face<faceNormals.Length;face++)
        {
            Vector3 n=faceNormals[face];
            Vector3 u=Vector3.Cross(Mathf.Abs(n.y)>.9f ? Vector3.forward : Vector3.up,n);
            Vector3 v=Vector3.Cross(n,u);
            float hu=Extent(half,u),hv=Extent(half,v),hn=Extent(half,n);
            for (int y=0;y<steps;y++)
                for(int x=0;x<steps;x++)
                {
                    float lx=BevelCoordinate(x,hu,radius),ly=BevelCoordinate(y,hv,radius);
                    Vector3 p=n*hn+u*lx+v*ly;
                    Vector3 c=new(Mathf.Clamp(p.x,-core.x,core.x),Mathf.Clamp(p.y,-core.y,core.y),Mathf.Clamp(p.z,-core.z,core.z));
                    Vector3 direction=(p-c).normalized;
                    int i=face*faceVertices+y*steps+x;
                    vertices[i]=c+direction*radius;
                    normals[i]=direction;
                    // Both scans are ~two metres across. The offsets decorrelate adjacent cutouts.
                    uv[i]=new(lx*.5f+position.x*.17f+face*.27f,ly*.5f+position.y*.25f+face*.19f);
                    if (y==steps-1 || x==steps-1) continue;
                    triangles[ti++]=i;triangles[ti++]=i+1;triangles[ti++]=i+steps;
                    triangles[ti++]=i+1;triangles[ti++]=i+steps+1;triangles[ti++]=i+steps;
                }
        }
        var mesh=new Mesh{name="K04 machined edges",hideFlags=HideFlags.DontSave};
        mesh.vertices=vertices;mesh.normals=normals;mesh.uv=uv;mesh.triangles=triangles;
        mesh.RecalculateTangents();
        MeshPart(parent,name,position,mesh,material);
    }
    private static float Extent(Vector3 half,Vector3 axis)=>Mathf.Abs(axis.x)*half.x+Mathf.Abs(axis.y)*half.y+Mathf.Abs(axis.z)*half.z;
    private static float BevelCoordinate(int index,float h,float r)
    {
        switch(index)
        {
            case 0: return -h;
            case 1: return -h+r*.48f;
            case 2: return -h+r;
            case 3: return h-r;
            case 4: return h-r*.48f;
            default: return h;
        }
    }

    private static void FinishLoungeSurfaces(Transform room,SceneLighting lights,Materials m)
    {
        if(!m.HasScans) return;
        var soffit=room.Find("Potolok");
        if(soffit!=null)
            foreach (var renderer in soffit.GetComponentsInChildren<MeshRenderer>())
            {
                Vector3 p=renderer.bounds.center;
                if(renderer.gameObject.name.StartsWith("Floor Tile",System.StringComparison.Ordinal) &&
                   p.x>-28.05f && p.x<-18.44f && p.z>19.70f && p.z<29.45f)
                    renderer.sharedMaterial=m.Ceiling;
            }
        var walls=room.Find("Walls");
        if(walls!=null)
            foreach(Transform panel in walls)
            {
                Vector3 p=panel.position;
                bool behindCabinet=p.x>-18.50f && p.x<-18.22f && p.z>21.3f && p.z<28.9f;
                bool oldLounge=p.z>29.37f && p.z<29.70f && p.x>-27.4f && p.x<-19.55f;
                if((behindCabinet || oldLounge) && panel.name.StartsWith("Wall Plain",System.StringComparison.Ordinal))
                    foreach(var renderer in panel.GetComponentsInChildren<MeshRenderer>())
                        if(renderer.enabled) renderer.sharedMaterial=m.LoungePlaster;
            }
        if(lights.Root!=null)
            foreach(var bulb in lights.Root.GetComponentsInChildren<Light>())
            {
                Vector3 p=bulb.transform.position;
                if(p.x>-28.1f && p.x<-18.5f && p.z>20f && p.z<29.2f && p.y>-4.34f)
                {
                    bulb.intensity*=.66f;
                    bulb.color=Color.Lerp(bulb.color,new Color(1f,.88f,.72f),.17f);
                }
            }
    }

    private readonly struct SceneLighting
    {
        public readonly Transform Root;
        public SceneLighting(Transform root) { Root=root; }
    }

    private static void AimWorkLight(Transform root,string name,Vector3 mount,Vector3 aim,Color color,float radius,float intensity,float angle)
    {
        var l=Make(root,name,mount,Quaternion.LookRotation(aim-mount)).gameObject.AddComponent<Light>();
        l.type=LightType.Spot;
        l.color=color;
        l.range=radius;
        l.intensity=intensity;
        l.spotAngle=angle;
        l.innerSpotAngle=angle*.52f;
        l.shadows=LightShadows.None;
    }
}
