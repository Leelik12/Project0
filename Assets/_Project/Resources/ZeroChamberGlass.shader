Shader "ProjectZero/Observation Laminate"
{
    Properties
    {
        _Tint("Laminate", Color)=(0.51,0.82,0.89,0.16)
    }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Back Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Tint;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A v)
            {
                V o=(V)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS=TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS=TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half grazing=pow(1-saturate(dot(normalize(GetWorldSpaceViewDir(i.positionWS)), normalize(i.normalWS))),3);
                float y=i.positionWS.y*0.77+i.positionWS.z*0.23;
                half bright=pow(1-abs(frac(y*.92)-.5)*2,9);
                half edge=smoothstep(.86,.95,abs(frac((i.positionWS.y+.48)*.82)-.5)*2)*.09;
                return half4(_Tint.rgb+(bright*.18+grazing*.14), saturate(_Tint.a+grazing*.35+bright*.08+edge));
            }
            ENDHLSL
        }
    }
}
