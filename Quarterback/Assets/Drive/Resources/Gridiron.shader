Shader "Quarterback/Gridiron"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Surface ("Surface", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Surface;
            CBUFFER_END
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 shade : TEXCOORD1;
            };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 tint : COLOR)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.position = TransformWorldToHClip(o.world);
                half3 n = TransformObjectToWorldNormal(normal);
                half sun = saturate(dot(n, half3(-.36,.8,-.48)));
                half3 baseColor = _Surface == 3 ? tint.rgb : _Color.rgb;
                half3 light = half3(.50,.55,.66) + half3(.69,.64,.53)*sun;
                o.shade = baseColor*light;
                if (_Surface == 3)
                {
                    half rim = 1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(o.world)));
                    o.shade += half3(.12,.17,.20)*rim*rim*saturate(n.y+.45);
                }
                return o;
            }
            float GridNoise(float2 p)
            {
                float3 v = frac(p.xyx*float3(.1031,.1030,.0973));
                v += dot(v,v.yzx+33.33);
                return frac((v.x+v.y)*v.z);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 color = i.shade;
                if (_Surface == 1)
                {
                    // Fade the grass grain with distance to avoid shimmer on a moving phone.
                    float2 grass = i.world.xz*float2(24,12);
                    float fade = saturate(1-length(fwidth(grass)));
                    color *= 1 + (GridNoise(floor(grass))-.5)*.24*fade;
                }
                if (_Surface == 2)
                {
                    // A seat is a fraction of a yard. Use the same pattern on both stands.
                    float2 stands = abs(i.world.xz-float2(0,50));
                    float along = stands.x-32 > stands.y-65 ? i.world.z : i.world.x;
                    float2 seat = float2(along*1.75,i.world.y/.65+.5);
                    float2 id = floor(seat);
                    float seed = GridNoise(id);
                    float2 p = frac(seat)-float2(.5,.44+seed*.12);
                    half3 fan = seed < .25 ? half3(.55,.12,.08) : half3(.04,.25,.55);
                    if (seed > .78) fan = half3(.73,.80,.87);
                    float2 head = (p-float2(0,.25))*float2(1,1.35);
                    if (dot(head,head) < .032) color = half3(.55,.34,.21);
                    else if (abs(p.x) < .36 && p.y < .12) color = fan*(.35+seed*.45);
                    // Divide the crowd into sections with concrete stairs.
                    if (frac((id.x+1)/21) < .045) color = half3(.12,.17,.22);
                }
                return half4(color,1);
            }
            ENDHLSL
        }
    }
}
