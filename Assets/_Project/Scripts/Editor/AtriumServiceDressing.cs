using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

/// Six hand-dressed Art stations snapped to named alley points. No collider, per-stall culling,
/// shared scan materials; the builder, not this kit, controls where the player walks.
public static class AtriumServiceDressing
{
    private const string Shared="Assets/_Project/Art/CyberStreet/";
    private const string Folder="Assets/_Project/Art/Atrium/MarketDressing";
    private const string RootName="ALLEY / DENSE SERVICE DETAIL";
    private const string AlleyName="ALLEY / НИЖНИЙ ТОРГОВЫЙ ПРОУЛОК";
    private const string ScenePath="Assets/_Project/Scenes/Atrium.unity";
    private const string CookwarePath="Assets/_Project/Art/Atrium/AtriumFoodCookware.fbx";
    private const string CookwareName="ALLEY / AUTHORED COOKWARE";
    private const string CupsName="ALLEY / TAKEAWAY CUP NEST";
    private static readonly Vector3 CounterFromSocket=new(.89f,1.1055f,.22f);
    private static readonly Vector2 CounterSize=new(.67f,2.27f);
    private enum M { Petrol, Ocher, Deck, Fabric, Steel, Carbon, Wire, Porcelain, Amber, Red, Mint, Food, Green, Paper, DarkGlass, Hot }
    private static readonly string[] SocketNames = {
        "ALLEY / FOOD COUNTER","ALLEY / RETAIL STOOLS","ALLEY / SERVICE CRATES",
        "ALLEY / VENT STACK","ALLEY / CLINIC PROPS","ALLEY / EAST CLUTTER"};
    private static Material[] mats;
    private static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;

    public static Transform Install(Transform marketRoot)
    {
        if(marketRoot==null)throw new ArgumentNullException(nameof(marketRoot));
        var existing = marketRoot.Find(RootName);
        if(existing!=null)
        {
            if(existing.Find(CookwareName)==null) ReplaceCookware(marketRoot,existing);
            return existing;
        }
        var sockets=SocketNames.Select(n => marketRoot.GetComponentsInChildren<Transform>(true)
            .SingleOrDefault(t=>t.name==n)).ToArray();
        if(sockets.Any(s=>s==null))
            throw new InvalidOperationException("Alley dressing missing sockets: "+
                string.Join(", ",SocketNames.Where((_,i)=>sockets[i]==null)));
        if(!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/_Project/Art/Atrium","MarketDressing");
        mats=Palette();
        var masses=new (string,Kit)[]{
            ("01 FOOD / hot counter",FoodSupport()),("02 FOOD / stools and deliveries",Seating()),
            ("03 SERVICE / parts deliveries",Crates()),("04 SERVICE / stacked condensing loop",Condensers()),
            ("05 CLINIC / cold supplies",Clinic()),("06 EAST / resident salvage",Salvage())
        };
        var root=Group(marketRoot,RootName,Vector3.zero);
        try
        {
            int tris=0;
            for(int i=0;i<masses.Length;i++)
            {
                var (name,kit)=masses[i];
                var slot=Group(root,name,Vector3.zero);
                slot.SetPositionAndRotation(sockets[i].position,sockets[i].rotation);
                // The socket names locate each bay; land the stock on the real countertop slab
                // (Food centre x=-2.14 top=1.1055, Clinic centre x=2.64 top=1.0545).
                if (i==0)
                {
                    slot.position += sockets[i].TransformVector(new Vector3(.89f,.015f,0f));
                    slot.localScale = new Vector3(.65f,1f,1f);
                }
                else if (i==1)
                {
                    slot.position += sockets[i].TransformVector(new Vector3(.58f,0f,.59f));
                    slot.localScale = new Vector3(.84f,1f,.88f);
                }
                else if (i==4)
                {
                    slot.position += sockets[i].TransformVector(new Vector3(-1.13f,.1105f,-.21f));
                    slot.localScale = new Vector3(.81f,1f,1f);
                }
                var mesh=kit.Build(name,out var materialIDs);
                EnforceWalkway(mesh.bounds,slot);
                tris+=Enumerable.Range(0,mesh.subMeshCount).Sum(n=>(int)mesh.GetIndexCount(n))/3;
                string path=Folder+(i==0?"/Station1_SupportOnly.asset":"/Station"+(i+1)+".asset");
                var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(old!=null)
                {
                    EditorUtility.CopySerialized(mesh,old);
                    Object.DestroyImmediate(mesh);
                    mesh=old;
                    EditorUtility.SetDirty(mesh);
                }
                else AssetDatabase.CreateAsset(mesh,path);
                slot.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
                var r=slot.gameObject.AddComponent<MeshRenderer>();
                r.sharedMaterials=materialIDs.Select(id=>mats[id]).ToArray();
                r.shadowCastingMode=ShadowCastingMode.Off;
                r.receiveShadows=true;
            }
            PlaceCookware(sockets[0],root);
            PlaceCupNest(sockets[0],root);
            View(root,"ALLEY / FOOD DETAIL CAMERA",new(-.62f,1.59f,9.52f),new(-2.13f,1.22f,10.64f),65f);
            View(root,"ALLEY / SERVICE DETAIL CAMERA",new(-.41f,1.65f,13.07f),new(-2.88f,1.17f,15.10f),70f);
            Debug.Log($"ATRIUM_SERVICE_DRESS_READY stations={masses.Length} triangles={tris} colliderCount={root.GetComponentsInChildren<Collider>().Length}");
            return root;
        }
        catch
        {
            Object.DestroyImmediate(root.gameObject);
            throw;
        }
    }

    private static void EnforceWalkway(Bounds b,Transform slot)
    {
        var world=new Bounds(slot.TransformPoint(b.center),Vector3.zero);
        for(int x=-1;x<=1;x+=2)for(int y=-1;y<=1;y+=2)for(int z=-1;z<=1;z+=2)
            world.Encapsulate(slot.TransformPoint(b.center+Vector3.Scale(b.extents,new Vector3(x,y,z))));
        bool cross(float x0,float x1,float z0,float z1) =>
            world.min.x<x1 && world.max.x>x0 && world.min.z<z1 && world.max.z>z0 && world.min.y<2.13f;
        if(cross(-1.60f,1.4f,9.4f,13.65f) || cross(-.9f,5.45f,13.65f,15.0f))
            throw new InvalidOperationException("Alley station crosses clear player lane: "+slot.name+" "+world);
    }

    [MenuItem("Tools/TechnoDeath/Replace Atrium Cookware")]
    public static void ApplyCookware()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Cookware authoring must be run outside play mode.");
        var previous=SceneManager.GetActiveScene();
        var scene=SceneManager.GetSceneByPath(ScenePath);
        bool opened=!scene.isLoaded;
        if(opened) scene=EditorSceneManager.OpenScene(ScenePath,OpenSceneMode.Additive);
        else if(scene.isDirty)throw new InvalidOperationException("Save your own Atrium edits before replacing cookware.");
        try
        {
            SceneManager.SetActiveScene(scene);
            var market=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true))
                .SingleOrDefault(t=>t.name==AlleyName);
            var dressing=market!=null?market.Find(RootName):null;
            if(dressing==null)throw new InvalidOperationException("Atrium alley dressing must exist before cookware replacement.");
            ReplaceCookware(market,dressing);
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new InvalidOperationException("Could not save cookware replacement.");
            AssetDatabase.SaveAssets();
        }
        finally
        {
            if(opened && scene.IsValid())EditorSceneManager.CloseScene(scene,true);
            if(previous.IsValid() && previous.isLoaded)SceneManager.SetActiveScene(previous);
        }
    }

    private static void ReplaceCookware(Transform market,Transform root)
    {
        var socket=market.Find(SocketNames[0]);
        if(socket==null)throw new InvalidOperationException("Food counter socket is missing.");
        var old=root.Find("01 FOOD / hot counter");
        var filter=old!=null?old.GetComponent<MeshFilter>():null;
        var renderer=old!=null?old.GetComponent<MeshRenderer>():null;
        if(filter==null || renderer==null)throw new InvalidOperationException("Old cookware mesh was not found.");
        if(root.Find(CookwareName)!=null && filter.sharedMesh!=null &&
            AssetDatabase.GetAssetPath(filter.sharedMesh).EndsWith("Station1_SupportOnly.asset",StringComparison.Ordinal))
        {
            mats=Palette();
            PlaceCupNest(socket,root);
            Debug.Log("ATRIUM_COOKWARE_ALREADY_REPLACED");
            return;
        }
        mats=Palette();
        var newMesh=FoodSupport().Build("Food counter under-table finishing only",out var slots);
        EnforceWalkway(newMesh.bounds,old);
        var hero=PlaceCookware(socket,root);
        try
        {
            const string meshPath=Folder+"/Station1_SupportOnly.asset";
            var saved=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(saved==null){AssetDatabase.CreateAsset(newMesh,meshPath);saved=newMesh;}
            else
            {
                EditorUtility.CopySerialized(newMesh,saved);EditorUtility.SetDirty(saved);
                Object.DestroyImmediate(newMesh);
            }
            filter.sharedMesh=saved;
            renderer.sharedMaterials=slots.Select(i=>mats[i]).ToArray();
            PlaceCupNest(socket,root);
        }
        catch
        {
            if(hero!=null)Object.DestroyImmediate(hero);
            throw;
        }
    }

    private static GameObject PlaceCookware(Transform socket,Transform root)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(CookwarePath);
        if(prefab==null)throw new InvalidOperationException("High-detail cookware has not been imported: "+CookwarePath);
        if(root.Find(CookwareName)!=null)
            throw new InvalidOperationException("A duplicate cookware station would be created.");
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab,root);
        try
        {
            go.name=CookwareName;
            var center=socket.TransformPoint(CounterFromSocket);
            go.transform.position=center;
            // Keep the FBX import correction. The authored front becomes Unity +Z, then faces the aisle (+X).
            go.transform.localRotation=Quaternion.Euler(0,90,0)*go.transform.localRotation;
            var meshes=go.GetComponentsInChildren<MeshRenderer>(true).Where(r=>r.enabled).ToArray();
            if(meshes.Length==0)throw new InvalidOperationException("Cookware FBX has no visible mesh.");
            Bounds Bounds()
            {
                Bounds b=meshes[0].bounds;
                for(int i=1;i<meshes.Length;i++)b.Encapsulate(meshes[i].bounds);
                return b;
            }
            var b=Bounds();
            if(b.size.z < b.size.x*1.65f || b.size.z < .75f || b.size.y < .21f)
                throw new InvalidOperationException("Cookware orientation/dimensions must match the counter: "+b.size);
            float scale=Mathf.Min(1f,(CounterSize.x-.055f)/b.size.x,(CounterSize.y-.41f)/b.size.z); // leave clear space for takeaway cups
            if(scale<.82f) throw new InvalidOperationException("Cookware is out of scale for a human-height stall: "+b.size);
            go.transform.localScale*=scale;
            b=Bounds();
            go.transform.position+=center-new Vector3(b.center.x,b.min.y,b.center.z)+Vector3.up*.0012f;
            b=Bounds();
            if(b.min.x<center.x-CounterSize.x*.5f+.02f || b.max.x>center.x+CounterSize.x*.5f-.02f ||
               b.min.z<center.z-CounterSize.y*.5f+.065f || b.max.z>center.z+CounterSize.y*.5f-.065f ||
               Mathf.Abs(b.min.y-center.y)>.003f)
                throw new InvalidOperationException("Cookware hangs off or floats over the counter: "+b);
            foreach(var c in go.GetComponentsInChildren<Collider>(true))c.enabled=false;
            int triangles=meshes.Sum(r=>r.GetComponent<MeshFilter>()?.sharedMesh?.triangles.Length/3??0);
            Debug.Log($"ATRIUM_COOKWARE_READY triangles={triangles} width={b.size.z:F3} depth={b.size.x:F3} height={b.size.y:F3} gap={b.min.y-center.y:F4} center={b.center:F3}");
            return go;
        }
        catch
        {
            Object.DestroyImmediate(go);
            throw;
        }
    }

    private static void PlaceCupNest(Transform socket,Transform root)
    {
        if(root.Find(CupsName)!=null)return;
        var kit=new Kit();
        const int rounds=58;
        // A shallow takeaway saucer and four nested paper cups; no duplication of the hero's dishes.
        kit.Lathe(M.Steel,Vector3.zero,new[]{(0f,0f),(.045f,0f),(.062f,.005f),(.069f,.013f),
            (.070f,.017f),(.065f,.019f),(.055f,.010f),(0f,.010f)},rounds);
        for(int i=0;i<4;i++)
        {
            float y=.012f+i*.0225f;
            Vector3 p=new(.002f*i,y,-.0006f*i);
            kit.Lathe(M.Paper,p,new[]{(0f,0f),(.031f,0f),(.0329f,.003f),(.0324f,.008f),(.034f,.015f),
                (.0410f,.082f),(.0413f,.086f),(.0431f,.089f),(.0433f,.092f),(.0417f,.094f),
                (.0399f,.0932f),(.0398f,.090f),(.0398f,.085f),(.0320f,.014f),(.031f,.008f),(0f,.008f)},rounds);
            kit.Lathe(M.Ocher,p,new[]{(.0371f,.047f),(.0385f,.062f),(.0398f,.072f)},rounds);
            kit.Torus(M.Porcelain,p+Y*.091f,.04115f,.0016f,Y,rounds,8);
        }
        var mesh=kit.Build(CupsName,out var authors);
        string path=Folder+"/CupNest.asset";
        var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(old==null){AssetDatabase.CreateAsset(mesh,path);old=mesh;}
        else{EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);}
        var t=Group(root,CupsName,Vector3.zero);
        t.position=socket.TransformPoint(new Vector3(.94f,1.106f,1.242f));
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=old;
        var mr=t.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterials=authors.Select(i=>mats[i]).ToArray();
        mr.shadowCastingMode=ShadowCastingMode.Off;
    }

    private static Kit FoodSupport()
    {
        var b=new Kit();
        // Keep only installation details below or on the front rail; the FBX owns the countertop.
        b.Sheet(M.Fabric,new(-.42f,1.01f,-.36f),.28f,.41f,.097f,Vector3.forward);
        b.Pipe(M.Steel,new(-.48f,1.057f,-.68f),new(-.48f,1.057f,-.015f),.017f,24);
        Cable(b,M.Wire,new(-.40f,.38f,-.52f),new(-.48f,.44f,-.23f),new(-.445f,.81f,-.075f),new(-.455f,1.12f,-.060f),.014f);
        b.Bevel(M.Ocher,new(-.254f,.123f,-.66f),new(.369f,.246f,.268f),.027f);
        b.Lathe(M.Carbon,new(-.276f,.246f,-.66f),new[]{(.11f,0),(.108f,.015f),(.06f,.031f),(.036f,.069f)},36);
        for(int i=0;i<4;i++)
            b.Bevel(i==0?M.Paper:M.Ocher,new(.421f,.416f,-.15f+i*.14f),new(.025f,.072f,.095f),.008f);
        return b;
    }

    private static Kit Seating()
    {
        var b=new Kit();
        Stool(b,new(.095f,0f,-.14f),.445f,11,M.Red);
        Stool(b,new(-.14f,0f,.439f),.391f,-19,M.Green);
        Crate(b,new(-.22f,0f,-.61f),new(.33f,.284f,.40f),-7,M.Ocher,true);
        b.Lathe(M.DarkGlass,new(-.186f,.284f,-.62f),new[]{(.068f,0),(.072f,.013f),(.070f,.112f),(.062f,.132f),(.055f,.132f),(.059f,.025f),(0,.025f)},16);
        b.Torus(M.Steel,new(-.106f,.374f,-.62f),.040f,.007f,Z,16,6);
        b.Bevel(M.Paper,new(-.113f,.286f,-.675f),new(.137f,.012f,.177f),.004f,11);
        b.Sheet(M.Fabric,new(-.038f,.426f,.45f),.19f,.17f,.062f,Z);
        b.Pipe(M.Wire,new(-.30f,.045f,-.30f),new(-.38f,.085f,.28f),.011f,9);
        return b;
    }

    private static Kit Crates()
    {
        var b=new Kit();
        Crate(b,new(-.23f,0f,-.34f),new(.64f,.38f,.52f),-9,M.Deck,true);
        Crate(b,new(-.21f,.382f,-.31f),new(.57f,.34f,.45f),8,M.Petrol,false);
        Crate(b,new(.32f,0f,.28f),new(.56f,.31f,.45f),13,M.Ocher,true);
        Crate(b,new(-.21f,0f,.48f),new(.49f,.273f,.41f),-10,M.Petrol,false);
        for(int i=0;i<3;i++)
            StockCylinder(b,new(.245f+i*.104f,.112f,.295f),.060f,.31f,i==1?M.Red:M.Ocher);
        // Removed fan assemblies in crate and a nonuniform cable spool on top.
        b.Torus(M.Steel,new(-.24f,.235f,-.31f),.144f,.017f,Y,22,8);
        b.Lathe(M.Carbon,new(-.26f,.223f,-.28f),new[]{(.081f,0),(.09f,.04f),(.061f,.081f)},18);
        var spool=new Vector3(-.205f,.722f,-.31f);
        b.Lathe(M.Deck,spool,new[]{(.154f,0),(.154f,.027f),(.104f,.035f),(.104f,.193f),(.154f,.198f),(.154f,.22f)},22);
        for(int i=0;i<10;i++)b.Torus(M.Wire,spool+Y*(.043f+i*.0145f),.111f,.009f,Y,19,6);
        Cable(b,M.Wire,spool+new Vector3(.106f,.065f,0),new(.031f,.713f,-.05f),new(.12f,.38f,.037f),new(.192f,.025f,.23f),.011f);
        b.Bevel(M.Paper,new(.373f,.314f,.33f),new(.14f,.014f,.093f),.006f,-6);
        return b;
    }

    private static Kit Condensers()
    {
        var b=new Kit();
        // Units face +X, into the alley. Stays, louvers, return loops, and a real caged impeller.
        Condenser(b,new(.02f,.16f,-.19f),1.04f,.61f,.48f,M.Petrol,false);
        Condenser(b,new(.015f,.905f,-.28f),.98f,.54f,.41f,M.Ocher,true);
        Condenser(b,new(-.055f,1.61f,.055f),.76f,.47f,.38f,M.Deck,false);
        foreach(float z in new[]{-.57f,.28f})
        {
            b.Bevel(M.Steel,new(-.233f,.97f,z),new(.087f,1.89f,.091f),.016f);
            b.Pipe(M.Steel,new(-.308f,.20f,z),new(.276f,.104f,z),.029f,10);
            b.Pipe(M.Steel,new(-.308f,.935f,z),new(.271f,.801f,z),.024f,10);
        }
        Cable(b,M.Steel,new(.075f,.33f,.44f),new(-.017f,.33f,.606f),new(-.119f,.48f,.666f),new(-.126f,3.04f,.667f),.035f);
        Cable(b,M.Ocher,new(.087f,1.062f,.36f),new(-.007f,1.122f,.51f),new(-.18f,1.217f,.55f),new(-.183f,3.40f,.55f),.026f);
        Cable(b,M.Wire,new(.07f,1.69f,.425f),new(-.01f,1.66f,.58f),new(-.15f,1.874f,.738f),new(-.181f,2.95f,.746f),.018f);
        for(int i=0;i<5;i++)
        {
            float y=.555f+i*.481f;
            b.Pipe(M.Ocher,new(-.139f,y,.666f),new(-.139f,y+.08f,.666f),.047f,12);
            b.Pipe(M.Steel,new(-.185f,y,.55f),new(-.185f,y+.071f,.55f),.037f,12);
            b.Bevel(M.Steel,new(-.243f,y+.051f,.605f),new(.09f,.079f,.235f),.012f);
        }
        b.Pipe(M.Deck,new(-.11f,3.03f,.67f),new(-.09f,3.17f,.67f),.13f,16);
        b.Pipe(M.Ocher,new(-.09f,3.16f,.67f),new(-.09f,3.40f,.67f),.11f,16);
        b.Lathe(M.Steel,new(-.119f,2.204f,.555f),new[]{(.039f,0),(.059f,.014f),(.052f,.05f)},12);
        return b;
    }

    private static Kit Clinic()
    {
        var b=new Kit();
        var desk = new Vector3(0,.944f,0);
        b.Bevel(M.Deck,desk+new Vector3(0,.032f,0),new(.68f,.066f,.692f),.015f);
        b.Bevel(M.Porcelain,desk+new Vector3(.051f,.080f,-.094f),new(.468f,.048f,.373f),.016f,-4);
        b.Bevel(M.Carbon,desk+new Vector3(.05f,.112f,-.09f),new(.425f,.017f,.34f),.007f,-4);
        for(int i=0;i<5;i++)
        {
            float z=-.211f+i*.057f;
            var p=desk+new Vector3(-.077f,.148f,z);
            b.Pipe(i%3==0?M.Amber:M.DarkGlass,p,p+X*.126f,.018f,9);
            b.Pipe(M.Porcelain,p+X*.106f,p+X*.139f,.019f,9);
            b.Pipe(M.Paper,p+X*.046f,p+X*.07f,.019f,9);
        }
        b.Bevel(M.Petrol,desk+new Vector3(-.21f,.16f,.21f),new(.27f,.274f,.237f),.029f,9);
        b.Bevel(M.Carbon,desk+new Vector3(-.32f,.242f,.208f),new(.022f,.068f,.152f),.009f);
        for(int i=0;i<3;i++)
            b.Bevel(i==1?M.Mint:M.Paper,desk+new Vector3(-.336f,.243f,.163f+i*.046f),new(.008f,.032f,.029f),.006f);
        b.Sheet(M.Fabric,desk+new Vector3(.244f,.067f,.273f),.173f,.17f,.232f,Z);
        Bottle(b,desk+new Vector3(.222f,.066f,.239f),.041f,.252f,M.Amber);
        // Small disposable filter reels and rough packaging, inside the existing counter footprint.
        b.Bevel(M.Ocher,new(.16f,.218f,.28f),new(.321f,.416f,.257f),.034f,-15);
        b.Bevel(M.Paper,new(.17f,.27f,.145f),new(.152f,.10f,.021f),.006f,-15);
        b.Torus(M.Steel,new(-.281f,1.12f,.244f),.074f,.014f,X,21,7);
        return b;
    }

    private static Kit Salvage()
    {
        var b=new Kit();
        Crate(b,new(-.16f,0f,.228f),new(.61f,.343f,.47f),13,M.Ocher,true);
        Crate(b,new(-.13f,.348f,.215f),new(.48f,.263f,.329f),-9,M.Petrol,false);
        StockCylinder(b,new(.255f,0f,-.413f),.146f,.666f,M.Green);
        StockCylinder(b,new(-.025f,0f,-.429f),.113f,.55f,M.Red);
        StockCylinder(b,new(.47f,0f,-.24f),.097f,.49f,M.Ocher);
        b.Bevel(M.Carbon,new(.265f,.157f,-.321f),new(.81f,.101f,.154f),.025f,13);
        b.Bevel(M.Deck,new(.355f,.42f,.247f),new(.384f,.081f,.34f),.018f,-9);
        for(int i=0;i<3;i++)
        {
            var p=new Vector3(.25f+i*.098f,.452f,.28f);
            b.Torus(M.Steel,p,.055f,.013f,Y,14,7);
            b.Torus(M.Wire,p+Y*.012f,.035f,.008f,Y,14,6);
        }
        // Wall-side ventilation cover waiting for installation.
        b.Bevel(M.Petrol,new(.521f,.648f,.309f),new(.088f,.892f,.57f),.035f,5);
        for(int i=0;i<12;i++)
            b.Bevel(M.Steel,new(.465f,.285f+i*.065f,.313f),new(.039f,.028f,.481f),.008f,5);
        return b;
    }

    private static void Bowl(Kit b,Vector3 p,float outer,M clay,bool filled)
    {
        var r=outer;
        b.Lathe(clay,p,new[]{(0f,0f),(r*.54f,0f),(r*.57f,.014f),(r*.82f,.043f),(r,.075f),
            (r*.998f,.088f),(r*.87f,.085f),(r*.69f,.053f),(r*.50f,.027f),(0f,.026f)},28);
        b.Torus(clay,p+Y*.080f,r*.965f,.0065f,Y,25,7);
        if(!filled)return;
        b.Lathe(M.Food,p,new[]{(0f,.061f),(r*.775f,.061f),(r*.779f,.058f)},27);
        for(int i=0;i<5;i++)
        {
            float x=(i-2)*r*.261f;
            b.Pipe(M.Paper,p+new Vector3(x,.063f,-r*.30f),p+new Vector3(x*.77f,.07f,r*.36f),.0052f,6);
        }
        for(int i=0;i<4;i++)
            b.Bevel(i==2?M.Red:M.Green,p+new Vector3((i-1.6f)*r*.27f,.069f,(i%2-.5f)*r*.58f),
                new(.022f,.009f,.035f),.003f,i*52);
    }

    private static void CupStack(Kit b,Vector3 p,int count,M color)
    {
        for(int i=0;i<count;i++)
        {
            var q=p+Y*(i*.041f)+X*(i*.001f);
            b.Lathe(color,q,new[]{(0f,0),(.043f,0),(.038f,.013f),(.056f,.092f),(.054f,.10f),
                (.047f,.10f),(.046f,.088f),(.032f,.019f),(0f,.018f)},22);
            b.Torus(M.Paper,q+Y*.093f,.053f,.004f,Y,21,6);
        }
    }

    private static void Bottle(Kit b,Vector3 p,float radius,float height,M body)
    {
        float r=radius,h=height;
        // Station-scale bottle: punt, rounded shoulders, a real neck bead and fluted closure.
        b.Lathe(body,p,new[]{(0f,h*.027f),(r*.62f,h*.009f),(r*.84f,0f),(r*.94f,h*.010f),
            (r*.986f,h*.03f),(r,h*.047f),(r,h*.65f),(r*.989f,h*.69f),(r*.936f,h*.727f),
            (r*.85f,h*.762f),(r*.71f,h*.793f),(r*.56f,h*.811f),(r*.452f,h*.833f),
            (r*.421f,h*.855f),(r*.418f,h*.910f),(r*.447f,h*.924f)},48);
        b.Torus(body,p+Vector3.up*(h*.888f),r*.435f,r*.032f,Y,38,10);
        b.Lathe(M.Carbon,p,new[]{(r*.473f,h*.90f),(r*.512f,h*.915f),(r*.512f,h*.975f),
            (r*.497f,h*.99f),(r*.434f,h),(0f,h)},48);
        for(int k=0;k<22;k++)
        {
            float a=k*Mathf.PI*2/22;
            Vector3 radial=new(Mathf.Cos(a),0,Mathf.Sin(a));
            b.Pipe(M.Carbon,p+radial*r*.51f+Y*(h*.926f),p+radial*r*.51f+Y*(h*.966f),.00103f,7);
        }
        b.Lathe(M.Paper,p,new[]{(r*1.007f,h*.268f),(r*1.007f,h*.58f)},48);
        b.Torus(M.Paper,p+Y*(h*.268f),r*1.006f,.0009f,Y,40,6);
        b.Torus(M.Paper,p+Y*(h*.579f),r*1.006f,.0009f,Y,40,6);
        b.Bevel(M.Red,p+new Vector3(r*1.008f,h*.440f,0),new(.004f,.018f,.035f),.002f);
        foreach (float row in new[]{.32f,.352f,.559f})
            b.Bevel(M.Carbon,p+new Vector3(r*1.009f,h*row,-.002f),new(.003f,.002f,.025f),.0008f);
    }

    private static void Stool(Kit b,Vector3 p,float h,float yaw,M paint)
    {
        b.Lathe(paint,p,new[]{(.13f,h-.063f),(.156f,h-.048f),(.161f,h-.018f),(.142f,h),(0f,h)},26);
        var q=Quaternion.Euler(0,yaw,0);
        for(int i=0;i<4;i++)
        {
            float a=i*Mathf.PI/2+.63f;
            var d=q*new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            b.Pipe(M.Steel,p+d*.166f+Y*.03f,p+d*.095f+Y*(h-.047f),.017f,9);
            b.Pipe(M.Carbon,p+d*.169f,p+d*.163f+Y*.046f,.023f,10);
        }
        b.Torus(M.Steel,p+Y*.186f,.132f,.010f,Y,25,8);
    }

    private static void Crate(Kit b,Vector3 p,Vector3 size,float yaw,M shell,bool open)
    {
        var q=Quaternion.Euler(0,yaw,0);
        Vector3 Pos(float x,float y,float z)=>p+q*new Vector3(x,y,z);
        float a=size.x*.5f,c=size.z*.5f,h=size.y;
        b.Bevel(shell,Pos(0,.043f,0),new(size.x,.083f,size.z),.018f,yaw);
        foreach(float m in new[]{-1f,1f})
        {
            b.Bevel(shell,Pos(m*(a-.026f),h*.52f,0),new(.052f,h*.90f,size.z-.018f),.011f,yaw);
            b.Bevel(shell,Pos(0,h*.52f,m*(c-.026f)),new(size.x-.057f,h*.90f,.052f),.008f,yaw);
            foreach(float n in new[]{-1f,1f})
            {
                b.Bevel(M.Steel,Pos(m*(a-.023f),h*.50f,n*(c-.023f)),new(.053f,h,.054f),.008f,yaw);
                b.Pipe(M.Carbon,Pos(m*(a-.051f),.028f,n*(c-.04f)),Pos(m*(a-.051f),.057f,n*(c-.04f)),.043f,10);
            }
            for(int i=0;i<3;i++)
                b.Bevel(M.Carbon,Pos(m*(a+.006f),h*.235f+i*h*.263f,0),new(.016f,.026f,size.z*.81f),.007f,yaw);
        }
        if(!open)
        {
            b.Bevel(shell,Pos(0,h,0),new(size.x*1.014f,.045f,size.z*1.021f),.019f,yaw);
            b.Bevel(M.Paper,Pos(size.x*.14f,h+.024f,-size.z*.20f),new(size.x*.28f,.008f,size.z*.17f),.003f,yaw+7);
        }
        ColorTag(b,Pos(-a-.014f,h*.603f,-c*.40f),shell==M.Ocher?M.Carbon:M.Paper,yaw);
    }

    private static void ColorTag(Kit b,Vector3 p,M color,float yaw)
    {
        var q=Quaternion.Euler(0,yaw,0);
        b.Bevel(color,p,new(.012f,.061f,.108f),.004f,yaw);
        for(int i=0;i<3;i++)
            b.Bevel(M.Ocher,p+q*new Vector3(-.007f,-.019f+i*.018f,.012f),new(.007f,.004f,.067f-i*.013f),.001f,yaw);
    }

    private static void StockCylinder(Kit b,Vector3 p,float radius,float h,M body)
    {
        b.Lathe(body,p,new[]{(0f,0f),(radius*.84f,0f),(radius*.96f,.03f),(radius,h*.69f),(radius*.88f,h*.80f),
            (radius*.51f,h*.89f),(radius*.35f,h*.94f)},25);
        b.Torus(M.Steel,p+Y*.055f,radius*.98f,.013f,Y,22,7);
        b.Torus(M.Steel,p+Y*(h*.72f),radius*.972f,.010f,Y,22,6);
        b.Lathe(M.Carbon,p,new[]{(radius*.31f,h*.898f),(radius*.359f,h*.916f),(radius*.359f,h*.994f),(0f,h)},17);
        b.Torus(M.Steel,p+Y*(h*.945f),radius*.327f,.0135f,Y,17,6);
    }

    private static void Condenser(Kit b,Vector3 p,float width,float height,float depth,M shell,bool fan)
    {
        var center=p+Y*(height*.49f);
        b.Bevel(shell,center,new(depth,height,width),.045f);
        float front=p.x+depth*.51f;
        b.Bevel(M.Carbon,new(front,p.y+height*.48f,p.z),new(.037f,height*.74f,width*.88f),.033f);
        float grille=fan?width*.40f:width*.81f;
        for(int i=0;i<13;i++)
        {
            float h=p.y+height*(.18f+i*.052f);
            b.Bevel(M.Steel,new(front+.021f,h,p.z+(fan?width*.199f:0f)),new(.032f,.020f,grille),.007f);
        }
        if(fan)
        {
            var c=new Vector3(front+.024f,p.y+height*.475f,p.z-width*.224f);
            float r=Mathf.Min(width*.218f,height*.385f);
            b.Torus(M.Steel,c,r,.018f,X,32,8);
            b.Torus(M.Steel,c+X*.011f,r*.56f,.0065f,X,25,6);
            b.Pipe(M.Ocher,c-X*.024f,c+X*.035f,.056f,16);
            for(int i=0;i<7;i++)
            {
                float a=i*Mathf.PI*2/7f;
                Vector3 n=new(0,Mathf.Cos(a),Mathf.Sin(a)),t=new(0,-n.z,n.y);
                b.Quad(M.Deck,c+n*r*.34f+t*.019f,c+n*r*.857f+t*.052f,
                    c+n*r*.936f-t*.021f,c+n*r*.32f-t*.026f);
                b.Pipe(M.Steel,c+X*.024f+n*.035f,c+X*.024f+n*r,.0059f,7);
            }
        }
        for(int i=0;i<2;i++)
        {
            float dz=(i-.5f)*width*.685f;
            b.Bevel(M.Paper,new(front+.034f,p.y+height*.92f,p.z+dz),new(.009f,.039f,.124f),.005f);
            b.Pipe(M.Steel,new(front+.019f,p.y+height*.844f,p.z+dz),new(front+.038f,p.y+height*.844f,p.z+dz),.017f,6);
        }
        b.Bevel(M.Mint,new(front+.055f,p.y+height*.81f,p.z+width*.316f),new(.012f,.021f,.034f),.006f);
    }

    private static void Cable(Kit b,M mat,Vector3 a,Vector3 c,Vector3 d,Vector3 e,float radius)
    {
        Vector3 prev=a;
        for(int i=1;i<=16;i++)
        {
            float t=i/16f,u=1-t;
            Vector3 next=a*u*u*u+3*c*u*u*t+3*d*u*t*t+e*t*t*t;
            b.Pipe(mat,prev,next,radius,8);prev=next;
        }
    }

    private static Material[] Palette()
    {
        return new[]{
            Scan("CS_SteelPetrol"), Scan("CS_SteelOcher"), Scan("CS_PatchDeck"), Scan("CS_MarketFabric"),
            Finish("Kitchen brushed steel",new(.54f,.56f,.55f),.62f,.50f),
            Finish("Seasoned carbon steel",new(.048f,.065f,.067f),.43f,.34f),
            Finish("Worn black wiring",new(.071f,.073f,.067f),.02f,.41f),
            Finish("Chipped bone glaze",new(.76f,.71f,.59f),.12f,.54f),
            Finish("Amber bottle resin",new(.37f,.169f,.058f),.17f,.66f),
            Finish("Food canister vermilion",new(.42f,.056f,.036f),.38f,.49f),
            Finish("Cool relay LED",new(.118f,.62f,.44f),.22f,.45f,new(.18f,.81f,.49f)),
            Finish("Brown broth and grill",new(.42f,.21f,.091f),.02f,.79f),
            Finish("Worker green paint",new(.128f,.26f,.165f),.23f,.47f),
            Finish("Packaging and transfers",new(.76f,.681f,.497f),.01f,.25f),
            Finish("Smoked opaque appliance glass",new(.036f,.080f,.075f),.22f,.8f),
            Finish("Heater lamp amber",new(.67f,.14f,.03f),.14f,.51f,new(.89f,.193f,.046f))
        };
    }

    private static Material Scan(string name)
    {
        var mat=AssetDatabase.LoadAssetAtPath<Material>(Shared+name+".mat");
        if(mat==null)throw new InvalidOperationException("Missing shared market scan "+name);
        return mat;
    }

    private static Material Finish(string name,Color c,float metal,float smooth,Color emission=default)
    {
        string p=Folder+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(p);
        if(m!=null)return m;
        var shader=Shader.Find("Universal Render Pipeline/Lit");
        if(shader==null)throw new InvalidOperationException("Dressing requires the URP Lit shader.");
        m=new Material(shader){name=name,color=c};
        m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
        if(emission!=default){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",emission);}
        AssetDatabase.CreateAsset(m,p);return m;
    }

    private static Transform Group(Transform parent,string name,Vector3 position)
    {
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=position;return t;
    }

    private static void View(Transform r,string name,Vector3 from,Vector3 to,float fov)
    {
        var t=Group(r,name,from);t.localRotation=Quaternion.LookRotation(to-from);
        var c=t.gameObject.AddComponent<Camera>();c.enabled=false;c.fieldOfView=fov;c.nearClipPlane=.055f;
    }

    private sealed class Kit
    {
        readonly List<Vector3> position=new(),normals=new();
        readonly List<Vector2> uv=new();
        readonly SortedDictionary<int,List<int>> sub=new();

        void Vertex(Vector3 p,Vector3 n,Vector2 t){position.Add(p);normals.Add(n);uv.Add(t);}
        List<int> Faces(M material)
        {
            int key=(int)material;
            if(!sub.TryGetValue(key,out var l))sub.Add(key,l=new List<int>());
            return l;
        }
        public void Quad(M m,Vector3 a,Vector3 b,Vector3 c,Vector3 d) =>
            Quad(m,a,b,c,d,Vector2.zero,Vector2.right,Vector2.one,Vector2.up);
        public void Quad(M m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 ua,Vector2 ub,Vector2 uc,Vector2 ud)
        {
            var n=Vector3.Cross(b-a,c-a);
            if(n.sqrMagnitude<=1e-12f)n=Vector3.Cross(c-a,d-a);
            if(n.sqrMagnitude<=1e-12f)return;
            n.Normalize();
            int i=position.Count;
            Vertex(a,n,ua);Vertex(b,n,ub);Vertex(c,n,uc);Vertex(d,n,ud);
            var f=Faces(m);f.Add(i);f.Add(i+1);f.Add(i+2);f.Add(i);f.Add(i+2);f.Add(i+3);
        }

        public void Bevel(M m,Vector3 at,Vector3 size,float radius,float yaw=0)
        {
            var q=Quaternion.Euler(0,yaw,0);
            var half=size*.5f;
            radius=Mathf.Min(radius,Mathf.Min(half.x,half.y,half.z)*.62f);
            var core=half-Vector3.one*radius;
            void Side(Vector3 n,Vector3 u,Vector3 w,float h,float sx,float sy)
            {
                float[] a={-sx,-sx+radius,sx-radius,sx};
                float[] b={-sy,-sy+radius,sy-radius,sy};
                int start=position.Count;
                for(int y=0;y<4;y++)for(int x=0;x<4;x++)
                {
                    Vector3 ideal=n*h+u*a[x]+w*b[y];
                    var p=new Vector3(Mathf.Clamp(ideal.x,-core.x,core.x),Mathf.Clamp(ideal.y,-core.y,core.y),Mathf.Clamp(ideal.z,-core.z,core.z));
                    Vector3 normal=(ideal-p).normalized;
                    Vertex(at+q*(p+normal*radius),q*normal,new((a[x]+sx)/(sx*2),(b[y]+sy)/(sy*2)));
                }
                var f=Faces(m);
                for(int y=0;y<3;y++)for(int x=0;x<3;x++)
                {
                    int i=start+y*4+x;
                    f.Add(i);f.Add(i+1);f.Add(i+5);f.Add(i);f.Add(i+5);f.Add(i+4);
                }
            }
            Side(Z,X,Y,half.z,half.x,half.y);Side(-Z,-X,Y,half.z,half.x,half.y);
            Side(X,-Z,Y,half.x,half.z,half.y);Side(-X,Z,Y,half.x,half.z,half.y);
            Side(Y,X,-Z,half.y,half.x,half.z);Side(-Y,X,Z,half.y,half.x,half.z);
        }

        public void Lathe(M m,Vector3 p,(float r,float y)[] profile,int segments)
        {
            int start=position.Count,stride=segments+1;
            for(int k=0;k<profile.Length;k++)
            {
                var a=profile[Mathf.Max(k-1,0)];var b=profile[Mathf.Min(k+1,profile.Length-1)];
                var d=new Vector2(b.y-a.y,a.r-b.r).normalized;
                for(int i=0;i<=segments;i++)
                {
                    float t=i*2*Mathf.PI/segments;
                    Vector3 radial=new(Mathf.Cos(t),0,Mathf.Sin(t));
                    Vertex(p+radial*profile[k].r+Y*profile[k].y,radial*d.x+Y*d.y,new(i/(float)segments,k/(float)(profile.Length-1)));
                }
            }
            var f=Faces(m);
            for(int k=0;k<profile.Length-1;k++)for(int i=0;i<segments;i++)
            {
                int a=start+k*stride+i,b=a+stride;
                f.Add(a);f.Add(b);f.Add(b+1);f.Add(a);f.Add(b+1);f.Add(a+1);
            }
        }

        public void Pipe(M m,Vector3 a,Vector3 b,float r,int segments)
        {
            Vector3 d=b-a;
            float len=d.magnitude;
            if(len<.001f)return;
            Vector3 n=d/len, u=Vector3.Cross(n,Mathf.Abs(n.y)>.94f?Z:Y).normalized,w=Vector3.Cross(n,u);
            int start=position.Count,stride=segments+1;
            for(int j=0;j<2;j++)for(int i=0;i<=segments;i++)
            {
                float a0=i*2f*Mathf.PI/segments;
                Vector3 n0=u*Mathf.Cos(a0)+w*Mathf.Sin(a0);
                Vertex((j==0?a:b)+n0*r,n0,new(i/(float)segments,j*len));
            }
            var f=Faces(m);
            for(int i=0;i<segments;i++)
            {
                int k=start+i,l=k+stride;
                f.Add(k);f.Add(k+1);f.Add(l+1);f.Add(k);f.Add(l+1);f.Add(l);
            }
        }

        public void Torus(M m,Vector3 p,float major,float minor,Vector3 axis,int rings,int sides)
        {
            Vector3 u=Vector3.Cross(axis,Mathf.Abs(axis.y)>.94f?Z:Y).normalized,w=Vector3.Cross(axis,u);
            int start=position.Count,stride=sides+1;
            for(int i=0;i<=rings;i++)
            {
                float a=i*2*Mathf.PI/rings;
                Vector3 r=u*Mathf.Cos(a)+w*Mathf.Sin(a);
                for(int j=0;j<=sides;j++)
                {
                    float b=j*2*Mathf.PI/sides;
                    var norm=r*Mathf.Cos(b)+axis*Mathf.Sin(b);
                    Vertex(p+r*major+norm*minor,norm,new(i/(float)rings,j/(float)sides));
                }
            }
            var f=Faces(m);
            for(int i=0;i<rings;i++)for(int j=0;j<sides;j++)
            {
                int k=start+i*stride+j,l=k+stride;
                f.Add(k);f.Add(l);f.Add(l+1);f.Add(k);f.Add(l+1);f.Add(k+1);
            }
        }

        public void Sheet(M m,Vector3 p,float width,float depth,float drop,Vector3 along)
        {
            const int wide=9,down=7;
            Vector3 right=Vector3.Cross(Y,along);
            Vector3 Point(float x,float y) => p+right*(x-.5f)*width+along*y*depth+
                Y*(-drop*y*y-.013f*Mathf.Sin(x*Mathf.PI*5)*Mathf.Sin(y*Mathf.PI*.7f));
            for(int x=0;x<wide;x++)for(int y=0;y<down;y++)
            {
                float u=x/(float)wide,v=y/(float)down,uu=(x+1f)/wide,vv=(y+1f)/down;
                var a=Point(u,v);var b=Point(uu,v);var c=Point(uu,vv);var d=Point(u,vv);
                Quad(m,a,b,c,d,new(u*width*3.1f,v*depth*3),new(uu*width*3.1f,v*depth*3),
                    new(uu*width*3.1f,vv*depth*3),new(u*width*3.1f,vv*depth*3));
            }
        }

        public Mesh Build(string name,out int[] ids)
        {
            var m=new Mesh{name=name,indexFormat=position.Count>65500?IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(position);m.SetNormals(normals);m.SetUVs(0,uv);
            ids=sub.Keys.ToArray();m.subMeshCount=ids.Length;
            for(int i=0;i<ids.Length;i++)m.SetTriangles(sub[ids[i]],i,false);
            m.RecalculateTangents();m.RecalculateBounds();
            return m;
        }
    }
}
