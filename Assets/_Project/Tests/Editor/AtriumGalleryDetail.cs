using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

/// <summary>Upper transit gallery only. All replacements are visual; the authored shell owns collision.</summary>
public static class AtriumGalleryDetail
{
    private const string Street="Assets/_Project/Art/CyberStreet/";
    private const string Art="Assets/_Project/Art/Atrium/";
    private const string Studio="Assets/ThirdParty/Props and Interier/Brick Project Studio/Apartment Kit/Common/Textures/Surface/";
    private const string Route=Art+"RouteIdentity/";
    private const string RootName="Gallery / пассажирский пролёт и контроль перехода";
    private static readonly Vector3 CoverA=new(-7.70f,3,15.10f), CoverB=new(-3.62f,3,25.90f);
    private static readonly Vector3 X=Vector3.right,Y=Vector3.up,Z=Vector3.forward;

    public static void Apply(Transform shell,Transform art,string folder)
    {
        if(art.Find(RootName)!=null)throw new InvalidOperationException("Apply GalleryDetail once, before the general realism pass.");
        ReplaceCover(shell,art,CoverA);
        ReplaceCover(shell,art,CoverB);
        var root=Node(art,RootName,Vector3.zero);
        var mat=new Finishes(folder);
        var lookout=new MeshSet();
        Glazing(lookout,mat);
        Bench(lookout,mat);
        SurveyIsland(lookout,mat,root);
        // Use the pendant's actual optical exit for every light origin; there is deliberately
        // no continuous overhead fill. Underfoot there are long stretches between the pools.
        Pendant("01 / last train",new(-7.93f,5.61f,3.54f),new(-7.18f,3.07f,4.27f),
            false,new(.48f,.78f,1f),12.8f,4.55f,49f,.65f,false);
        Pendant("02 / night shift",new(-8.14f,5.54f,12.41f),new(-8.95f,3.11f,13.60f),
            true,new(1f,.60f,.29f),18.1f,4.95f,67f,.46f,true);
        Pendant("03 / platform transfer",new(-6.48f,5.65f,23.02f),new(-5.83f,4.28f,25.79f),
            false,new(.56f,.76f,.94f),13.3f,4.69f,54f,.56f,false);

        // A grazing reflection from the real sign face, not a pink wash across the upper floor.
        Spot(root,"04 / NIGHTLINE glass bounce",new(-4.99f,5.91f,13.96f),
            new(-6.88f,3.32f,14.44f),new(1f,.34f,.65f),10.4f,4.84f,88f,.30f,false);
        lookout.Save(Node(root,"01 / Пассажирская зона",Vector3.zero),folder,"Observation");
        var crossing=new MeshSet();
        Utilities(crossing,mat);
        Threshold(crossing,mat,root);
        TransferWall(crossing,mat,root);
        Checkpoint(crossing,mat,root);
        crossing.Save(Node(root,"02 / Переход и сервис",Vector3.zero),folder,"Crossing");
        void Pendant(string name,Vector3 centre,Vector3 target,bool sodium,Color rgb,
            float power,float throwDistance,float cone,float inner,bool shadow)
        {
            var axis=(target-centre).normalized;
            Fixture(lookout,mat,centre,target,sodium);
            Spot(root,name,centre+axis*.238f,target,rgb,power,throwDistance,cone,inner,shadow);
        }
        if(root.GetComponentsInChildren<Collider>(true).Length!=0)
            throw new InvalidOperationException("Gallery dressing must not author gameplay collision.");
        Debug.Log($"ATRIUM_GALLERY art-only colliders=0 legacy cover colliders=2 materials={lookout.Bins}/{crossing.Bins} triangles={lookout.Triangles+crossing.Triangles}; upper corridor, bay hardware, observation workstation and checkpoint.");
    }

    private static void ReplaceCover(Transform shell,Transform art,Vector3 at)
    {
        int found=0;
        foreach(var r in shell.GetComponentsInChildren<MeshRenderer>(true))
        {
            if(r.name!="Укрытие / литой корпус" || !Near(r.transform.position,at,.012f))continue;
            var col=r.GetComponent<BoxCollider>();
            if(col==null||!col.enabled)
                throw new InvalidOperationException("Gallery legacy cover has no author collision at "+at);
            r.enabled=false;
            found++;
        }
        foreach(var r in art.GetComponentsInChildren<MeshRenderer>(true))
        {
            var p=r.transform.position;
            if(r.name=="Укрытие / защитная отбортовка" && Near(p,at,.012f)
               || r.name=="Укрытие / номерная шина" && Mathf.Abs(p.x-at.x)<.012f && Mathf.Abs(p.z-at.z)<1.50f && p.y>3)
                r.enabled=false;
        }
        if(found!=1)throw new InvalidOperationException($"Expected one gallery legacy cover at {at}, found {found}");
        static bool Near(Vector3 a,Vector3 b,float e)=>Mathf.Abs(a.x-b.x)<e && Mathf.Abs(a.z-b.z)<e;
    }

    private static void Glazing(MeshSet m,Finishes f)
    {
        // Small milled brackets stay below eye level and behind the traversable edge of the deck.
        foreach(float z in new[]{6.4f,9.6f,12.8f,16f,19.2f,22.4f})
        {
            m.Round(f.Paint,new(-4.833f,3.148f,z),new(.145f,.243f,.149f),.018f);
            m.Round(f.Stainless,new(-4.914f,3.063f,z),new(.192f,.049f,.263f),.016f);
            m.Round(f.Rubber,new(-4.910f,3.204f,z),new(.045f,.111f,.112f),.010f);
            m.Round(f.Patch,new(-4.945f,3.28f,z),new(.054f,.071f,.156f),.013f);
            foreach(float d in new[]{-.073f,.073f})
            {
                Bolt(m,f,new(-4.972f,3.093f,z+d),Y,.012f);
                Bolt(m,f,new(-4.917f,3.271f,z+d),-X,.008f);
            }
            // Short clips fasten the joint seal; no new glass or milky decals in the panorama.
            m.Round(f.Rubber,new(-4.801f,3.54f,z),new(.042f,.38f,.074f),.009f);
        }
        Ledge(8.42f,1.58f,false);
        Ledge(16.60f,2.52f,true);

        void Ledge(float z,float len,bool instrumented)
        {
            m.Round(f.Paint,new(-4.943f,3.918f,z),new(.32f,.107f,len),.026f);
            m.Round(f.Stainless,new(-5.013f,3.995f,z),new(.422f,.066f,len-.02f),.027f);
            m.Round(f.Rubber,new(-5.208f,3.967f,z),new(.056f,.048f,len-.126f),.017f);
            foreach(float dz in new[]{-len*.36f,len*.36f})
            {
                var a=new Vector3(-5.144f,3.925f,z+dz);
                var b=new Vector3(-4.857f,3.63f,z+dz);
                m.Strut(f.Paint,a,b,.059f,.049f);
                m.Round(f.Stainless,b,new(.037f,.270f,.105f),.013f);
                Bolt(m,f,b-Y*.076f-X*.022f,-X,.009f);
            }
            if(instrumented)
            {
                m.Round(f.Paint,new(-4.986f,4.044f,z+.45f),new(.224f,.057f,.64f),.013f);
                m.Round(f.Rubber,new(-5.003f,4.0755f,z+.45f),new(.17f,.015f,.544f),.006f);
                for(int i=0;i<5;i++)
                    m.Round(i==1?f.Warm:f.Mint,new(-5.032f,4.0825f,z+.263f+i*.093f),new(.029f,.006f,.058f),.003f);
                m.Curve(f.Rubber,new[]{new Vector3(-4.894f,4.040f,z+.77f),new(-4.868f,3.981f,z+.83f),new(-4.853f,3.82f,z+.89f),new(-4.857f,3.54f,z+.88f)},.014f,10);
            }
        }
    }

    private static void Bench(MeshSet m,Finishes f)
    {
        const float x=-9.89f,z=13.12f;
        m.Round(f.Paint,new(x,3.358f,z),new(.42f,.094f,2.01f),.029f);
        m.Cylinder(f.Patch,new(x+.17f,3.342f,z-1.026f),new(x+.17f,3.342f,z+1.026f),.027f,14);
        foreach(float side in new[]{-.79f,.79f})
        {
            m.Round(f.Patch,new(x-.12f,3.041f,z+side),new(.33f,.081f,.192f),.022f);
            m.Strut(f.Paint,new(x-.15f,3.076f,z+side),new(x+.017f,3.368f,z+side),.068f,.087f);
            Bolt(m,f,new(x-.060f,3.083f,z+side-.044f),Y,.011f);
            Bolt(m,f,new(x-.232f,3.083f,z+side+.044f),Y,.011f);
        }
        for(int i=0;i<4;i++)
        {
            float cz=z-.754f+i*.503f;
            m.Round(i==2?f.FabricDust:f.Seat,new(x+.06f,3.431f,cz),new(.531f,.114f,.488f),.042f);
            m.Round(f.Seat,new(x-.196f,3.638f,cz),new(.095f,.314f,.484f),.036f,Quaternion.Euler(0,0,-12));
            m.Cylinder(f.Patch,new(x-.2f,3.71f,cz-.206f),new(x-.2f,3.71f,cz+.206f),.009f,10);
        }
        foreach(float cz in new[]{z-1.01f,z+1.01f})
            m.Curve(f.Stainless,new[]{new Vector3(x-.241f,3.442f,cz),new(x-.19f,3.56f,cz),new(x-.125f,3.575f,cz),new(x+.17f,3.572f,cz),new(x+.202f,3.535f,cz),new(x+.193f,3.444f,cz)},.019f,14);
        // Scuffed insulated messenger bag: a padded main shell, folded lid, seam and actual rings.
        var bag=new Vector3(x+.06f,3.607f,z-.72f);
        var q=Quaternion.Euler(0,17,-8);
        var front=q*X;var along=q*Z;
        m.Round(f.FabricDust,bag,new(.285f,.279f,.368f),.070f,q);
        m.Round(f.FabricDust,bag+front*.135f+Y*.037f,new(.070f,.199f,.352f),.031f,q);
        m.Round(f.Rubber,bag+front*.177f+Y*.036f,new(.012f,.106f,.251f),.009f,q);
        m.Round(f.FabricDust,bag+front*.184f+Y*.040f,new(.026f,.082f,.228f),.014f,q);
        m.Curve(f.Rubber,new[]{bag+along*.14f+Y*.102f,bag+along*.093f+Y*.177f,bag+Y*.189f,bag-along*.092f+Y*.175f,bag-along*.146f+Y*.115f},.011f,11);
        foreach(float sign in new[]{-1f,1f})
        {
            var g=bag+front*.195f+Y*.018f+along*(sign*.078f);
            m.Round(f.Rubber,g,new(.022f,.114f,.027f),.006f,q);
            m.Round(f.Stainless,g+front*.013f+Y*.006f,new(.021f,.043f,.038f),.008f,q);
            m.Round(f.Patch,g+front*.025f+Y*.003f,new(.006f,.021f,.023f),.003f,q);
        }
        m.Round(f.FabricDust,new(x+.105f,3.505f,z+.64f),new(.239f,.043f,.289f),.014f,Quaternion.Euler(0,12,0));
        m.Round(f.Paper,new(x+.123f,3.529f,z+.61f),new(.189f,.009f,.214f),.004f,Quaternion.Euler(0,12,0));
        for(int i=0;i<4;i++)
            m.Round(f.Rubber,new(x+.127f+i*.024f,3.535f,z+.638f-i%2*.017f),new(.005f,.0015f,.116f-i*.009f),.0007f,Quaternion.Euler(0,12,0));
    }

    private static void SurveyIsland(MeshSet m,Finishes f,Transform root)
    {
        var c=CoverA;
        m.Round(f.Rubber,c+Y*.081f,new(.733f,.161f,2.735f),.037f);
        m.Round(f.Paint,c+Y*.457f,new(.717f,.773f,2.758f),.050f);
        m.Round(f.Stainless,c+Y*.866f,new(.746f,.082f,2.793f),.025f);
        // Replace the opaque block with flanged, independently removable module faces and their real recesses.
        foreach(float side in new[]{-1f,1f})
        {
            var n=X*side;
            foreach(float z in new[]{-.90f,.14f,.91f})
            {
                float w=z<-.8f?.68f:.62f;
                var p=c+n*.356f+new Vector3(0,.448f,z);
                m.Round(f.Rubber,p,new(.019f,.574f,w+.070f),.009f);
                m.Round(z>0.8f?f.Patch:f.Paint,p+n*.012f,new(.021f,.532f,w),.010f);
                foreach(float h in new[]{-.203f,.199f})
                foreach(float dz in new[]{-.238f,.238f})Bolt(m,f,p+n*.026f+new Vector3(0,h,dz),n,.0071f);
                if(z>.8f)
                {
                    m.Round(f.Rubber,p+n*.027f,new(.011f,.299f,.395f),.005f);
                    for(int i=0;i<7;i++)
                    {
                        m.Round(f.Stainless,p+n*.036f+Y*(-.119f+i*.039f),new(.022f,.012f,.363f),.004f,Quaternion.Euler(0,0,side*16));
                    }
                }
                else
                {
                    var g=p+n*.024f+new Vector3(0,.096f,-.155f);
                    m.Round(f.Rubber,g,new(.014f,.078f,.192f),.006f);
                    m.Curve(f.Stainless,new[]{g-Z*.074f,g-Z*.066f+n*.027f,g-Z*.049f+n*.034f,g+Z*.049f+n*.034f,g+Z*.066f+n*.027f,g+Z*.074f},.006f,12);
                }
            }
        }
        var k=c+new Vector3(.038f,.901f,-.66f);
        var tilt=Quaternion.Euler(0,0,-6);
        m.Round(f.Patch,k,new(.363f,.039f,.658f),.016f,tilt);
        m.Round(f.Rubber,k+Y*.021f,new(.328f,.023f,.604f),.009f,tilt);
        m.Round(f.Display,k+Y*.033f,new(.289f,.008f,.456f),.0035f,tilt);
        for(int i=0;i<4;i++)
            m.Round(i==3?f.Warm:f.Mint,k+Y*.039f+new Vector3(.102f-i*.072f,0,.259f),new(.037f,.007f,.044f),.003f);
        for(int i=0;i<3;i++)
        {
            var p=c+new Vector3(.215f,.909f,.38f+i*.163f);
            m.Round(f.Patch,p,new(.058f,.016f,.081f),.006f);
            m.Round(f.Rubber,p+Y*.009f,new(.045f,.008f,.062f),.0039f);
            Bolt(m,f,p+Y*.012f,Y,.0082f);
        }
        Plate(m,f,root,"LOOKOUT 03",c+new Vector3(0,.746f,-1.387f),-Z,new(.648f,.161f),null,true);
    }

    private static void Utilities(MeshSet m,Finishes f)
    {
        // The major run is in the dead strip on the wall; only the mounting hardware reaches down.
        float x=-9.88f;
        for(int i=0;i<5;i++)
        {
            float z=6.01f+i*3.48f;
            m.Cylinder(f.Rubber,new(x,5.83f,z),new(x,5.83f,z+3.46f),.084f,20);
            m.Cylinder(f.Patch,new(x-.26f,5.625f,z+.015f),new(x-.26f,5.625f,z+3.44f),.046f,15);
            m.Cylinder(f.Stainless,new(x,5.83f,z+.032f),new(x,5.83f,z+.104f),.092f,18);
            m.Cylinder(f.Paint,new(x-.26f,5.625f,z+.041f),new(x-.26f,5.625f,z+.126f),.061f,15);
            if(i%2==1)m.Cylinder(f.Warm,new(x,5.83f,z+.117f),new(x,5.83f,z+.135f),.085f,14);
            foreach(float dz in new[]{.158f,1.967f})
            {
                var p=new Vector3(x,5.83f,z+dz);
                m.Cylinder(f.Patch,p-Z*.018f,p+Z*.018f,.096f,18);
                m.Strut(f.Paint,p-X*.027f,p-X*.326f+Y*.103f,.072f,.051f);
                Bolt(m,f,p-X*.302f+Y*.109f,Y,.008f);
            }
        }
        // External splice fittings under the crossing, not in the headset/hand envelope.
        foreach(float z in new[]{19.84f,21.35f,23.28f})
        {
            m.Round(f.Patch,new(-4.606f,2.804f,z),new(.072f,.306f,.526f),.022f);
            m.Round(f.Paint,new(-4.570f,2.81f,z),new(.066f,.191f,.336f),.017f);
            foreach(float dz in new[]{-.18f,.18f})
            foreach(float y in new[]{2.72f,2.89f})
                Bolt(m,f,new(-4.518f,y,z+dz),X,.0105f);
        }
        m.Cylinder(f.Stainless,new(-4.561f,2.702f,19.44f),new(-4.561f,2.702f,23.87f),.036f,14);
        m.Cylinder(f.Rubber,new(-4.551f,2.616f,19.71f),new(-4.551f,2.616f,23.70f),.025f,11);
    }

    private static void Threshold(MeshSet m,Finishes f,Transform root)
    {
        var warning=AssetDatabase.LoadAssetAtPath<Material>(Route+"ATX_TactileHazard.mat")??f.Warm;
        // Segmented flush cast plates: no physical bump, clear width and volume unchanged.
        for(int i=0;i<8;i++)
        {
            float x=-9.94f+i*.697f;
            m.Round(f.Rubber,new(x,3.0105f,23.974f),new(.686f,.018f,.316f),.007f);
            m.Round(f.Patch,new(x,3.021f,23.974f),new(.672f,.012f,.293f),.0055f);
            m.Round(warning,new(x,3.027f,24.036f),new(.646f,.006f,.041f),.0025f);
            foreach(float dx in new[]{-.282f,.282f})
            foreach(float dz in new[]{-.111f,.103f})Bolt(m,f,new(x+dx,3.028f,23.974f+dz),Y,.006f);
        }
        Plate(m,f,root,"TRANSFER 03",new(-10.204f,4.43f,22.09f),X,new(1.05f,.535f),
            AssetDatabase.LoadAssetAtPath<Material>(Route+"ATX_Maintenance.mat"),false);
    }

    private static void TransferWall(MeshSet m,Finishes f,Transform root)
    {
        // Existing north portal's west wing has its collider front at z26.00.
        // This liner fills only the blank interval between the west service set and the lift's approach.
        const float z=25.971f;
        for(int i=0;i<4;i++)
        {
            float x=-7.65f+i*.982f;
            m.Round(f.Paint,new(x,3.535f,z),new(.953f,.971f,.053f),.021f);
            m.Round(i==1?f.Paint:f.Patch,new(x,5.029f,z+.003f),new(.953f,1.947f,.051f),.024f);
            m.Round(f.Patch,new(x,3.125f,z-.033f),new(.953f,.183f,.041f),.017f);
            foreach(float dx in new[]{-.410f,.410f})
            foreach(float y in new[]{3.273f,3.924f,4.173f,5.916f})
                Bolt(m,f,new(x+dx,y,z-.030f),-Z,.0095f);
        }
        m.Round(f.Rubber,new(-6.18f,4.038f,z-.019f),new(3.88f,.074f,.052f),.016f);
        m.Round(f.Stainless,new(-6.18f,4.066f,z-.048f),new(3.88f,.031f,.035f),.012f);
        Plate(m,f,root,"TRANSFER INSPECTION",new(-6.34f,5.39f,z-.060f),-Z,new(1.59f,.815f),
            AssetDatabase.LoadAssetAtPath<Material>(Route+"ATX_Maintenance.mat"),false);
        var p=new Vector3(-5.18f,4.71f,z-.045f);
        m.Round(f.Rubber,p,new(.568f,1.071f,.080f),.037f);
        m.Round(f.Paint,p-Z*.051f,new(.518f,.996f,.067f),.028f);
        m.Round(f.Rubber,p+new Vector3(0,.248f,-.089f),new(.404f,.288f,.026f),.012f);
        for(int i=0;i<6;i++)m.Round(f.Stainless,p+new Vector3(0,.143f+i*.041f,-.110f),new(.358f,.012f,.026f),.005f);
        foreach(float x in new[]{-.122f,.122f})
        {
            var j=p+new Vector3(x,-.116f,-.089f);
            m.Cylinder(f.Patch,j,j-Z*.033f,.052f,20);
            m.Cylinder(f.Display,j-Z*.033f,j-Z*.036f,.039f,20);
            m.Round(x<0?f.Warm:f.Mint,j+new Vector3(0,.011f,-.039f),new(.032f,.009f,.006f),.003f);
        }
        foreach(float x in new[]{-.129f,.140f})
        {
            var a=p+new Vector3(x,-.506f,-.041f);
            m.Cylinder(f.Patch,a+Y*.037f,a-Y*.036f,.036f,14);
            m.Curve(f.Rubber,new[]{a,a-Y*.143f,a+new Vector3(-.019f,-.306f,-.022f),
                a+new Vector3(-.126f,-.448f,-.015f),a+new Vector3(-.175f,-.607f,.009f)},.014f,10);
        }
        m.Round(f.Paint,new(-5.36f,3.496f,z-.078f),new(.72f,.195f,.099f),.026f);
        Bolt(m,f,new(-5.61f,3.495f,z-.135f),-Z,.009f);
        Bolt(m,f,new(-5.10f,3.495f,z-.135f),-Z,.009f);
    }

    private static void Checkpoint(MeshSet m,Finishes f,Transform root)
    {
        var c=CoverB;
        m.Round(f.Rubber,c+Y*.112f,new(1.309f,.221f,1.207f),.045f);
        m.Round(f.Paint,c+Y*.548f,new(1.308f,.961f,1.193f),.079f);
        m.Round(f.Stainless,c+Y*1.043f,new(1.345f,.117f,1.232f),.033f);
        var center=c+new Vector3(-.212f,1.088f,-.186f);
        var tilt=Quaternion.Euler(6,0,0);
        m.Round(f.Paint,center,new(.579f,.064f,.629f),.022f,tilt);
        m.Round(f.Rubber,center+Y*.035f,new(.505f,.022f,.544f),.010f,tilt);
        m.Round(f.Display,center+Y*.044f+Z*.052f,new(.424f,.008f,.378f),.004f,tilt);
        for(int i=0;i<4;i++)
        {
            var p=center+new Vector3(.112f-i*.082f,.014f,-.216f);
            m.Round(i==0?f.Warm:f.Mint,p,new(.037f,.013f,.058f),.006f,tilt);
        }
        var pad=c+new Vector3(.326f,1.109f,-.074f);
        m.Round(f.Rubber,pad,new(.205f,.022f,.345f),.011f);
        m.Round(f.Ceramic,pad+Y*.015f,new(.180f,.008f,.309f),.0038f);
        for(int i=0;i<3;i++)m.Round(f.Warm,pad+Y*.021f+Z*(.107f+i*.018f),new(.117f-i*.024f,.002f,.004f),.001f);
        foreach(float dx in new[]{-.47f,.49f})
        {
            m.Round(f.Patch,c+new Vector3(dx,.442f,-.585f),new(.256f,.624f,.065f),.026f);
            foreach(float y in new[]{.269f,.634f})Bolt(m,f,c+new Vector3(dx,y,-.619f),-Z,.009f);
        }
        var grill=c+new Vector3(.126f,.350f,-.597f);
        m.Round(f.Rubber,grill,new(.449f,.276f,.045f),.022f);
        for(int i=0;i<7;i++)
            m.Round(f.Stainless,grill+new Vector3(0,-.099f+i*.032f,-.024f),new(.391f,.011f,.015f),.005f);
        var side=c+new Vector3(.654f,.555f,.09f);
        m.Round(f.Rubber,side,new(.022f,.660f,.741f),.011f);
        m.Round(f.Paint,side+X*.014f,new(.015f,.608f,.689f),.007f);
        foreach(float y in new[]{-.226f,.217f})
        foreach(float z in new[]{-.245f,.245f})Bolt(m,f,side+new Vector3(.024f,y,z),X,.0075f);
        Plate(m,f,root,"CONTROL 03",c+new Vector3(.11f,.825f,-.603f),-Z,new(.694f,.265f),
            AssetDatabase.LoadAssetAtPath<Material>(Route+"ATX_Gallery.mat"),true);
    }

    private static void Plate(MeshSet m,Finishes f,Transform root,string label,Vector3 p,Vector3 face,Vector2 size,Material art,bool warm)
    {
        var q=Quaternion.LookRotation(face);
        Vector3 u=q*X, v=q*Y;
        m.Round(f.Patch,p,new(size.x+.052f,size.y+.047f,.052f),.019f,q);
        m.Round(f.Rubber,p+face*.028f,new(size.x+.013f,size.y+.014f,.015f),.007f,q);
        foreach(float s in new[]{-1f,1f})
            Bolt(m,f,p+face*.029f+u*(s*(size.x*.5f+.012f)),face,.0064f);
        if(art)
        {
            Vector3 a=p+face*.037f;
            m.Quad(art,a-u*size.x*.5f-v*size.y*.5f,a+u*size.x*.5f-v*size.y*.5f,
                a+u*size.x*.5f+v*size.y*.5f,a-u*size.x*.5f+v*size.y*.5f,new Vector2(-1,1),new Vector2(1,0));
        }
        else
        {
            var go=new GameObject(label,typeof(RectTransform));
            go.transform.SetParent(root,false);
            go.transform.SetPositionAndRotation(p+face*.039f,Quaternion.LookRotation(-face));
            var t=go.AddComponent<TextMeshPro>();
            var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/Resources/Fonts/TechnoDeath UI SDF.asset");
            if(font!=null)t.font=font;
            t.rectTransform.sizeDelta=size;
            t.fontSize=Mathf.Min(.49f,size.y*3.26f);
            t.alignment=TextAlignmentOptions.Center;
            t.color=warm?new Color(.97f,.81f,.56f):new Color(.75f,.91f,.92f);
            t.characterSpacing=3.0f;t.textWrappingMode=TextWrappingModes.NoWrap;t.text=label;t.raycastTarget=false;
        }
    }

    // Spun enamel station luminaire with a recessed warm/cool aperture; profile is modelled
    // inside and out. Faceted bracket and glass use separate materials so the entire hood never glows.
    private static void Fixture(MeshSet m,Finishes f,Vector3 lamp,Vector3 aim,bool warm)
    {
        var q=Quaternion.LookRotation(aim-lamp);
        var a=q*X;var b=q*Y;var axis=q*Z;
        const float ceiling=6.446f;
        Vector3 Pole(float d)=>lamp+axis*d;
        Vector3 Ring(float angle,float r,float d)=>Pole(d)+(a*Mathf.Cos(angle)+b*Mathf.Sin(angle))*r;
        void Skin(Material mat,float r0,float d0,float r1,float d1,bool inside=false)
        {
            const int segments=36;
            for(int i=0;i<segments;i++)
            {
                float t=2f*Mathf.PI*i/segments,s=2f*Mathf.PI*(i+1)/segments;
                var p0=Ring(t,r0,d0);var p1=Ring(s,r0,d0);var p2=Ring(s,r1,d1);var p3=Ring(t,r1,d1);
                var uv=new Vector2(1f/segments,(Mathf.Abs(d0-d1)+Mathf.Abs(r0-r1))/.46f);
                var off=new Vector2(i/(float)segments,d0);
                if(inside) m.Quad(mat,p3,p2,p1,p0,uv,off); else m.Quad(mat,p0,p1,p2,p3,uv,off);
            }
        }
        m.Cylinder(f.Paint,Pole(-.222f),Pole(-.068f),.078f,24);
        Skin(f.Patch,.079f,-.076f,.148f,-.034f);
        Skin(f.Paint,.148f,-.034f,.249f,.076f);
        Skin(f.Paint,.249f,.076f,.287f,.158f);
        Skin(f.Patch,.287f,.158f,.299f,.177f);
        Skin(f.Stainless,.299f,.177f,.299f,.192f);
        Skin(f.Rubber,.299f,.192f,.286f,.192f);
        Skin(f.Stainless,.075f,.037f,.204f,.113f,true);
        Skin(f.Stainless,.204f,.113f,.286f,.192f,true);
        var lens=warm?f.HotLens:f.CoolLens;
        m.Cylinder(lens,Pole(.045f),Pole(.072f),.126f,36);
        // A rolled rim returns a dim halo sideways; the recessed core faces only the subject.
        Skin(warm?f.Warm:f.Mint,.286f,.157f,.290f,.160f);
        for(int i=0;i<3;i++)
        {
            float t=2*Mathf.PI*i/3f;
            m.Curve(f.Patch,new[]{Ring(t,.281f,.194f),Ring(t,.199f,.214f),Ring(t,.020f,.221f)},.0041f,8);
        }
        Vector3 yoke=Pole(-.135f);
        m.Cylinder(f.Stainless,yoke-a*.177f,yoke+a*.177f,.019f,14);
        foreach(float side in new[]{-1f,1f})
        {
            var pivot=yoke+a*side*.17f;
            var top=new Vector3(pivot.x,ceiling-.066f,pivot.z);
            m.Cylinder(f.Patch,pivot-a*.016f,pivot+a*.016f,.040f,16);
            m.Strut(f.Paint,pivot,top,.030f,.038f);
            m.Round(f.Paint,top+Y*.037f,new(.12f,.079f,.135f),.016f);
        }
        var end=Pole(-.216f);
        m.Curve(f.Rubber,new[]{new Vector3(end.x+.19f,ceiling-.008f,end.z+.10f),
            new(end.x+.19f,ceiling-.20f,end.z+.11f),end+new Vector3(.16f,-.025f,.11f),end},.0095f,10);
    }
    private static void Bolt(MeshSet m,Finishes f,Vector3 p,Vector3 normal,float r)
    {
        m.Cylinder(f.Patch,p-normal*.001f,p+normal*(r*.23f),r*1.03f,10);
        m.Cylinder(f.Stainless,p+normal*(r*.22f),p+normal*(r*.58f),r*.73f,6);
    }

    private static Transform Node(Transform parent,string name,Vector3 p)
    {
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);t.position=p;
        return t;
    }

    private static void Spot(Transform root,string label,Vector3 from,Vector3 aim,Color rgb,float intensity,float range,float degrees,float inner,bool shadow)
    {
        var t=Node(root,"Gallery practical / "+label,from);
        t.rotation=Quaternion.LookRotation(aim-from);
        var l=t.gameObject.AddComponent<Light>();
        l.type=LightType.Spot;l.color=rgb;l.intensity=intensity;l.range=range;
        l.spotAngle=degrees;l.innerSpotAngle=degrees*inner;
        l.shadows=shadow?LightShadows.Hard:LightShadows.None;
        if(shadow)
        {
            l.shadowStrength=.87f;l.shadowBias=.035f;l.shadowNormalBias=.095f;
            l.shadowNearPlane=.14f;l.shadowResolution=LightShadowResolution.Low;
        }
    }
    private sealed class Finishes
    {
        public readonly Material Paint, Patch, Stainless,Rubber,Seat,FabricDust,Paper,Display,Warm,Mint,Ceramic,HotLens,CoolLens;
        private readonly string folder;
        public Finishes(string dir)
        {
            folder=dir;
            Paint=From("CuredCerulean",Street+"CS_SteelPetrol.mat",new(1.13f,1.10f,1.00f),.018f,.43f,.50f);
            Patch=From("ZincWear",Street+"CS_PatchDeck.mat",new(.94f,.99f,1.065f),.24f,.37f,.56f);
            Stainless=Surface("DrawnSteel","BrushedMetal",new(.77f,.81f,.83f),.64f,.52f,.58f);
            Rubber=Surface("EPDM","Plastic_01",new(.168f,.177f,.181f),0,.28f,.61f);
            Seat=Surface("TransitUpholstery","Leather",new(.40f,.55f,.52f),0,.31f,.68f);
            FabricDust=From("TravelCanvas",Street+"CS_MarketFabric.mat",new(.62f,.473f,.35f),0,.21f,.54f);
            Paper=Solid("Ticket",new(.59f,.565f,.45f),.06f,.21f);
            Display=Solid("InstrumentGlass",new(.065f,.165f,.166f),.22f,.77f,new(.025f,.075f,.070f));
            Ceramic=Solid("CardSensor",new(.26f,.31f,.30f),.04f,.47f);
            Warm=Solid("AmberSegment",new(.57f,.34f,.16f),.03f,.42f,new(.61f,.295f,.085f));
            Mint=Solid("FrostSegment",new(.30f,.58f,.52f),.08f,.48f,new(.16f,.46f,.40f));
            // Explicit HDR unlit glass retains an actual radiant core even if Lit strips GI keywords.
            HotLens=Load("SodiumLensHDR",Shader.Find("Universal Render Pipeline/Unlit"));
            CoolLens=Load("OpalLensHDR",Shader.Find("Universal Render Pipeline/Unlit"));
            HotLens.SetColor("_BaseColor",new Color(4.35f,2.25f,.76f));
            CoolLens.SetColor("_BaseColor",new Color(1.40f,2.55f,3.38f));
            EditorUtility.SetDirty(HotLens);EditorUtility.SetDirty(CoolLens);
        }

        private Material From(string key,string donorPath,Color tint,float metal,float smooth,float bump)
        {
            var donor=AssetDatabase.LoadAssetAtPath<Material>(donorPath);
            if(donor==null)throw new InvalidOperationException("Gallery missing photo source "+donorPath);
            var m=Load(key,donor.shader);
            m.CopyPropertiesFromMaterial(donor);
            m.SetColor("_BaseColor",tint);
            m.SetFloat("_Cull",2);m.SetFloat("_BumpScale",bump);m.SetFloat("_OcclusionStrength",.48f);
            m.SetTexture("_MetallicGlossMap",null);m.DisableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);
            EditorUtility.SetDirty(m);
            return m;
        }
        private Material Surface(string key,string maps,Color tint,float metal,float gloss,float bump)
        {
            var m=Solid(key,tint,metal,gloss);
            var color=AssetDatabase.LoadAssetAtPath<Texture2D>(Studio+maps+"_A.png");
            var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(Studio+maps+"_N.png");
            if(color==null||normal==null)throw new InvalidOperationException("Missing gallery material maps for "+maps);
            m.SetTexture("_BaseMap",color);m.SetTexture("_BumpMap",normal);m.SetFloat("_BumpScale",bump);
            m.EnableKeyword("_NORMALMAP");EditorUtility.SetDirty(m);
            return m;
        }
        private Material Solid(string key,Color tint,float metal,float gloss,Color emit=default)
        {
            var m=Load(key,Shader.Find("Universal Render Pipeline/Lit"));
            m.SetColor("_BaseColor",tint);m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",gloss);
            if(emit.maxColorComponent>0)
            {
                m.SetColor("_EmissionColor",emit);m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags=MaterialGlobalIlluminationFlags.None;
            }
            EditorUtility.SetDirty(m);
            return m;
        }
        private Material Load(string key,Shader shader)
        {
            string name="AT_Gallery_"+key,path=folder+"/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(shader){name=name};AssetDatabase.CreateAsset(m,path);}
            if(m.shader!=shader)m.shader=shader;
            return m;
        }
    }

    private sealed class MeshSet
    {
        private readonly Dictionary<Material,Part> parts=new();
        public int Bins=>parts.Count;
        public int Triangles { get {int count=0;foreach(var p in parts.Values)count+=p.I.Count/3;return count;} }
        private Part Get(Material m)
        {
            if(!parts.TryGetValue(m,out var p))parts[m]=p=new();
            return p;
        }

        public void Round(Material m,Vector3 center,Vector3 dim,float radius,Quaternion q=default)
        {
            if(q==default)q=Quaternion.identity;
            Vector3 h=dim*.5f;
            radius=Mathf.Min(radius,h.x*.99f,h.y*.99f,h.z*.99f);
            var inner=h-Vector3.one*radius;
            int edge=radius>.022f?3:(radius>.009f?2:1);
            var p=Get(m);
            Face(X,Y,Z,h.x,h.y,h.z);
            Face(-X,Y,-Z,h.x,h.y,h.z);
            Face(Y,Z,X,h.y,h.z,h.x);
            Face(-Y,Z,-X,h.y,h.z,h.x);
            Face(Z,X,Y,h.z,h.x,h.y);
            Face(-Z,X,-Y,h.z,h.x,h.y);
            void Face(Vector3 n,Vector3 u,Vector3 v,float nn,float uu,float vv)
            {
                int width=2*edge+2,start=p.V.Count;
                for(int j=0;j<width;j++)
                for(int i=0;i<width;i++)
                {
                    float a=Coord(i,uu),b=Coord(j,vv);
                    var square=n*nn+u*a+v*b;
                    var clamp=new Vector3(Mathf.Clamp(square.x,-inner.x,inner.x),Mathf.Clamp(square.y,-inner.y,inner.y),Mathf.Clamp(square.z,-inner.z,inner.z));
                    var normal=(square-clamp).normalized;
                    p.Vertex(center+q*(clamp+normal*radius),q*normal,PaintUv(m,center,a,b,n));
                }
                for(int j=0;j<width-1;j++)
                for(int i=0;i<width-1;i++)
                {
                    int s=start+j*width+i;
                    p.Face(s,s+1,s+1+width,s+width);
                }
            }
            float Coord(int i,float extent)=>
                i<=edge ? -extent+radius*i/edge : extent-radius*(2*edge+1-i)/edge;
        }

        private static Vector2 PaintUv(Material m,Vector3 origin,float u,float v,Vector3 axis)
        {
            string s=m.name;
            float metres=s.Contains("Cerulean")?1.38f:s.Contains("Zinc")?1.8f:s.Contains("Canvas")?.33f:s.Contains("Upholstery")?.64f:.92f;
            if(s.EndsWith("DrawnSteel",StringComparison.Ordinal))return new((u-v*4f)*.677f,(u+v*4f)*.677f);
            float a=(origin.x*.329f+origin.z*.195f)%1f,b=(origin.y*.624f+origin.z*.079f)%1f;
            return new(u/metres+a+axis.x*.11f,v/metres+b+axis.z*.07f);
        }

        public void Strut(Material m,Vector3 a,Vector3 b,float w,float h)
        {
            Round(m,(a+b)*.5f,new(w,h,(b-a).magnitude+.005f),Mathf.Min(.016f,w*.28f),Quaternion.LookRotation(b-a));
        }

        public void Cylinder(Material m,Vector3 a,Vector3 b,float r,int sides)
        {
            var axis=(b-a).normalized;
            var normal=Mathf.Abs(axis.y)>.92f?X:Vector3.Cross(axis,Y).normalized;
            Curve(m,new[]{a,b},r,sides,normal);
            Cap(a,-axis);Cap(b,axis);
            void Cap(Vector3 at,Vector3 n)
            {
                var p=Get(m);int c=p.V.Count;
                var d=Vector3.Cross(n,normal).normalized;
                p.Vertex(at,n,new(.5f,.5f));
                for(int i=0;i<sides;i++)
                {
                    float t=i*2*Mathf.PI/sides;
                    p.Vertex(at+(normal*Mathf.Cos(t)+d*Mathf.Sin(t))*r,n,new(.5f+Mathf.Cos(t)*.5f,.5f+Mathf.Sin(t)*.5f));
                }
                for(int i=0;i<sides;i++)p.Tri(c,c+1+i,c+1+(i+1)%sides);
            }
        }

        public void Curve(Material m,Vector3[] samples,float r,int sides,Vector3 normal=default)
        {
            // Parallel-transport the section as the bend changes direction; shares vertex normals across joins.
            var p=Get(m);int start=p.V.Count,width=sides+1;
            float dist=0;
            for(int j=0;j<samples.Length;j++)
            {
                var a=samples[Mathf.Max(0,j-1)];var b=samples[Mathf.Min(samples.Length-1,j+1)];
                var tangent=(b-a).normalized;
                if(normal==default)normal=Mathf.Abs(tangent.y)>.94f?X:Y;
                normal=Vector3.ProjectOnPlane(normal,tangent).normalized;
                if(normal.sqrMagnitude<.25f)normal=Vector3.Cross(tangent,Mathf.Abs(tangent.x)>.85f?Z:X).normalized;
                var d=Vector3.Cross(tangent,normal).normalized;
                dist+=Vector3.Distance(samples[j],a);
                for(int i=0;i<=sides;i++)
                {
                    float t=i*2*Mathf.PI/sides;var n=normal*Mathf.Cos(t)+d*Mathf.Sin(t);
                    p.Vertex(samples[j]+n*r,n,new Vector2((float)i/sides,dist*1.2f));
                }
                if(j==0)continue;
                int s=start+(j-1)*width;
                for(int i=0;i<sides;i++)p.Face(s+i,s+i+1,s+i+1+width,s+i+width);
            }
        }

        public void Quad(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Vector2 scale,Vector2 offset)
        {
            var p=Get(m);int i=p.V.Count;var n=Vector3.Cross(b-a,d-a).normalized;
            p.Vertex(a,n,offset);p.Vertex(b,n,offset+new Vector2(scale.x,0));
            p.Vertex(c,n,offset+scale);p.Vertex(d,n,offset+new Vector2(0,scale.y));p.Face(i,i+1,i+2,i+3);
        }

        public void Save(Transform parent,string folder,string band)
        {
            foreach(var pair in parts)
            {
                var name="AT_Gallery_"+band+"_"+pair.Key.name.Replace("AT_Gallery_","").Replace(" ","_");
                var path=folder+"/"+name+".asset";
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(m==null){m=new Mesh(){name=name};AssetDatabase.CreateAsset(m,path);}
                m.Clear();
                m.indexFormat=pair.Value.V.Count>ushort.MaxValue?IndexFormat.UInt32:IndexFormat.UInt16;
                m.SetVertices(pair.Value.V);m.SetNormals(pair.Value.N);
                m.SetUVs(0,pair.Value.U);m.SetTriangles(pair.Value.I,0);
                m.RecalculateTangents();m.RecalculateBounds();EditorUtility.SetDirty(m);
                var t=Node(parent,name,Vector3.zero);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                var mr=t.gameObject.AddComponent<MeshRenderer>();mr.sharedMaterial=pair.Key;
                mr.lightProbeUsage=LightProbeUsage.Off;
                mr.reflectionProbeUsage=ReflectionProbeUsage.BlendProbes;
                mr.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
                mr.receiveShadows=true;
                // Only solid, local close-up silhouettes enter the amber light's shadow pass.
                bool silhouette=band=="Observation" && (pair.Key.name.EndsWith("_CuredCerulean",StringComparison.Ordinal)
                    || pair.Key.name.EndsWith("_TransitUpholstery",StringComparison.Ordinal)
                    || pair.Key.name.EndsWith("_TravelCanvas",StringComparison.Ordinal));
                mr.shadowCastingMode=silhouette?ShadowCastingMode.On:ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);
            }
        }
        private sealed class Part
        {
            public readonly List<Vector3> V=new(),N=new();
            public readonly List<Vector2> U=new();
            public readonly List<int> I=new();
            public void Vertex(Vector3 p,Vector3 n,Vector2 u){V.Add(p);N.Add(n);U.Add(u);}
            public void Tri(int a,int b,int c){I.Add(a);I.Add(b);I.Add(c);}
            public void Face(int a,int b,int c,int d){Tri(a,b,c);Tri(a,c,d);}
        }
    }
}
