// The whole city: roads, buildings, cars, pavement. One light shader made for phones.
// Sun with soft shadows, sky ambient, darker walls near the street, a sky reflection drawn from two colours
// (no reflection probe), windows that light up at night, and wet roads in the rain.
// Weather.cs sets the _Chase... globals.
Shader "Chase/World"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = .15
        _AlphaSmooth("Smoothness from texture alpha", Float) = 0
        _Building("Building: street shading, neutral roof, windows", Float) = 0
        _Car("Car: always a little brighter than the street", Float) = 0
        _Pattern("0 none, 1 paving stones, 2 grass", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Smoothness;
            half _AlphaSmooth;
            half _Building;
            half _Pattern;
            half _Car;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            half4 _ChaseSkyTop, _ChaseSkyLow;
            half _ChaseWet, _ChaseNight;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(.1031, .1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + float2(1,1)), f.x), f.y);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
                half3 albedo = tex.rgb * _BaseColor.rgb;
                half3 n = normalize(i.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half up = saturate(n.y * 4 - 3);          // 1 on flat tops
                half smooth = _Smoothness;
                half ao = 1;
                half3 glow = 0;
                half pane = 0;

                if (_AlphaSmooth > .5)
                {
                    // the road: dry it is matt; wet it is dark and shiny, most of all in the puddles
                    half puddle = smoothstep(.45, .8, tex.a);
                    smooth = lerp(tex.a * .35, lerp(.72, .96, puddle), _ChaseWet);
                    albedo *= lerp(1, lerp(.62, .42, puddle), _ChaseWet);
                    float2 r = i.positionWS.xz * 2.2;
                    half2 ripple = half2(sin(r.x * 3.1 + _Time.y * 9 + sin(r.y * 2.3) * 2), cos(r.y * 2.9 - _Time.y * 8 + sin(r.x * 2.7) * 2));
                    n = normalize(n + half3(ripple.x, 0, ripple.y) * .035 * _ChaseWet);
                }
                else if (_Pattern > 1.5 && up > .5)
                {
                    float2 p = i.positionWS.xz;           // grass: mowing stripes and soft patches
                    albedo *= .9 + .1 * step(.5, frac((p.x + p.y) * .22)) + .22 * (Noise(p * .7) - .5) + .16 * (Noise(p * 5) - .5);
                }
                else if (_Pattern > .5 && up > .5)
                {
                    float2 p = i.positionWS.xz / 1.25;    // paving stones: joints, and each stone a little different
                    float2 w = max(fwidth(p), 1e-4), d = abs(frac(p) - .5);
                    float2 joint = saturate((d - .47) / w + .5) * saturate(.25 / max(w.x, w.y));
                    albedo *= (.94 + .12 * Hash(floor(p) + 71)) * (1 - .22 * max(joint.x, joint.y));
                    smooth = lerp(smooth, .6, _ChaseWet);
                    albedo *= lerp(1, .72, _ChaseWet);
                }

                if (_Building > .5)
                {
                    // darker toward the street, like light that can't reach down between houses
                    ao = lerp(.5, 1, saturate(i.positionWS.y / 7));
                    // roofs: greyer, so a street of coloured houses isn't a sheet of colour from above
                    half grey = dot(albedo, half3(.3, .59, .11));
                    albedo = lerp(albedo, lerp(grey.xxx, half3(.42, .43, .46), .55), up * .72);

                    // window glass: the light-blue colours of the building kit's atlas
                    half glass = step(.625, i.uv.x) * step(i.uv.x, .75) * step(.5, i.uv.y) * step(i.uv.y, .75) * (1 - up);
                    if (glass > .5)
                    {
                        float3 q = floor(i.positionWS * float3(.62, .5, .62) + n * .5);
                        float room = Hash(q.xz * 7.3 + q.y * 19.1 + 40);
                        half3 lamp = lerp(half3(1, .62, .25), half3(1, .86, .58), frac(room * 17));
                        lamp = lerp(lamp, half3(.45, .8, 1), step(.9, frac(room * 31)));
                        half on = step(.42, room) * _ChaseNight;
                        albedo = lerp(half3(.10, .19, .30), half3(.05, .06, .09), on);
                        smooth = .85;
                        pane = .38 * (1 - on);
                        glow = lamp * on * (1.1 + 1.1 * frac(room * 53));
                    }
                }

                // sun and shadow
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half shade = sun.shadowAttenuation * sun.distanceAttenuation;
                half3 light = sun.color * (saturate(dot(n, sun.direction)) * shade * lerp(1, ao, .5)) + SampleSH(n) * ao;

                light *= 1 + _Car * .22;
                light += _Car * _ChaseNight * half3(.42, .42, .48); // cars must stand out in the dark

                half power = exp2(3 + smooth * 7);
                half3 h = normalize(sun.direction + view);
                half3 spec = sun.color * (pow(saturate(dot(n, h)), power) * smooth * smooth * 1.6 * shade);

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint k = 0u; k < count; k++)
                {
                    Light l = GetAdditionalLight(k, i.positionWS);
                    half3 c = l.color * (l.distanceAttenuation);
                    light += c * saturate(dot(n, l.direction));
                    spec += c * (pow(saturate(dot(n, normalize(l.direction + view))), power) * smooth * smooth);
                }
                #endif

                // the sky mirrored in glass, car paint and wet asphalt
                half3 r = reflect(-view, n);
                half3 sky = lerp(_ChaseSkyLow.rgb, _ChaseSkyTop.rgb, saturate(r.y * 1.3));
                half fresnel = .04 + .96 * pow(1 - saturate(dot(n, view)), 5);
                half mirror = saturate(fresnel + .12 * smooth + pane) * smooth;

                half3 color = albedo * light * (1 - mirror) + sky * mirror * lerp(1, ao, .6) + spec + glow;
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                float4 c = TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.normalOS), _LightDirection));
                return ApplyShadowClamping(c);
            }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformObjectToHClip(v.positionOS.xyz); }
            half4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
