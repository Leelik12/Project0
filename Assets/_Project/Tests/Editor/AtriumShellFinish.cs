using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Render-only, UV-authored skins over Atrium's fixed collision and baked navigation.</summary>
public static class AtriumShellFinish
{
    private const string Warehouse = "Assets/ThirdParty/Builds/SciFi Warehouse Kit/Art/Materials/";
    private const string Ceramic = "Assets/_Project/Art/Atrium/AT_WallCeramic.mat";
    private static readonly Rect BlankPanel = new(.51f,.015f,.475f,.468f);
    private static readonly Rect VentPanel = new(.017f,.514f,.466f,.47f);
    private static readonly Rect PlainCeiling = new(.51f,.514f,.475f,.474f);
    private static readonly Rect VentCeiling = new(.017f,.514f,.466f,.47f);
    private static readonly Rect Full = new(0,0,1,1);

    public static void Build(Transform parent, string folder)
    {
        var root = new GameObject("Чистовая отделка / PBR, кассеты, потолок").transform;
        root.SetParent(parent,false);

        var scanTile=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/CyberStreet/CS_Pavement.mat");
        var scanWall=AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Art/CyberStreet/CS_GlossGrime.mat");
        var floor = scanTile != null ? ScanVariant(folder,"AT_upper_concrete_scan",scanTile,new Color(.96f,.95f,.91f)) : Surface(folder,"AT_finish_deck", "Floor Tile Mat",
            "fbe5e58554dd2a247bfd39321c4abfbb","1ff204db5ae1e1f4cb7dc3aa73275e5c",
            new Color(.86f,.86f,.83f),.18f,.49f);
        var lower = scanTile != null ? ScanVariant(folder,"AT_service_concrete_scan",scanTile,new Color(.74f,.72f,.67f)) : Surface(folder,"AT_finish_service", "Floor Tile Mat",
            "fbe5e58554dd2a247bfd39321c4abfbb","1ff204db5ae1e1f4cb7dc3aa73275e5c",
            new Color(.66f,.62f,.56f),.28f,.42f);
        var ceiling = Surface(folder,"AT_finish_ceiling", "Ceiling Mat",
            "7a37f125ecd5f244bb8c85075016606a","7bfc418e1a246e44ebe858b7c0360d03",
            new Color(.82f,.83f,.80f), .22f,.33f);
        var wall = Surface(folder,"AT_finish_technical", "Walls",
            "b23b96e58405f5a47a3552f22652ba7b","1153af84499b94845918edffb27b71fa",
            new Color(.80f,.76f,.69f),.28f,.41f);
        var ceilingStrip = Solid(folder,"AT_finish_luminaire",new Color(.72f,.68f,.57f), .11f,.50f,
            new Color(.064f,.067f,.077f));
        var trim = Solid(folder,"AT_finish_stainless",new Color(.35f,.37f,.37f), .57f,.44f);
        var joint = Solid(folder,"AT_finish_joints",new Color(.073f,.077f,.079f),.14f,.38f);
        var ceramic = AssetDatabase.LoadAssetAtPath<Material>(Ceramic);
        bool hasCeramic = ceramic != null;
        ceramic ??= Solid(folder,"AT_finish_porcelain_fallback",new Color(.54f,.56f,.57f),.12f,.44f);

        var deck=new Skin(floor);
        var service=new Skin(lower);
        float span=scanTile!=null?3.5f:7.6f;
        Floor(deck,-10.349f,10.349f,-3.998f,-.009f,3.006f,span);
        Floor(deck,-10.345f,-4.654f,.006f,23.994f,3.006f,span);
        Floor(deck,-10.345f,10.345f,24.006f,28.59f,3.006f,span);
        Floor(service,-10.39f,10.39f,-3.99f,28.591f,.006f,span);
        Ramp(service,0,0,3,9,0,span);
        Ramp(service,3.1f,15,0,24,3,span);

        var cassettes = new Skin(ceramic);
        var castWalls = new Skin(scanWall ?? ceramic);
        var skirting = new Skin(wall);
        var seams = new Skin(joint);
        var edges = new Skin(trim);
        var sockets = new Skin(ceilingStrip);
        var soffits = new Skin(ceiling);

        Wall(new Vector3(10.326f,0,-3.97f),Vector3.forward,32.52f,true,true);
        Wall(new Vector3(-10.326f,0,28.55f),Vector3.back,32.52f,false);
        Wall(new Vector3(-10.324f,0,-4.003f),Vector3.right,20.648f,false);
        Wall(new Vector3(10.32f,0,28.591f),Vector3.left,20.64f,false);

        // Mid-height undercroft, main crown and the quiet gallery soffit each get their own density.
        Ceiling(soffits,-10.315f,10.315f,-3.98f,28.58f,8.659f,3.4f,3.24f, false);
        Ceiling(soffits,-10.25f,-4.75f,.07f,23.94f,6.444f,1.8f,3.08f, true);
        Ceiling(soffits,-10.30f,-4.72f,.035f,23.91f,2.553f,1.85f,3.10f, true);
        Ceiling(soffits,-10.32f,10.30f,24.06f,28.55f,2.553f,2.9f,2.15f,true);

        // Recessed wide fixtures break the dark ceiling in realistic groups, not wall-to-wall neon.
        foreach (float x in new[] {-7.56f,-2.91f,3.10f,8.0f})
            for (int i=0;i<5;i++)
            {
                float z=-1.35f+i*6.38f;
                Vector3 c=new(x,8.567f,z);
                CapsuleFrame(c,Vector3.right,Vector3.forward,1.28f,2.21f,seams,sockets);
            }
        for (int i=0;i<6;i++) CapsuleFrame(new Vector3(-7.59f,6.39f,1.2f+i*4.12f),Vector3.right,Vector3.forward,
            .80f,1.16f,seams,sockets);

        deck.Save(root,folder,"DeckTiles");
        service.Save(root,folder,"ServiceTiles");
        cassettes.Save(root,folder,"CeramicFacades");
        castWalls.Save(root,folder,"ScannedCastWall");
        skirting.Save(root,folder,"TechnicalSkirt");
        seams.Save(root,folder,"DarkRecesses");
        edges.Save(root,folder,"BevelAndTrim");
        soffits.Save(root,folder,"VaultCassettes");
        sockets.Save(root,folder,"RecessedLuminaires");
        Debug.Log($"ATRIUM_SHELL on fixed colliders: authored atlas UVs, ceramic={hasCeramic}, eight static renderer groups.");

        void Wall(Vector3 origin,Vector3 u,float length,bool warmth,bool skyline=false)
        {
            Vector3 v=Vector3.up;
            Vector3 n=Vector3.Cross(u,v);
            int bays=Mathf.Max(1,Mathf.RoundToInt(length/3.15f));
            float width=length/bays;
            for(int i=0;i<bays;i++)
            {
                Vector3 center=origin+u*((i+.5f)*width);
                // Current service plaques lie in front of this skirting, not underneath it.
                Plate(center+v*1.35f,u,v,width-.058f,2.53f,.12f,.019f,skirting,edges,i%3==1?VentPanel:BlankPanel);
                if(!skyline)Plate(center+v*4.56f,u,v,width-.086f,2.87f,.11f,.041f,
                    i%3==0?cassettes:castWalls,edges,i%3==0?Full:new Rect((i%5)*.37f,0,width/2f,1.435f));
                if(!skyline)Plate(center+v*7.42f,u,v,width-.10f,1.94f,.115f,.028f,cassettes,edges,Full);

                // Hairline base rail, bracket and belt course catch real highlights in the VR view.
                Plane(edges,center+v*.116f+n*.04f,u,v,width-.035f,.055f,Full);
                Plane(edges,center+v*2.83f+n*.052f,u,v,width-.025f,.055f,Full);
                if(!skyline)Plane(edges,center+v*6.14f+n*.048f,u,v,width-.025f,.075f,Full);
                Plane(seams,center+v*3.013f+n*.029f,u,v,width-.018f,.195f,Full);
                if(!skyline)Plane(seams,center+v*6.323f+n*.028f,u,v,width-.018f,.105f,Full);

                if (!skyline && ((i%3)==1 || warmth && (i%2)==0))
                {
                    Vector3 pin=center+u*(width*.382f)+v*5.58f+n*.061f;
                    Plane(seams,pin,u,v,.219f,.235f,Full);
                    Plane(edges,pin+n*.007f,u,v,.169f,.175f,Full);
                    Plane(sockets,pin+n*.010f,u,v,.096f,.034f,Full);
                }
            }
        }
    }

    private static void Floor(Skin skin,float x0,float x1,float z0,float z1,float y,float span)
    {
        // Material units stay the same on every route and the UV origin stays world-aligned.
        skin.Quad(new(x0,y,z1),new(x1,y,z1),new(x1,y,z0),new(x0,y,z0),
            new Rect(x0/span,-z1/span,(x1-x0)/span,(z1-z0)/span));
    }

    private static void Ramp(Skin skin,float x,float z0,float y0,float z1,float y1,float span)
    {
        Vector3 u=Vector3.right;
        Vector3 start=new(x,y0,z0), end=new(x,y1,z1);
        Vector3 v=(start-end).normalized;
        Vector3 n=Vector3.Cross(u,v)*.007f;
        var a=end-u*2.349f+n; var b=end+u*2.349f+n; var c=start+u*2.349f+n; var d=start-u*2.349f+n;
        skin.Quad(a,b,c,d, new Rect((x-2.349f)/span,-z1/span,4.698f/span,(end-start).magnitude/span));
    }

    private static void Ceiling(Skin skin,float x0,float x1,float z0,float z1,float y,float mx,float mz,bool gallery)
    {
        int cols=Mathf.CeilToInt((x1-x0)/mx), rows=Mathf.CeilToInt((z1-z0)/mz);
        float w=(x1-x0)/cols, d=(z1-z0)/rows;
        for(int i=0;i<cols;i++) for(int j=0;j<rows;j++)
        {
            Rect uv = !gallery && ((i+j*2)%5)==1 ? VentCeiling : PlainCeiling;
            Plane(skin,new Vector3(x0+(i+.5f)*w,y,z0+(j+.5f)*d),Vector3.right,Vector3.forward,w-.025f,d-.029f,uv);
        }
    }

    private static void CapsuleFrame(Vector3 c,Vector3 u,Vector3 v,float w,float h,Skin body,Skin lamp)
    {
        var n=Vector3.Cross(u,v);
        Plane(body,c,u,v,w,h,Full);
        Plane(lamp,c+n*.009f+u*(w*.242f),u,v,w*.145f,h*.89f,Full);
        Plane(lamp,c+n*.009f-u*(w*.242f),u,v,w*.145f,h*.89f,Full);
    }

    private static void Plate(Vector3 p,Vector3 u,Vector3 v,float w,float h,float clip,float depth,
        Skin face,Skin edge,Rect uv)
    {
        // Identical octagonal perimeter, outer rim and recessed seam. Separate face normals
        // make the bevel show in VR even when ambient intensity is reduced by the floor mode.
        var n=Vector3.Cross(u,v);
        Vector2[] path={
            new(-w/2+clip,-h/2),new(w/2-clip,-h/2),new(w/2,-h/2+clip),new(w/2,h/2-clip),
            new(w/2-clip,h/2),new(-w/2+clip,h/2),new(-w/2,h/2-clip),new(-w/2,-h/2+clip)};
        var front=p+n*depth;
        for(int i=0;i<path.Length;i++)
        {
            var a=path[i]; var b=path[(i+1)%path.Length];
            Vector3 oa=p+u*a.x+v*a.y, ob=p+u*b.x+v*b.y;
            var ia=a*.981f; var ib=b*.981f;
            Vector3 fa=front+u*ia.x+v*ia.y, fb=front+u*ib.x+v*ib.y;
            edge.Quad(oa,ob,fb,fa,Full);
            Vector2 uvA=new(uv.x+(ia.x/w+.5f)*uv.width,uv.y+(ia.y/h+.5f)*uv.height);
            Vector2 uvB=new(uv.x+(ib.x/w+.5f)*uv.width,uv.y+(ib.y/h+.5f)*uv.height);
            face.Triangle(front,fa,fb,uv.center,uvA,uvB);
        }
    }

    private static void Plane(Skin skin,Vector3 c,Vector3 u,Vector3 v,float w,float h,Rect uv)
    {
        Vector3 a=u*(w*.5f),b=v*(h*.5f);
        skin.Quad(c-a-b,c+a-b,c+a+b,c-a+b,uv);
    }

    private static Material ScanVariant(string folder,string name,Material scan,Color tint)
    {
        string path=folder+"/"+name+".mat";
        var result=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(result==null)
        {
            result=new Material(scan){name=name};
            AssetDatabase.CreateAsset(result,path);
        }
        if(result.shader!=scan.shader)result.shader=scan.shader;
        result.CopyPropertiesFromMaterial(scan);
        result.SetColor("_BaseColor",scan.GetColor("_BaseColor")*tint);
        EditorUtility.SetDirty(result);
        return result;
    }

    private static Material Surface(string folder,string name,string asset,string albedo,string normal,Color tint,float metal,float smooth)
    {
        var donor=AssetDatabase.LoadAssetAtPath<Material>(Warehouse+asset+".mat");
        var palette=donor!=null ? donor.GetTexture("_BaseMap") : null;
        var detail=donor!=null ? donor.GetTexture("_BumpMap") : null;
        if(palette==null||detail==null||AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(palette))!=albedo||
            AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(detail))!=normal)
            throw new InvalidOperationException("Bad texture atlas binding: "+asset);
        var m=Solid(folder,name,tint,metal,smooth);
        m.SetTexture("_BaseMap",palette);
        m.SetTexture("_BumpMap",detail);
        m.SetFloat("_BumpScale",.68f);
        m.SetTextureScale("_BaseMap",Vector2.one);
        m.EnableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material Solid(string folder,string name,Color tint,float metal,float smooth,Color emissive=default)
    {
        var path=folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m==null)
        {
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader==null)throw new InvalidOperationException("URP shader missing.");
            m=new Material(shader){name=name};
            AssetDatabase.CreateAsset(m,path);
        }
        m.SetColor("_BaseColor",tint); m.SetFloat("_Metallic",metal); m.SetFloat("_Smoothness",smooth);
        if(emissive!=default){m.SetColor("_EmissionColor",emissive);m.EnableKeyword("_EMISSION");}
        EditorUtility.SetDirty(m);
        return m;
    }

    private sealed class Skin
    {
        private readonly Material material;
        private readonly List<Vector3> v=new();
        private readonly List<Vector2> uv=new();
        private readonly List<int> tri=new();
        public Skin(Material material)=>this.material=material;

        public void Triangle(Vector3 a,Vector3 b,Vector3 c,Vector2 ua,Vector2 ub,Vector2 uc)
        {
            int i=v.Count;
            v.Add(a);v.Add(b);v.Add(c);
            uv.Add(ua);uv.Add(ub);uv.Add(uc);
            tri.Add(i);tri.Add(i+1);tri.Add(i+2);
        }

        public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Rect r)
        {
            int i=v.Count;
            v.Add(a);v.Add(b);v.Add(c);v.Add(d);
            uv.Add(new(r.xMin,r.yMin));uv.Add(new(r.xMax,r.yMin));uv.Add(new(r.xMax,r.yMax));uv.Add(new(r.xMin,r.yMax));
            tri.Add(i);tri.Add(i+1);tri.Add(i+2);tri.Add(i);tri.Add(i+2);tri.Add(i+3);
        }

        public void Save(Transform root,string folder,string name)
        {
            var path=folder+"/AT_mesh_"+name+".asset";
            var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(m==null)
            {
                m=new Mesh(){name=name};
                AssetDatabase.CreateAsset(m,path);
            }
            m.Clear();
            m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(tri,0);
            m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();
            EditorUtility.SetDirty(m);
            var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(root,false);
            go.GetComponent<MeshFilter>().sharedMesh=m;
            var r=go.GetComponent<MeshRenderer>();r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.reflectionProbeUsage=ReflectionProbeUsage.Off;
            r.lightProbeUsage=LightProbeUsage.Off;
            r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
            GameObjectUtility.SetStaticEditorFlags(go,StaticEditorFlags.BatchingStatic);
        }
    }
}
