Shader "Quarterback/Gridiron"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct Varyings { float4 position : SV_POSITION; half3 shade : TEXCOORD0; };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL)
            {
                Varyings o;
                o.position = TransformObjectToHClip(position);
                half diffuse = saturate(dot(TransformObjectToWorldNormal(normal), half3(-.36,.8,-.48)));
                o.shade = _Color.rgb * (.62h + .47h * diffuse);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(i.shade, 1); }
            ENDHLSL
        }
    }
}
