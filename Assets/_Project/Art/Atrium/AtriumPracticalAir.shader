Shader "ProjectZero/Atrium Local Lamp Scatter"
{
    SubShader
    {
        Tags { "Queue"="Transparent+7" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Local air scatter"
            Tags { "LightMode"="UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float3 world:TEXCOORD0; half3 normal:TEXCOORD1; half axial:TEXCOORD2; half3 color:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V Vert(A x)
            {
                V o=(V)0;
                UNITY_SETUP_INSTANCE_ID(x);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(x.positionOS.xyz);
                o.positionCS=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(x.normalOS);
                o.axial=x.uv.y;
                o.color=x.color.rgb;
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half face=saturate(dot(normalize(i.normal),GetWorldSpaceNormalizeViewDir(i.world)));
                half axial=smoothstep(0,.15,i.axial)*(1-smoothstep(.22,1,i.axial));
                half dimNoise=.94+.06*sin(dot(i.world,float3(6.7,5.9,13.1)));
                return half4(i.color*(axial*face*face*dimNoise),0);
            }
            ENDHLSL
        }
    }
}
