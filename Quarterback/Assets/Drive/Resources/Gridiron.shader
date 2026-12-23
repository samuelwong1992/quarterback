Shader "Quarterback/Gridiron"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Surface ("Surface", Float) = 0
        _FaceDetail ("Facial detail", 2D) = "gray" {}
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
            half3 _HomeFans;
            half _NightGame;
            TEXTURE2D(_FaceDetail);
            SAMPLER(sampler_FaceDetail);
            struct Varyings
            {
                float4 position : SV_POSITION;
                float3 world : TEXCOORD0;
                half3 shade : TEXCOORD1;
                float3 cloth : TEXCOORD2;
                float3 face : TEXCOORD3;
                half4 shell : TEXCOORD4;
            };
            Varyings Vert(float3 position : POSITION, float3 normal : NORMAL, half4 tint : COLOR, float2 finish : TEXCOORD1)
            {
                Varyings o;
                o.world = TransformObjectToWorld(position);
                o.position = TransformWorldToHClip(o.world);
                half3 n = TransformObjectToWorldNormal(normal);
                half sun = saturate(dot(n, half3(-.36,.8,-.48)));
                // Skin vertices have zero alpha. All uniform colors stay opaque.
                half3 baseColor = _Surface == 3 ? lerp(_Color.rgb,tint.rgb,tint.a) : _Color.rgb;
                half3 light = half3(.50,.55,.66) + half3(.69,.64,.53)*sun;
                o.shade = baseColor*light;
                // Invert the helmet fit applied in tools/athletes.py.
                o.face = float3(position.xy/float2(.84*.23,.865*.25)+float2(.5,.6),finish.x-1.5);
                o.shell = half4(n,saturate(1-abs(finish.x-1)));
                o.cloth = float3(position.x + .68*position.z, position.y, saturate(-finish.x));
                if (_Surface == 3)
                {
                    half rim = 1-saturate(dot(n,GetWorldSpaceNormalizeViewDir(o.world)));
                    half3 halfway = normalize(GetWorldSpaceNormalizeViewDir(o.world) + half3(-.36,.8,-.48));
                    half specular = saturate(dot(n,halfway));
                    o.shade += (1-tint.a)*.065*pow(specular,14);
                    o.shade += half3(.075,.095,.11)*rim*rim*saturate(n.y+.45);
                    o.shade *= 1-.78*finish.y;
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
                if (_Surface == 3)
                {
                    if (i.shell.w>.5)
                    {
                        // Evaluate the curved shell per pixel to keep small
                        // highlights moving continuously across the crown.
                        half3 view = GetWorldSpaceNormalizeViewDir(i.world);
                        half3 n = normalize(i.shell.xyz);
                        half3 reflection = reflect(-view,n);
                        half sky = smoothstep(.05,.5,reflection.y);
                        half edge = 1-saturate(dot(view,n));
                        color += lerp(half3(.015,.027,.017),half3(.13,.19,.28),sky)
                               * (.21+.79*edge*edge);
                        half glint = saturate(dot(reflection,half3(-.36,.8,-.48)));
                        color += .86*pow(glint,46);
                    }
                    if (i.face.z>0)
                        color *= 2*SAMPLE_TEXTURE2D(_FaceDetail,sampler_FaceDetail,i.face.xy).rgb;
                    // Local coordinates keep the weave fixed to the moving jersey.
                    float2 uv = i.cloth.xy*float2(240,310);
                    float strength = i.cloth.z*saturate(1-length(fwidth(uv)));
                    uv.x += .5*frac(floor(uv.y)*.5);
                    float2 stitch = frac(uv)-.5;
                    color *= 1 + strength*(.06-.29*saturate(1-8*dot(stitch,stitch)));
                }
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
                    half3 fan = seed < .25 ? half3(.55,.12,.08) : _HomeFans;
                    if (seed > .78) fan = half3(.73,.80,.87);
                    float2 head = (p-float2(0,.25))*float2(1,1.35);
                    if (dot(head,head) < .032) color = half3(.55,.34,.21);
                    else if (abs(p.x) < .36 && p.y < .12) color = fan*(.35+seed*.45);
                    // Divide the crowd into sections with concrete stairs.
                    if (frac((id.x+1)/21) < .045) color = half3(.12,.17,.22);
                }
                return half4(color * lerp(1.0, .83, _NightGame),1);
            }
            ENDHLSL
        }
    }
}
