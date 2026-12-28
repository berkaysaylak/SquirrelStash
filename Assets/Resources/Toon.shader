Shader "SquirrelStash/Toon"
{
    Properties { _BaseColor ("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                float3 world = TransformObjectToWorld(v.positionOS.xyz) + TransformObjectToWorldNormal(v.normalOS) * 0.02;
                o.positionCS = TransformWorldToHClip(world);
                return o;
            }
            half4 frag(Varyings i) : SV_Target { return half4(_BaseColor.rgb * 0.22 + half3(0.05, 0.02, 0.0), 1); }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            Varyings vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 frag(Varyings i) : SV_Target
            {
                Light light = GetMainLight();
                float3 n = normalize(i.normalWS);
                float band = smoothstep(-0.2, 0.35, dot(n, light.direction));
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float shine = smoothstep(0.94, 0.985, dot(n, normalize(light.direction + view)));
                float rim = smoothstep(0.55, 0.95, 1.0 - saturate(dot(n, view)));
                float3 color = _BaseColor.rgb * lerp(0.76, 1.08, band) + shine * 0.3 + rim * 0.12;
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
