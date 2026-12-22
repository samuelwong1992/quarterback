Shader "Quarterback/Roster"
{
    Properties
    {
        _BaseMap("Jersey weave",2D)="white"{}
        _BaseColor("Team",Color)=(1,1,1,1)
        _Print("Numbers",Color)=(1,1,1,1)
        _Number("Number",Float)=54
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            // Core declares VertexPositionInputs for the URP lighting and shadow headers.
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _Print;
                float _Number;
            CBUFFER_END
            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);
            struct Varying { float4 position:SV_POSITION; float2 uv:TEXCOORD0; half3 normal:TEXCOORD1; };
            Varying Vert(float4 vertex:POSITION,float3 normal:NORMAL,float2 uv:TEXCOORD0)
            {
                Varying v;
                v.position=TransformObjectToHClip(vertex.xyz);
                v.normal=TransformObjectToWorldNormal(normal);
                v.uv=uv;
                return v;
            }
            // Block numerals with clipped corners. UVs are in jersey.svg units.
            float digit(float2 p,int n)
            {
                float2 q=abs(p);
                float outside=max(max(q.x-23,q.y-47),q.x+q.y-62);
                bool h=(p.y < -24) ? n!=1 && n!=4 :
                        (p.y > 24) ? n!=1 && n!=4 && n!=7 : n!=0 && n!=1 && n!=7;
                bool v=p.x<0 ? (p.y<0 ? n!=1 && n!=2 && n!=3 && n!=7 : n==0 || n==2 || n==6 || n==8)
                             : (p.y<0 ? n!=5 && n!=6 : n!=2);
                float d=min(h ? abs(q.y-round(q.y/40)*40)-7 : 100,v ? 9-q.x : 100);
                if(n==1) d=q.x-7;
                float aa=clamp(fwidth(p.y)+fwidth(p.x),1,8);
                return 1-smoothstep(-aa*.5,aa*.5,max(d,outside));
            }
            half4 Frag(Varying v):SV_Target
            {
                float2 uv=v.uv*float2(1024,512);
                float2 p=uv.x<735 ? (uv-float2(589,268)) / float2(.94,1.12)
                                  : (uv-float2(881,265)) / float2(1.08,1.18);
                float ink=max(digit(p+float2(28,0),(int)(_Number/10)),digit(p-float2(28,0),(int)_Number%10));
                half3 src=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,v.uv).rgb;
                half3 cloth=_BaseColor.rgb;
                if(uv.x<470) cloth=lerp(cloth,_Print.rgb,smoothstep(.25,.85,src.g));
                half3 n=normalize(v.normal);
                Light sun=GetMainLight();
                half3 light=max(.23h,SampleSH(n))+sun.color*saturate(dot(n,sun.direction));
                return half4(lerp(cloth,_Print.rgb,ink)*light,1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
