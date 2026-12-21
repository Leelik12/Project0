Shader "ProjectZero/SignalDecay"
{
    Properties { _BaseMap("Base",2D)="white"{} _BaseColor("Tint",Color)=(1,1,1,1) _HeightRange("Bounds",Vector)=(0,1,0,0) _Progress("Decay", Range(0,1))=0 _Cutoff("Alpha cutoff",Float)=0 _Cull("Cull",Float)=2 }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" }
        Pass {
            Name "Signal decay" Tags {"LightMode"="UniversalForward"} Cull [_Cull] ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST,_BaseColor,_HeightRange;
            float _Progress,_Cutoff,_Cull;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 ws:TEXCOORD1; half3 n:TEXCOORD2; half fog:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A v) { V o=(V)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws=TransformObjectToWorld(v.positionOS.xyz); o.positionCS=TransformWorldToHClip(o.ws); o.n=TransformObjectToWorldNormal(v.normalOS);
                o.uv=TRANSFORM_TEX(v.uv,_BaseMap); o.fog=ComputeFogFactor(o.positionCS.z); return o; }
            half4 frag(V i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 c=floor(i.ws*32); float noise=frac(dot(frac(c*float3(.1031,.11369,.13787)),float3(15.27,43.32,21.13)));
                float h=saturate((i.ws.y-_HeightRange.x)*_HeightRange.y)*.86+noise*.14;
                float edge=h-_Progress*1.03; clip(edge);
                half4 base=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor; clip(base.a-_Cutoff);
                Light l=GetMainLight(); half3 n=normalize(i.n); half3 rgb=base.rgb*(SampleSH(n)+saturate(dot(n,l.direction))*l.color);
                rgb+=half3(.09,.84,.82)*(1-smoothstep(0,.026,edge))*smoothstep(0,.06,_Progress);
                return half4(MixFog(rgb,i.fog),1);
            }
            ENDHLSL
        }
    }
}
