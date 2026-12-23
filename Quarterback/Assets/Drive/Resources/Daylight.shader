Shader "Quarterback/Daylight"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "RenderPipeline"="UniversalPipeline" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Sky { float4 position : SV_POSITION; float3 direction : TEXCOORD0; };
            Sky Vert(float3 position : POSITION)
            {
                Sky o;
                o.position = TransformObjectToHClip(position);
                o.direction = position;
                return o;
            }
            half _NightGame, _Cloud, _Roof;
            half4 Frag(Sky i) : SV_Target
            {
                float3 d = normalize(i.direction);
                half3 blue = lerp(half3(.68,.86,1),half3(.045,.26,.68),saturate(d.y*1.65));
                half sun = saturate(dot(d,normalize(float3(-.36,.8,-.48))));
                if (_Roof > .5) return half4(half3(.22,.25,.3)+.09*step(.9,frac(d.x*12)),1);
                blue=lerp(blue,half3(.42,.51,.59),_Cloud);
                blue=lerp(blue,half3(.018,.035,.1),_NightGame);
                sun*=1-max(_Cloud,_NightGame);
                return half4(blue+half3(1,.88,.65)*(.42*pow(sun,32)+pow(sun,900)),1);
            }
            ENDHLSL
        }
    }
}
