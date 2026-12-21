using UnityEngine;
using B=UnityEngine.HumanBodyBones;
public static partial class ChromeRunnerArt
{
    sealed partial class Form
    {
        public void Model(){ Midsection();Carapace();Cranium(); for(int s=-1;s<=1;s+=2){Arm(s);Leg(s);} }
        static readonly float[] WarpQ={0,.09f,.24f,.45f,.68f,.84f,1f};
        void Midsection(){
            Loft(Hip,Weave,new[]{V(0,.808f,-.015f),V(0,.838f,-.016f),V(0,.878f,-.019f),V(0,.915f,-.023f),V(0,.967f,-.022f),V(0,1.005f,-.012f)},
                new[]{.068f,.128f,.157f,.159f,.15f,.129f},new[]{.064f,.085f,.096f,.104f,.094f,.080f},36);
            Loft(Hip,Leather,new[]{V(0,.92f,-.018f),V(0,.925f,-.018f),V(0,.946f,-.017f),V(0,.972f,-.017f),V(0,.975f,-.017f)},
                new[]{.154f,.163f,.16f,.151f,.144f},new[]{.097f,.101f,.104f,.1f,.093f},36,-180,360,.88f);
            for(int i=0;i<9;i++){
                float a=i*Mathf.PI*2/9+.18f;var pos=V(.158f*Mathf.Sin(a),.949f,-.017f+.101f*Mathf.Cos(a));
                var d=V(Mathf.Sin(a),0,Mathf.Cos(a));Barrel(Hip,i==0?Brass:Steel,pos,pos+d*.009f,.0095f,.007f,10);
            }
            // Tensioned knit abdominal bellows, with hard articulated sternal tongues.
            Loft(Sp,Weave,new[]{V(0,.954f,-.012f),V(0,1.017f,-.013f),V(0,1.072f,-.01f),V(0,1.133f,-.002f),V(0,1.201f,.008f),V(0,1.237f,.007f)},
                 new[]{.139f,.134f,.119f,.13f,.151f,.163f},new[]{.093f,.092f,.085f,.089f,.091f,.1f},36);
            for(int i=0;i<5;i++){
                float y=1.008f+i*.042f;float wid=.11f+Mathf.Abs(2-i)*.009f;float z=.072f+i*.0022f;
                for(int s=-1;s<=1;s+=2){
                    Vector3 a=V(.012f*s,y+.014f,z),b=V(wid*s,y-.014f,z-.029f);
                    Sleeve(Sp,i==0?Leather:Steel,a,b,new[]{0f,.12f,.4f,.76f,1f},new[]{.008f,.016f,.020f,.017f,.007f},new[]{.009f,.016f,.018f,.012f,.004f},18);
                }
            }
            for(int s=-1;s<=1;s+=2){
                Cord(Sp,Rubber,.008f,V(s*.075f,.988f,.052f),V(s*.130f,1.063f,.015f),V(s*.13f,1.15f,-.055f),V(s*.13f,1.23f,-.06f));
                // Red side gusset, cut along the hip rather than a generic skirt.
                Sleeve(Hip,Leather,V(s*.147f,.83f,-.007f),V(s*.127f,.979f,-.006f),WarpQ,
                    Mul(new[]{.33f,.80f,.99f,1f,.83f,.7f,.42f},.046f),Mul(new[]{.36f,.81f,.98f,1f,.91f,.8f,.42f},.084f),24);
            }
        }
        void Carapace(){
            // Compressed breastbone and trapezius, cage open on one side.
            Loft(Ch,Weave,new[]{V(0,1.166f,.004f),V(0,1.21f,.01f),V(0,1.27f,.018f),V(0,1.35f,.024f),V(0,1.414f,.027f),V(0,1.45f,.035f),V(0,1.487f,.058f)},
                new[]{.128f,.15f,.171f,.187f,.18f,.155f,.078f},new[]{.091f,.098f,.109f,.117f,.1f,.079f,.062f},40);
            // Left breast: worn oxblood leather vest with separate piping. Right: exposed bioreactor.
            Loft(Ch,Leather,new[]{V(0,1.175f,.004f),V(0,1.20f,.014f),V(0,1.255f,.020f),V(0,1.346f,.024f),V(0,1.403f,.033f),V(0,1.447f,.033f),V(0,1.480f,.056f)},
                new[]{.126f,.153f,.175f,.198f,.195f,.172f,.087f},new[]{.096f,.103f,.116f,.126f,.114f,.092f,.07f},32,-170,159,.9f);
            Cord(Ch,Brass,.0036f,V(-.029f,1.199f,.11f),V(-.031f,1.275f,.133f),V(-.041f,1.36f,.151f),V(-.051f,1.433f,.127f),V(-.049f,1.47f,.119f));
            Cord(Ch,Leather,.008f,V(-.04f,1.2f,.109f),V(-.05f,1.32f,.143f),V(-.064f,1.40f,.138f),V(-.065f,1.46f,.122f));
            // Four arched chromed ribs wrap the loose right-hand filter cassette into the clavicle.
            var pillA=V(.081f,1.225f,.114f);var pillB=V(.132f,1.409f,.11f);
            Egg(Ch,Steel,pillA,pillB,.053f,.029f,32);
            Sleeve(Ch,Optic,pillA,pillB,new[]{.11f,.2f,.5f,.75f,.88f},new[]{.018f,.032f,.037f,.031f,.019f},new[]{.012f,.031f,.033f,.031f,.012f},26,-80,160);
            for(int i=0;i<5;i++){
                float t=.15f+i*.172f;var c=Vector3.Lerp(pillA,pillB,t);
                Cord(Ch,i%2==0?Alloy:Steel,.0072f,c+V(-.050f,.016f,-.005f),c+V(-.04f,.011f,.027f),c+V(.006f,-.002f,.041f),c+V(.045f,-.01f,.025f),c+V(.057f,-.021f,-.008f));
                Barrel(Ch,Brass,c+V(-.050f,.016f,-.003f),c+V(-.050f,.016f,.009f),.006f,0,10);
            }
            // Upper pump over shoulder; forward intake has raised rim, concentric gas vanes and hot iris.
            Vector3 socket=V(.168f,1.428f,.039f);
            var axis=V(.20f,.39f,.9f).normalized;
            Barrel(Ch,Steel,socket-axis*.07f,socket+axis*.033f,.056f,.062f,32);
            Barrel(Ch,Alloy,socket+axis*.03f,socket+axis*.049f,.059f,.061f,36);
            Barrel(Ch,Rubber,socket+axis*.049f,socket+axis*.052f,.05f,.05f,32);
            for(int i=0;i<6;i++){
                float a=i*Mathf.PI/3;Vector3 v=Quaternion.AngleAxis(a*Mathf.Rad2Deg,axis)*Vector3.Cross(axis,Vector3.up).normalized;
                Cord(Ch,Alloy,.0034f,socket+axis*.055f+v*.046f,socket+axis*.061f+Quaternion.AngleAxis(20,axis)*v*.031f,socket+axis*.062f+Quaternion.AngleAxis(40,axis)*v*.012f);
            }
            Barrel(Ch,Optic,socket+axis*.054f,socket+axis*.065f,.012f,0,24);
            // The back is an independently modelled spinal rail and a leather split yoke.
            for(int i=0;i<6;i++){
                float y=1.188f+i*.048f;float z=-.095f;
                Egg(Ch,Steel,V(0,y-.017f,z),V(0,y+.024f,z),.031f,.016f,18);
                for(int s=-1;s<=1;s+=2)Cord(Ch,Alloy,.0055f,V(0,y,z-.013f),V(s*.038f,y+.008f,z-.015f),V(s*.065f,y+.029f,z+.003f));
            }
            for(int i=0;i<3;i++){float x=.075f+i*.021f;Cord(Ch,i==1?Brass:Rubber,i==1?.005f:.010f,V(x,1.26f,-.092f),V(x+.01f,1.35f,-.106f),V(x+.025f,1.444f,-.066f),socket+V(.004f*(i-1),.012f,-.043f));}
            Cord(Ch,Steel,.011f,V(-.164f,1.425f,.044f),V(-.132f,1.457f,.087f),V(-.084f,1.479f,.103f),V(-.045f,1.49f,.096f));
            Egg(Ne,Steel,V(0,1.451f,.047f),V(0,1.601f,.088f),.062f,.062f);
            for(int i=0;i<4;i++){var a=V(0,1.497f+i*.025f,.061f+i*.006f);Barrel(Ne,i==1?Alloy:Rubber,a,a+V(0,.010f,.002f),.059f-(i==3?.005f:0),.052f);}
        }
        void Cranium(){
            // Cranial crown profile is drawn forehead-first with a cropped nape. Cheek and jaw are separate assemblies.
            Loft(Hd,Steel,new[]{V(0,1.575f,.082f),V(0,1.61f,.088f),V(0,1.653f,.091f),V(0,1.699f,.089f),V(0,1.751f,.082f),V(0,1.794f,.072f),V(0,1.824f,.070f)},
                 new[]{.05f,.065f,.081f,.092f,.09f,.068f,.016f},new[]{.046f,.059f,.077f,.093f,.098f,.085f,.024f},40);
            Loft(Hd,Ceramic,new[]{V(0,1.677f,.083f),V(0,1.697f,.091f),V(0,1.749f,.083f),V(0,1.792f,.072f),V(0,1.815f,.065f),V(0,1.833f,.063f)},
                new[]{.083f,.097f,.098f,.081f,.05f,.016f},new[]{.084f,.10f,.105f,.088f,.063f,.024f},38,-158,174,.91f);
            // Distinct bolted crown panels/cornrows around plated right temple.
            for(int i=0;i<4;i++){
                float x=.023f+i*.016f;
                Cord(Hd,i==1?Alloy:Rubber,.0048f,V(x,1.713f,.186f-i*.009f),V(x+(.003f*i),1.767f,.171f-i*.009f),V(x,1.812f-i*.007f,.092f),V(x,1.795f-i*.009f,.013f),V(x,1.74f-i*.005f,-.003f));
            }
            // Nose bridge with nasal intake.
            Sleeve(Hd,Alloy,V(0,1.638f,.185f),V(0,1.733f,.172f),new[]{0f,.14f,.43f,.78f,1f},new[]{.016f,.021f,.012f,.01f,.021f},new[]{.008f,.018f,.011f,.01f,.004f},22);
            for(int s=-1;s<=1;s+=2){
                float sz=s<0?.028f:.021f;Vector3 eye=V(s*.040f,1.703f,.170f);
                var axis=V(s*.20f,.035f,.97f).normalized;
                Barrel(Hd,Steel,eye-axis*.019f,eye+axis*.010f,sz*1.50f,sz,32);
                Barrel(Hd,s<0?Alloy:Brass,eye+axis*.01f,eye+axis*.018f,sz,sz*.82f,32);
                Barrel(Hd,Rubber,eye+axis*.018f,eye+axis*.022f,sz*.83f,sz*.70f,28);
                Barrel(Hd,Optic,eye+axis*.020f,eye+axis*.024f,sz*.54f,sz*.46f,28);
                Barrel(Hd,Steel,eye+axis*.024f,eye+axis*.026f,sz*.25f,0,16);
                Cord(Hd,s<0?Ceramic:Alloy,.009f,V(s*.009f,1.715f,.187f),V(s*.034f,1.723f,.186f),V(s*.065f,1.722f,.161f),V(s*.083f,1.707f,.135f));
                // Split mandibular frames: shaped cheeks, lateral hinges, respirator hardlines, opposed chin jaws.
                Egg(Hd,s<0?Ceramic:Alloy,V(s*.069f,1.661f,.141f),V(s*.082f,1.69f,.130f),.023f,.019f);
                Cord(Hd,Alloy,.010f,V(s*.077f,1.682f,.122f),V(s*.081f,1.65f,.122f),V(s*.049f,1.608f,.149f),V(s*.013f,1.593f,.165f));
                Cord(Hd,Steel,.0055f,V(s*.070f,1.656f,.153f),V(s*.057f,1.64f,.166f),V(s*.029f,1.626f,.180f),V(s*.015f,1.617f,.181f));
                var ear=V(s*.088f,1.667f,.079f);Barrel(Hd,Steel,ear-V(s*.005f,0,0),ear+V(s*.014f,0,0),.027f,.032f,28);Barrel(Hd,Brass,ear+V(s*.014f,0,0),ear+V(s*.018f,0,0),.013f,0,18);
                for(int j=0;j<3;j++){float x=s*(.018f+j*.013f);Cord(Hd,Rubber,.0045f,V(x,1.653f,.172f),V(x,1.638f,.184f-j*.004f),V(x*.72f,1.614f,.168f));}
                Cord(Hd,Rubber,.008f,ear,V(s*.087f,1.626f,.057f),V(s*.072f,1.592f,.062f),V(s*.056f,1.578f,.096f));
            }
        }
    }
}

