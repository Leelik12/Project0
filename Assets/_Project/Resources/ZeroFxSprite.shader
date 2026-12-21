Shader "ProjectZero/WorldMark"
{
    Properties { _Form("Shape",Float)=0 _Dst("Destination blend", Float)=10 }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass {
            Blend SrcAlpha [_Dst]
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Form; float _Dst;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; half4 color:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A v) { V o=(V)0; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS=TransformObjectToHClip(v.positionOS.xyz); o.uv=v.uv*2-1; o.color=v.color; return o; }
            half4 frag(V i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p=i.uv; half a;
                if (_Form<0.5) { float r=dot(p,p); a=saturate(1-r); a*=a; }
                else if (_Form<1.5) { a=saturate((1-abs(p.x)*1.25-abs(p.y))*4); }
                else { float d=abs(length(p)-0.66); a=1-smoothstep(0.06,0.19,d); }
                return half4(i.color.rgb,a*i.color.a);
            }
            ENDHLSL
        }
    }
}
