using UnityEngine;
using B=UnityEngine.HumanBodyBones;
public static partial class ChromeRunnerArt
{
    sealed partial class Form
    {
        void Arm(int s){
            var U=s<0?B.LeftUpperArm:B.RightUpperArm;var L=s<0?B.LeftLowerArm:B.RightLowerArm;var H=s<0?B.LeftHand:B.RightHand;
            var a=canonical[U];var e=canonical[L];var h=canonical[H];var outer=V(s,0,0);
            // Sleeves and shoulder cap: freer left deltoid versus right exposed actuator.
            Egg(U,Rubber,a+V(-s*.024f,.024f,-.004f),e+V(0,.002f,.002f),.048f,.049f,24);
            Sleeve(U,s<0?Leather:Steel,a+V(-s*.026f,.024f,0),e, new[]{0f,.09f,.23f,.40f,.51f},new[]{.037f,.063f,.077f,.073f,.056f},new[]{.039f,.065f,.073f,.06f,.045f},28);
            var ba=Vector3.Lerp(a,e,.24f);var bb=Vector3.Lerp(a,e,.84f);
            if(s<0){
                Sleeve(U,Weave,ba,bb,WarpQ,Mul(new[]{.70f,.89f,1f,1.02f,.95f,.89f,.72f},.057f),Mul(new[]{.73f,.9f,.98f,1f,.91f,.85f,.74f},.055f),28);
                Cord(U,Leather,.007f,ba+outer*.055f,Vector3.Lerp(ba,bb,.5f)+outer*.056f,bb+outer*.039f);
                for(int k=0;k<4;k++){var c=Vector3.Lerp(ba,bb,.14f+.19f*k);Cord(U,Brass,.0025f,c+V(s*.042f,.002f,.028f),c+V(s*.053f,.004f,.012f));}
            }else{
                Egg(U,Alloy,ba+V(0,0,.033f),bb+V(0,.002f,.024f),.040f,.028f,30);
                Egg(U,Steel,ba+V(s*.014f,0,-.038f),bb+V(s*.006f,0,-.025f),.033f,.02f,26);
                Cord(U,Brass,.008f,ba+V(-s*.036f,0,.02f),Vector3.Lerp(ba,bb,.6f)+V(-s*.039f,0,.017f),bb+V(-s*.023f,0,.012f));
            }
            // Elbow: housed lateral pin with visible circlip and slotted end.
            Barrel(L,Rubber,e-V(s*.045f,0,0),e+V(s*.044f,0,0),.044f,.042f,28);
            Barrel(L,Steel,e+outer*.037f,e+outer*.050f,.033f,0,26);Barrel(L,Alloy,e+outer*.049f,e+outer*.056f,.019f,0,22);Barrel(L,Rubber,e+outer*.056f,e+outer*.058f,.008f,0,12);
            var v1=Vector3.Lerp(e,h,.12f);var v2=Vector3.Lerp(e,h,.9f);
            Sleeve(L,Steel,v1,v2,WarpQ,Mul(new[]{.73f,1f,.99f,.91f,.73f,.67f,.60f},.049f),Mul(new[]{.7f,.97f,1f,.91f,.80f,.63f,.60f},.05f),26);
            // Overlapping ceramic radial guard, not a featureless vambrace.
            Sleeve(L,s<0?Alloy:Ceramic,v1+V(s*.006f,0,.019f),v2+V(s*.006f,0,.016f),WarpQ,Mul(new[]{.5f,.89f,1f,.96f,.79f,.66f,.32f},.044f),Mul(new[]{.5f,.82f,1f,.88f,.72f,.60f,.4f},.039f),26,-93f,181f);
            for(int i=0;i<2;i++){var offset=V(s*(.012f+i*.014f),0,-.030f);Barrel(L,i==0?Alloy:Brass,v1+offset,v2+offset*.72f,.007f,0,12);}
            Barrel(H,Rubber,h+V(0,.024f,-.003f),h+V(0,-.016f,.003f),.034f,.036f,24);
            // Human-scale articulated glove; fingers curve towards the palm at rest.
            var wrist=h;var knuckle=h+V(s*.001f,-.066f,.017f);
            Egg(H,s<0?Leather:Rubber,wrist,knuckle+V(0,-.018f,0),.029f,.049f,26,Vector3.right);
            for(int j=0;j<4;j++){
                float len=new[]{.068f,.078f,.070f,.056f}[j];
                var baseP=knuckle+V(s*.006f,-.003f+j*.0015f,.039f-j*.022f);var mid=baseP+V(-s*.006f,-len*.49f,-.004f);
                var tip=baseP+V(-s*.026f,-len*.86f,-.009f);
                Egg(H,Rubber,baseP+V(0,.010f,0),mid,.0098f,.0104f,14);Egg(H,Alloy,mid+V(0,.005f,0),tip,.0085f,.0095f,14);
                Egg(H,s<0?Leather:Steel,baseP+V(s*.010f,.008f,-.003f),baseP+V(s*.012f,-.011f,.001f),.010f,.010f,12);
            }
            var thumb=knuckle+V(-s*.005f,.036f,.038f);var end=thumb+V(-s*.019f,-.035f,.023f);
            Egg(H,Rubber,thumb,end,.013f,.014f,16);Egg(H,Alloy,end,end+V(-s*.012f,-.020f,-.002f),.009f,.011f,16);
        }
        void Leg(int s){
            var T=s<0?B.LeftUpperLeg:B.RightUpperLeg;var K=s<0?B.LeftLowerLeg:B.RightLowerLeg;var F=s<0?B.LeftFoot:B.RightFoot;
            var hip=canonical[T];var knee=canonical[K];var foot=canonical[F];var outer=V(s,0,0);
            // Anatomical thigh mass has a lateral sweep and is thinner at the knee.
            Loft(T,Weave,new[]{hip+V(0,.015f,0),hip+V(s*.009f,-.034f,0),Vector3.Lerp(hip,knee,.25f)+V(s*.013f,0,.009f),Vector3.Lerp(hip,knee,.5f)+V(s*.012f,0,.008f),Vector3.Lerp(hip,knee,.76f),knee+V(0,.014f,0)},
                new[]{.07f,.090f,.09f,.080f,.061f,.05f},new[]{.08f,.106f,.100f,.082f,.065f,.055f},32);
            Vector3 upper=Vector3.Lerp(hip,knee,.13f),lower=Vector3.Lerp(hip,knee,.80f);
            Sleeve(T,s<0?Leather:Steel,upper+V(s*.015f,0,.026f),lower+V(s*.008f,0,.016f),WarpQ,
             Mul(new[]{.40f,.80f,1f,.94f,.81f,.66f,.35f},.081f),Mul(new[]{.54f,.90f,1f,.86f,.77f,.65f,.43f},.085f),25,-90,165);
            // Lateral cabling and buckle/keeper on trousers.
            Cord(T,Steel,.009f,upper+V(s*.075f,0,-.04f),Vector3.Lerp(upper,lower,.45f)+V(s*.083f,0,-.024f),lower+V(s*.052f,0,.012f));
            var strap=Vector3.Lerp(hip,knee,s<0?.42f:.34f);
            Sleeve(T,Rubber,strap+V(0,.011f,0),strap+V(0,-.012f,.002f),new[]{0f,.12f,.88f,1f},new[]{.085f,.088f,.088f,.085f},new[]{.094f,.096f,.096f,.093f},28);
            var buckle=strap+V(s*.035f,0,.089f);Barrel(T,Brass,buckle,buckle+V(0,0,.007f),.022f,.012f,12);
            Barrel(K,Steel,knee-V(s*.048f,0,0),knee+V(s*.059f,0,0),.057f,.052f,30);
            Barrel(K,Alloy,knee+outer*.051f,knee+outer*.065f,.041f,0,28);Barrel(K,Rubber,knee+outer*.064f,knee+outer*.068f,.026f,0,26);Barrel(K,Brass,knee+outer*.068f,knee+outer*.070f,.016f,0,12);
            Egg(K,s<0?Steel:Ceramic,knee+V(0,-.046f,.042f),knee+V(0,.048f,.043f),.054f,.034f,30);
            var top=knee+V(0,-.047f,-.002f);var end=foot+V(0,.039f,.002f);
            // Exposed tibia: two bright piston shafts and separate floating anterior plate.
            Sleeve(K,Rubber,top,end,WarpQ,Mul(new[]{.68f,.89f,1f,.88f,.67f,.54f,.47f},.047f),Mul(new[]{.75f,.91f,1f,.87f,.73f,.58f,.52f},.060f),25);
            for(int j=-1;j<=1;j+=2){
                var off=V(j*.035f,0,-.024f);
                Barrel(K,Steel,top+off,Vector3.Lerp(top,end,.55f)+off,.018f,.018f,18);
                Barrel(K,Alloy,Vector3.Lerp(top,end,.49f)+off,end+off*.65f,.011f,0,18);
                Barrel(K,Brass,Vector3.Lerp(top,end,.51f)+off,Vector3.Lerp(top,end,.55f)+off,.019f,0,18);
            }
            Sleeve(K,s<0?Steel:Ceramic,top+V(0,0,.031f),end+V(0,.017f,.017f),WarpQ,
                Mul(new[]{.68f,1f,.95f,.78f,.61f,.48f,.30f},.044f),Mul(new[]{.5f,.94f,1f,.84f,.67f,.5f,.32f},.045f),26,-103,208);
            Cord(K,Leather,.0075f,top+V(-s*.046f,.004f,-.011f),Vector3.Lerp(top,end,.41f)+V(-s*.056f,0,-.016f),Vector3.Lerp(top,end,.73f)+V(-s*.043f,0,-.003f),end+V(-s*.021f,0,0));
            // Contoured lasts and separated counter / toe bumper / flexible sole.
            float x=foot.x,z=foot.z;
            Loft(F,Rubber,new[]{V(x,.019f,z+.038f),V(x,.024f,z+.043f),V(x,.033f,z+.044f),V(x,.047f,z+.046f),V(x,.055f,z+.044f)},
                new[]{.055f,.064f,.066f,.065f,.061f},new[]{.119f,.133f,.136f,.131f,.126f},34,-180,360,.74f);
            Loft(F,Leather,new[]{V(x,.045f,z+.041f),V(x,.061f,z+.044f),V(x,.076f,z+.041f),V(x,.095f,z+.021f),V(x,.116f,z+.002f),V(x,.155f,z),V(x,.167f,z)},
                new[]{.06f,.062f,.061f,.057f,.050f,.045f,.039f},new[]{.123f,.127f,.123f,.099f,.063f,.049f,.042f},32,-180,360,.82f);
            Sleeve(F,s<0?Steel:Alloy,V(x,.046f,z+.121f),V(x,.077f,z+.118f),WarpQ,Mul(new[]{.86f,.94f,1f,.98f,.88f,.76f,.45f},.054f),Mul(new[]{.8f,.9f,1f,.95f,.83f,.71f,.32f},.051f),24,-81,162);
            for(int i=0;i<3;i++){float y=.09f+i*.013f;float f=.086f-i*.020f;Cord(F,Rubber,.0042f,V(x-.036f,y,z+f),V(x,y+.008f,z+f+.010f),V(x+.036f,y,z+f));}
        }
    }
}

