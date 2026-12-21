using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

/// Upper landing and cabin art. The new visible leaf moves with the pre-existing door,
/// and none of these decorative objects modifies the old triggers, NavMesh or colliders.
public static class AtriumNorthCheckpoint
{
    private const string RootLabel="NORTH / ГРУЗОВОЙ ШЛЮЗ И ЛИФТ";
    private const string DoorLabel="NORTH / Moving door face";
    private const string Folder="Assets/_Project/Art/Atrium/NorthCheckpoint";
    private const string Cyber="Assets/_Project/Art/CyberStreet/";
    private const string Identity="Assets/_Project/Art/Atrium/RouteIdentity/";
    private enum M { Petrol, Ocher, Steel, Carbon, Deck, Wall, Copper, Rubber, Amber, Mint, Glass, Pale, Rose, Sign, Maintenance, Tactile, MercuryLens, ServiceLens, WayfindingLens }
    private static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;
    private static Material[] materials;
    private static TMP_FontAsset font;
    private static float gateX, floorY, faceZ;
    // The light and the visible diffuser share this anchor; radii/position are in metres.
    private static Vector3 GateLens => new(gateX+1.46f,6.015f,faceZ-1.42f);
    private static Vector3 WorkLens => new(8.24f,5.010f,25.327f);
    private static Vector3 WayfindingLens(float offset) => new(gateX+offset,6.031f,faceZ-.427f);

    public static Transform Install(Transform scenic)
    {
        if(scenic==null)throw new ArgumentNullException(nameof(scenic));
        var existing=scenic.Find(RootLabel);
        if(existing!=null)return existing;
        var scene=scenic.gameObject.scene;
        if(!scene.IsValid() || !scene.isLoaded)throw new InvalidOperationException("No valid Atrium scene for North.");
        var loaded=scene.GetRootGameObjects();
        var door=loaded.SelectMany(g=>g.GetComponentsInChildren<LevelDoors>(true))
            .SingleOrDefault(t=>Mathf.Abs(t.transform.position.z-26.24f)<.12f && Mathf.Abs(t.transform.position.y-3f)<.14f);
        var lift=loaded.SelectMany(g=>g.GetComponentsInChildren<ElevatorController>(true))
            .SingleOrDefault(t=>Mathf.Abs(t.transform.position.z-27.10f)<.13f && Mathf.Abs(t.transform.position.y-3f)<.16f);
        if(door==null || lift==null) throw new InvalidOperationException("Authored Atrium north lift or moving door is missing.");
        var leaf=door.GetComponentsInChildren<BoxCollider>(true).SingleOrDefault(c=>!c.isTrigger);
        var trigger=lift.GetComponent<BoxCollider>();
        if(leaf==null || trigger==null || !trigger.isTrigger)throw new InvalidOperationException("North door/trigger no longer matches authored layout.");
        Physics.SyncTransforms();
        var gateCollider=leaf.bounds;
        var triggerBounds=trigger.bounds;
        gateX=door.transform.position.x; floorY=door.transform.position.y; faceZ=gateCollider.min.z;
        if(Mathf.Abs(floorY-3f)>.05f || Mathf.Abs(faceZ-26.08f)>.10f || triggerBounds.extents.x<1.6f)
            throw new InvalidOperationException("North visual pass expected deck y3 and doorway at z26.08.");
        if(!AssetDatabase.IsValidFolder(Folder))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Atrium","NorthCheckpoint");
        materials=Palette();
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Resources/Fonts/TechnoDeath UI SDF.asset");
        if(font==null)throw new InvalidOperationException("Missing Atrium display lettering.");

        Transform root=Group(scenic,RootLabel,Vector3.zero);
        Transform moving=null;
        try
        {
            var pieces=new (string,MeshKit)[]{
                ("01 Aperture / fixed rails and panelwork",Aperture()),
                ("02 West / shift control and breathing loop",West()),
                ("03 East / cargo maintenance",East()),
                ("04 Threshold / brushed deck inlays",Threshold())
            };
            if (pieces[0].Item2.AnyWorld(p=>Mathf.Abs(p.x-gateX)<1.90f && p.y<5.91f && p.z>25.37f) ||
                pieces[1].Item2.AnyWorld(p=>p.x>-8.23f || p.z<24.35f) ||
                pieces[2].Item2.AnyWorld(p=>p.x<6.56f || p.z<24.35f))
                throw new InvalidOperationException("Fixed north art crossed its reserved installation envelope.");
            int tris=0;
            foreach(var (name,kit) in pieces)
            {
                Mesh mesh=kit.Finish(name,root.worldToLocalMatrix,out var surfaceSlots);
                tris+=Triangles(mesh);
                Spawn(root,name,Save(mesh,"North_"+name.Substring(0,2)),surfaceSlots);
            }
            if(door.transform.Find(DoorLabel)!=null)throw new InvalidOperationException("North moving face was already attached without its matching root.");
            var leafArt=DoorFace();
            var leafMesh=leafArt.Finish(DoorLabel,door.transform.worldToLocalMatrix,out var leafSlots);
            tris+=Triangles(leafMesh);
            moving=Spawn(door.transform,DoorLabel,Save(leafMesh,"North_DoorMovingSkin"),leafSlots);

            // Seat the front fascia on the projecting lintel; its artwork must not sit inside the steel hood.
            Plate(root,"Transit transfer header",new(gateX,6.51f,faceZ-.352f),2.61f,.84f,M.Sign,"LIFT EXIT",.50f);
            Plate(root,"Cargo maintenance remit",new(8.09f,5.08f,faceZ-.117f),1.60f,.82f,M.Maintenance,"SERVICE",.31f);
            Type(root,"GATE STATUS",new(-2.87f,5.075f,faceZ-.205f),.142f,new(.78f,.87f,.82f));
            Type(root,"CLEAR SECTOR TO UNLOCK",new(0,5.958f,faceZ-.359f),.186f,new(.85f,.88f,.70f));
            Type(root,"ZONE 07",new(2.84f,5.35f,faceZ-.138f),.28f,new(.64f,.87f,.83f));
            Type(root,"STAFF ONLY",new(-8.98f,5.612f,faceZ-.109f),.25f,new(.79f,.84f,.77f));
            // Keep the hanging practical as the main floor source, not a head-on highlight on the leaf.
            Practical(root,"NORTH / shaded threshold pendant",GateLens-Y*.047f,
                new(gateX+.43f,floorY+.022f,faceZ-.87f),new(.61f,.88f,.84f),8.6f,4.50f,57f,33f,true);
            // Approximate the long exit sign's diffuse spill with two splayed, unshadowed pools.
            // Their grazed edges pick up panel seams without the old source reflected at eye height.
            foreach(float offset in new[]{-.78f,.78f})
                Practical(root,offset<0?"NORTH / exit fascia spill left":"NORTH / exit fascia spill right",
                    WayfindingLens(offset)-Y*.047f-Z*.083f,new(gateX+offset*.95f,4.52f,faceZ-.095f),
                    new(.64f,1f,.27f),offset<0?1.56f:1.14f,3.70f,80f,40f,false);
            Practical(root,"NORTH / under-shelf inspection tube",WorkLens-Y*.029f,
                new(8.36f,3.97f,25.15f),new(1f,.62f,.34f),2.65f,2.32f,61f,41f,false);
            View(root,"NORTH / FORECOURT EYE",new(2.82f,4.63f,24.35f),new(-.29f,4.66f,26.18f),68f);
            View(root,"NORTH / CALL AND DOOR",new(-3.38f,4.55f,24.61f),new(-1.72f,4.49f,26.06f),58f);
            View(root,"NORTH / MAINTENANCE BAY",new(5.96f,4.62f,24.22f),new(8.44f,4.20f,25.75f),67f);

            if(root.GetComponentsInChildren<Collider>(true).Length!=0 ||
               moving.GetComponentsInChildren<Collider>(true).Length!=0 ||
               trigger.bounds!=triggerBounds || leaf.bounds!=gateCollider)
                throw new InvalidOperationException("North art changed gameplay collision.");
            Debug.Log($"ATRIUM_NORTH_READY tris={tris} addedColliders=0 clearPortal=3.75m " +
                $"LiftTrigger={triggerBounds.center:F3} frameFace={faceZ:F3} scene={scene.name}");
            return root;
        }
        catch
        {
            if(moving!=null)Object.DestroyImmediate(moving.gameObject);
            Object.DestroyImmediate(root.gameObject);
            throw;
        }
    }

    private static MeshKit Aperture()
    {
        var b=new MeshKit();
        foreach(int sign in new[]{-1,1})
        {
            float x=gateX+sign*2.087f;
            b.Bevel(M.Steel,new(x,4.515f,faceZ-.075f),new(.319f,3.027f,.165f),.037f);
            b.Bevel(M.Carbon,new(x+sign*.202f,4.558f,faceZ-.063f),new(.21f,3.105f,.173f),.039f);
            b.Bevel(M.Ocher,new(x+sign*.399f,4.551f,faceZ-.059f),new(.185f,3.06f,.142f),.035f);
            b.Bevel(M.Petrol,new(x+sign*.572f,4.55f,faceZ-.029f),new(.161f,2.95f,.094f),.028f);
            b.Bevel(M.Carbon,new(x,3.235f,faceZ-.159f),new(.30f,.464f,.147f),.043f);
            b.Bevel(M.Mint,new(x,4.764f,faceZ-.164f),new(.027f,1.34f,.018f),.008f);
            b.Bevel(M.Pale,new(x,5.484f,faceZ-.164f),new(.027f,.109f,.019f),.006f);
            for(int i=0;i<5;i++)
            {
                float y=3.63f+i*.479f;
                b.Bevel(M.Steel,new(x+sign*.143f,y,faceZ-.165f),new(.111f,.184f,.083f),.019f);
                b.Tube(M.Copper,new(x+sign*.187f,y-.109f,faceZ-.209f),new(x+sign*.187f,y+.109f,faceZ-.209f),.024f,16,true);
                Bolt(b,new(x+sign*.096f,y-.045f,faceZ-.209f),.017f);
                Bolt(b,new(x+sign*.096f,y+.046f,faceZ-.209f),.017f);
            }
            Cable(b,M.Rubber,new(x+sign*.587f,5.882f,faceZ-.12f),new(x+sign*.768f,5.724f,faceZ-.23f),
                new(x+sign*.873f,5.717f,faceZ-.198f),new(x+sign*.946f,5.561f,faceZ-.152f),.028f);
            for(int i=0;i<4;i++)
            {
                float y=3.46f+i*.555f;
                b.Bevel(M.Deck,new(x+sign*1.35f,y,faceZ-.017f),new(1.34f,.484f,.04f),.011f);
                b.Bevel(M.Rubber,new(x+sign*1.35f,y+.24f,faceZ-.033f),new(1.36f,.023f,.015f),.006f);
            }
        }
        b.Bevel(M.Carbon,new(gateX,6.31f,faceZ-.078f),new(4.46f,.697f,.246f),.089f);
        b.Bevel(M.Petrol,new(gateX,6.29f,faceZ-.22f),new(4.12f,.572f,.074f),.057f);
        b.Bevel(M.Steel,new(gateX,6.029f,faceZ-.24f),new(4.25f,.082f,.108f),.026f);
        foreach(float offset in new[]{-.78f,.78f})
        {
            Vector3 lens=WayfindingLens(offset);
            b.Bevel(M.Carbon,lens+Y*.018f+Z*.069f,new(1.16f,.072f,.165f),.020f);
            b.Bevel(M.WayfindingLens,lens-Y*.014f,new(1.06f,.020f,.034f),.007f);
            foreach(float fastener in new[]{-.547f,.547f})
                b.Bevel(M.Steel,lens+X*fastener,new(.039f,.040f,.071f),.012f);
        }
        foreach(float x in new[]{-1.81f,-1.62f,1.62f,1.81f}) Bolt(b,new(gateX+x,6.486f,faceZ-.279f),.022f);
        GatePendant(b);
        Call(b,new(-2.97f,4.47f,faceZ-.107f));
        Call(b,new(2.91f,4.46f,faceZ-.104f));
        return b;
    }

    private static void GatePendant(MeshKit b)
    {
        Vector3 p=GateLens; // lens centre, with a supply cord to the actual high ceiling
        Vector3 slab=new(p.x,8.666f,p.z);
        b.Tube(M.Carbon,slab-Y*.079f,slab,.135f,24,true);
        b.Tube(M.Steel,slab-Y*.122f,slab-Y*.067f,.046f,18,true);
        b.Tube(M.Rubber,p+Y*.382f,slab-Y*.107f,.0105f,10,true);
        b.Tube(M.Copper,p+Y*.335f,p+Y*.413f,.033f,16,true);
        b.Tube(M.Carbon,p+Y*.215f,p+Y*.349f,.065f,22,true);
        // Spun enamel hood: folded outer rim, concave inner reflector, exposed opal lens.
        b.Lathe(M.Ocher,p,new[]{(.294f,.028f),(.299f,.043f),(.284f,.058f),
            (.228f,.130f),(.138f,.216f),(.101f,.255f),(.069f,.266f)},42);
        b.Lathe(M.Steel,p,new[]{(.056f,.204f),(.104f,.191f),(.162f,.148f),
            (.245f,.064f),(.292f,.030f)},42);
        b.Torus(M.Carbon,p+Y*.031f,.292f,.008f,Y,40,7);
        b.Lathe(M.MercuryLens,p,new[]{(0f,-.020f),(.043f,-.014f),(.074f,.013f),
            (.082f,.043f),(.079f,.077f),(.053f,.121f),(.040f,.136f)},36);
        b.Tube(M.Steel,p+Y*.125f,p+Y*.203f,.047f,20,true);
        // Sideways slots at the lip show the powered reflector in silhouette at player height.
        for(int i=0;i<5;i++)
        {
            float a=2f*Mathf.PI*i/5;
            Vector3 radial=new(Mathf.Cos(a),0,Mathf.Sin(a));
            b.Tube(M.Carbon,p+radial*.179f+Y*.018f,p+radial*.247f+Y*.066f,.005f,6,true);
        }
        b.Torus(M.Steel,p+Y*.018f,.177f,.005f,Y,32,6);
    }

    private static MeshKit DoorFace()
    {
        var b=new MeshKit();
        float baseY=floorY+.026f, z=faceZ-.026f;
        b.Bevel(M.Petrol,new(gateX,baseY+1.41f,z),new(3.66f,2.78f,.055f),.046f);
        for(int i=0;i<7;i++)
        {
            float y=baseY+.217f+i*.348f;
            float w=i==6?3.47f:3.58f;
            b.Bevel(i==0?M.Deck:i==4?M.Ocher:M.Petrol,new(gateX,y,z-.033f),new(w,.331f,.049f),.031f);
            b.Bevel(M.Steel,new(gateX,y+.136f,z-.066f),new(w-.067f,.034f,.018f),.009f);
        }
        foreach(float x in new[]{-1.68f,1.68f})
        {
            b.Bevel(M.Carbon,new(gateX+x,baseY+1.40f,z-.056f),new(.119f,2.61f,.07f),.021f);
            for(int i=0;i<7;i++) Bolt(b,new(gateX+x,baseY+.39f+i*.303f,z-.103f),.018f);
        }
        b.Bevel(M.Carbon,new(gateX,baseY+1.542f,z-.058f),new(1.33f,.277f,.072f),.045f);
        b.Bevel(M.Glass,new(gateX,baseY+1.552f,z-.106f),new(1.14f,.151f,.038f),.023f);
        for(int i=0;i<12;i++)
            b.Bevel(i<3?M.Amber:M.Steel,new(gateX-.487f+i*.088f,baseY+1.543f,z-.131f),
                new(.052f,.041f,.012f),.007f);
        return b;
    }

    private static void Call(MeshKit b,Vector3 c)
    {
        b.Bevel(M.Carbon,c,new(.529f,.802f,.167f),.07f);
        b.Bevel(M.Steel,c+new Vector3(0,0,-.076f),new(.475f,.692f,.092f),.057f);
        b.Bevel(M.Petrol,c+new Vector3(0,.044f,-.132f),new(.392f,.553f,.064f),.045f);
        b.Bevel(M.Glass,c+new Vector3(0,.172f,-.172f),new(.269f,.141f,.029f),.021f);
        for(int i=0;i<5;i++)
            b.Bevel(i%3==0?M.Amber:M.Mint,c+new Vector3(-.092f+i*.046f,.178f,-.192f),new(.025f,.027f,.009f),.007f);
        b.Torus(M.Steel,c+new Vector3(-.079f,-.075f,-.183f),.057f,.0095f,Z,26,8);
        b.Tube(M.Amber,c+new Vector3(-.079f,-.075f,-.193f),c+new Vector3(-.079f,-.075f,-.204f),.033f,22,true);
        b.Torus(M.Steel,c+new Vector3(.076f,-.075f,-.184f),.053f,.009f,Z,24,7);
        b.Tube(M.Carbon,c+new Vector3(.076f,-.075f,-.183f),c+new Vector3(.076f,-.075f,-.199f),.037f,24,true);
        for(int i=0;i<6;i++)b.Bevel(M.Carbon,c+new Vector3(0,-.169f-i*.013f,-.182f),new(.221f,.006f,.009f),.0025f);
        foreach(int sign in new[]{-1,1})
        {
            Bolt(b,c+new Vector3(sign*.196f,.315f,-.141f),.014f);
            Bolt(b,c+new Vector3(sign*.196f,-.319f,-.141f),.014f);
        }
        Cable(b,M.Rubber,c+new Vector3(0,-.35f,.004f),c+new Vector3(.064f,-.54f,-.043f),
            c+new Vector3(.216f,-.53f,-.058f),c+new Vector3(.227f,-.72f,-.058f),.018f);
        b.Bevel(M.Carbon,c+new Vector3(.23f,-.83f,-.03f),new(.10f,.356f,.082f),.017f);
    }

    private static MeshKit West()
    {
        var b=new MeshKit();
        var c=new Vector3(-9.16f,3f,25.53f);
        b.Bevel(M.Petrol,c+Y*.647f,new(1.56f,1.274f,.875f),.056f);
        b.Bevel(M.Steel,c+Y*1.32f,new(1.65f,.091f,.95f),.029f);
        b.Bevel(M.Carbon,c+new Vector3(0,.09f,-.118f),new(1.61f,.192f,.85f),.043f);
        for(int i=0;i<7;i++)
            b.Bevel(M.Deck,c+new Vector3(-.442f,.345f+i*.108f,-.443f),new(.521f,.068f,.047f),.018f);
        b.Bevel(M.Ocher,c+new Vector3(.37f,.742f,-.461f),new(.52f,.799f,.059f),.033f);
        b.Bevel(M.Carbon,c+new Vector3(.42f,.854f,-.514f),new(.46f,.204f,.057f),.026f);
        for(int i=0;i<3;i++)
            b.Bevel(i==0?M.Amber:M.Mint,c+new Vector3(.29f+i*.14f,.874f,-.552f),new(.049f,.035f,.023f),.008f);
        b.Bevel(M.Carbon,c+new Vector3(-.411f,1.482f,-.035f),new(.341f,.248f,.349f),.052f);
        b.Bevel(M.Glass,c+new Vector3(-.411f,1.514f,-.221f),new(.279f,.154f,.038f),.025f);
        for(int i=0;i<8;i++)
            b.Bevel(M.Mint,c+new Vector3(-.531f+i*.028f,1.511f+.026f*Mathf.Sin(i*.73f),-.245f),
                new(.017f,.012f,.008f),.004f);
        Crate(b,c+new Vector3(.356f,1.372f,-.082f),new(.46f,.37f,.41f),8,M.Deck,true);
        Spool(b,c+new Vector3(.36f,1.482f,-.083f),.138f,.245f);
        Bottle(b,c+new Vector3(.11f,1.37f,-.301f),.044f,.19f,M.Rose);
        Cable(b,M.Rubber,c+new Vector3(-.471f,1.404f,.127f),c+new Vector3(-.561f,1.42f,-.4f),
            c+new Vector3(-.691f,1.21f,-.537f),c+new Vector3(-.69f,.982f,-.478f),.016f);
        b.Tube(M.Copper,new(-9.91f,3.289f,25.935f),new(-9.91f,5.696f,25.935f),.093f,26,true);
        b.Tube(M.Steel,new(-9.91f,5.696f,25.935f),new(-9.32f,5.696f,25.935f),.093f,26,true);
        for(int i=0;i<6;i++)b.Tube(M.Ocher,new(-9.91f,3.52f+i*.347f,25.935f),new(-9.91f,3.556f+i*.347f,25.935f),.11f,20,true);
        return b;
    }

    private static MeshKit East()
    {
        var b=new MeshKit();
        var c=new Vector3(8.505f,3f,25.53f);
        for(float x=c.x-.95f;x<=c.x+.951f;x+=1.9f)
        {
            b.Bevel(M.Steel,new(x,4.12f,25.81f),new(.083f,2.22f,.093f),.023f);
            b.Bevel(M.Petrol,new(x,4.12f,25.11f),new(.094f,2.22f,.103f),.024f);
            b.Tube(M.Steel,new(x,3.43f,25.11f),new(x,4.38f,25.82f),.034f,12,true);
            b.Tube(M.Steel,new(x,4.38f,25.11f),new(x,4.91f,25.82f),.025f,12,true);
        }
        foreach(float y in new[]{3.21f,3.91f,4.65f,5.21f})
        {
            b.Bevel(M.Deck,new(8.51f,y,25.485f),new(1.985f,.068f,.75f),.026f);
            b.Bevel(M.Ocher,new(8.51f,y-.055f,25.092f),new(1.977f,.091f,.058f),.018f);
        }
        Crate(b,new(8.05f,3.25f,25.50f),new(.77f,.513f,.615f),-7,M.Petrol,false);
        Crate(b,new(8.899f,3.245f,25.51f),new(.591f,.42f,.537f),5,M.Ocher,false);
        Crate(b,new(8.035f,3.947f,25.46f),new(.682f,.526f,.61f),8,M.Ocher,true);
        Crate(b,new(8.925f,3.952f,25.49f),new(.771f,.466f,.633f),-3,M.Petrol,true);
        Spool(b,new(8.907f,4.007f,25.492f),.21f,.31f);
        for(int i=0;i<3;i++) Bottle(b,new(7.86f+i*.19f,3.995f,25.401f+i*.061f),.081f,.296f+i*.067f,i==0?M.Steel:M.Petrol);
        b.Torus(M.Steel,new(8.164f,4.685f,25.43f),.178f,.031f,X,26,9);
        b.Torus(M.Carbon,new(8.185f,4.685f,25.43f),.163f,.021f,X,22,10);
        Cable(b,M.Rubber,new(8.209f,4.701f,25.419f),new(8.579f,4.76f,25.29f),new(8.65f,4.408f,25.263f),new(8.904f,4.373f,25.47f),.018f);
        b.Bevel(M.Steel,new(9.03f,4.866f,25.55f),new(.414f,.345f,.38f),.066f);
        b.Bevel(M.Carbon,new(9.03f,4.911f,25.339f),new(.34f,.16f,.059f),.031f);
        for(int i=0;i<3;i++)b.Bevel(i==0?M.Amber:M.Mint,new(8.916f+i*.115f,4.91f,25.306f),new(.042f,.048f,.028f),.01f);
        b.Bevel(M.Carbon,new(8.24f,5.098f,25.332f),new(1.11f,.144f,.249f),.052f);
        b.Bevel(M.ServiceLens,WorkLens,new(.94f,.027f,.158f),.011f);
        foreach(float dx in new[]{-.494f,.494f})
            b.Bevel(M.Carbon,WorkLens+X*dx,new(.052f,.038f,.173f),.012f);

        // Sheltered hand trolley with real bearings, rubber rims and an offset crate.
        var q = new Vector3(6.96f,3.145f,25.005f);
        for(float s=-1;s<=1;s+=2)
        {
            b.Tube(M.Steel,q+new Vector3(s*.23f,0,-.34f),q+new Vector3(s*.23f,0,.33f),.038f,12,true);
            b.Tube(M.Ocher,q+new Vector3(s*.22f,.159f,.22f),q+new Vector3(s*.25f,1.045f,.35f),.034f,15,true);
            foreach(float z in new[]{-.29f,.30f})
            {
                Vector3 p=q+new Vector3(s*.259f,-.037f,z);
                b.Tube(M.Rubber,p-X*.027f,p+X*.027f,.096f,22,true);
                b.Torus(M.Steel,p+X*.026f,.050f,.015f,X,23,9);
                b.Tube(M.Ocher,p-X*.037f,p+X*.041f,.031f,16,true);
            }
        }
        b.Tube(M.Rubber,q+new Vector3(-.25f,1.051f,.35f),q+new Vector3(.25f,1.051f,.35f),.051f,20,true);
        b.Bevel(M.Deck,q+new Vector3(0,.062f,0),new(.502f,.087f,.76f),.052f);
        Crate(b,q+new Vector3(0,.109f,-.08f),new(.447f,.363f,.468f),-10,M.Petrol,false);
        b.Tube(M.Copper,new(9.842f,3.24f,25.89f),new(9.842f,6.10f,25.89f),.057f,21,true);
        b.Tube(M.Rubber,new(9.716f,3.34f,25.79f),new(9.716f,6.17f,25.79f),.043f,19,true);
        for(int i=0;i<6;i++)
            b.Bevel(M.Ocher,new(9.768f,3.552f+i*.402f,25.843f),new(.285f,.06f,.216f),.016f);
        return b;
    }

    private static MeshKit Threshold()
    {
        var b=new MeshKit();
        float y=floorY+.008f;
        b.Quad(M.Tactile,new(gateX-1.68f,y,25.50f),new(gateX-1.68f,y,25.82f),
            new(gateX+1.68f,y,25.82f),new(gateX+1.68f,y,25.50f),new(0,0),new(0,.25f),new(3.2f,.25f),new(3.2f,0));
        b.Quad(M.Deck,new(-1.75f,y,26.115f),new(-1.75f,y,26.592f),new(1.75f,y,26.592f),new(1.75f,y,26.115f),
            new(0,0),new(0,.30f),new(2.0f,.30f),new(2.0f,0));
        for(int i=0;i<14;i++)
        {
            float x=gateX-1.59f+i*.245f;
            b.Bevel(M.Steel,new(x,y+.008f,26.265f),new(.039f,.013f,.234f),.005f);
        }
        foreach(float x in new[]{-1.26f,1.26f})
        {
            b.Quad(M.Mint,new(x-.051f,y,24.58f),new(x-.051f,y,25.034f),new(x+.051f,y,25.034f),new(x+.051f,y,24.58f));
            b.Tri(M.Mint,new(x-.142f,y,24.991f),new(x,y,25.187f),new(x+.142f,y,24.991f));
        }
        return b;
    }

    private static void Crate(MeshKit b,Vector3 center,Vector3 size,float yaw,M m,bool open)
    {
        var q=Quaternion.Euler(0,yaw,0);
        Vector3 P(float x,float y,float z)=>center+q*new Vector3(x,y,z);
        float a=size.x*.5f,c=size.z*.5f,h=size.y;
        b.Bevel(m,P(0,.035f,0),new(size.x,.069f,size.z),.018f,yaw);
        foreach(int s in new[]{-1,1})
        {
            b.Bevel(m,P(s*(a-.026f),h*.51f,0),new(.055f,h*.89f,size.z-.032f),.014f,yaw);
            b.Bevel(m,P(0,h*.51f,s*(c-.024f)),new(size.x-.082f,h*.89f,.055f),.014f,yaw);
            foreach(int n in new[]{-1,1})
            {
                b.Bevel(M.Steel,P(s*(a-.024f),h*.51f,n*(c-.022f)),new(.061f,h-.009f,.064f),.014f,yaw);
                b.Tube(M.Carbon,P(s*(a-.041f),-.001f,n*(c-.039f)),P(s*(a-.041f),.047f,n*(c-.039f)),.042f,13,true);
            }
        }
        if(!open)b.Bevel(m,P(0,h,0),new(size.x*1.033f,.052f,size.z*1.042f),.026f,yaw);
        b.Bevel(M.Carbon,P(0,h*.632f,-c-.016f),new(size.x*.492f,.093f,.028f),.015f,yaw);
        b.Bevel(M.Pale,P(-a*.28f,h*.62f,-c-.035f),new(size.x*.204f,.051f,.009f),.007f,yaw);
        for(int i=0;i<3;i++)b.Bevel(M.Carbon,P(-a*.355f+i*.024f,h*.62f,-c-.042f),new(.008f,.025f,.006f),.002f,yaw);
    }
    private static void Spool(MeshKit b,Vector3 p,float radius,float height)
    {
        b.Tube(M.Ocher,p,p+Y*.028f,radius,26,true);
        b.Tube(M.Carbon,p+Y*.029f,p+Y*(height-.028f),radius*.716f,27,true);
        for(int i=0;i<12;i++) b.Torus(M.Rubber,p+Y*(.035f+i*(height-.066f)/11),radius*.753f,.011f,Y,23,6);
        b.Tube(M.Deck,p+Y*(height-.029f),p+Y*height,radius,26,true);
        b.Tube(M.Steel,p+Y*(height-.010f),p+Y*(height+.014f),radius*.248f,20,true);
    }
    private static void Bottle(MeshKit b,Vector3 p,float r,float h,M m)
    {
        b.Lathe(m,p,new[]{(0f,0f),(r*.65f,0f),(r*.93f,h*.016f),(r,h*.047f),(r,h*.72f),
            (r*.975f,h*.751f),(r*.812f,h*.799f),(r*.57f,h*.847f),(r*.445f,h*.882f),(r*.445f,h*.951f)},42);
        b.Lathe(M.Carbon,p,new[]{(r*.495f,h*.918f),(r*.52f,h*.949f),(r*.48f,h*.994f),(0f,h)},36);
        b.Torus(M.Steel,p+Y*(h*.103f),r*.996f,.007f,Y,36,7);
        b.Torus(M.Steel,p+Y*(h*.743f),r*.98f,.007f,Y,36,7);
        b.Lathe(M.Pale,p,new[]{(r*1.006f,h*.36f),(r*1.008f,h*.586f)},38);
    }
    private static void Cable(MeshKit b,M m,Vector3 a,Vector3 c1,Vector3 c2,Vector3 d,float r)
    {
        Vector3 prev=a;
        for(int i=1;i<=16;i++)
        {
            float t=i/16f,u=1-t;
            Vector3 next=a*u*u*u+3*c1*u*u*t+3*c2*u*t*t+d*t*t*t;
            b.Tube(m,prev,next,r,8,false);
            prev=next;
        }
    }
    private static void Bolt(MeshKit b,Vector3 p,float r)
    {
        b.Tube(M.Steel,p,p-Z*.018f,r,12,true);
        b.Bevel(M.Carbon,p-Z*.021f,new(r*1.26f,r*.28f,.006f),.002f);
    }

    private static Material[] Palette()
    {
        return new[]{
            Existing(Cyber+"CS_SteelPetrol.mat", "Enamel",new(.28f,.38f,.37f),.43f,.45f),
            Existing(Cyber+"CS_SteelOcher.mat","Ocher primer",new(.48f,.33f,.13f),.47f,.47f),
            Existing("Assets/_Project/Art/Atrium/AT_Alloy.mat","Welded stainless",new(.49f,.52f,.51f),.66f,.45f),
            Finish("Magnetite paint",new(.063f,.079f,.084f),.34f,.37f),
            Existing(Cyber+"CS_PatchDeck.mat","Chequered steel",new(.33f,.36f,.35f),.62f,.46f),
            Existing(Cyber+"CS_GlossGrime.mat","Casting",new(.32f,.34f,.33f),.1f,.43f),
            Finish("Heat patina",new(.52f,.27f,.14f),.68f,.44f),
            Finish("Used insulation",new(.092f,.105f,.098f),.05f,.31f),
            Finish("Amber lamp diffuser",new(.55f,.29f,.087f),.15f,.64f,new(.72f,.33f,.041f)),
            Finish("Mint station lamp",new(.103f,.28f,.23f),.14f,.51f,new(.20f,.75f,.56f)),
            Finish("Smoked control glass",new(.062f,.129f,.115f),.4f,.76f),
            Finish("Transfer lacquer",new(.72f,.66f,.51f),.08f,.48f),
            Finish("Red oxide access carrier",new(.45f,.13f,.106f),.31f,.39f),
            Existing(Identity+"ATX_Lift.mat","Lift enamel plate",new(.079f,.12f,.10f),.27f,.45f),
            Existing(Identity+"ATX_Maintenance.mat","Shift enamel plate",new(.105f,.15f,.14f),.25f,.45f),
            Existing(Identity+"ATX_TactileHazard.mat","Tactile nosing",new(.44f,.24f,.081f),.07f,.53f),
            Phosphor("Pendant opal lens",new(.74f,1.48f,1.20f)),
            Phosphor("Shelf task phosphor",new(3.2f,1.76f,.65f)),
            Phosphor("Exit fascia lime phosphor",new(1.04f,2.1f,.25f))
        };
    }
    private static Material Phosphor(string name,Color hdr)
    {
        string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        var shader=Shader.Find("Universal Render Pipeline/Unlit");
        if(shader==null)throw new InvalidOperationException("Missing North luminaire shader.");
        if(m==null){m=new Material(shader){name=name};AssetDatabase.CreateAsset(m,path);}
        m.shader=shader;m.SetColor("_BaseColor",hdr);EditorUtility.SetDirty(m);
        return m;
    }
    private static Material Existing(string path,string name,Color c,float metal,float smooth)
    {return AssetDatabase.LoadAssetAtPath<Material>(path) ?? Finish(name,c,metal,smooth);}
    private static Material Finish(string name,Color c,float metal,float smooth,Color emission=default)
    {
        string path=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m!=null)return m;
        var lit=Shader.Find("Universal Render Pipeline/Lit");
        if(lit==null)throw new InvalidOperationException("North requires URP Lit.");
        m=new Material(lit){name=name,color=c};
        m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
        if(emission!=default){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission);}
        AssetDatabase.CreateAsset(m,path);
        return m;
    }

    private static void Plate(Transform root,string label,Vector3 p,float w,float h,M slot,string fallback,float labelSize)
    {
        var b=new MeshKit();
        b.Bevel(M.Carbon,p+Z*.038f,new(w+.135f,h+.116f,.099f),.052f);
        b.Bevel(M.Steel,p+Z*.007f,new(w+.026f,h+.018f,.062f),.04f);
        float depth=p.z-.033f;
        b.Quad(slot,new(p.x+w*.5f,p.y-h*.5f,depth),new(p.x-w*.5f,p.y-h*.5f,depth),
            new(p.x-w*.5f,p.y+h*.5f,depth),new(p.x+w*.5f,p.y+h*.5f,depth),Vector2.right,Vector2.zero,Vector2.up,Vector2.one);
        foreach(float x in new[]{-w*.478f,w*.478f})
            foreach(float y in new[]{-h*.43f,h*.43f}) Bolt(b,p+new Vector3(x,y,-.040f),.020f);
        Spawn(root,label,Save(b.Finish(label,root.worldToLocalMatrix,out var slots),label.Replace(" ","_")),slots);
        if(!AssetDatabase.GetAssetPath(materials[(int)slot]).StartsWith(Identity,StringComparison.Ordinal))
            Type(root,fallback,p-Z*.043f,labelSize,new(.82f,.86f,.76f));
    }

    private static void Type(Transform root,string value,Vector3 p,float size,Color color)
    {
        var t=Group(root,value,root.InverseTransformPoint(p));
        var m=t.gameObject.AddComponent<TextMeshPro>();
        if(font!=null){m.font=font;m.fontSharedMaterial=font.material;}
        m.characterSpacing=3.0f;m.text=value.ToUpperInvariant();m.fontSize=size*4f;m.color=color;m.alignment=TextAlignmentOptions.Center;
        m.rectTransform.sizeDelta=new(5.0f,.70f);m.textWrappingMode=TextWrappingModes.NoWrap;
    }

    private static void Practical(Transform root,string label,Vector3 p,Vector3 target,Color color,float power,float range,float outer,float inner,bool casts)
    {
        var t=Group(root,label,root.InverseTransformPoint(p));t.rotation=Quaternion.LookRotation(target-p);
        var l=t.gameObject.AddComponent<Light>();
        l.type=LightType.Spot;l.color=color;l.intensity=power;l.range=range;l.spotAngle=outer;
        l.innerSpotAngle=inner;l.shadows=casts?LightShadows.Hard:LightShadows.None;
        l.shadowBias=.035f;l.shadowNormalBias=.10f;l.shadowNearPlane=.085f;l.shadowStrength=.91f;
        l.renderMode=LightRenderMode.Auto;
    }
    private static void View(Transform r,string label,Vector3 p,Vector3 target,float fov)
    {
        var t=Group(r,label,r.InverseTransformPoint(p));t.rotation=Quaternion.LookRotation(target-p);
        var c=t.gameObject.AddComponent<Camera>();c.enabled=false;c.fieldOfView=fov;c.nearClipPlane=.057f;
    }
    private static Transform Spawn(Transform host,string name,Mesh mesh,int[] sub)
    {
        var t=Group(host,name,Vector3.zero);
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterials=sub.Select(s=>materials[s]).ToArray();
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=true;
        return t;
    }
    private static Transform Group(Transform root,string label,Vector3 p)
    {var t=new GameObject(label).transform;t.SetParent(root,false);t.localPosition=p;return t;}
    private static Mesh Save(Mesh fresh,string name)
    {
        string path=Folder+"/"+name+".asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old==null){AssetDatabase.CreateAsset(fresh,path);return fresh;}
        EditorUtility.CopySerialized(fresh,old);EditorUtility.SetDirty(old);Object.DestroyImmediate(fresh);return old;
    }
    private static int Triangles(Mesh mesh) =>
        Enumerable.Range(0,mesh.subMeshCount).Sum(i=>(int)mesh.GetIndexCount(i))/3;

    private sealed class MeshKit
    {
        readonly List<Vector3> pos=new(),normal=new();
        readonly List<Vector2> uv=new();
        readonly SortedDictionary<int,List<int>> sub=new();
        List<int> Id(M m) {int i=(int)m;if(!sub.TryGetValue(i,out var l))sub[i]=l=new();return l;}
        void V(Vector3 p,Vector3 n,Vector2 t){pos.Add(p);normal.Add(n);uv.Add(t);}
        public void Tri(M m,Vector3 a,Vector3 b,Vector3 c)
        {
            int i=pos.Count;Vector3 n=Vector3.Cross(b-a,c-a).normalized;
            V(a,n,Vector2.zero);V(b,n,Vector2.up);V(c,n,Vector2.right);var t=Id(m);t.Add(i);t.Add(i+1);t.Add(i+2);
        }
        public void Quad(M m,Vector3 a,Vector3 b,Vector3 c,Vector3 d) =>
            Quad(m,a,b,c,d,Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
        public void Quad(M m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ud)
        {
            var n=Vector3.Cross(b-a,c-a).normalized;
            if(n.sqrMagnitude<.1f)return;
            int i=pos.Count;V(a,n,ua);V(b,n,ub);V(c,n,uc);V(d,n,ud);
            var t=Id(m);t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);
        }
        public void Bevel(M m,Vector3 p,Vector3 size,float radius,float yaw=0)
        {
            Quaternion q=Quaternion.Euler(0,yaw,0);
            Vector3 half=size*.5f;
            radius=Mathf.Min(radius,Mathf.Min(half.x,half.y,half.z)*.65f);
            Vector3 core=half-Vector3.one*radius;
            void Face(Vector3 n,Vector3 u,Vector3 w,float h,float a,float b)
            {
                float[] xs={-a,-a+radius*.42f,-a+radius,a-radius,a-radius*.42f,a};
                float[] ys={-b,-b+radius*.42f,-b+radius,b-radius,b-radius*.42f,b};
                int first=pos.Count;
                for(int y=0;y<6;y++)for(int x=0;x<6;x++)
                {
                    var raw=n*h+u*xs[x]+w*ys[y];
                    var p0=new Vector3(Mathf.Clamp(raw.x,-core.x,core.x),Mathf.Clamp(raw.y,-core.y,core.y),Mathf.Clamp(raw.z,-core.z,core.z));
                    var v=(raw-p0).normalized;
                    V(p+q*(p0+v*radius),q*v,new((xs[x]+a)/(2*a),(ys[y]+b)/(2*b)));
                }
                var f=Id(m);
                for(int y=0;y<5;y++)for(int x=0;x<5;x++)
                {int i=first+y*6+x;f.Add(i);f.Add(i+1);f.Add(i+7);f.Add(i);f.Add(i+7);f.Add(i+6);}
            }
            Face(Z,X,Y,half.z,half.x,half.y);Face(-Z,-X,Y,half.z,half.x,half.y);
            Face(X,-Z,Y,half.x,half.z,half.y);Face(-X,Z,Y,half.x,half.z,half.y);
            Face(Y,X,-Z,half.y,half.x,half.z);Face(-Y,X,Z,half.y,half.x,half.z);
        }

        public void Tube(M m,Vector3 a,Vector3 b,float r,int sides,bool caps)
        {
            var axis=(b-a).normalized;
            if(axis==Vector3.zero)return;
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.94f?Z:Y).normalized;
            Vector3 w=Vector3.Cross(axis,u);
            int i0=pos.Count,stride=sides+1;
            for(int j=0;j<2;j++)for(int i=0;i<=sides;i++)
            {
                float t=2f*Mathf.PI*i/sides;
                Vector3 d=u*Mathf.Cos(t)+w*Mathf.Sin(t);
                V((j==0?a:b)+d*r,d,new(i/(float)sides,j*(b-a).magnitude));
            }
            var sub=Id(m);
            for(int i=0;i<sides;i++)
            {
                int k=i0+i,l=k+stride;sub.Add(k);sub.Add(k+1);sub.Add(l+1);sub.Add(k);sub.Add(l+1);sub.Add(l);
            }
            if(!caps)return;
            for(int i=0;i<sides;i++)
            {
                int k=i0+i,l=k+stride;
                Tri(m,a,pos[k+1],pos[k]);Tri(m,b,pos[l],pos[l+1]);
            }
        }

        public void Torus(M m,Vector3 p,float major,float minor,Vector3 axis,int rings,int sides)
        {
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.94f?Z:Y).normalized,w=Vector3.Cross(axis,u);
            int first=pos.Count,stride=sides+1;
            for(int i=0;i<=rings;i++)
            {
                float a=i*2*Mathf.PI/rings;Vector3 r=u*Mathf.Cos(a)+w*Mathf.Sin(a);
                for(int j=0;j<=sides;j++)
                {
                    float q=j*2*Mathf.PI/sides;
                    var n=r*Mathf.Cos(q)+axis*Mathf.Sin(q);
                    V(p+r*major+n*minor,n,new(i/(float)rings,j/(float)sides));
                }
            }
            var f=Id(m);
            for(int i=0;i<rings;i++)for(int j=0;j<sides;j++)
            {int k=first+i*stride+j,l=k+stride;f.Add(k);f.Add(l);f.Add(l+1);f.Add(k);f.Add(l+1);f.Add(k+1);}
        }

        public void Lathe(M m,Vector3 p,(float r,float h)[] profile,int radial)
        {
            int first=pos.Count,stride=radial+1;
            for(int k=0;k<profile.Length;k++)
            {
                var a=profile[Mathf.Max(k-1,0)];var b=profile[Mathf.Min(k+1,profile.Length-1)];
                var n=new Vector2(b.h-a.h,a.r-b.r).normalized;
                for(int j=0;j<=radial;j++)
                {
                    float t=j*2*Mathf.PI/radial;
                    var r=new Vector3(Mathf.Cos(t),0,Mathf.Sin(t));
                    V(p+r*profile[k].r+Y*profile[k].h,r*n.x+Y*n.y,new(j/(float)radial,k/(float)(profile.Length-1)));
                }
            }
            var f=Id(m);
            for(int i=0;i<profile.Length-1;i++)for(int j=0;j<radial;j++)
            {int k=first+i*stride+j,l=k+stride;f.Add(k);f.Add(l);f.Add(l+1);f.Add(k);f.Add(l+1);f.Add(k+1);}
        }

        public bool AnyWorld(System.Predicate<Vector3> condition)=>pos.Exists(condition);

        public Mesh Finish(string name,Matrix4x4 local,out int[] ids)
        {
            var m=new Mesh{name=name,indexFormat=pos.Count>65500?IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(pos.Select(p=>local.MultiplyPoint3x4(p)).ToList());
            m.SetNormals(normal.Select(n=>local.MultiplyVector(n).normalized).ToList());
            m.SetUVs(0,uv);ids=sub.Keys.ToArray();m.subMeshCount=ids.Length;
            for(int i=0;i<ids.Length;i++)m.SetTriangles(sub[ids[i]],i,false);
            m.RecalculateTangents();m.RecalculateBounds();return m;
        }
    }
}
