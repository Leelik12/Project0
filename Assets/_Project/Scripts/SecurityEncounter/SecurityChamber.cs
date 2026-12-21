using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// Art-only build of the fourth-floor test bay. Existing walkable geometry and window collision are preserved.
public static partial class SecurityChamber
{
    public const string StageName = "K04 · Impulse test chamber";
    public static readonly Vector3 Pad = new(-23.43f,-5.787f,24.63f);
    public static readonly Vector3 Entry = new(-28.26f,-5.80f,24.60f);
    public static readonly Vector3 WindowCamera = new(-31.32f,-4.24f,26.61f);
    public static readonly Vector3 HallCamera = new(-27.10f,-4.22f,20.60f);
    public static readonly Vector3 ExitAudio = new(-23.28f,-4.05f,32f);
    public const float OuterRadius = 1.94f;

    // Explicit authored tabletop families in the exact lounge. Keep the separate coffee
    // table, bar counter, computer desk and their decor, even where they are nearby.
    private static readonly (string table, string[] items)[] RetiredTables = {
        ("Table_Dining_Apt_01_Setup Variant", new[]{"DrinkingGlass_02 (1)", "DrinkingGlass_01 (1)", "DrinkingGlass_01 (2)", "Bowl_Apt_01"}),
        ("Table_Dining_Apt_01_Setup Variant (1)", new[]{"DrinkingGlass_01 (3)", "DrinkingGlass_01 (4)", "DrinkingGlass_02 (6)", "MirrorPlate_Filled Variant (1)"}),
        ("Table_Dining_Apt_01_Setup Variant (2)", new[]{"DrinkingGlass_01", "DrinkingGlass_02", "Bowl_Apt_01_Stacked", "wine thin glass White Wine"}),
        ("Table_Dining_Apt_01_Setup Variant (3)", new[]{"DrinkingGlass_02 (2)", "DrinkingGlass_02 (3)", "DrinkingGlass_02 (4)", "DrinkingGlass_02 (5)", "Bowl_Apt_01_Stacked (1)", "wine thin glass Red Wine"})
    };
    private static readonly Color Ink = new(.066f,.094f,.106f);
    private static readonly Color Pale = new(.76f,.84f,.90f);
    private static readonly Color Copper = new(.72f,.31f,.092f);
    private static readonly Color Sea = new(.18f,.8f,.93f);
    private static readonly Color Ultraviolet = new(.74f,.25f,.99f);

    public static bool Build(Scene scene)
    {
        if (scene.name != SecurityEncounter.Floor || !scene.isLoaded) return false;
        Transform room = null, authoredLights = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (root.name == StageName) return true;
            if (root.name == "Room") room = root.transform;
            if (root.name == "Light") authoredLights = root.transform;
        }
        if (room == null) return false;
        Transform walls = room.Find("Walls");
        if (walls == null) return false;
        var left = Panel(walls,"Wall Plain (9)",21.64f);
        var right = Panel(walls,"Wall Plain (10)",25.60f);
        if (left == null || right == null) return false; // fail open if the author moves the tray

        var art = new GameObject(StageName).transform;
        SceneManager.MoveGameObjectToScene(art.gameObject, scene);
        var owner=art.gameObject.AddComponent<SecurityChamberAssets>();
        var m = new Materials(owner);
        Window(art, left, m);
        Window(art, right, m);
        var props = room.Find("PropsBldushnik");
        if (props != null)
            foreach (var family in RetiredTables)
            {
                // A surviving dining table shares this name; Find would stop at the first one.
                Transform table=null;
                foreach (Transform candidate in props)
                    if (candidate.name==family.table && Mathf.Abs(candidate.position.x-Pad.x)<=3.35f && Mathf.Abs(candidate.position.z-Pad.z)<=3.27f)
                    {
                        table=candidate;
                        break;
                    }
                if (table==null) continue;
                table.gameObject.SetActive(false);
                foreach(string itemName in family.items)
                {
                    Transform item=props.Find(itemName);
                    // Exact authored family; bowls and stemware use different pivot heights.
                    if (item!=null) item.gameObject.SetActive(false);
                }
            }

        BuildPad(art,m);
        BuildEntry(art,m);
        BuildRetrofitWall(art,m);
        BuildOldLoungePatch(art,m);
        FinishLoungeSurfaces(room,new SceneLighting(authoredLights),m);
        AimWorkLight(art,"Bounce from glazed corridor",new(-26.21f,-3.84f,24.56f),new(-24.06f,-5.70f,24.78f),new Color(.57f,.71f,.72f),5.0f,2.25f,99f);
        AimWorkLight(art,"Splice station grounded work lamp",new(-20.87f,-3.81f,24.49f),new(-18.78f,-4.75f,24.84f),new Color(1f,.78f,.56f),5.35f,4.0f,79f);
        Transform exit=Make(art,"K04 Exit Audio",ExitAudio,Quaternion.identity);
        if (Application.isPlaying) AudioRouteGuide.Place(AudioRouteGuide.Node.K04Exit,exit);
        return true;
    }

    // Capture-only actor. Does not enter level objectives and has no collision, movement or attacks.
    public static void PreviewGuard(Transform chamber, bool secondPhase)
    {
        if(chamber==null || Application.isPlaying || chamber.Find("K04 · Preview guard")!=null) return;
        Vector3 flat=Entry-Pad; flat.y=0f;
        Transform t=Make(chamber,"K04 · Preview guard",Pad+new Vector3(.35f,-.015f,-.08f),Quaternion.LookRotation(flat));
        var art=new SecurityArt(t,true);
        art.Animate(true,secondPhase?2:1,secondPhase?.46f:1f,secondPhase?.68f:.18f,0f);
        if(secondPhase)
        {
            PreviewRing(chamber,"Phase II danger",SecurityRules.OverdriveRadius,Ultraviolet);
            PreviewRing(chamber,"Phase II safe center",SecurityRules.SafeCoreRadius,Sea);
        }
    }

    private static void PreviewRing(Transform chamber,string name,float radius, Color color)
    {
        var line=SecurityArt.Ring(name,chamber);
        line.transform.localPosition=Pad+new Vector3(.35f,.07f,-.08f);
        line.transform.localScale=new Vector3(radius,1f,radius);
        line.startColor=line.endColor=color;
        line.widthMultiplier=.056f;
        line.enabled=true;
    }

    private static BoxCollider Panel(Transform walls,string name,float z)
    {
        foreach (Transform obj in walls)
        {
            if (obj.name != name || Mathf.Abs(obj.position.x-Entry.x)>.17f || Mathf.Abs(obj.position.z-z)>.17f) continue;
            return obj.GetComponentInChildren<BoxCollider>(true);
        }
        return null;
    }

    // Keep the original BoxCollider, tag/layer and baked nav boundary. Only replace its opaque art.
    private static void Window(Transform root, BoxCollider panel, Materials m)
    {
        Transform occupied = panel.transform;
        foreach (var r in occupied.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
        Bounds bounds = panel.bounds;
        float x=bounds.center.x, z=bounds.center.z, y=bounds.min.y;
        float w=bounds.size.z, h=Mathf.Min(2.26f,bounds.size.y);
        if (w<1.6f || h<2.1f) { foreach (var r in occupied.GetComponentsInChildren<Renderer>(true)) r.enabled=true; return; }
        Transform win=Make(root,"Laminated observation panel",new(x,y,z),Quaternion.identity);
        Quad(win,"Clear laminate",new(0,.5f*h,0),new(.04f,1.40f,w-.20f),m.Glass);
        Quad(win,"Lower frame / reaction rail",new(0,.24f,0),new(.17f,.48f,w+.006f),m.Gunmetal);
        Quad(win,"Upper frame",new(0,h-.19f,0),new(.17f,.39f,w+.006f),m.Gunmetal);
        Quad(win,"Secondary lower trim",new(-.005f,.495f,0),new(.20f,.046f,w-.038f),m.Titanium);
        for(int i=-1;i<=1;i+=2)
        {
            Quad(win,"Laminated seal",new(0,h*.50f,i*(w*.5f-.045f)),new(.20f,h,.105f),m.Gunmetal);
            Quad(win,"Edge illumination",new(-.104f,h*.49f,i*(w*.5f-.113f)),new(.008f,h*.61f,.014f),m.Nickel);
            Quad(win,"Braided trim",new(.102f,h*.49f,i*(w*.5f-.10f)),new(.01f,h*.60f,.025f),m.Copper);
        }
        for(int i=0;i<5;++i)
            Quad(win,"Laminate serial stripe",new(-.032f,.87f,-.41f+i*.182f),new(.004f,.02f,.127f),m.Frost);
        Compact(win);
    }

    private static void BuildPad(Transform root, Materials m)
    {
        Transform deck=Make(root,"Induction stage · flush armoured deck",Pad,Quaternion.identity);
        MeshPart(deck,"Dark inlaid decking",Vector3.zero,Quarter(0,OuterRadius,0,360,48),m.Gunmetal);
        MeshPart(deck,"Machined outside lip",Vector3.up*.003f,Quarter(1.84f,1.94f,0,360,64),m.Titanium);
        MeshPart(deck,"Amber inlay",Vector3.up*.006f,Quarter(1.77f,1.804f,0,360,64),m.Copper);
        MeshPart(deck,"Compression gasket",Vector3.up*.007f,Quarter(1.60f,1.74f,0,360,64),m.Dark);
        MeshPart(deck,"Central load bearing disk",Vector3.up*.008f,Quarter(0f,.87f,0,360,48),m.Titanium);
        MeshPart(deck,"Inductor cover",Vector3.up*.010f,Quarter(0f,.58f,0,360,48),m.Dark);
        MeshPart(deck,"Center mark",Vector3.up*.014f,Quarter(.185f,.228f,0,360,40),m.Copper);
        for (int i=0;i<8;i++)
        {
            float a=i*45f;
            MeshPart(deck,"Segmented winding",Vector3.up*.010f,Quarter(.96f,1.48f,a+3.4f,38f,8),i%2==0?m.Copper:m.Titanium);
            MeshPart(deck,"Radial insulator",Vector3.up*.013f,Quarter(1.04f,1.37f,a+17f,9f,4),m.Gunmetal);
            MeshPart(deck,"Sequence status dash",Vector3.up*.012f,Quarter(1.64f,1.69f,a+1.5f,14f,4),i%2==0?m.Frost:m.Copper);
        }

        // Surface decals only; round the stage via either side without a new collider or nav cut.
        for(int side=-1;side<=1;side+=2)
            for(int i=0;i<4;i++)
            {
                var t=Quad(deck,"Flanking lane marker",new(-3.2f+.64f*i,.007f,side*2.25f),new(.29f,.007f,.056f),m.Frost);
                t.localRotation=Quaternion.Euler(0,side*-26f,0);
            }
        Text(deck,"04",new(0f,.016f,-1.23f),Quaternion.Euler(90,180,0),1.25f,new Vector2(.53f,.21f),Pale);
        Compact(deck);
    }

    private static void BuildEntry(Transform root,Materials m)
    {
        Transform gate=Make(root,"Bay 04 · door head",Entry,Quaternion.identity);
        Quad(gate,"Identification beam",new(-.136f,2.095f,0),new(.10f,.29f,1.92f),m.Gunmetal);
        RetrofitEntry(gate,m);
        Text(gate,"К-04   /   ИМПУЛЬСНЫЙ ЗАЛ",new(-.198f,2.085f,0), Quaternion.Euler(0,90,0),.85f,new Vector2(1.80f,.17f),Pale);
        var sign = Make(gate,"Phase guide from corridor",new(-.15f,1.39f,2.77f),Quaternion.Euler(0,90,0));
        Quad(sign,"Terminal enclosure",Vector3.zero,new(.86f,.57f,.068f),m.Gunmetal);
        Quad(sign,"Quartz screen",new(0,.014f,-.039f),new(.79f,.49f,.013f),m.Dark);
        Quad(sign,"Violet accent",new(-.396f,.013f,-.048f),new(.015f,.49f,.015f),m.Violet);
        Quad(sign,"Guide separator",new(0,.070f,-.048f),new(.63f,.011f,.013f),m.Titanium);
        Quad(sign,"Violet danger key",new(-.274f,-.027f,-.052f),new(.065f,.053f,.015f),m.Violet);
        Quad(sign,"Cyan safe-center key",new(-.274f,-.140f,-.052f),new(.065f,.053f,.015f),m.Sea);
        Text(sign,"ФАЗА II",new(0,.159f,-.055f),Quaternion.identity,.58f,new Vector2(.65f,.14f),Pale);
        Text(sign,"ВНЕ КРУГА",new(.038f,-.027f,-.055f),Quaternion.identity,.50f,new Vector2(.49f,.10f),Pale);
        Text(sign,"В ЦЕНТР",new(.038f,-.140f,-.055f),Quaternion.identity,.50f,new Vector2(.49f,.10f),Pale);
    }

    public static bool TryGuardPosition(NavMeshQueryFilter filter,out Vector3 position)
    {
        // Old props may have subtracted pockets from the baked mesh. Select a connected original
        // surface near the new pad; don't rebuild the NavMesh or teleport the player.
        Vector3 inside = new(-26.88f,Pad.y,24.60f);
        if (NavMesh.SamplePosition(inside,out var door,1.1f,filter))
        {
            var path = new NavMeshPath();
            for(int i=0;i<9;i++)
            {
                float a=i*2.39996f, r=i==0?0f:1.04f;
                var candidate=Pad+new Vector3(Mathf.Cos(a)*r,0,Mathf.Sin(a)*r);
                if (NavMesh.SamplePosition(candidate,out var hit,.93f,filter) &&
                    Mathf.Abs(hit.position.y-Pad.y)<.40f && Vector3.Distance(hit.position,Pad)<1.9f &&
                    NavMesh.CalculatePath(door.position,hit.position,filter,path) && path.status==NavMeshPathStatus.PathComplete)
                { position=hit.position; return true; }
            }
        }
        position=Pad;
        return false;
    }

    private static Transform Make(Transform parent,string name,Vector3 position,Quaternion rotation)
    {
        Transform t=new GameObject(name).transform;
        t.SetParent(parent,false);
        t.localPosition=position;
        t.localRotation=rotation;
        t.gameObject.layer=parent.gameObject.layer;
        return t;
    }

    private static Transform Quad(Transform parent,string name,Vector3 position,Vector3 scale,Material material)
    {
        var t=Make(parent,name,position,Quaternion.identity);
        t.localScale=scale;
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=Materials.Box;
        Render(t,material);
        return t;
    }

    private static void MeshPart(Transform parent,string name,Vector3 position,Mesh mesh,Material mat)
    {
        var t=Make(parent,name,position,Quaternion.identity);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        t.GetComponentInParent<SecurityChamberAssets>()?.Own(mesh);
        Render(t,mat);
    }

    private static void Render(Transform shape,Material m)
    {
        var r=shape.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial=m;
        r.lightProbeUsage=LightProbeUsage.BlendProbes;
        r.shadowCastingMode=ShadowCastingMode.Off;
    }

    private static void Text(Transform parent,string message,Vector3 position,Quaternion rotation,float size,Vector2 bounds,Color color)
    {
        var t=Make(parent,"Sign",position,rotation).gameObject.AddComponent<TextMeshPro>();
        var font=Resources.Load<TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        if(font!=null)t.font=font;
        t.fontSize=size;
        t.textWrappingMode=TextWrappingModes.NoWrap;
        t.alignment=TextAlignmentOptions.Center;
        t.color=color;
        t.rectTransform.sizeDelta=bounds;
        t.text=message;
    }

    private static void Point(Transform parent,string name,Vector3 position,Color color,float radius,float intensity)
    {
        var l=Make(parent,name,position,Quaternion.identity).gameObject.AddComponent<Light>();
        l.type=LightType.Point;
        l.color=color;
        l.range=radius;
        l.intensity=intensity;
        l.shadows=LightShadows.None;
    }

    private static Mesh Quarter(float inner,float outer,float start,float count,int div)
    {
        var v = new Vector3[(div+1)*2];
        var uv = new Vector2[v.Length];
        var normals = new Vector3[v.Length];
        var triangles = new int[div*6];
        for(int i=0;i<=div;i++)
        {
            float a=(start+count*i/div)*Mathf.Deg2Rad;
            Vector3 x=new(Mathf.Cos(a),0,Mathf.Sin(a));
            v[2*i]=x*inner;
            v[2*i+1]=x*outer;
            uv[2*i]=new(x.x*inner*.50f,x.z*inner*.50f);
            uv[2*i+1]=new(x.x*outer*.50f,x.z*outer*.50f);
            normals[2*i]=normals[2*i+1]=Vector3.up;
            if(i==div) continue;
            int k=6*i,j=2*i;
            triangles[k]=j; triangles[k+1]=j+2; triangles[k+2]=j+1;
            triangles[k+3]=j+1; triangles[k+4]=j+2; triangles[k+5]=j+3;
        }
        var mesh=new Mesh{name="Segmented winding", hideFlags=HideFlags.DontSave};
        mesh.vertices=v; mesh.uv=uv; mesh.normals=normals; mesh.triangles=triangles;
        mesh.RecalculateTangents();
        return mesh;
    }

    private sealed class Materials
    {
        public readonly Material Gunmetal, Dark, Titanium, Copper, Sea, Violet, Frost, Glass, Nickel, Oxide, AmberStatus, Ceiling, LoungePlaster;
        public readonly bool HasScans;
        public static Mesh Box { get; private set; }

        public Materials(SecurityChamberAssets owner)
        {
            if(Box==null)
            {
                var sample=GameObject.CreatePrimitive(PrimitiveType.Cube);
                Box=sample.GetComponent<MeshFilter>().sharedMesh;
                sample.SetActive(false);
                if(Application.isPlaying) Object.Destroy(sample); else Object.DestroyImmediate(sample);
            }
            Shader lit=Shader.Find("Universal Render Pipeline/Lit");
            Shader glass=Resources.Load<Shader>("ZeroChamberGlass");
            var library=Resources.Load<SecurityChamberFinishLibrary>("K04Materials/ScannedFinishes");
            Material steel=library!=null?library.sheetSteel:null;
            Material concrete=library!=null?library.layeredConcrete:null;
            HasScans=steel!=null && concrete!=null && steel.GetTexture("_BaseMap")!=null && concrete.GetTexture("_BaseMap")!=null;
            if(HasScans)
            {
                Gunmetal=Scan(lit,"Blackened steel · dark worn petrol",steel,steel,steel,new Color(.57f,.62f,.60f),.54f,.54f,.46f);
                Dark=Scan(lit,"Matte furnace graphite · pitted",concrete,steel,concrete,new Color(.43f,.40f,.38f),.37f,.37f,.37f);
                Titanium=Scan(lit,"Machined depot alloy · oily residue",steel,steel,steel,new Color(.78f,.82f,.81f),.72f,.60f,.43f);
                Copper=Scan(lit,"Aged warm ceramic paint",steel,steel,concrete,new Color(1.16f,.80f,.58f),.58f,.47f,.46f);
                Nickel=Scan(lit,"Industrial nickel · rubbed bare",steel,steel,steel,new Color(1.13f,1.08f,.91f),.81f,.72f,.46f);
                Oxide=Scan(lit,"Reclaimed oxide · matte flaking paint",steel,steel,concrete,new Color(.83f,.64f,.52f),.43f,.58f,.51f);
                Ceiling=Scan(lit,"Underside of old mineral panels",concrete,concrete,concrete,new Color(.78f,.79f,.75f),.29f,.30f,.39f);
                LoungePlaster=Scan(lit,"Scuffed wall around retrofit",concrete,concrete,concrete,new Color(.98f,.95f,.89f),.33f,.60f,.48f);
            }
            else
            {
                Gunmetal=Wear(Coat(lit,"Old industrial graphite",Ink,.52f,.58f),"Gunmetal",Color.white);
                Dark=Wear(Coat(lit,"Grimy black compensator",new Color(.034f,.046f,.050f),.35f,.48f),"Gunmetal",new Color(.55f,.49f,.44f),.55f);
                Titanium=Wear(Coat(lit,"Reclaimed brushed titanium",new Color(.29f,.365f,.421f),.70f,.68f),"Nickel",new Color(.69f,.78f,.79f));
                Copper=Wear(Coat(lit,"Chipped amber enamel",SecurityChamber.Copper,.36f,.56f),"AmberEnamel",Color.white,.76f);
                Nickel=Wear(Coat(lit,"Worn raw nickel",new Color(.51f,.50f,.43f),.71f,.64f),"Nickel",new Color(1f,.93f,.77f));
                Oxide=Wear(Coat(lit,"Heat-patinated oxide",new Color(.25f,.15f,.09f),.29f,.46f),"Oxide",Color.white,.76f);
            }
            AmberStatus=Coat(lit,"Amber standby indicator",new Color(.89f,.40f,.13f),.13f,.61f,.46f);
            Sea=Coat(lit,"Cyan ribbon",SecurityChamber.Sea,.08f,.52f,1.80f);
            Violet=Coat(lit,"Violet mark",Ultraviolet,.08f,.52f,1.25f);
            Frost=Coat(lit,"Stencilled ceramic",Pale,.02f,.38f,.07f);
            Glass=new Material(glass!=null?glass:lit) {name="Observation glass", hideFlags=HideFlags.DontSave};
            Glass.SetColor("_Tint",new Color(.39f,.53f,.51f,.10f));
            foreach (var m in new[]{Gunmetal,Dark,Titanium,Copper,Sea,Violet,Frost,Glass,Nickel,Oxide,AmberStatus,Ceiling,LoungePlaster}) owner.Own(m);
        }

        private static Material Scan(Shader shader,string name,Material color,Material normal,Material mask,Color tint,float smoothness,float surfaceRelief,float occlusion)
        {
            var target=Coat(shader,name,tint,0f,smoothness);
            target.SetTexture("_BaseMap",color.GetTexture("_BaseMap"));
            target.SetTexture("_BumpMap",normal.GetTexture("_BumpMap"));
            target.SetTexture("_MetallicGlossMap",mask.GetTexture("_MetallicGlossMap"));
            target.SetTexture("_OcclusionMap",mask.GetTexture("_MetallicGlossMap"));
            target.EnableKeyword("_NORMALMAP");
            target.EnableKeyword("_METALLICSPECGLOSSMAP");
            target.EnableKeyword("_OCCLUSIONMAP");
            target.SetFloat("_BumpScale",surfaceRelief);
            target.SetFloat("_OcclusionStrength",occlusion);
            return target;
        }

        private static Material Wear(Material target,string layer, Color tint,float metalness=1f)
        {
            var color=Resources.Load<Texture2D>("K04Materials/"+layer);
            if(color==null) return target;
            target.SetColor("_BaseColor",tint);
            target.SetTexture("_BaseMap",color);
            var normal=Resources.Load<Texture2D>("K04Materials/WearNormal");
            if(normal!=null)
            {
                target.SetTexture("_BumpMap",normal);
                target.EnableKeyword("_NORMALMAP");
                target.SetFloat("_BumpScale",.51f);
            }
            var packed=Resources.Load<Texture2D>("K04Materials/WearMetalSmooth");
            if(packed!=null && metalness>=.99f)
            {
                target.SetTexture("_MetallicGlossMap",packed);
                target.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            return target;
        }

        private static Material Coat(Shader shader,string name,Color color,float metal,float smooth,float emissive=0f)
        {
            var mat=new Material(shader){name=name,hideFlags=HideFlags.DontSave};
            mat.SetColor("_BaseColor",color);
            mat.SetFloat("_Metallic",metal);
            mat.SetFloat("_Smoothness",smooth);
            if(emissive>0f){mat.EnableKeyword("_EMISSION"); mat.SetColor("_EmissionColor",color*emissive);}
            return mat;
        }
    }
}
