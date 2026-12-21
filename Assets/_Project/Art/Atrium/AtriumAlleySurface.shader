Shader "ProjectZero/Atrium Alley Surface"
{
    Properties
    {
        _Mode("0 wet ground / 1 local steam / 2 contact",Float)=0
        _Amber("Warm sign position (W)",Vector)=(0,0,0,0)
        _Mint("RX sign position (W)",Vector)=(0,0,0,0)
        _VaporLamp("Dispenser practical position (W)",Vector)=(0,0,0,0)
        _DryTint("Substrate",Color)=(0.065,0.071,0.070,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+3" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Mode;
            float4 _Amber, _Mint, _VaporLamp;
            half4 _DryTint;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; float2 uv:TEXCOORD1; half4 color:COLOR; UNITY_VERTEX_OUTPUT_STEREO };

            half hash(float2 p)
            {
                p=frac(p*float2(.1573,.1831));
                p+=dot(p,p+19.71);
                return frac(p.x*p.y);
            }

            half fleck(float2 p)
            {
                float2 i=floor(p),f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(hash(i),hash(i+float2(1,0)),f.x),
                    lerp(hash(i+float2(0,1)),hash(i+1),f.x),f.y);
            }

            V vert(A v)
            {
                V o=(V)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 p=v.positionOS.xyz;
                if (_Mode>.5 && _Mode<1.5)
                {
                    p.x+=sin(v.uv.y*4.4-_Time.y*1.65+v.color.b*2.7)*v.uv.y*.075;
                    p.z+=cos(v.uv.y*3.4-_Time.y*1.16+v.color.b*3.1)*v.uv.y*.087;
                }
                o.positionWS=TransformObjectToWorld(p);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.uv=v.uv;
                o.color=v.color;
                return o;
            }

            // Mirrors two finite lengths of shop glass into the uneven water. Sign positions are
            // authored in world space; the ray originates in each eye separately, not screen UVs.
            half ribbon(float3 origin, float3 direction, float3 anchor, float polarity,
                        float tubeLength, float bow, half grain, half rough)
            {
                // Each projecting sign is canted toward the south approach by its steel mount.
                float2 front=float2(-polarity,-.63)*.8461;
                float2 along=float2(-front.y,front.x);
                float originInFront=dot(origin.xz-anchor.xz,front);
                float dx=dot(direction.xz,front);
                float distanceToSign=(-originInFront)/(abs(dx)>.018 ? dx : (dx<0 ? -.018 : .018));
                // Clamp before differentiating so pixels crossing parallel do not send huge values to fp16.
                float3 rel=origin+direction*clamp(distanceToSign,0.0,12.0)-anchor;
                float z=dot(rel.xz,along);
                float axis=rel.y - bow*z - (grain-.5)*.032;
                float spread=.030+min(max(distanceToSign,0.0)*.013,.105)*(.32+.68*rough);
                float aa=min(fwidth(axis),.12);
                float az=min(fwidth(z),.16);
                float ends=1.0-smoothstep(tubeLength*.5-.045-az,tubeLength*.5+.045+az,abs(z));
                float core=1.0-smoothstep(.011,.026+spread+aa,abs(axis));
                float jacket=1.0-smoothstep(spread,.059+spread*1.9+aa,abs(axis));
                // A dark socket cuts the tube; weathered glass has detail but not a noisy pixel comb.
                float socket=smoothstep(.017,.041+az,abs(z+.18*tubeLength));
                float across=saturate(originInFront*3.0);
                return ends*across*step(.01,distanceToSign)*(1-smoothstep(8.0,12.0,distanceToSign))
                    * (.80*core*socket + .20*jacket) * (.050/(.026+spread+aa*.65));
            }
            // Coarse wet grit scatters a much softer trace of the same visible light than standing water.
            // Evaluate in the half-vector domain so the highlight stays in world space in both eyes.
            half dampSpec(float3 origin, float3 view, float3 anchor, float polarity, half rough)
            {
                float2 front=float2(-polarity,-.63)*.8461;
                float3 toSign=anchor-origin;
                float d2=max(dot(toSign,toSign),.01);
                float3 incoming=toSign*rsqrt(d2);
                float side=smoothstep(-.025,.42,-dot(incoming.xz,front));
                float3 h=incoming+view;
                float sinSq=dot(h.xz,h.xz)/max(dot(h,h),.01);
                float q=sinSq/lerp(.092,.226,rough);
                float gloss=rcp(1.0+2.25*q*q);
                return side*saturate(incoming.y)*gloss*rcp(1.0+.14*d2)
                    *(1.0-smoothstep(12.0,28.0,d2));
            }

            half4 frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                if (_Mode>1.5)
                {
                    half d=length(i.uv*2-1);
                    half alpha=(1-smoothstep(.09,1,d))*.36*i.color.a;
                    return half4(.001,.001,.001,alpha);
                }
                if (_Mode>.5)
                {
                    float2 uv=i.uv;
                    half sideFade=1-smoothstep(.08,.50,abs(uv.x-.5));
                    half taper=smoothstep(0,.15,uv.y)*(1-smoothstep(.31,1,uv.y));
                    float seed=i.color.b*7;
                    float2 drift=float2(uv.x*3.1+sin(uv.y*3.6+_Time.y*.76)*.23, uv.y*1.92-_Time.y*.21+seed);
                    half foam=fleck(drift)*.61+fleck(drift*2.04+4.0)*.39;
                    half visible=smoothstep(.23,.72,foam)*sideFade*taper*i.color.a;
                    // The condenser is readable only where the pharmacy practical reaches its plume.
                    float3 dm=i.positionWS-_VaporLamp.xyz;
                    half scatter=1.0/(1.0+dot(dm,dm)*.82);
                    return half4(half3(.017,.040,.045)+half3(.13,.43,.39)*scatter,visible*.29);
                }
                half edge=smoothstep(.02,.65,i.color.a);
                float2 field=i.positionWS.xz;
                // Keep subpixel scratches from crawling in VR: unresolved normals converge to the mean.
                float footprint=max(fwidth(field.x),fwidth(field.y));
                half detail=1-smoothstep(.012,.065,footprint);
                half grain=(fleck(field*18.0)-.5)*detail+.5;
                half roll=fleck(field*float2(6.6,2.4));
                float wave=sin(field.x*25.0+field.y*8.3+roll*4.5+_Time.y*.52)*detail;
                float3 n=normalize(float3((grain-.5)*.083+wave*.009,1.0,(roll-.5)*.077));
                float3 v=normalize(GetWorldSpaceViewDir(i.positionWS));
                float3 wr=reflect(-v,n);
                half nv=1-saturate(dot(v,n));
                half fresnel=.022+.978*nv*nv*nv*nv*nv;
                half grit=smoothstep(.12,.79,grain*.62+roll*.38);
                half rough=1-grit;
                half a=ribbon(i.positionWS,wr,_Amber.xyz,-1,1.65,.016,grain,rough);
                half m=ribbon(i.positionWS,wr,_Mint.xyz,1,1.48,-.012,grain,rough);
                const half3 amber=half3(1.0,.295,.052);
                const half3 magenta=half3(1.0,.043,.375);
                half3 mirror=(a*amber*9.1+m*magenta*7.7)*(fresnel*(.45+.55*grit));
                half softA=dampSpec(i.positionWS,v,_Amber.xyz,-1,rough);
                half softM=dampSpec(i.positionWS,v,_Mint.xyz,1,rough);
                half scuff=lerp(.48,1.0,smoothstep(.22,.80,roll*.72+grain*.28));
                half3 reflected=mirror+(softA*amber*1.12+softM*magenta*.96)*scuff;
                half spec=max(reflected.r,max(reflected.g,reflected.b));
                // Keep the real lamps' diffuse response beneath the film; only solid specular raises its opacity.
                half film=.085+.10*grit;
                half alpha=edge*saturate(film+spec*1.25);
                half3 body=_DryTint.rgb*(.065+.10*roll);
                return half4(body+reflected,alpha);
            }
            ENDHLSL
        }
    }
}
