using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// Real-scale food stock for two market shelves. Static decorative geometry, no gameplay components.
public static class AtriumShelfProvisions
{
    private const string Art="Assets/_Project/Art/Atrium/";
    private const string Shared="Assets/_Project/Art/CyberStreet/";

    public static void Build(Transform shelfParent,Vector3 surfaceCenter,Quaternion rotation,float usableWidth,int variant)
    {
        if(shelfParent==null || usableWidth<.72f) return;
        string key="Food shelf stock · "+variant;
        var prior=shelfParent.Find(key);
        if(prior!=null) Object.DestroyImmediate(prior.gameObject);
        var shelf=new GameObject(key).transform;
        shelf.SetParent(shelfParent,false);
        shelf.localPosition=surfaceCenter;
        shelf.localRotation=rotation;
        shelf.gameObject.isStatic=true;
        var m=new Finish();
        var shapes=new Shapes();
        if((variant&1)==0)
        {
            Can(shapes,m,P(-.384f,.011f,usableWidth,5),.059f,.144f);
            Fish(shapes,m,P(-.205f,.042f,usableWidth,-13));
            Jar(shapes,m,P(-.028f,-.020f,usableWidth,7),.060f,.180f);
            Can(shapes,m,P(.128f,.052f,usableWidth,-4),.048f,.118f);
            Pouch(shapes,m,P(.295f,-.013f,usableWidth,13),.140f,.187f);
            Fish(shapes,m,P(.430f,.065f,usableWidth,5),.82f);
        }
        else
        {
            Jar(shapes,m,P(-.386f,-.006f,usableWidth,-8),.062f,.195f);
            Can(shapes,m,P(-.231f,.059f,usableWidth,-4),.047f,.112f);
            Pouch(shapes,m,P(-.104f,-.018f,usableWidth,9),.121f,.180f);
            Fish(shapes,m,P(.064f,.043f,usableWidth,-15),.98f);
            Can(shapes,m,P(.232f,-.026f,usableWidth,7),.057f,.160f);
            Jar(shapes,m,P(.405f,.016f,usableWidth,-10),.049f,.141f);
        }
        shapes.Save(shelf,variant);
    }

    private static Pose P(float x,float z,float width,float yaw) => new(new Vector3(x*width,.001f,z),Quaternion.Euler(0,yaw,0));
    private static Pose Shift(Pose p,Vector3 offset) => new(p.position+p.rotation*offset,p.rotation);
    private static Pose Turn(Pose p,Vector3 offset,Quaternion rot) => new(p.position+p.rotation*offset,p.rotation*rot);
    private static Vector2 R(float r,float y)=>new(r,y);

    private static void Can(Shapes s,Finish m,Pose p,float r,float h)
    {
        // Drawn tinplate with rolled foot, curled seam, inset lid and crimped beads.
        s.Lathe(m.Steel,p,48,1,1,R(0,.001f),R(r*.81f,.001f),R(r*.95f,.003f),R(r,.006f),R(r,.009f),
            R(r*.968f,.013f),R(r*.968f,h-.012f),R(r,h-.008f),R(r,h-.003f),R(r*.965f,h),R(r*.85f,h),
            R(r*.819f,h-.0036f),R(r*.33f,h-.004f),R(0,h-.004f));
        s.Roll(m.SteelLight,Shift(p,new(0,h-.005f,0)),r*.967f,.0024f,1,1,48,6);
        s.Roll(m.SteelLight,Shift(p,new(0,h-.0036f,0)),r*.71f,.001f,1,1,40,5);
        s.Wrap(m.Print,p,0,r*.974f,.018f,h-.016f,1f,1f,1.16f);
        Tab(s,m,p,new(r*.14f,h+.0003f,r*.10f),r*.92f);
    }

    private static void Fish(Shapes s,Finish m,Pose p,float scale=1f)
    {
        float r=.054f*scale,h=.046f*scale;
        float a=1.61f,b=.84f;
        s.Lathe(m.Steel,p,48,a,b,R(0,.001f),R(r*.73f,.001f),R(r*.927f,.003f),R(r,.006f),R(r,h-.009f),
            R(r*1.018f,h-.005f),R(r*.99f,h),R(r*.81f,h),R(r*.79f,h-.003f),R(0,h-.003f));
        s.Roll(m.SteelLight,Shift(p,new(0,h-.004f,0)),r*.983f,.0024f,a,b,48,6);
        s.Wrap(m.Print,p,1,r*1.006f,.009f,h-.010f,a,b,1.15f);
        // Paper presentation on inset top, behind an always-exposed bare metal tab.
        s.TopPrint(m.Print,Shift(p,new(-.009f,h-.0022f,0)),1,.107f*scale,.053f*scale);
        Tab(s,m,p,new(.0535f*scale,h+.001f,.004f),r*.80f);
    }

    private static void Jar(Shapes s,Finish m,Pose p,float r,float h)
    {
        // Refraction is implied by tinted glass, shoulder/floor glints and real contents underneath.
        s.Lathe(m.Glass,p,48,1,1,R(0,.002f),R(r*.78f,.002f),R(r*.938f,.005f),R(r,.012f),
            R(r,.055f),R(r*.998f,h-.048f),R(r*.963f,h-.035f),R(r*.78f,h-.024f),
            R(r*.746f,h-.016f),R(r*.756f,h-.009f),R(r*.642f,h-.009f),R(r*.63f,h-.017f));
        s.Roll(m.Glass,Shift(p,new(0,.013f,0)),r*.936f,.0023f,1,1,48,5);
        float fillY=h-.035f;
        s.Lathe(m.Liquid,p,40,1,1,R(0,.011f),R(r*.825f,.011f),R(r*.922f,.021f),R(r*.921f,fillY-.006f),
            R(r*.871f,fillY),R(0,fillY));
        for(int i=0;i<6;i++)
        {
            float a=i*2f*Mathf.PI/6f;
            float offset=r*(i%3==0?.47f:.57f);
            float hr=(h-.050f)*(.66f+i%3*.13f);
            float pr=r*(.195f+i%2*.021f);
            var spear=Turn(p,new(Mathf.Sin(a)*offset,.015f,Mathf.Cos(a)*offset),
                Quaternion.Euler(7f*Mathf.Sin(a)+3f,0,9f*Mathf.Cos(a)));
            s.Lathe(i%2==0?m.Pickle:m.PickleDark,spear,12,1,.92f,R(0,0),R(pr*.63f,.004f),
                R(pr,.026f),R(pr*.97f,hr*.65f),R(pr*.89f,hr-.011f),R(pr*.63f,hr),R(0,hr+.004f));
        }
        s.Lathe(m.Cap,p,48,1,1,R(0,h-.020f),R(r*.715f,h-.020f),R(r*.807f,h-.018f),R(r*.834f,h-.014f),
            R(r*.828f,h-.005f),R(r*.788f,h),R(r*.688f,h+.001f),R(0,h+.001f));
        s.Roll(m.SteelLight,Shift(p,new(0,h-.015f,0)),r*.810f,.0013f,1,1,48,5);
        for(int i=0;i<32;i++)
        {
            float a=i*Mathf.PI*2f/32;
            Vector3 spot=new(Mathf.Sin(a)*r*.816f,h-.010f,Mathf.Cos(a)*r*.816f);
            s.Rib(m.CapHighlight,Turn(p,spot,Quaternion.Euler(0,a*Mathf.Rad2Deg,0)),new(.0018f,.0062f,.0015f));
        }
        s.Wrap(m.Print,p,2,r*1.006f,.031f,Mathf.Min(.115f,h-.052f),1f,1f,.88f);
    }

    private static void Pouch(Shapes s,Finish m,Pose p,float w,float h)
    {
        s.Pillow(m.Print,p,w,h,.037f,3);
        s.Rib(m.WrapperEdge,Turn(p,new(0,h-.006f,-.002f),Quaternion.Euler(0,0,2f)),new(w*.923f,.0051f,.0053f));
        s.Rib(m.WrapperEdge,Shift(p,new(0,.0063f,-.001f)),new(w*.913f,.0038f,.0042f));
    }

    private static void Tab(Shapes s,Finish m,Pose p,Vector3 position,float scale)
    {
        var tab=Turn(p,position,Quaternion.Euler(0,23f,0));
        s.Roll(m.SteelLight,Shift(tab,new(0,.0013f,0)),scale*.196f,scale*.030f,.79f,1.28f,32,6);
        s.Rib(m.Steel,Shift(tab,new(0,.0007f,-scale*.269f)),new(scale*.174f,scale*.032f,scale*.19f));
        s.Lathe(m.SteelLight,Shift(tab,new(0,.0014f,-scale*.32f)),26,1,1,
            R(0,0),R(scale*.070f,0),R(scale*.071f,scale*.011f),R(scale*.044f,scale*.026f),R(0,scale*.029f));
    }

    private sealed class Finish
    {
        public readonly Material Steel,SteelLight,Print,Glass,Liquid,Pickle,PickleDark,Cap,CapHighlight,WrapperEdge;
        public Finish()
        {
            var scan=AssetDatabase.LoadAssetAtPath<Material>(Shared+"CS_PatchDeck.mat");
            Texture normal=scan!=null?scan.GetTexture("_BumpMap"):null;
            Steel=Get("Tinplate",new(.53f,.52f,.47f),.79f,.58f,null,normal,.12f);
            SteelLight=Get("Rolled tin seam",new(.71f,.70f,.63f),.72f,.67f,null,normal,.07f);
            Print=Get("Printed paper atlas",Color.white,.04f,.31f,AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"AlleyProvisionsLabels.png"));
            Glass=Get("Bottle glass",new(.72f,.84f,.72f,.255f),.03f,.89f,null,null,0,true);
            Liquid=Get("Pickle brine",new(.44f,.53f,.21f,.226f),.01f,.75f,null,null,0,true);
            Pickle=Get("Pickle earthy olive",new(.29f,.34f,.106f),.02f,.41f,null,normal,.39f);
            PickleDark=Get("Pickle dark olive",new(.197f,.252f,.075f),.01f,.48f,null,normal,.42f);
            Cap=Get("Olive enamel lid",new(.264f,.335f,.202f),.05f,.52f,null,normal,.11f);
            CapHighlight=Get("Lid knurl emboss",new(.384f,.427f,.236f),.09f,.48f,null,normal,.11f);
            WrapperEdge=Get("Pouch hot seal",new(.56f,.31f,.106f),.064f,.47f);
        }
        private static Material Get(string name,Color color,float metal,float smooth,Texture albedo=null,Texture normal=null,float normalScale=0f,bool transparent=false)
        {
            string path=Art+"Provisions_"+name.Replace(' ','_')+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name}; AssetDatabase.CreateAsset(m,path); }
            m.SetColor("_BaseColor",color);
            m.SetFloat("_Metallic",metal);
            m.SetFloat("_Smoothness",smooth);
            m.SetTexture("_BaseMap",albedo);
            if(normal!=null) { m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",normalScale);m.EnableKeyword("_NORMALMAP"); }
            if(transparent)
            {
                m.SetFloat("_Surface",1f);
                m.SetFloat("_Blend",0f);
                m.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite",0f);
                m.SetOverrideTag("RenderType","Transparent");
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                m.renderQueue=name=="Pickle brine"?2998:3000;
                m.SetShaderPassEnabled("ShadowCaster",false);
            }
            EditorUtility.SetDirty(m);
            return m;
        }
    }

    // Aggregation across products reduces renderer count; transparent liquids remain a separate batch.
    private sealed class Shapes
    {
        private readonly Dictionary<Material,Part> parts=new();
        private Part For(Material mat)
        {
            if(!parts.TryGetValue(mat,out var p)) parts[mat]=p=new Part();
            return p;
        }

        public void Lathe(Material material,Pose origin,int steps,float xScale,float zScale,params Vector2[] path)
        {
            var dst=For(material);
            int start=dst.V.Count;
            int width=steps+1;
            for(int j=0;j<path.Length;j++)
            {
                int prev=Mathf.Max(0,j-1),next=Mathf.Min(path.Length-1,j+1);
                Vector2 slope=(path[next]-path[prev]).normalized;
                for(int i=0;i<=steps;i++)
                {
                    float t=(float)i/steps;
                    float a=t*Mathf.PI*2;
                    float x=Mathf.Sin(a),z=Mathf.Cos(a);
                    Vector3 n=new Vector3(slope.y*x/xScale,-slope.x,slope.y*z/zScale).normalized;
                    dst.Add(origin,new Vector3(x*path[j].x*xScale,path[j].y,z*path[j].x*zScale),
                        n,new Vector2(t*.57f,path[j].y*2.7f));
                    if(i==steps || j==path.Length-1) continue;
                    int q=start+j*width+i;
                    if(path[j].x>.0001f) dst.Tri(q,q+1,q+width+1);
                    if(path[j+1].x>.0001f) dst.Tri(q,q+width+1,q+width);
                }
            }
        }

        public void Roll(Material material,Pose origin,float radius,float bead,float sx,float sz,int axial,int edge)
        {
            var dst=For(material);
            int start=dst.V.Count;
            for(int i=0;i<=axial;i++)
            {
                float a=i*2f*Mathf.PI/axial;
                float x=Mathf.Sin(a),z=Mathf.Cos(a);
                for(int j=0;j<=edge;j++)
                {
                    float b=j*2f*Mathf.PI/edge,dx=Mathf.Cos(b),dy=Mathf.Sin(b);
                    float r=radius+bead*dx;
                    dst.Add(origin,new(x*r*sx,dy*bead,z*r*sz),new Vector3(dx*x/sx,dy,dx*z/sz).normalized,new((float)i/axial,.04f+(float)j/edge*.12f));
                    if(i==axial||j==edge) continue;
                    int k=start+i*(edge+1)+j,next=k+edge+1;
                    dst.Tri(k,next,next+1);dst.Tri(k,next+1,k+1);
                }
            }
        }

        public void Wrap(Material print,Pose origin,int tile,float radius,float low,float high,float sx,float sz,float spread)
        {
            if(high<=low) return;
            var dst=For(print);
            int start=dst.V.Count;
            const int steps=40;
            for(int i=0;i<=steps;i++)
            {
                float u=(float)i/steps,a=(u*2-1)*spread,x=Mathf.Sin(a),z=Mathf.Cos(a);
                Vector3 n=new Vector3(x/sx,0,z/sz).normalized;
                dst.Add(origin,new(x*radius*sx,low,z*radius*sz),n,Tile(tile,u,0));
                dst.Add(origin,new(x*radius*sx,high,z*radius*sz),n,Tile(tile,u,1));
                if(i==steps) continue;
                int q=start+i*2;
                dst.Tri(q,q+2,q+3);dst.Tri(q,q+3,q+1);
            }
        }

        public void TopPrint(Material print,Pose origin,int tile,float w,float h)
        {
            var dst=For(print); int q=dst.V.Count;
            dst.Add(origin,new(-w/2,0,h/2),Vector3.up,Tile(tile,0,0));
            dst.Add(origin,new(w/2,0,h/2),Vector3.up,Tile(tile,1,0));
            dst.Add(origin,new(-w/2,0,-h/2),Vector3.up,Tile(tile,0,1));
            dst.Add(origin,new(w/2,0,-h/2),Vector3.up,Tile(tile,1,1));
            dst.Tri(q,q+1,q+2);dst.Tri(q+2,q+1,q+3);
        }

        public void Pillow(Material print,Pose origin,float w,float h,float depth,int tile)
        {
            const int nx=12,ny=18;
            var dst=For(print);int start=dst.V.Count;
            for(int face=0;face<2;face++)
            {
                float sign=face==0?1:-1;
                for(int y=0;y<=ny;y++)
                    for(int x=0;x<=nx;x++)
                    {
                        float u=(float)x/nx,v=(float)y/ny,a=u*2-1;
                        float weight=Mathf.Pow(Mathf.Max(0,1-a*a)*Mathf.Sin(v*Mathf.PI),.68f);
                        float silhouette=.936f+.049f*Mathf.Cos((v-.14f)*6.45f)+.011f*Mathf.Sin(v*21f);
                        float crease=.045f*Mathf.Sin(27f*u+13f*v)+.031f*Mathf.Sin(v*47f-u*6f);
                        Vector3 p=new(w*.5f*a*silhouette+(v-.5f)*w*.095f,v*h+(.5f-Mathf.Abs(a))*.004f*v,
                            sign*depth*.5f*(.041f+weight*(1f+crease)));
                        Vector3 n=new Vector3(a*.47f,(v-.5f)*.38f,sign).normalized;
                        dst.Add(origin,p,n,Tile(tile,face==0?u:1-u,v));
                        if(x==nx||y==ny) continue;
                        int k=start+face*(nx+1)*(ny+1)+y*(nx+1)+x, next=k+nx+1;
                        if(face==0){dst.Tri(k,k+1,next+1);dst.Tri(k,next+1,next);}
                        else {dst.Tri(k,next+1,k+1);dst.Tri(k,next,next+1);}
                    }
            }
        }

        public void Rib(Material material,Pose origin,Vector3 scale)
        {
            var dst=For(material);
            Vector3[] normals={Vector3.up,Vector3.down,Vector3.left,Vector3.right,Vector3.forward,Vector3.back};
            foreach(Vector3 n in normals)
            {
                Vector3 u=Vector3.Cross(Mathf.Abs(n.y)>.9f ? Vector3.forward : Vector3.up,n);
                Vector3 v=Vector3.Cross(n,u);
                int q=dst.V.Count;
                dst.Add(origin,Vector3.Scale(scale,(n-u-v)*.5f),n,new(0,0));
                dst.Add(origin,Vector3.Scale(scale,(n+u-v)*.5f),n,new(.2f,0));
                dst.Add(origin,Vector3.Scale(scale,(n-u+v)*.5f),n,new(0,.2f));
                dst.Add(origin,Vector3.Scale(scale,(n+u+v)*.5f),n,new(.2f,.2f));
                dst.Tri(q,q+1,q+2);dst.Tri(q+2,q+1,q+3);
            }
        }

        private static Vector2 Tile(int tile,float u,float v)
        {
            // Eight texels of margin protect the other printed product at every mip.
            float x=(tile%2)*.5f, y=tile<2?.5f:0;
            // The shopper faces the +Z side, so screen right is local -X. This also
            // keeps the tin lid readable when seen from the front edge of the shelf.
            return new Vector2(x+.014f+.472f*(1f-u),y+.014f+.472f*v);
        }

        public void Save(Transform parent,int variant)
        {
            foreach(var pair in parts)
            {
                string key="AlleyShelf_"+variant+"_"+pair.Key.name.Replace(' ','_');
                string path=Art+key+".asset";
                Mesh generated=pair.Value.Build(key);
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(mesh==null){mesh=generated;AssetDatabase.CreateAsset(mesh,path);}
                else{EditorUtility.CopySerialized(generated,mesh);Object.DestroyImmediate(generated);EditorUtility.SetDirty(mesh);}
                var go=new GameObject(pair.Key.name,typeof(MeshFilter),typeof(MeshRenderer));
                go.isStatic=true;
                go.transform.SetParent(parent,false);
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
                var r=go.GetComponent<MeshRenderer>();
                r.sharedMaterial=pair.Key;
                r.lightProbeUsage=LightProbeUsage.BlendProbes;
                r.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
                r.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
    }

    private sealed class Part
    {
        public readonly List<Vector3> V=new(),N=new();
        private readonly List<Vector2> uv=new();
        private readonly List<int> tris=new();
        public void Add(Pose o,Vector3 p,Vector3 n,Vector2 t) {V.Add(o.position+o.rotation*p);N.Add(o.rotation*n);uv.Add(t);}
        public void Tri(int a,int b,int c) {tris.Add(a);tris.Add(b);tris.Add(c);}
        public Mesh Build(string name)
        {
            var mesh=new Mesh{name=name};
            if(V.Count>ushort.MaxValue) mesh.indexFormat=IndexFormat.UInt32;
            mesh.SetVertices(V);mesh.SetNormals(N);mesh.SetUVs(0,uv);mesh.SetTriangles(tris,0);
            mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;
        }
    }
}
