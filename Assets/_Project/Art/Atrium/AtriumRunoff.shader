Shader "ProjectZero/Atrium Runoff"
{
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+2" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Conduit runoff"
            Tags { "LightMode"="UniversalForward" }
            Blend DstColor OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 world:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A x)
            {
                V o=(V)0;
                UNITY_SETUP_INSTANCE_ID(x);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(x.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.world);
                o.uv=x.uv;
                return o;
            }
            float H(float2 p)
            {
                float3 n=frac(float3(p.xyx)*.1031);
                n+=dot(n,n.yzx+33.33);
                return frac((n.x+n.y)*n.z);
            }
            float N(float2 p)
            {
                float2 i=floor(p), f=frac(p);
                f=f*f*(3-2*f);
                return lerp(lerp(H(i),H(i+float2(1,0)),f.x),
                    lerp(H(i+float2(0,1)),H(i+1),f.x),f.y);
            }
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.uv;
                float2 seed=floor(i.world.xz*.19);
                float coarse=N(uv*float2(12,3)+seed);
                float grain=N(uv*float2(77,47)+41+seed);
                float drift=N(uv*float2(33,2)+2+seed);
                float envelope=smoothstep(.03,.25,uv.x)*(1-smoothstep(.75,.98,uv.x))
                    *smoothstep(.0,.36,uv.y)*(1-smoothstep(.88,1,uv.y));
                float veins=smoothstep(.44,.8,drift*.60+coarse*.40);
                float pepper=smoothstep(.56,.85,grain)*.23;
                float alpha=envelope*((veins*.51+pepper)*smoothstep(.13,.74,coarse)+.075);
                half3 oxides=lerp(half3(.023,.017,.013),half3(.100,.051,.030),
                    smoothstep(.60,.81,coarse*.66+grain*.34));
                half a=alpha*.67; return half4((oxides*2.7+.26)*a,a);
            }
            ENDHLSL
        }
    }
}
