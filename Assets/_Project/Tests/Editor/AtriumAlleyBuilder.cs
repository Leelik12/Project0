using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>A dense street built under the existing Atrium: no runtime generator or alternate scene.</summary>
public static class AtriumAlleyBuilder
{
    public const string RootName = "ALLEY / НИЖНИЙ ТОРГОВЫЙ ПРОУЛОК";
    private const string Mats = "Assets/_Project/Art/CyberStreet/";
    private const string Signs = Mats+"AlleySigns/";
    private const string Art = "Assets/_Project/Art/Atrium/";

    public static void Build(Transform geometry,Transform visual,string folder)
    {
        Transform alley=Child(visual,RootName,Vector3.zero);
        Transform blocking=Child(geometry,"ALLEY / физические корпуса",Vector3.zero);
        var font=Resources.Load<TMPro.TMP_FontAsset>("Fonts/TechnoDeath UI SDF");
        var finishes=new AtriumAlleyFinishes(folder);
        var mesh=new Batch();
        var iron=finishes.Powder;
        var rust=Read("CS_SteelOcher",Mat("Ocher",new(.27f,.15f,.088f),.15f,.47f));
        var concrete=Read("CS_GlossGrime",Mat("Concrete",new(.34f,.34f,.31f),.15f,.42f));
        var patch=Read("CS_PatchDeck",Mat("Galvanized",new(.33f,.34f,.31f),.38f,.37f));
        var canvas=Read("CS_MarketFabric",Mat("Canvas",new(.30f,.21f,.14f),.03f,.64f));
        var tar=finishes.Rubber;
        var nickel=finishes.Post;
        var frost=Mat("OpaqueGlass",new(.44f,.56f,.50f),.11f,.29f);
        var mint=Mat("FrostMint",new(.58f,1.10f,.92f),0,.41f,true);
        var amber=Mat("WarmGlass",new(1.63f,.78f,.31f),0,.33f,true);
        var ivory=Mat("IvoryGlass",new(1.55f,1.26f,.96f),0,.33f,true);
        var pink=Mat("MutedRose",new(1.6f,.37f,.59f),0,.33f,true);

        // Shop-front cross-section: local u spans the bay, furniture recedes along -normal.
        var leftFood=new Bay(new Vector3(-2.01f,0,10.63f),Vector3.forward,Vector3.right,2.25f,1.56f);
        var leftRepair=new Bay(new Vector3(-2.29f,0,13.34f),Vector3.forward,Vector3.right,2.74f,1.79f);
        var rightClinic=new Bay(new Vector3(2.28f,0,11.98f),Vector3.back,Vector3.left,2.82f,1.92f);

        Food(leftFood);
        mesh.Save(alley,folder,"Food"); mesh=new Batch();
        Repair(leftRepair);
        mesh.Save(alley,folder,"Repair"); mesh=new Batch();
        Clinic(rightClinic);
        RecessedSideEntrance(new Vector3(2.42f,0,9.97f));
        mesh.Save(alley,folder,"Clinic"); mesh=new Batch();
        UpperServices();
        Portal();

        Transform bench=Child(alley,"ALLEY / VFX WORKBENCH",new(-2.88f,0,13.18f));
        bench.rotation=Quaternion.Euler(0,90,0);
        if(Import("UndercityCyberRepairBench",bench)==null)BenchFallback(leftRepair);
        Child(alley,"ALLEY / FOOD COUNTER",new(-3.03f,0,10.43f));
        Child(alley,"ALLEY / RETAIL STOOLS",new(-2.67f,0,11.50f));
        Child(alley,"ALLEY / SERVICE CRATES",new(-2.72f,0,15.46f));
        Child(alley,"ALLEY / VENT STACK",new(-3.74f,0,15.16f));
        Child(alley,"ALLEY / CLINIC PROPS",new(3.77f,0,13.07f));
        Child(alley,"ALLEY / EAST CLUTTER",new(4.38f,0,9.79f));

        Practical("Steam enamel pendant",leftFood.P(-.28f,2.43f,-.21f),
            leftFood.P(-.28f,2.08f,-.08f),leftFood.P(.07f,1.00f,-.26f),iron,ivory,
            new Color(1f,.65f,.34f),.155f,3.8f,2.85f,78f,true);
        Practical("Synapse bench task head",leftRepair.P(-.28f,2.55f,-.09f),
            leftRepair.P(-.28f,2.20f,.00f),leftRepair.P(.20f,.97f,-.51f),finishes.Post,pink,
            new Color(.84f,.48f,.65f),.109f,3.75f,2.85f,56f);
        Practical("RX inspection pendant",rightClinic.P(.04f,2.46f,.00f),
            rightClinic.P(.04f,2.14f,.09f),rightClinic.P(-.14f,1.17f,-.44f),iron,mint,
            new Color(.45f,.85f,.91f),.122f,3.35f,2.7f,75f);
        // Hanger cantilevered from the exhaust upper beam, not a lamp floating in the walkway.
        var ventSocket=new Vector3(-.57f,4.35f,16.18f);
        mesh.Tube(iron,new Vector3(-.57f,4.35f,16.83f),ventSocket,.026f,10);
        mesh.Tube(nickel,new Vector3(-.57f,4.08f,16.74f),ventSocket,.014f,8);
        Practical("Portal sodium downlight",ventSocket,new Vector3(-.57f,3.81f,16.15f),
            new Vector3(-.27f,.10f,15.10f),iron,amber,new Color(1f,.55f,.26f),.164f,9.3f,4.85f,46f);
        mesh.Save(alley,folder,"Common");

        Plug("AtriumServiceDressing","Install",alley);
        Plug("AtriumAlleyAtmosphere","Build",alley);
        AtriumAlleyFinishes.ConfigureReflection(alley);
        var foodDress=alley.Find("ALLEY / DENSE SERVICE DETAIL");
        if(foodDress!=null)
        foreach(var renderer in foodDress.GetComponentsInChildren<MeshRenderer>(true))
            if(renderer.name.StartsWith("01 FOOD",StringComparison.Ordinal) || renderer.name.StartsWith("05 CLINIC",StringComparison.Ordinal))
                renderer.shadowCastingMode=ShadowCastingMode.On;

        Preview("CAM / 07 Торговый проулок",new(.13f,1.65f,9.47f),new(-.86f,1.95f,16.34f));
        Preview("CAM / 08 Портал и мастерская",new(.78f,1.64f,12.15f),new(-1.17f,1.84f,15.94f));
        Preview("CAM / 09 Уличная аптека",new(-1.20f,1.61f,10.12f),new(2.35f,1.59f,12.08f));
        Debug.Log($"ATRIUM_ALLEY storefronts=3 camera=3 meshes={mesh.Count} colliders={blocking.childCount}; dense detail lies off the VR routes.");

        void Food(Bay b)
        {
            // Patchwork take-out front. Open counter and shelves, red corrugation, real steam piping.
            Back(b,concrete,2.42f);
            Solid(b.P(0,.52f,-.21f),new(.49f,1.04f,b.Width-.22f),"Уличная кухня / прилавок");
            // A working stainless counter over removable painted cabinet fronts, not vent bars.
            // Back of the carcass and the collision profile stay in exactly the old positions.
            Bar(b,.02f,.52f,-.2825f,b.Width-.21f,1.04f,.435f,finishes.FoodPaint);
            Bar(b,.006f,.627f,-.059f,1.984f,.788f,.012f,tar);
            FoodFront(b,-.407f,.872f,1.148f,.279f,0); // shallow service drawer
            FoodFront(b,-.407f,.485f,1.148f,.475f,1); // deep pan drawer
            FoodFront(b,.602f,.628f,.814f,.771f,2); // separate utility door
            FoodPull(b,-.407f,.861f,.145f,false);
            FoodPull(b,-.407f,.555f,.179f,false);
            FoodPull(b,.307f,.759f,.101f,true);
            Bar(b,.02f,.086f,-.033f,b.Width-.257f,.141f,.022f,finishes.Kick);
            Bar(b,.02f,1.06f,-.13f,b.Width+.02f,.091f,.67f,finishes.Worktop);
            Bar(b,.02f,1.045f,.209f,b.Width+.007f,.046f,.024f,finishes.WorktopLip);
            Bar(b,-.29f,1.053f,-1.01f,1.49f,.074f,.71f,finishes.Worktop);
            Bar(b,-.29f,.538f,-1.09f,1.35f,.995f,.49f,iron);
            Eave(b,2.48f,1.04f,rust,iron);
            RamenBlade(b);
            Bar(b,0,2.19f,-.35f,b.Width-.14f,.061f,.063f,iron);
            FaceSign(b,"AL_Noodles",.05f,2.72f,1.08f,1.73f,.62f,"STEAM / NIGHT NOODLES",amber,true);
            for(int i=0;i<2;i++)
            {
                float y=1.36f+i*.51f;
                Bar(b,-.22f,y,-1.23f,1.19f,.065f,.46f,iron);
                var localSurface=alley.InverseTransformPoint(b.P(-.22f,y+.0325f,-1.23f));
                var localFacing=Quaternion.Inverse(alley.rotation)*Quaternion.LookRotation(b.Front);
                AtriumShelfProvisions.Build(alley,localSurface,localFacing,1.10f,i);
            }
            // Countertop cookware is supplied by the authored kitchen kit; only the extractor stays here.
            mesh.Tube(iron,b.P(.81f,1.47f,-1.27f),b.P(.81f,2.31f,-1.27f),.118f,12);
            mesh.Tube(iron,b.P(.81f,2.31f,-1.27f),b.P(.38f,2.31f,-1.14f),.115f,12);
            FaceSign(b,"AL_StreetNotice",-1.02f,1.58f,.012f,.312f,.45f,"",amber,false);
        }

        void FoodFront(Bay b,float x,float y,float width,float height,int panel)
        {
            // Pressed sheet-metal face with softly clipped corners and a real recessed shadow reveal.
            // Atlas offsets keep adjacent drawer faces from sharing identical scuff placement.
            const float edge=.005f;
            Vector2 uvOrigin=new(.12f+panel*.23f,.16f+panel*.16f);
            var rim=Ring(width*.5f,height*.5f,.012f,-.043f);
            var face=Ring(width*.5f-edge,height*.5f-edge,.008f,-.036f);
            var returnLip=Ring(width*.5f,height*.5f,.012f,-.059f);
            var uv=new Vector2[8];
            for(int i=0;i<8;i++)
            {
                Vector3 p=face[i]-b.P(x,y,-.036f);
                uv[i]=uvOrigin+new Vector2(Vector3.Dot(p,b.Right),p.y)*.87f;
            }
            mesh.FanBackwards(finishes.FoodPaint,b.P(x,y,-.036f),face,uvOrigin,uv);
            for(int i=0;i<8;i++)
            {
                int next=(i+1)%8;
                mesh.Quad(finishes.FoodPaint,rim[i],rim[next],returnLip[next],returnLip[i],new Rect(uvOrigin.x,uvOrigin.y,.38f,.016f));
                if(i==0||i==2)
                {
                    float bite=.055f+(panel*.013f);
                    float start=i==0?.79f-panel*.16f:.16f+panel*.24f;
                    Bevel(finishes.FoodPaint,0,start);
                    Bevel(finishes.Post,start,start+bite);
                    Bevel(finishes.FoodPaint,start+bite,1);
                }
                else Bevel(finishes.FoodPaint,0,1);

                void Bevel(Material m,float t0,float t1)
                {
                    mesh.Quad(m,Vector3.Lerp(face[i],face[next],t0),Vector3.Lerp(face[i],face[next],t1),
                        Vector3.Lerp(rim[i],rim[next],t1),Vector3.Lerp(rim[i],rim[next],t0),
                        new Rect(uvOrigin.x+t0*.52f,uvOrigin.y,(t1-t0)*.52f,.008f));
                }
            }

            Vector3[] Ring(float w,float h,float clip,float d) => new[]
            {
                b.P(x-w+clip,y-h,d), b.P(x+w-clip,y-h,d), b.P(x+w,y-h+clip,d),
                b.P(x+w,y+h-clip,d), b.P(x+w-clip,y+h,d), b.P(x-w+clip,y+h,d),
                b.P(x-w,y+h-clip,d), b.P(x-w,y-h+clip,d)
            };
        }

        void FoodPull(Bay b,float x,float y,float halfSpan,bool vertical)
        {
            const float face=-.035f;
            const float bend=.029f;
            const float lead=.013f;
            const int bends=7;
            var center=b.P(x,y,face);
            Vector3 along=vertical?Vector3.up:b.Right, across=vertical?b.Right:Vector3.up;
            var path=new List<Vector3>(2*bends+4) { At(-halfSpan,.006f) };
            for(int i=0;i<=bends;i++)
            {
                float a=Mathf.PI*(1f-i/(2f*bends));
                path.Add(At(-halfSpan+bend+bend*Mathf.Cos(a),lead+bend*Mathf.Sin(a)));
            }
            for(int i=0;i<=bends;i++)
            {
                float a=Mathf.PI*(.5f-i/(2f*bends));
                path.Add(At(halfSpan-bend+bend*Mathf.Cos(a),lead+bend*Mathf.Sin(a)));
            }
            path.Add(At(halfSpan,.006f));
            mesh.Sweep(finishes.Worktop,path,across,.0095f,.0067f,16);
            foreach(float sign in new[]{-1f,1f})
            {
                Vector3 foot=At(sign*halfSpan,0);
                // The nitrile seat and satin washer sit down on the face. The shank disappears into the boss.
                mesh.RoundTube(tar,foot-b.Front*.001f,foot+b.Front*.0025f,.0189f,16,true);
                mesh.RoundTube(finishes.Post,foot+b.Front*.0025f,foot+b.Front*.0084f,.0168f,16,true);
                Vector3 screw=foot+across*.023f;
                mesh.RoundTube(finishes.WorktopLip,screw-b.Front*.0002f,screw+b.Front*.0024f,.0047f,10,true);
                Vector3 slot=screw+b.Front*.0026f;
                var diag=(along+across*.44f).normalized;
                mesh.Tube(tar,slot-diag*.003f,slot+diag*.003f,.00065f,6);
            }
            Vector3 At(float alongOffset,float depth)=>center+along*alongOffset+b.Front*depth;
        }

        void Repair(Bay b)
        {
            // The bay is recessed 28 cm, split into a bench and a shuttered parts alcove.
            Back(b,iron,2.69f);
            Eave(b,2.62f,.70f,patch,iron);
            Bar(b,-.31f,2.36f,-.12f,1.48f,.039f,.075f,iron);
            FaceSign(b,"AL_Implant",.06f,2.93f,.79f,2.16f,.847f,"SYNAPSE / WETWARE SERVICE",pink,true);
            Solid(b.P(-1.07f,.34f,-.62f),new(.59f,.68f,.53f),"Мастерская / закрытая тумба");
            Bar(b,-1.07f,.34f,-.62f,.59f,.68f,.53f,patch);
            for(int row=0;row<5;row++) Bar(b,-1.07f,.195f+row*.075f,-.349f,.44f,.018f,.015f,tar);
            for(int j=0;j<6;j++)
            {
                float x=-1.08f+.32f*j;
                mesh.Cable(tar,b.P(x,2.45f,-.33f),b.P(x+.33f,2.41f,-.97f),.105f+(j%3)*.035f,.022f);
            }
            mesh.Tube(nickel,b.P(1.21f,.19f,-.08f),b.P(1.21f,2.52f,-.08f),.065f);
            for(int k=0;k<4;k++)
                mesh.Tube(iron,b.P(1.21f,.51f+k*.55f,-.08f),b.P(1.21f,.57f+k*.55f,-.08f),.081f);
            FaceSign(b,"AL_Warning",1.14f,1.31f,.021f,.42f,.21f,"",pink,false);
        }

        void Clinic(Bay b)
        {
            // High inset screen and tinted openings, layered drug inventory, adjacent exchange.
            Back(b,concrete,2.57f);
            Bar(b,0,.49f,-.42f,b.Width-.21f,.98f,.54f,finishes.ClinicPaint);
            Bar(b,0,.079f,-.140f,b.Width-.268f,.14f,.023f,finishes.Kick);
            Solid(b.P(0,.489f,-.42f),new(.54f,.98f,b.Width-.24f),"Аптека / нижний корпус");
            Bar(b,0,1.016f,-.36f,b.Width+.01f,.077f,.73f,finishes.Worktop);
            Bar(b,0,1.005f,.016f,b.Width-.009f,.041f,.020f,finishes.WorktopLip);
            Bar(b,-.92f,.909f,-1.48f,1.23f,.070f,.72f,finishes.Worktop);
            Bar(b,-.92f,.47f,-1.55f,1.13f,.87f,.52f,iron);
            for(int j=0;j<3;j++)
            {
                float xx=-.86f+.86f*j;
                Bar(b,xx,1.60f,-1.13f,.72f,.87f,.091f,tar);
                Bar(b,xx,1.60f,-1.073f,.606f,.72f,.028f,frost);
                Bar(b,xx,1.93f,-1.048f,.598f,.041f,.029f,mint);
                for(int k=0;k<4;k++)
                    Bar(b,xx-.19f+k*.12f,1.48f+k%2*.085f,-.987f,.085f,.255f,.067f,k==2?rust:nickel);
            }
            Eave(b,2.52f,.81f,iron,patch);
            for(int j=0;j<2;j++)Bar(b,j==0?-.69f:.65f,2.34f,-.25f,.982f,.048f,.058f,iron);
            FaceSign(b,"AL_Pharmacy",.31f,2.91f,.86f,1.74f,.94f,"RX/24 / DISPENSARY",mint,true);
            FaceSign(b,"AL_Battery",-1.12f,1.39f,.04f,.64f,.28f,"",mint,false);
            var glass=new Vector3(b.Origin.x-.10f,1.19f,11.39f);
            // Supply shelf and its existing ItemPickupTrigger remain at x1.7.
            mesh.Tube(iron,glass+new Vector3(.26f,-.89f,-.72f),glass+new Vector3(.26f,1.14f,-.72f),.055f);
            mesh.Tube(iron,glass+new Vector3(.26f,-.89f,.72f),glass+new Vector3(.26f,1.14f,.72f),.055f);
        }
        void RecessedSideEntrance(Vector3 p)
        {
            // Angled shutter between the first ramp and clinic. A second facade line is
            // deliberately recessed so the entrance is not a flat axial corridor.
            Quaternion q=Quaternion.Euler(0,20,0);
            mesh.Block(tar,p+new Vector3(.74f,1.22f,-.21f),new(.09f,2.38f,1.25f),q);
            mesh.Block(iron,p+new Vector3(.64f,1.24f,-.21f),new(.19f,2.48f,1.42f),q);
            for(int j=0;j<14;j++)mesh.Block(j%4==0?nickel:patch,
                p+new Vector3(.50f,.20f+j*.14f,-.21f),new(.041f,.058f,1.22f),q);
            mesh.Tube(amber,p+new Vector3(.46f,2.34f,-.87f),p+new Vector3(.46f,2.34f,.45f),.027f,9);
            Solid(p+new Vector3(.63f,1.18f,-.23f),new(.20f,2.36f,1.23f),"Шторка обменника");
        }

        void UpperServices()
        {
            // There really is a second storey above the shops: enclosed service rooms, a
            // grated catwalk and exterior braces instead of a low rectangular ceiling slab.
            var q=Quaternion.identity;
            for(int i=0;i<5;i++)
            {
                float z=9.81f+i*1.30f;
                mesh.Block(i%2==0?iron:patch,new Vector3(-3.22f,3.46f,z),new(2.45f,.13f,1.26f),q);
                mesh.Block(i%2==0?concrete:iron,new Vector3(-3.55f,4.35f,z),new(.17f,1.61f,1.23f),q);
                mesh.Block(tar,new Vector3(-3.442f,4.35f,z),new(.037f,.70f,.97f),q);
                mesh.Block(i%3==2?mint:ivory,new Vector3(-3.413f,4.35f,z),new(.025f,.62f,.85f),q);
                for(int l=0;l<4;l++)
                    mesh.Block(iron,new Vector3(-3.392f,4.11f+l*.16f,z),new(.071f,.043f,.91f),q);
                mesh.Tube(tar,new Vector3(-2.01f,3.49f,z-.57f),new Vector3(-2.01f,4.30f,z-.57f),.037f);
                mesh.Tube(nickel,new Vector3(-2.02f,3.51f,z-.57f),new Vector3(-3.48f,2.62f,z-.57f),.046f);
                for(int rail=0;rail<7;rail++)
                    mesh.Block(patch,new Vector3(-2.32f,3.367f,z-.48f+rail*.16f),new(1.16f,.027f,.035f),q);
            }
            mesh.Tube(iron,new Vector3(-2.01f,4.286f,9.12f),new Vector3(-2.01f,4.286f,15.73f),.043f,11);
            mesh.Tube(nickel,new Vector3(-2.01f,3.85f,9.14f),new Vector3(-2.01f,3.85f,15.73f),.030f,9);
            mesh.Tube(tar,new Vector3(-2.01f,3.47f,9.12f),new Vector3(-2.01f,3.47f,15.73f),.046f);
            for(int j=0;j<3;j++)
            {
                float z=9.86f+j*2.7f;
                mesh.Tube(iron,new Vector3(-2.01f,4.61f,z),new Vector3(3.43f,4.70f,z+.27f),.067f,10);
                mesh.Tube(nickel,new Vector3(-2.01f,4.61f,z),new Vector3(2.91f,4.32f,z+.27f),.027f);
                for(int k=0;k<4;k++)
                    mesh.Cable(tar,new Vector3(-1.91f,4.71f,z+.091f*k),
                        new Vector3(3.42f,4.48f,z+.25f+.14f*k),.28f+.04f*k,.017f);
            }
            mesh.Tube(tar,new Vector3(2.86f,3.23f,9.18f),new Vector3(2.85f,3.34f,14.06f),.100f);
            mesh.Tube(nickel,new Vector3(2.65f,3.40f,9.10f),new Vector3(2.61f,3.47f,14.21f),.052f);
            for(int j=0;j<3;j++)
            {
                float z=9.62f+j*1.45f;
                mesh.RoundTube(nickel,new Vector3(2.86f,3.24f,z),
                    new Vector3(2.86f,3.24f,z+.089f),.114f,11,false);
            }
            // Readable, single institutional banner seen from the lower y=1.65 m head height.
            var end=new Bay(new Vector3(-.16f,0,16.79f),Vector3.right,Vector3.back,1.62f,.88f);
            FaceSign(end,"AL_Warning",0,3.12f,.09f,1.22f,.61f,"",amber,false);
        }

        void Portal()
        {
            var p=new Vector3(-.30f,0,16.77f);
            mesh.Block(iron,p+new Vector3(0,2.04f,.47f),new(1.60f,4.08f,1.04f),Quaternion.identity);
            mesh.Block(patch,p+new Vector3(0,2.32f,-.088f),new(1.42f,3.44f,.13f),Quaternion.identity);
            Solid(p+new Vector3(0,1.87f,.40f),new(1.58f,3.74f,.85f),"Вытяжная шахта / торцевая");
            mesh.Block(tar,p+new Vector3(0,1.88f,-.158f),new(1.25f,1.54f,.05f),Quaternion.identity);
            // An actual visible industrial circulation fan and slatted intake behind the portal.
            Vector3 center=p+new Vector3(0,1.92f,-.20f);
            mesh.RoundTube(nickel,center,center+Vector3.back*.061f,.564f,30,false);
            mesh.RoundTube(tar,center+Vector3.back*.067f,center+Vector3.back*.086f,.507f,30,true);
            for(int blade=0;blade<7;blade++)
            {
                var q=Quaternion.Euler(0,0,blade*360f/7f+22f);
                mesh.Block(patch,center+q*new Vector3(0,.274f,-.093f),new(.142f,.385f,.027f),q);
            }
            mesh.RoundTube(nickel,center+Vector3.back*.10f,center+Vector3.back*.185f,.117f,17,true);
            for(int j=0;j<6;j++) mesh.Block(iron,p+new Vector3(0,1.48f+j*.173f,-.411f),new(1.13f,.043f,.04f),Quaternion.identity);
            foreach(float x in new[]{-.70f,.70f})
            {
                mesh.Tube(nickel,p+new Vector3(x,.3f,-.25f),p+new Vector3(x,3.52f,-.25f),.068f,12);
                mesh.Tube(ivory,p+new Vector3(x,.78f,-.34f),p+new Vector3(x,2.66f,-.34f),.025f,11);
            }
            mesh.Block(tar,p+new Vector3(0,3.63f,-.18f),new(1.41f,.53f,.09f),Quaternion.identity);
            FlushSign("AL_Exhaust",p+new Vector3(0,3.63f,-.236f),1.36f,.44f,amber);
            // Separate shaft fan, duct head and tucked cable trays frame rather than block the ramp.
            mesh.Block(iron,p+new Vector3(.34f,4.29f,.22f),new(2.06f,.46f,.79f),Quaternion.identity);
            mesh.Tube(patch,p+new Vector3(-.72f,4.42f,-.16f),p+new Vector3(1.38f,4.42f,-.16f),.073f,12);
            for(int s=0;s<3;s++)
                mesh.Cable(tar,p+new Vector3(-1.42f,4.51f,-.23f+s*.17f),p+new Vector3(1.21f,4.33f,-.23f+s*.17f),.21f,.028f);
            var guide=new Bay(new Vector3(.84f,0,15.45f),Vector3.right,Vector3.back,1.02f,.75f);
            FlushSign("AL_LiftGuide",guide.P(0,2.64f,.03f),1.01f,.303f,mint);
            mesh.Block(iron,guide.P(0,2.65f,-.064f),new(1.04f,.31f,.12f),Quaternion.identity);
            mesh.Tube(mint,guide.P(.14f,2.48f,.012f),guide.P(.55f,2.48f,.012f),.018f,8);
            mesh.Tube(mint,guide.P(.55f,2.48f,.012f),guide.P(.40f,2.62f,.012f),.018f,8);
        }


        // A light starts at the aperture, not in mid-air at the front of the shop.
        // Four reflector heads share the existing metal/glass batches; no runtime rigs, no collision.
        void Practical(string label, Vector3 socket, Vector3 lip, Vector3 aim, Material enamel, Material glass,
            Color tint, float radius, float power, float radiusOfInfluence, float angle, bool contact=false)
        {
            Vector3 axis=(aim-lip).normalized;
            Vector3 a=Vector3.Cross(axis,Mathf.Abs(axis.z)>.85f?Vector3.right:Vector3.forward).normalized;
            Vector3 b=Vector3.Cross(axis,a).normalized;
            float depth=radius*1.23f;
            Vector3 cap=lip-axis*depth;
            // Punched ceiling shoe, armoured supply line and a strain relief behind the lamp.
            mesh.RoundTube(nickel,socket-Vector3.up*.015f,socket+Vector3.up*.016f,.038f,12,true);
            mesh.Cable(tar,socket,cap,.020f,.010f);
            mesh.RoundTube(iron,cap-axis*.036f,cap+axis*.025f,radius*.265f,16,true);
            // Outer pressed housing, rolled edge and inner brushed reflector; emitter sits behind the lip.
            RingSection(enamel,1.00f,.24f,.82f,.47f);
            RingSection(enamel,.82f,.47f,.49f,.69f);
            RingSection(enamel,.49f,.69f,.10f,.98f);
            RingSection(nickel,.10f,.98f,0f,1f);
            RingSection(nickel,0f,1f,.012f,.935f);
            RingSection(nickel,.012f,.935f,.38f,.46f);
            RingSection(glass,.38f,.46f,.43f,.25f);
            Vector3 lamp=lip-axis*depth*.40f;
            mesh.RoundTube(glass,lamp-axis*.010f,lamp+axis*.010f,radius*.47f,20,true);
            // Protector wires at the aperture silhouette. Geometry remains readable at counter distance.
            for (int j=0;j<3;j++)
            {
                float t=j*Mathf.PI/3f;
                Vector3 v=a*Mathf.Cos(t)+b*Mathf.Sin(t);
                Vector3 left=lip-v*radius*.92f,right=lip+v*radius*.92f;
                Vector3 d=axis*.025f;
                mesh.Tube(iron,left,left+v*radius*.20f+d,.0035f,6);
                mesh.Tube(iron,left+v*radius*.20f+d,right-v*radius*.20f+d,.0035f,6);
                mesh.Tube(iron,right-v*radius*.20f+d,right,.0035f,6);
            }
            // Near clip starts beyond the guard wires; the dish itself cannot occlude its own beam.
            Light(alley,"Practical / "+label,lip+axis*.045f,aim,tint,power,radiusOfInfluence,angle,contact);

            void RingSection(Material material,float d0,float r0,float d1,float r1)
            {
                const int seg=24;
                for(int k=0;k<seg;k++)
                {
                    float t0=2*Mathf.PI*k/seg,t1=2*Mathf.PI*(k+1)/seg;
                    Vector3 u=a*Mathf.Cos(t0)+b*Mathf.Sin(t0),v=a*Mathf.Cos(t1)+b*Mathf.Sin(t1);
                    Vector3 c0=lip-axis*d0*depth,c1=lip-axis*d1*depth;
                    mesh.Quad(material,c0+u*(radius*r0),c0+v*(radius*r0),c1+v*(radius*r1),c1+u*(radius*r1),
                        new Rect((float)k/seg,d0,1f/seg,d1-d0));
                }
            }
        }
        void RamenBlade(Bay b)
        {
            // Profile sign above the canopy, aligned *along* the customer's approach.
            // Real glass/ties/connectors on one wire cage. No new collider or realtime light.
            var orange=Mat("NK_MandarinGlass",new(2.86f,.36f,.063f),0,.30f,true);
            var gold=Mat("NK_NoodleGlass",new(2.75f,1.30f,.39f),0,.30f,true);
            Vector3 P(float x,float y,float inset=0)=>b.P(-1.045f+inset,2.966f+y,.646f+x);
            void Trace(Material m,float thick,Vector2[] points,float inset=0,int faces=9)
            {
                for(int i=1;i<points.Length;i++)mesh.Tube(m,P(points[i-1].x,points[i-1].y,inset),P(points[i].x,points[i].y,inset),thick,faces);
            }
            // Off-axis standoffs, wiring loom, and 2 steel braces. No floating art.
            mesh.Tube(iron,P(-.58f,.26f,.035f),P(.297f,.26f,.035f),.018f,9);
            mesh.Tube(nickel,P(-.57f,.05f,.035f),P(-.24f,.26f,.035f),.013f,8);
            mesh.Tube(iron,P(-.58f,-.60f,.035f),P(-.58f,.30f,.035f),.025f,9);
            mesh.Tube(tar,P(-.47f,.25f,.052f),P(-.31f,-.06f,.052f),.012f,8);
            foreach(float x in new[]{-.20f,.21f}) mesh.Tube(nickel,P(x,.264f,.035f),P(x,.20f,.025f),.007f,7);
            var ring=new Vector2[49];for(int i=0;i<ring.Length;i++){float a=Mathf.PI*2*i/48f;ring[i]=new Vector2(Mathf.Cos(a)*.335f,Mathf.Sin(a)*.27f);}
            Trace(iron,.018f,ring,.026f,10);
            Trace(orange,.009f,new[]{new Vector2(-.221f,-.013f),new Vector2(.226f,-.013f)},-.009f);
            var bowl=new Vector2[22];for(int i=0;i<bowl.Length;i++){float a=Mathf.PI*i/(bowl.Length-1);bowl[i]=new Vector2(.208f*Mathf.Cos(a),-.036f-.119f*Mathf.Sin(a));}
            Trace(gold,.012f,bowl,-.01f);
            Trace(orange,.010f,new[]{new Vector2(-.076f,-.176f),new Vector2(.079f,-.176f)},-.01f);
            for(int j=0;j<3;j++)
            {
                var steam=new Vector2[10];for(int i=0;i<steam.Length;i++){float t=i/(float)(steam.Length-1);steam[i]=new Vector2(-.118f+j*.071f+.012f*Mathf.Sin(6f*t+j*.16f),.018f+t*(.125f+j*.015f));}
                Trace(orange,.009f,steam,-.010f);
            }
            Trace(gold,.007f,new[]{new Vector2(.08f,.021f),new Vector2(.244f,.109f)},-.011f);
            Trace(gold,.007f,new[]{new Vector2(.12f,.021f),new Vector2(.273f,.090f)},-.011f);
            foreach(float x in new[]{-.16f,0f,.16f})
               mesh.Tube(nickel,P(x,-.013f,.05f),P(x,-.013f,-.006f),.008f,8);
        }


        void BenchFallback(Bay b)
        {
            Bar(b,.17f,.49f,-.59f,1.39f,.98f,.54f,iron);
            Bar(b,.17f,1.021f,-.57f,1.52f,.065f,.66f,patch);
            Bar(b,.34f,1.35f,-.77f,.63f,.44f,.26f,tar);
            Bar(b,.34f,1.35f,-.62f,.48f,.34f,.025f,mint);
        }

        void Eave(Bay b,float height,float overhang,Material plate,Material rim)
        {
            // Real pressed corrugation, with a folded drip edge and rivets. Slight roll-off into the street.
            float full=b.Width+.23f;
            float start=-full*.5f;
            const int folds=25;
            for(int i=0;i<folds;i++)
            {
                float a=start+i*full/folds,d=start+(i+1)*full/folds;
                var r0=b.P(a,height+(i%2)*.034f,-.34f);
                var r1=b.P(d,height+((i+1)%2)*.034f,-.34f);
                var f0=b.P(a,height-.22f+(i%2)*.034f,overhang);
                var f1=b.P(d,height-.22f+((i+1)%2)*.034f,overhang);
                mesh.Quad(plate,r0,r1,f1,f0,new Rect(i*full/folds*.5f,0,full/folds*.5f,.69f));
                const float canvasRepeat=.34f;
                mesh.Quad(finishes.Canvas,f0,f1,r1,r0,new Rect(i*full/folds/canvasRepeat,0,full/folds/canvasRepeat,(.34f+overhang)/canvasRepeat));
                if(i%4==0)
                    mesh.Tube(nickel,f0+Vector3.down*.038f,f0+Vector3.down*.013f,.024f,7);
            }
            mesh.Tube(rim,b.P(start,height-.209f,overhang),b.P(-start,height-.209f,overhang),.039f,11);
            foreach(float x in new[]{start+.035f,-start-.035f})
                mesh.Tube(rim,b.P(x,height-.24f,overhang),b.P(x,height-.57f,-.13f),.029f,9);
        }

        void Back(Bay b,Material surface,float height)
        {
            Bar(b,0,height*.5f,-b.Depth,b.Width,height,.12f,surface);
            foreach(float x in new[]{-b.Width*.5f,b.Width*.5f})
            {
                Bar(b,x,height*.50f,-b.Depth*.49f,.12f,height,b.Depth,iron);
                Bar(b,x,height*.50f,.025f,.18f,height,.20f,finishes.Post);
                Bar(b,x,.17f,.04f,.24f,.27f,.26f,finishes.Kick);
            }
            Bar(b,0,height-.051f,-.03f,b.Width,.12f,.19f,iron);
        }

        void Bar(Bay b,float x,float y,float depth,float width,float height,float thickness,Material mat) =>
            mesh.Block(mat,b.P(x,y,depth),new(width,height,thickness),Quaternion.LookRotation(-b.Front));

        void Solid(Vector3 center,Vector3 size,string name)
        {
            Transform o=Child(blocking,name,center);
            o.gameObject.layer=LayerMask.NameToLayer("Obstacle");
            o.gameObject.AddComponent<BoxCollider>().size=size;
        }

        void FlushSign(string asset,Vector3 p,float w,float h,Material fallback)
        {
            var art=AssetDatabase.LoadAssetAtPath<Material>(Signs+asset+".mat");
            var m=art!=null?Diffuser(art,asset):fallback;
            var right=Vector3.right*(w*.5f);var up=Vector3.up*(h*.5f);
            mesh.Quad(m,p-right+up,p+right+up,p+right-up,p-right-up,new Rect(0,1,1,-1));
        }

        void FaceSign(Bay b,string asset,float x,float y,float depth,float w,float h,string fallback,Material fallbackMat,bool angled)
        {
            Vector3 f=angled?(b.Front+Vector3.back*.63f).normalized:b.Front;
            var q=Quaternion.LookRotation(-f);
            Vector3 p=b.P(x,y,depth),right=q*Vector3.right,up=Vector3.up;
            var mat=AssetDatabase.LoadAssetAtPath<Material>(Signs+asset+".mat");
            if((angled || asset=="AL_Battery") && mat!=null)mat=Diffuser(mat,asset);
            mesh.Block(tar,p-f*.034f,new(w+.08f,h+.065f,.073f),q);
            if(angled)
            {
                foreach(float side in new[]{-.37f,.37f})
                {
                    var tab=p+right*(w*side)+Vector3.up*(h*.49f)-f*.048f;
                    mesh.Tube(nickel,tab,tab+Vector3.up*.39f,.014f,8);
                    mesh.Tube(tar,tab+Vector3.up*.39f,b.P(side*w,y+h*.49f+.39f,-.17f),.019f,9);
                }
            }
            var s=p+f*.009f;
            mesh.Quad(mat!=null?mat:fallbackMat,s-right*w*.5f+up*h*.5f,s+right*w*.5f+up*h*.5f,
                s+right*w*.5f-up*h*.5f,s-right*w*.5f-up*h*.5f,new Rect(0,1,1,-1));
            if(mat==null&&!string.IsNullOrEmpty(fallback))
                Label(fallback,p+f*.018f,f,2.35f,Color.white);
        }

        Material Diffuser(Material source,string asset)
        {
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Art+"AtriumAlleySignGlow.shader");
            if(shader==null)return source;
            var path=folder+"/AT_AL_Diffuser_"+asset+".mat";
            var output=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(output==null){output=new Material(shader){name="AT_AL_Diffuser_"+asset};AssetDatabase.CreateAsset(output,path);}
            output.shader=shader;
            foreach(string tex in new[]{"_BaseMap","_EmissionMap"})
            {
                output.SetTexture(tex,source.GetTexture(tex));
                output.SetTextureScale(tex,source.GetTextureScale(tex));
                output.SetTextureOffset(tex,source.GetTextureOffset(tex));
            }
            output.SetFloat("_Gain",asset=="AL_Implant"?2.5f:asset=="AL_Noodles"?2.30f:asset=="AL_Pharmacy"?2.35f:1.72f);
            EditorUtility.SetDirty(output);
            return output;
        }

        void Label(string value,Vector3 pos,Vector3 front,float size,Color color)
        {
            var go=new GameObject("ALLEY / "+value,typeof(RectTransform)).AddComponent<TMPro.TextMeshPro>();
            go.transform.SetParent(alley,false);
            go.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(-front));
            if(font!=null)go.font=font;
            go.rectTransform.sizeDelta=new(5.2f,.80f);
            go.text=value;go.fontSize=size;go.textWrappingMode=TMPro.TextWrappingModes.NoWrap;
            go.alignment=TMPro.TextAlignmentOptions.Center;go.raycastTarget=false;go.color=color;
        }

        void Preview(string name,Vector3 eye,Vector3 target)
        {
            var t=Child(alley,name,eye);
            t.rotation=Quaternion.LookRotation(target-eye);
        }

        Material Read(string n,Material fallback)=>AssetDatabase.LoadAssetAtPath<Material>(Mats+n+".mat")??fallback;

        Material Mat(string n,Color c,float metal,float smooth,bool unlit=false)
        {
            var path=folder+"/AT_AL_"+n+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit");
            if(m==null) {m=new Material(shader){name="AT_AL_"+n};AssetDatabase.CreateAsset(m,path);}
            if(m.shader!=shader)m.shader=shader;
            m.SetColor("_BaseColor",c);
            if(!unlit) {m.SetFloat("_Metallic",metal);m.SetFloat("_Smoothness",smooth);}
            EditorUtility.SetDirty(m);
            return m;
        }
    }

    private readonly struct Bay
    {
        public readonly Vector3 Origin, Right, Front;
        public readonly float Width,Depth;
        public Bay(Vector3 o,Vector3 right,Vector3 front,float w,float d) { Origin=o;Right=right;Front=front;Width=w;Depth=d; }
        public Vector3 P(float x,float y,float depth)=>Origin+Right*x+Vector3.up*y+Front*depth;
    }

    private static void Plug(string type,string method,Transform root)
    {
        var impl=AppDomain.CurrentDomain.GetAssemblies().Select(a=>a.GetType(type,false)).FirstOrDefault(t=>t!=null);
        var fn=impl?.GetMethod(method,BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic,null,new[]{typeof(Transform)},null);
        if(fn==null){Debug.Log("ALLEY_OPTIONAL "+type+" not available; base frontage remains populated.");return;}
        fn.Invoke(null,new object[]{root});
    }

    private static GameObject Import(string name,Transform socket)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Art+name+".fbx");
        if(prefab==null)return null;
        var placed=(GameObject)PrefabUtility.InstantiatePrefab(prefab,socket);
        var baseRotation=placed.transform.localRotation;
        placed.transform.localPosition=Vector3.zero;
        placed.transform.localRotation=baseRotation;
        foreach(var c in placed.GetComponentsInChildren<Collider>()) c.enabled=false;
        return placed;
    }

    private static Transform Child(Transform owner,string name,Vector3 world)
    {
        var t=new GameObject(name).transform;
        t.SetParent(owner,false);t.position=world;
        return t;
    }

    private static void Light(Transform root,string label,Vector3 from,Vector3 aim,Color rgb,float intensity,float range,float degrees,bool contact=false)
    {
        Transform t=Child(root,label,from);t.rotation=Quaternion.LookRotation(aim-from);
        var l=t.gameObject.AddComponent<Light>();
        l.type=LightType.Spot;l.color=rgb;l.intensity=intensity;l.range=range;l.spotAngle=degrees;l.innerSpotAngle=degrees*.52f;
        l.shadows=contact?LightShadows.Soft:LightShadows.None;
        if(contact){l.shadowStrength=.78f;l.shadowBias=.045f;l.shadowNormalBias=.095f;l.shadowNearPlane=.06f;}
    }
    private sealed class Batch
    {
        private readonly Dictionary<Material,Part> parts=new();
        public int Count=>parts.Count;
        public void Quad(Material m,Vector3 a,Vector3 b,Vector3 c,Vector3 d,Rect uv)
        {
            if(!parts.TryGetValue(m,out var p))parts[m]=p=new Part();
            int s=p.V.Count;
            p.V.Add(a);p.V.Add(b);p.V.Add(c);p.V.Add(d);
            bool brushed=m.GetTag("AlleyGrain",false)=="lengthwise";
            p.U.Add(Map(uv.x,uv.y));p.U.Add(Map(uv.x+uv.width,uv.y));
            p.U.Add(Map(uv.x+uv.width,uv.y+uv.height));p.U.Add(Map(uv.x,uv.y+uv.height));
            Vector2 Map(float u,float v)=>brushed?new Vector2((u-v*6.2f)*.7071f,(u+v*6.2f)*.7071f):new Vector2(u,v);
            p.I.Add(s);p.I.Add(s+1);p.I.Add(s+2);
            p.I.Add(s);p.I.Add(s+2);p.I.Add(s+3);
        }

        public void FanBackwards(Material m,Vector3 center,Vector3[] rim,Vector2 centerUv,Vector2[] rimUv)
        {
            if(!parts.TryGetValue(m,out var p))parts[m]=p=new Part();
            int s=p.V.Count;
            p.V.Add(center);p.U.Add(centerUv);
            p.V.AddRange(rim);p.U.AddRange(rimUv);
            for(int i=0;i<rim.Length;i++)
            {
                p.I.Add(s);p.I.Add(s+1+(i+1)%rim.Length);p.I.Add(s+1+i);
            }
        }

        public void Sweep(Material m,List<Vector3> samples,Vector3 crossPlane,float radiusA,float radiusB,int sides)
        {
            if(!parts.TryGetValue(m,out var p))parts[m]=p=new Part();
            int start=p.V.Count;
            float length=0;
            for(int k=0;k<samples.Count;k++)
            {
                var prev=samples[Mathf.Max(k-1,0)];
                var point=samples[k];
                var next=samples[Mathf.Min(k+1,samples.Count-1)];
                length+=Vector3.Distance(point,prev);
                var axis=(next-prev).normalized;
                var other=Vector3.Cross(axis,crossPlane).normalized;
                for(int j=0;j<sides;j++)
                {
                    float phi=2f*Mathf.PI*j/sides;
                    p.V.Add(point+crossPlane*(radiusA*Mathf.Cos(phi))+other*(radiusB*Mathf.Sin(phi)));
                    p.U.Add(new Vector2(length*7.7f,.45f+Mathf.Sin(phi)*.33f));
                }
                if(k==0)continue;
                int a=start+(k-1)*sides,b=a+sides;
                for(int j=0;j<sides;j++)
                {
                    int n=(j+1)%sides;
                    p.I.Add(a+j);p.I.Add(a+n);p.I.Add(b+n);
                    p.I.Add(a+j);p.I.Add(b+n);p.I.Add(b+j);
                }
            }
        }

        public void Block(Material m,Vector3 c,Vector3 d,Quaternion q)
        {
            var x=q*Vector3.right*d.x*.5f;
            var y=q*Vector3.up*d.y*.5f;
            var z=q*Vector3.forward*d.z*.5f;
            float repeat=m.name switch {"CS_SteelPetrol"=>2.5f,"CS_SteelOcher"=>1.35f,_=>2f};
            if(float.TryParse(m.GetTag("AlleyRepeat",false),System.Globalization.NumberStyles.Float,System.Globalization.CultureInfo.InvariantCulture,out var realRepeat) && realRepeat>.01f)repeat=realRepeat;
            var xy=new Rect(0,0,d.x/repeat,d.y/repeat);
            var zy=new Rect(0,0,d.z/repeat,d.y/repeat);
            var xz=new Rect(0,0,d.x/repeat,d.z/repeat);
            Quad(m,c-x-y+z,c+x-y+z,c+x+y+z,c-x+y+z,xy);
            Quad(m,c+x-y-z,c-x-y-z,c-x+y-z,c+x+y-z,xy);
            Quad(m,c+x-y+z,c+x-y-z,c+x+y-z,c+x+y+z,zy);
            Quad(m,c-x-y-z,c-x-y+z,c-x+y+z,c-x+y-z,zy);
            Quad(m,c-x+y+z,c+x+y+z,c+x+y-z,c-x+y-z,xz);
            Quad(m,c-x-y-z,c+x-y-z,c+x-y+z,c-x-y+z,xz);
        }

        public void Tube(Material m,Vector3 a,Vector3 b,float r,int sides=9)=>RoundTube(m,a,b,r,sides,false);

        public void RoundTube(Material m,Vector3 a,Vector3 b,float r,int sides,bool capped)
        {
            Vector3 axis=(b-a).normalized;
            if(axis==Vector3.zero)return;
            var x=Vector3.Cross(axis,Mathf.Abs(axis.y)>.96f?Vector3.right:Vector3.up).normalized*r;
            var y=Vector3.Cross(axis,x).normalized*r;
            for(int i=0;i<sides;i++)
            {
                float a0=Mathf.PI*2*i/sides,a1=Mathf.PI*2*(i+1)/sides;
                Vector3 p=x*Mathf.Cos(a0)+y*Mathf.Sin(a0),q=x*Mathf.Cos(a1)+y*Mathf.Sin(a1);
                Quad(m,a+p,a+q,b+q,b+p,new Rect((float)i/sides,0,1f/sides,1));
                if(capped)
                {
                    if(!parts.TryGetValue(m,out var shape))parts[m]=shape=new Part();
                    Tri(shape,b,b+p,b+q,p/r,q/r);
                    Tri(shape,a,a+q,a+p,q/r,p/r);
                }
            }
        }

        private static void Tri(Part p,Vector3 a,Vector3 b,Vector3 c,Vector3 uvB,Vector3 uvC)
        {
            int s=p.V.Count;
            p.V.Add(a);p.V.Add(b);p.V.Add(c);
            p.U.Add(new(.5f,.5f));p.U.Add(new(.5f+uvB.x*.35f,.5f+uvB.z*.35f));p.U.Add(new(.5f+uvC.x*.35f,.5f+uvC.z*.35f));
            p.I.Add(s);p.I.Add(s+1);p.I.Add(s+2);
        }

        public void Cable(Material m,Vector3 a,Vector3 b,float sag,float thickness)
        {
            Vector3 p=a;
            for(int i=1;i<=12;i++)
            {
                float t=i/12f;
                Vector3 c=Vector3.Lerp(a,b,t)+Vector3.down*(4*t*(1-t)*sag);
                Tube(m,p,c,thickness,7);p=c;
            }
        }

        public void Save(Transform root,string folder,string band)
        {
            foreach(var pair in parts)
            {
                string name="AT_Alley_"+band+"_"+pair.Key.name.Replace(" ","_");
                string path=folder+"/"+name+".asset";
                var m=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(m==null){m=new Mesh(){name=name};AssetDatabase.CreateAsset(m,path);}
                m.Clear();if(pair.Value.V.Count>ushort.MaxValue)m.indexFormat=IndexFormat.UInt32;
                m.SetVertices(pair.Value.V);m.SetUVs(0,pair.Value.U);m.SetTriangles(pair.Value.I,0);
                m.RecalculateNormals();m.RecalculateTangents();m.RecalculateBounds();EditorUtility.SetDirty(m);
                Transform t=Child(root,name,Vector3.zero);
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=m;
                var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=pair.Key;
                r.lightProbeUsage=LightProbeUsage.Off;
                bool finish=pair.Key.name.StartsWith("AT_AL_Surface_",StringComparison.Ordinal);
                r.reflectionProbeUsage=finish?ReflectionProbeUsage.BlendProbes:ReflectionProbeUsage.Off;
                r.shadowCastingMode=finish?ShadowCastingMode.On:ShadowCastingMode.Off;
                r.receiveShadows=true;
                r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject,StaticEditorFlags.BatchingStatic);
            }
        }

        private sealed class Part
        {
            public readonly List<Vector3> V=new();
            public readonly List<Vector2> U=new();
            public readonly List<int> I=new();
        }
    }
}
