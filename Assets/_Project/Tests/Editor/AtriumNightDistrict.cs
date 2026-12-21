using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>Night transit and inhabited undercroft: static skins and three solid stalls.</summary>
public static class AtriumNightDistrict
{
    private const string Shared = "Assets/_Project/Art/CyberStreet/";
    private const string LocalArt = "Assets/_Project/Art/Atrium/";
    public const string MarketRoot = "04 / Ночной рынок под галереей";
    public const string SkylineRoot = "05 / Ночной город за витражом";
    public const string TransitRoot = "06 / Инфраструктура и верхний транзит";
    private static readonly Color Warm = new(1f,.60f,.30f);
    private static readonly Color Ice = new(.38f,.76f,.80f);
    private static readonly Color Wine = new(.78f,.20f,.30f);

    public static void Build(Transform shell, Transform world, string folder)
    {
        var metal = MaterialAt("CS_SteelPetrol", "night_petrol", new(.18f,.31f,.30f));
        var primer = MaterialAt("CS_SteelOcher", "night_primer", new(.42f,.24f,.13f));
        var cladding = MaterialAt("CS_GlossGrime", "night_cladding", new(.32f,.31f,.30f));
        var road = MaterialAt("CS_Pavement", "night_pavement", new(.21f,.20f,.21f));
        var patch = MaterialAt("CS_PatchDeck", "night_patch", new(.31f,.25f,.19f));
        var brass = M("night_anodized", new(.29f,.22f,.13f), .46f,.49f);
        var black = M("night_tar", new(.039f,.045f,.055f), .06f,.29f);
        var cable = M("night_rubber", new(.076f,.068f,.061f), .08f,.37f);
        var cloth=AssetDatabase.LoadAssetAtPath<Material>(Shared+"CS_MarketFabric.mat");
        var folds = cloth!=null ? CanvasVariant("night_canvas_carmine",cloth,new Color(.66f,.44f,.38f)) :
            M("night_canvas_carmine", new(.30f,.095f,.092f), .02f,.22f);
        var sails = cloth!=null ? CanvasVariant("night_canvas_petrol",cloth,new Color(.47f,.60f,.53f)) :
            M("night_canvas_petrol", new(.08f,.19f,.17f), .02f,.26f);
        var foil = M("night_ad_paper", new(.72f,.66f,.49f), .01f,.31f);

        var amber = M("night_amber_glass", new(.50f,.20f,.061f), .08f,.53f,Warm*2.35f);
        var white = M("night_pearl_glass", new(.62f,.70f,.68f), .03f,.52f,new Color(.14f,1.50f,2.25f));
        var pink = M("night_pink_glass", new(.58f,.065f,.14f), .05f,.52f,new Color(2.6f,.145f,.71f));
        var pinkCore=M("night_pink_tube_core",Color.white,0,.4f,new Color(3.2f,.84f,1.30f));
        var whiteCore=M("night_blue_tube_core",Color.white,0,.4f,new Color(.75f,2.4f,3.8f));
        var amberCore=M("night_amber_tube_core",Color.white,0,.4f,new Color(3.8f,1.82f,.42f));
        var deepGlass=M("night_window_reflection",new(.098f,.136f,.149f),.27f,.26f);
        var aluminum=M("night_window_aluminum",new(.35f,.34f,.31f),.49f,.31f);
        var curtain=M("night_window_linen",new(.30f,.24f,.18f),.02f,.76f);
        var incandescent=M("night_window_incandescent",new(.63f,.41f,.25f),0,.4f,new Color(.52f,.30f,.13f));
        var warmRoom=M("night_window_warm",new(.70f,.63f,.52f),0,.4f,new Color(.74f,.52f,.33f));
        var reflectedRoom=M("night_window_cool",new(.46f,.58f,.60f),0,.4f,new Color(.28f,.42f,.53f));
        var dimRoom=M("night_window_dim",new(.48f,.44f,.35f),0,.4f,new Color(.22f,.17f,.12f));
        var market = Child(world,MarketRoot);
        var skyline = Child(world,SkylineRoot);
        var transit = Child(world,TransitRoot);
        var solid = Child(shell,"Ночной рынок / коллизии торговых точек");

        var urban = new Meshes();
        var infra = new Meshes();
        var city = new Meshes();
        var e=Vector3.right; var n=Vector3.forward; var u=Vector3.up;

        // Work crews patched over the original corporate tile; asphalt and drainage
        // live on the lower route, polished tile remains upstairs.
        Floor(urban, road, -3.25f,8.94f,9.20f,14.55f,.015f,3.5f);
        Floor(urban, patch,-8.77f,-3.35f,8.67f,18.05f,.015f,2.0f);
        Floor(urban, road,5.63f,10.22f,5.5f,22.07f,.015f,3.5f);
        Floor(urban,patch,-2.62f,-.79f,14.5f,22.32f,.015f,2.0f);
        for(int i=0;i<5;i++)
        {
            float z=9.35f+i*1.88f;
            urban.Block(black,new Vector3(-2.22f,.024f,z),new(.39f,.014f,1.66f),Quaternion.identity);
            for(int j=0;j<7;j++)
                urban.Block(brass,new Vector3(-2.22f,.034f,z-.69f+j*.225f),new(.335f,.008f,.035f),Quaternion.identity);
        }
        Eatery(new(8.45f,0,7.90f));
        Repairs(new(-7.44f,0,12.88f));
        // Main provisioning moved into the dedicated lower street frontage.
        Exchange(new(8.61f,0,11.78f));
        Ticket(new(-1.40f,3,-1.15f),false);
        Ticket(new(1.40f,3,-1.15f),true);
        Neon(transit,infra,"GATE 03",new(-5.95f,5.73f,1.08f),0,2.59f,.86f,white);
        Neon(transit,infra,"PROXY",new(-10.20f,4.87f,13.4f),-90,2.27f,.76f,pink);
        Neon(transit,infra,"NIGHTLINE",new(-4.89f,5.98f,13.89f),90,2.52f,.49f,pink);
        foreach (float k in new [] {12.72f,15.06f})
        {
            infra.Tube(metal,new Vector3(-4.80f,6.31f,k),new Vector3(-4.80f,6.11f,k),.022f,8);
            infra.Tube(pink,new Vector3(-4.925f,5.80f,k),new Vector3(-4.925f,5.93f,k),.013f,8);
        }
        infra.Tube(cable,new Vector3(-4.84f,6.31f,12.72f),new Vector3(-4.64f,6.31f,12.37f),.016f,8);
        Neon(transit,infra,"GRID D9",new(-10.19f,4.91f,20.7f),-90,1.92f,.64f,amber);
        Neon(transit,infra,"NIGHT TRANSIT",new(-.13f,6.99f,2.05f),0,4.41f,.36f,pink,true,true);
        for(int i=0;i<7;i++)
        {
            float z=1.5f+i*3.1f;
            Vector3 p=new(-4.52f,5.95f,z);
            infra.Tube(metal,p,p+new Vector3(.37f,-.78f,0),.044f);
            infra.Tube(brass,p+new Vector3(.37f,-.78f,0),p+new Vector3(.07f,-.82f,0),.03f);
        }

        Overhead(10.98f,6.64f); Overhead(18.64f,7.23f);
        for(int i=0;i<4;i++)
        {
            float dx=-1.05f+i*.21f;
            infra.Sag(cable, new Vector3(8.74f+dx,7.65f,3.5f),new Vector3(8.74f+dx,7.54f,24.4f),.46f+i*.044f,.017f);
            infra.Sag(i%2==0?metal:cable,new Vector3(-4.47f,5.77f,2.2f+i*5.45f),
                new Vector3(9.92f,6.93f,4.45f+i*5.45f),.52f,.018f);
        }
        for(int i=0;i<3;i++)
        {
            float z=6.9f+i*5.8f;
            infra.Tube(i==1?primer:metal,new Vector3(9.92f,7.35f,z),new Vector3(9.92f,3.43f,z+.14f),.105f,10);
            infra.Tube(brass,new Vector3(9.92f,4.36f,z+.105f),new Vector3(9.92f,4.52f,z+.101f),.125f,10);
        }
        Billboard(new Vector3(5.58f,5.96f,10.55f),3.12f,1.06f,"AFTERHOUR",pink,16f);
        Billboard(new Vector3(-.56f,6.26f,17.41f),2.45f,.73f,"RELAY 033",white,-8f);
        Neon(skyline,city,"KROMA",new(16.99f,7.23f,4.65f),90,3.09f,.89f,pink);
        Neon(skyline,city,"NEXUS",new(20.09f,7.06f,11.46f),90,3.80f,1.04f,white);
        Neon(skyline,city,"SILO 09",new(15.89f,7.20f,18.75f),90,2.58f,.66f,amber);

        // Standoff brackets terminate on actual facade surfaces, not floating billboards.
        foreach (var b in new [] { new Vector3(17.2f,7.23f,4.65f), new Vector3(20.3f,7.06f,11.46f),
            new Vector3(16.1f,7.20f,18.75f) })
        foreach (int side in new [] {-1,1})
            city.Block(brass,b+new Vector3(-.089f,.20f,side*.77f),new(.245f,.085f,.088f),Quaternion.identity);

        // Physical geometry past the clerestory, not a projected city image.
        Tower(15.7f, -2.7f,6.6f,12.92f,77,cladding);
        Tower(17.2f, 4.65f,6.42f,16.9f,127,metal);
        Tower(20.3f, 11.46f,7.44f,18.7f,8,cladding);
        Tower(16.1f, 18.17f,6.13f,12.8f,33,primer);
        Tower(18.4f, 25.13f,6.24f,17.7f,47,cladding);
        Tower(14.8f, 31.7f,6.16f,13.4f,63,metal);
        Tower(28.3f, -5.2f,7.62f,21.6f,103,black);
        Tower(36.8f, 3.8f,8.40f,29.3f,22,metal);
        Tower(33.7f, 14.2f,10.15f,25.9f,130,black);
        Tower(28.3f, 23.8f,9.0f,20.1f,93,metal);
        Tower(34.1f, 35.2f,10.1f,26.8f,40,black);
        city.Block(black,new Vector3(48,13.0f,15.2f),new(.3f,35f,89f),Quaternion.identity);
        city.Sag(cable,new Vector3(12.1f,8.2f,-1.8f),new Vector3(13.45f,8.8f,27.7f),.8f,.028f);
        city.Sag(cable,new Vector3(12.7f,7.9f,-2.5f),new Vector3(14f,8.5f,28.7f),.91f,.018f);
        city.Block(black,new Vector3(13.04f,6.08f,13.90f),new(2.1f,.42f,5.7f),Quaternion.identity);
        city.Block(white,new Vector3(11.997f,6.15f,13.9f),new(.034f,.036f,5.35f),Quaternion.identity);


        var runoffShader=AssetDatabase.LoadAssetAtPath<Shader>(LocalArt+"AtriumRunoff.shader");
        if(runoffShader!=null)
        {
            const string asset="AT_night_runoff.mat";
            var grime=AssetDatabase.LoadAssetAtPath<Material>(folder+"/"+asset);
            if(grime==null) { grime=new Material(runoffShader){name="Night Runoff"}; AssetDatabase.CreateAsset(grime,folder+"/"+asset); }
            foreach (float z in new [] { 2.98f,7.44f,14.95f,19.87f,22.94f })
                Stain(urban,new Vector3(10.116f,1.43f,z),-n,u,1.70f,2.51f);
            foreach (float z in new [] { .98f,4.92f,11.38f,16.51f,21.04f })
                Stain(infra,new Vector3(-10.087f,4.46f,z),n,u,1.32f,2.24f);
            Stain(infra,new Vector3(4.86f,4.61f,25.89f),-e,u,1.9f,2.26f);
            Stain(infra,new Vector3(-4.42f,4.64f,25.89f),-e,u,1.38f,2.33f);
            foreach (var p in new [] { new Vector3(6.99f,.036f,10.8f), new Vector3(-2.2f,.036f,14.3f),
                new Vector3(8.67f,.033f,17.92f), new Vector3(-6.19f,3.019f,14.86f) })
                Stain(urban,p,e,n,1.64f,2.52f);

            void Stain(Meshes batch,Vector3 c,Vector3 x,Vector3 y,float width,float height)
            {
                x*=width*.5f; y*=height*.5f;
                batch.Quad(grime,c-x-y,c+x-y,c+x+y,c-x+y,new Rect(0,0,1,1));
            }
        }

        urban.Save(market,folder,"Street");
        infra.Save(transit,folder,"Transit");
        city.Save(skyline,folder,"Skyline");
        Debug.Log($"ATRIUM_NIGHT market render groups {urban.Count}, transit {infra.Count}, skyline {city.Count}; traversable branches baked separately.");

        void Eatery(Vector3 p)
        {
            urban.Block(black,p+new Vector3(.27f,.51f,0),new(.92f,1.02f,2.71f),Quaternion.identity);
            urban.Block(primer,p+new Vector3(-.22f,.64f,0),new(.064f,.38f,2.48f),Quaternion.identity);
            urban.Block(cladding,p+new Vector3(-.09f,1.03f,0),new(1.76f,.077f,2.93f),Quaternion.identity);
            urban.Block(metal,p+new Vector3(.66f,1.64f,0),new(.13f,1.27f,2.56f),Quaternion.identity);
            AddSolid(solid,"Ларёк / закрытая тумба",p+new Vector3(.25f,.54f,0),new(.92f,1.1f,2.62f));
            foreach(int k in new[]{-1,1})
            {
                urban.Tube(brass,p+new Vector3(-.68f,1.05f,k*1.19f),p+new Vector3(-.68f,2.36f,k*1.19f),.041f);
                urban.Tube(cable,p+new Vector3(.59f,1.04f,k*1.25f),p+new Vector3(.59f,2.58f,k*1.25f),.053f);
            }
            Canopy(urban,folds,primer,p+new Vector3(-1.11f,2.32f,-1.51f),p+new Vector3(.78f,2.62f,-1.51f),n,3.02f,7,.096f);
            urban.Block(amber,p+new Vector3(-.43f,2.21f,0),new(.042f,.028f,2.49f),Quaternion.identity);
            Spot(market,"Tea kiosk / soffit lamp",p+new Vector3(-.43f,2.14f,0),p+new Vector3(-.26f,.96f,.0f),Warm,3.10f,2.2f,79f);
            urban.Tube(black,p+new Vector3(.25f,1.08f,-.89f),p+new Vector3(.25f,1.37f,-.89f),.19f,14);
            urban.Tube(brass,p+new Vector3(.25f,1.36f,-.89f),p+new Vector3(.25f,1.41f,-.89f),.203f,14);
            for(int k=0;k<4;k++) urban.Tube(k%2==0?primer:foil,
                p+new Vector3(.12f,1.07f,-.39f+k*.25f),p+new Vector3(.12f,1.24f,-.39f+k*.25f),.055f,10);
            Neon(market,urban,"HOT TEA",p+new Vector3(-1.139f,2.367f,0),90,1.64f,.55f,amber);
            Crates(urban,p+new Vector3(.40f,0,-1.83f),primer,metal,2);
        }

        void Repairs(Vector3 p)
        {
            urban.Block(metal,p+new Vector3(-.3f,.514f,0),new(1.16f,1.03f,3.42f),Quaternion.identity);
            urban.Block(cladding,p+new Vector3(.06f,1.064f,0),new(1.65f,.075f,3.55f),Quaternion.identity);
            AddSolid(solid,"Ремонт / закрытый корпус",p+new Vector3(-.25f,.51f,0),new(1.13f,1.03f,3.29f));
            urban.Block(black,p+new Vector3(-.82f,1.58f,0),new(.11f,1.08f,3.45f),Quaternion.identity);
            for(int k=0;k<5;k++) urban.Block(brass,p+new Vector3(-.748f,1.32f+.17f*k,0),new(.019f,.025f,3.13f),Quaternion.identity);
            Canopy(urban,sails,metal,p+new Vector3(.87f,2.265f,-1.83f),p+new Vector3(-.81f,2.49f,-1.83f),n,3.61f,12,.031f);
            urban.Block(white,p+new Vector3(.54f,2.23f,-.17f),new(.035f,.023f,2.96f),Quaternion.identity);
            Spot(market,"Solder bench / soffit lamp",p+new Vector3(.54f,2.15f,-.17f),p+new Vector3(.0f,1.10f,-.13f),new(.69f,.82f,.74f),2.40f,2.31f,77f);
            Neon(market,urban,"SOLDER",p+new Vector3(.903f,2.106f,0),-90,1.49f,.495f,white);
            for(int k=0;k<3;k++)
            {
                urban.Block(k%2==0?primer:cladding,p+new Vector3(-.17f,1.153f,.34f*k-.47f),
                    new(.41f,.12f,.29f),Quaternion.Euler(0,5*k,0));
                urban.Sag(cable,p+new Vector3(-.71f,1.95f,-.7f+k*.65f),p+new Vector3(-.28f,1.23f,-.44f+k*.65f),.21f,.018f);
            }
            Crates(urban,p+new Vector3(-.52f,0,2.08f),metal,brass,2);
        }

        void Exchange(Vector3 p)
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(LocalArt+"UndercityBatterySwap.fbx");
            if(prefab!=null)
            {
                var station=(GameObject)PrefabUtility.InstantiatePrefab(prefab,market);
                station.name="Подземный обмен / батарейный автомат";
                var rotation=station.transform.localRotation;
                station.transform.SetPositionAndRotation(p,Quaternion.Euler(0,90,0)*rotation);
                foreach(var c in station.GetComponentsInChildren<Collider>()) c.enabled=false;
                AddSolid(solid,"Обменник / корпус батарей",p+new Vector3(0,1.05f,0),new(.78f,2.1f,2.12f));
            }
            else
            {
                urban.Block(cladding,p+new Vector3(0,1.025f,0),new(.81f,2.05f,2.24f),Quaternion.identity);
                AddSolid(solid,"Обменник / корпус батарей",p+new Vector3(0,1.025f,0),new(.78f,2.05f,2.15f));
                for(int i=0;i<4;i++)
                {
                    float z=(i-1.5f)*.51f;
                    urban.Block(black,p+new Vector3(-.416f,1.16f,z),new(.026f,.59f,.403f),Quaternion.identity);
                    urban.Tube(i%2==0?primer:metal,p+new Vector3(-.451f,.93f,z),p+new Vector3(-.451f,1.34f,z),.11f,10);
                    urban.Tube(white,p+new Vector3(-.451f,1.337f,z),p+new Vector3(-.451f,1.376f,z),.09f,10);
                }
            }
            Neon(market,urban,"CELL 24",p+new Vector3(-.478f,2.42f,0),90,1.93f,.64f,pink);

        }
        void Ticket(Vector3 p,bool other)
        {
            Neon(transit,infra,other?"B-02":"A-01",p+new Vector3(0,.585f,-.714f),0,.41f,.16f,white,false,true);
        }

        void Overhead(float z,float y)
        {
            const float a=-4.57f,b=10.16f;
            foreach(float dz in new[]{-.29f,.29f})
            {
                infra.Tube(black,new Vector3(a,y-.17f,z+dz),new Vector3(b,y-.17f,z+dz),.060f);
                infra.Tube(metal,new Vector3(a,y+.23f,z+dz),new Vector3(b,y+.23f,z+dz),.065f);
                for(int i=0;i<11;i++)
                {
                    float x=Mathf.Lerp(a,b,i/11f);
                    float to=Mathf.Lerp(a,b,(i+1)/11f);
                    infra.Tube(i%3==0?primer:metal,new Vector3(x,y-.15f,z+dz),new Vector3(to,y+.20f,z+dz),.037f);
                    infra.Tube(black,new Vector3(to,y+.20f,z+dz),new Vector3(to,y-.15f,z+dz),.028f);
                    if (i%2==0) infra.Tube(brass,new Vector3(to,y+.22f,z-.29f),new Vector3(to,y+.22f,z+.29f),.035f);
                }
            }
            infra.Tube(cable,new Vector3(a,y+.29f,z),new Vector3(b,y+.29f,z),.06f,11);
        }

        void Billboard(Vector3 p,float w,float h,string caption,Material glass,float yaw)
        {
            var q=Quaternion.Euler(0,yaw,0);
            Vector3 right=q*e;
            Neon(transit,infra,caption,p,yaw,w,h,glass);
            infra.Tube(cable,p-right*(w*.39f)+u*(h*.54f),p-right*(w*.39f)+new Vector3(0,1.26f,0),.018f,8);
            infra.Tube(cable,p+right*(w*.39f)+u*(h*.54f),p+right*(w*.39f)+new Vector3(0,1.26f,0),.018f,8);
            infra.Block(amber,p+u*(-h*.49f),new(w*.71f,.018f,.071f),q);
        }


        // Shop marquees use a custom slanted glass-tube alphabet (not UI text).
        // Each stem has a dark socket, saturated glass and a smaller offset hot core.
        void Neon(Transform parent, Meshes batch, string caption, Vector3 p, float yaw,
            float w,float h,Material glass, bool panel=true, bool industrial=false)
        {
            var q=Quaternion.Euler(0,yaw,0);
            Vector3 right=q*e, up=u, facing=q*Vector3.back;
            float radius=Mathf.Clamp(h*(industrial?.027f:.039f),.005f,.036f);
            float hScale=Mathf.Min(h*.66f/7,w*.83f/(caption.Length*6.6f));
            float baseline=-(caption.Length*6.6f-1.6f)*hScale*.5f;
            float mount=Mathf.Min(.034f,h*.08f);
            if(panel)
            {
                batch.Block(black,p-facing*.019f,new(w,h,.072f),q);
                batch.Block(cladding,p-facing*.009f,new(w*.987f,h*.96f,.065f),q);
                batch.Tube(metal,p-right*w*.47f+up*h*.445f+facing*.02f,
                    p+right*w*.47f+up*h*.445f+facing*.02f,.017f,7);
                batch.Tube(glass,p-right*w*.43f-up*h*.41f+facing*mount,
                    p-right*w*.13f-up*h*.41f+facing*mount,radius*.45f,8);
                batch.Tube(glass,p+right*w*.31f-up*h*.41f+facing*mount,
                    p+right*w*.43f-up*h*.41f+facing*mount,radius*.45f,8);
                foreach(int side in new []{-1,1})
                foreach(int level in new []{-1,1})
                {
                    Vector3 pin=p+right*(side*w*.467f)+up*(level*h*.34f)+facing*.022f;
                    batch.Tube(brass,pin,pin+facing*.03f,Mathf.Min(.018f,h*.034f),6);
                }
            }

            var label=Child(parent,"Neon / "+caption);
            label.SetPositionAndRotation(p,q);
            for (int i=0;i<caption.Length;i++)
            {
                string paths=TubeGlyph(caption[i]);
                if (paths==null) continue;
                foreach(var path in paths.Split('/'))
                {
                    Vector3 At(int j)
                    {
                        float x=path[j]-'0',y=path[j+1]-'0';
                        return p + right*(baseline+(x+i*6.6f+(industrial?.10f:.18f)*y)*hScale)
                            +up*((y-3.5f)*hScale+h*.055f)+facing*mount;
                    }
                    for(int j=0;j+3<path.Length;j+=2)
                    {
                        Vector3 a=At(j),b=At(j+2);
                        if((a-b).sqrMagnitude<.000001f)continue;
                        Vector3 t=(b-a).normalized;
                        batch.Tube(black,a-t*radius*.68f,b+t*radius*.68f,radius*1.52f,7);
                        batch.Tube(glass,a+facing*radius*.66f-t*radius*.60f,
                            b+facing*radius*.66f+t*radius*.60f,radius,10);
                        // A strong color with a narrower crest, rather than a solid flat stripe.
                        var crest=glass==pink?pinkCore:glass==white?whiteCore:amberCore;
                        batch.Tube(crest,a+facing*radius*1.45f,b+facing*radius*1.45f,radius*.41f,7);
                    }
                }
            }
        }
        void Tower(float x,float z,float width,float height,int seed,Material body)
        {
            float d=1.68f+(seed%4)*.37f;
            city.Block(body,new(x+d/2,height/2,z),new(d,height,width),Quaternion.identity);
            city.Block(black,new(x-.035f,height-.083f,z),new(.237f,.26f,width+.33f),Quaternion.identity);
            int floors=Mathf.Max(1,Mathf.FloorToInt((height-2f)/1.57f));
            int cols=Mathf.Max(2,Mathf.FloorToInt(width/1.26f));
            float cell=width/cols;
            var dice=new System.Random(seed);
            for(int f=0;f<floors;f++)
            {
                float y=1.42f+f*1.57f;
                city.Block(black,new(x-.025f,y-.54f,z),new(.13f,.15f,width-.10f),Quaternion.identity);
                for(int c=0;c<cols;c++)
                {
                    float zz=z-width/2+(c+.5f)*cell;
                    city.Block(black,new(x-.061f,y,zz),new(.064f,.94f,cell*.81f),Quaternion.identity);
                    // Apartment light behind a deep jamb: curtains cover uneven amounts, sill is a 3D lip.
                    int on=dice.Next(15);
                    var interior=on>=10?(on>=13?warmRoom:incandescent):on==9?reflectedRoom:on>=7?dimRoom:deepGlass;
                    city.Block(interior,new(x-.103f,y,zz),new(.012f,.75f,cell*.64f),Quaternion.identity);
                    float half=cell*.330f;
                    city.Block(aluminum,new(x-.174f,y-.416f,zz),new(.182f,.074f,cell*.815f),Quaternion.identity);
                    city.Block(metal,new(x-.149f,y+.418f,zz),new(.13f,.069f,cell*.79f),Quaternion.identity);
                    city.Block(metal,new(x-.149f,y,zz-half),new(.13f,.824f,.049f),Quaternion.identity);
                    city.Block(metal,new(x-.149f,y,zz+half),new(.13f,.824f,.049f),Quaternion.identity);
                    city.Block(aluminum,new(x-.153f,y,zz+(c%2==0?.092f:-.081f)),new(.084f,.78f,.026f),Quaternion.identity);
                    if(on>6)
                    {
                        float depth=on%3==0?.21f:.105f;
                        city.Block(curtain,new(x-.118f,y+.045f,zz-half+depth*.5f+.051f),new(.01f,.69f,depth),Quaternion.identity);
                        if(on%2==0)city.Block(curtain,new(x-.118f,y+.205f,zz+.14f),new(.01f,.30f,.269f),Quaternion.identity);
                    }
                    else if(on%3==2) city.Block(aluminum,new(x-.114f,y+.13f,zz),new(.01f,.021f,cell*.53f),Quaternion.identity);
                    if(on==6||on==8) city.Block(metal,new(x-.10f,y-.33f,zz+.31f),new(.21f,.18f,.26f),Quaternion.identity);
                }
            }
            if(seed%2==0 || x<18f)
            {
                float zSign=z+width*.354f;
                city.Block(black,new(x-.221f,7.36f,zSign),new(.24f,2.84f,.72f),Quaternion.identity);
                city.Block(seed%3==0?pink:white,new(x-.356f,7.36f,zSign+.295f),new(.037f,2.61f,.041f),Quaternion.identity);
                for(int row=0;row<5;row++)
                    city.Block(seed%3==0?pink:amber,new(x-.35f,6.31f+row*.53f,zSign),new(.03f,.112f,.43f),Quaternion.identity);
            }
        }

        Material CanvasVariant(string name,Material scan,Color modulation)
        {
            string path=folder+"/AT_"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null) { m=new Material(scan){name=name}; AssetDatabase.CreateAsset(m,path); }
            if(m.shader!=scan.shader)m.shader=scan.shader;
            m.CopyPropertiesFromMaterial(scan);
            m.SetColor("_BaseColor",scan.GetColor("_BaseColor")*modulation);
            EditorUtility.SetDirty(m);
            return m;
        }

        Material MaterialAt(string source,string fallback,Color color)
        {
            return AssetDatabase.LoadAssetAtPath<Material>(Shared+source+".mat") ?? M(fallback,color,.09f,.39f);
        }

        Material M(string name,Color tint,float metallic,float smoothness,Color emission=default)
        {
            var path=folder+"/AT_"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            // Lit import validation turns _EMISSION off on materials flagged EmissiveIsBlack.
            // Actual self-lit windows use HDR Unlit instead of depending on GI/import keywords.
            bool emissive=emission!=default;
            var shader=Shader.Find(emissive ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            if(m==null)
            {
                m=new Material(shader){name=name};
                AssetDatabase.CreateAsset(m,path);
            }
            else if(m.shader!=shader)m.shader=shader;
            m.SetColor("_BaseColor",emissive?emission:tint);
            if(!emissive){m.SetFloat("_Metallic",metallic);m.SetFloat("_Smoothness",smoothness);}
            EditorUtility.SetDirty(m);
            return m;
        }
    }


    private static string TubeGlyph(char c) => c switch
    {
        'A'=>"001727375750/0353", 'B'=>"00074756554303/034352514000",
        'C'=>"5747170601104050", 'D'=>"00073756513000", 'E'=>"57070050/0343",
        'F'=>"570700/0343", 'G'=>"57471706011040515333", 'H'=>"0700/5750/0353",
        'I'=>"0757/2720/0050", 'J'=>"275751300001", 'K'=>"0700/570350",
        'L'=>"070050", 'M'=>"0007235750", 'N'=>"00075057", 'O'=>"16374756514010010616",
        'P'=>"00073756554403", 'Q'=>"16374756514010010616/3250",
        'R'=>"00073756554403/2350", 'S'=>"574717060514435251401000",
        'T'=>"0757/2720", 'U'=>"070110405157", 'V'=>"071120305157",
        'W'=>"0710254057", 'X'=>"0750/5700", 'Y'=>"072357/2320", 'Z'=>"07570050",
        '0'=>"16374756514010010616/1056", '1'=>"062720/0040",
        '2'=>"06174756554413010050", '3'=>"0757255451401000", '4'=>"070353/4740",
        '5'=>"570704435251401000", '6'=>"4737170601104051534303",
        '7'=>"07572420", '8'=>"1737475655441304050617/134352514010010213",
        '9'=>"0353535657471706051444535650", '/'=>"0057", '-'=>"1343", _=>null
    };
    private static void Floor(Meshes mesh,Material mat,float x0,float x1,float z0,float z1,float y,float repeat) =>
        mesh.Quad(mat,new(x0,y,z1),new(x1,y,z1),new(x1,y,z0),new(x0,y,z0),
            new Rect(x0/repeat,-z1/repeat,(x1-x0)/repeat,(z1-z0)/repeat));

    private static void Canopy(Meshes mesh,Material fabric,Material edge,Vector3 start,Vector3 end,
        Vector3 span,float width,int n,float fold)
    {
        for(int i=0;i<n;i++)
        {
            Vector3 off=span*(float)i/n*width, off2=span*(float)(i+1)/n*width;
            Vector3 peak=Vector3.down*(i%2==0?fold:0), peak2=Vector3.down*((i+1)%2==0?fold:0);
            var a=start+off+peak; var b=end+off+peak; var c=end+off2+peak2; var d=start+off2+peak2;
            const float fabricSpan=.34f;
            var uv=new Rect(0,(float)i/n*width/fabricSpan,(end-start).magnitude/fabricSpan,width/n/fabricSpan);
            mesh.Quad(fabric,a,b,c,d,uv);
            if(!fabric.HasProperty("_Cull") || fabric.GetFloat("_Cull")!=0f) mesh.Quad(fabric,d,c,b,a,uv);
            mesh.Tube(edge,a,d,.018f,7);
            mesh.Tube(edge,b,c,.014f,7);
            if(i%3==0) mesh.Tube(edge,a,b,.018f,7);
        }
    }

    private static void Crates(Meshes mesh,Vector3 p,Material walls,Material rim,int levels)
    {
        for(int i=0;i<levels;i++)
        {
            Vector3 c=p+new Vector3(i*.11f,.19f+i*.382f,i*.035f);
            var q=Quaternion.Euler(0,-13+i*19,0);
            mesh.Block(walls,c,new(.60f,.368f,.47f),q);
            mesh.Block(rim,c+new Vector3(0,.146f,0),new(.64f,.055f,.50f),q);
            mesh.Block(rim,c+new Vector3(0,-.153f,0),new(.64f,.048f,.50f),q);
            var edge=q*Vector3.back*.243f;
            mesh.Block(rim,c+edge+Vector3.up*.015f,new(.19f,.07f,.015f),q);
        }
    }

    private static void AddSolid(Transform parent,string name,Vector3 pos,Vector3 size)
    {
        var t=Child(parent,name);
        t.position=pos;t.gameObject.layer=LayerMask.NameToLayer("Obstacle");
        t.gameObject.AddComponent<BoxCollider>().size=size;
    }

    private static void Spot(Transform parent,string name,Vector3 position,Vector3 aim,Color color,float intensity,float range,float angle)
    {
        var t=Child(parent,name);
        t.SetPositionAndRotation(position,Quaternion.LookRotation(aim-position));
        var light=t.gameObject.AddComponent<Light>();
        light.type=LightType.Spot; light.color=color; light.range=range;
        light.intensity=intensity;light.spotAngle=angle;light.innerSpotAngle=angle*.48f;
        light.shadows=LightShadows.None;
    }

    private static Transform Child(Transform parent,string name)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        return t;
    }

    private sealed class Meshes
    {
        private readonly Dictionary<Material,Part> parts=new();
        public int Count=>parts.Count;
        private Part Get(Material m)=>parts.TryGetValue(m,out var p)?p:parts[m]=new Part();
        public void Quad(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Rect uv)
        {
            var p=Get(m);int i=p.Pos.Count;
            p.Pos.Add(a);p.Pos.Add(b);p.Pos.Add(c);p.Pos.Add(d);
            p.Uv.Add(new(uv.x,uv.y));p.Uv.Add(new(uv.x+uv.width,uv.y));
            p.Uv.Add(new(uv.x+uv.width,uv.y+uv.height));p.Uv.Add(new(uv.x,uv.y+uv.height));
            p.Tris.Add(i);p.Tris.Add(i+1);p.Tris.Add(i+2);p.Tris.Add(i);p.Tris.Add(i+2);p.Tris.Add(i+3);
        }

        public void Block(Material m,Vector3 p,Vector3 size,Quaternion q)
        {
            var x=q*Vector3.right*size.x*.5f;var y=q*Vector3.up*size.y*.5f;var z=q*Vector3.forward*size.z*.5f;
            var r=new Rect(0,0,1,1);
            Quad(m,p-x-y+z,p+x-y+z,p+x+y+z,p-x+y+z,r);
            Quad(m,p+x-y-z,p-x-y-z,p-x+y-z,p+x+y-z,r);
            Quad(m,p+x-y+z,p+x-y-z,p+x+y-z,p+x+y+z,r);
            Quad(m,p-x-y-z,p-x-y+z,p-x+y+z,p-x+y-z,r);
            Quad(m,p-x+y+z,p+x+y+z,p+x+y-z,p-x+y-z,r);
            Quad(m,p-x-y-z,p+x-y-z,p+x-y+z,p-x-y+z,r);
        }

        public void Tube(Material m,Vector3 a,Vector3 b,float r,int sides=8)
        {
            var axis=(b-a).normalized;
            if(axis==Vector3.zero)return;
            var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.95f?Vector3.right:Vector3.up).normalized*r;
            var y=Vector3.Cross(axis,x).normalized*r;
            for(int i=0;i<sides;i++)
            {
                float a0=Mathf.PI*2*i/sides,a1=Mathf.PI*2*(i+1)/sides;
                Vector3 v0=x*Mathf.Cos(a0)+y*Mathf.Sin(a0),v1=x*Mathf.Cos(a1)+y*Mathf.Sin(a1);
                Quad(m,a+v0,a+v1,b+v1,b+v0,new Rect((float)i/sides,0,1f/sides,1));
            }
        }

        public void Sag(Material m,Vector3 a,Vector3 b,float droop,float radius)
        {
            Vector3 from=a;
            for(int i=1;i<=12;i++)
            {
                float t=(float)i/12;Vector3 at=Vector3.Lerp(a,b,t)+Vector3.down*(4*t*(1-t)*droop);
                Tube(m,from,at,radius,6);from=at;
            }
        }

        public void Save(Transform parent,string folder,string band)
        {
            foreach(var pair in parts)
            {
                string name="AT_Street_"+band+"_"+pair.Key.name.Replace(' ','_');
                string path=folder+"/"+name+".asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(mesh==null){mesh=new Mesh(){name=name};AssetDatabase.CreateAsset(mesh,path);}
                mesh.Clear();
                if(pair.Value.Pos.Count>ushort.MaxValue)mesh.indexFormat=IndexFormat.UInt32;
                mesh.SetVertices(pair.Value.Pos);mesh.SetUVs(0,pair.Value.Uv);mesh.SetTriangles(pair.Value.Tris,0);
                mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
                EditorUtility.SetDirty(mesh);
                var t=Child(parent,name);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=pair.Key;
                r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
                r.shadowCastingMode=ShadowCastingMode.Off;r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);
            }
        }

        private sealed class Part
        {
            public readonly List<Vector3> Pos=new();
            public readonly List<Vector2> Uv=new();
            public readonly List<int> Tris=new();
        }
    }
}
