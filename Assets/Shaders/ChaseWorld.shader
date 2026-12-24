// The whole city: roads, buildings, cars, pavement. One light shader made for phones.
// - Moon or sun with soft shadows, and sky ambient.
// - Every street lamp lights what is near it. There are no real lights: lamps stand on a grid, so each pixel can work out
//   where its nearest lamp is (keep LAMP_ in step with CityBuilder.LampHead).
// - Wet asphalt mirrors the lamps in long streaks, and the sky.
// - Facades are photos laid out in world units, so a building that is lowered loses floors instead of being squashed.
// Weather.cs sets the _Chase... globals.
Shader "Chase/World"
{
    Properties
    {
        [MainTexture] _BaseMap("Texture", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (1,1,1,1)
        _Smoothness("Smoothness", Range(0,1)) = .15
        _Road("The road: smoothness and puddles from alpha", Float) = 0
        _WorldTile("World units per texture tile; 0 uses the mesh UV", Float) = 0
        _Joints("Paving joints, units apart; 0 none", Float) = 0
        _Facade("Facade: columns, rows, tile width, tile height", Vector) = (0,0,0,0)
        [Toggle(_ALPHATEST_ON)] _Leaves("Leaves: cut out by alpha", Float) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        _Vehicle("Car: colours and surface kinds in the vertices; 2 also has a texture", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            float4 _Facade;
            half _Smoothness;
            half _Road;
            float _WorldTile;
            float _Joints;
            half _Vehicle;
            half _Leaves;
            half _Cull;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"
        float4 _ChaseCar; // the player's car, set by CameraFollow; w = 0 when nothing should be cleared

        // Leaves between the camera and the car, or right in front of the lens, dissolve so a tree never hides the car.
        void ClearTheView(float3 p, float2 pixel)
        {
            if (_ChaseCar.w < .5) return;
            float3 toCar = _ChaseCar.xyz - _WorldSpaceCameraPos, q = p - _WorldSpaceCameraPos;
            float t = dot(q, toCar) / max(dot(toCar, toCar), .01);
            float off = length(q - toCar * saturate(t));
            float keep = max(smoothstep(1.5, 2.6, off), step(1.15, t)) * smoothstep(2.5, 5, length(q));
            clip(keep - InterleavedGradientNoise(pixel, 0) * .98 - .01);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

            TEXTURE2D(_ChaseAsphaltNormal); TEXTURECUBE(_ChaseCity); SAMPLER(sampler_ChaseCity);
            half _ChaseMirror, _ChaseCityReady;
            TEXTURE2D(_ChaseAsphalt); TEXTURE2D(_ChaseSigns);
            half4 _ChaseSkyTop, _ChaseSkyLow, _ChaseLamp;
            half _ChaseWet, _ChaseNight;

            #define LAMP_CELL 20.0
            #define LAMP_AT 2.6
            #define LAMP_Y 4.6

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                half fog : TEXCOORD3;
                half4 color : TEXCOORD4;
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
                o.color = v.color;
                return o;
            }

            float Hash(float2 p)
            {
                p = frac(p * float2(.1031, .1030));
                p += dot(p, p.yx + 33.33);
                return frac((p.x + p.y) * p.x);
            }

            half3 RoomLight(float k) // warm bulbs, office white, now and then a blue screen
            {
                half3 c = lerp(half3(1, .58, .22), half3(1, .82, .56), frac(k * 17));
                c = lerp(c, half3(.72, .86, 1), step(.72, frac(k * 31)));
                return lerp(c, half3(.25, .5, 1), step(.93, frac(k * 47)));
            }

            half3 Neon(float k)
            {
                k = frac(k * 7.7) * 5;
                return k < 1 ? half3(1, .12, .34) : k < 2 ? half3(.08, .75, 1) : k < 3 ? half3(1, .5, .08) : k < 4 ? half3(.55, .2, 1) : half3(.95, .95, 1);
            }

            // What the wet road mirrors: follows the reflected ray through the picture until it goes behind something.
            // a = how sure it is
            half4 MirrorScene(float3 p, float3 r, float2 pixel)
            {
                float t = .5 * (1 + .35 * InterleavedGradientNoise(pixel, 0)), last = 0;
                for (int k = 0; k < 18; k++)
                {
                    float3 q = p + r * t;
                    float4 c = TransformWorldToHClip(q);
                    float2 uv = ComputeNormalizedDeviceCoordinates(q, UNITY_MATRIX_VP);
                    if (c.w <= .1 || any(uv < 0) || any(uv > 1)) break;
                    float behind = c.w - LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r, _ZBufferParams);
                    if (behind > 0 && behind < 1 + t * .4)
                    {
                        float a = last, b = t;
                        for (int m = 0; m < 4; m++)
                        {
                            float mid = (a + b) * .5;
                            q = p + r * mid;
                            uv = ComputeNormalizedDeviceCoordinates(q, UNITY_MATRIX_VP);
                            float d = LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r, _ZBufferParams);
                            if (TransformWorldToHClip(q).w > d) b = mid; else a = mid;
                        }
                        float2 blur = float2(.0012, .004) * min(t, 6);
                        half3 seen = SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, uv, 0).rgb * .4
                                   + SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, uv + blur, 0).rgb * .3
                                   + SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, uv - blur, 0).rgb * .3;
                        float2 edge = saturate((.5 - abs(uv - .5)) * 9);
                        return half4(min(seen, 1.6), edge.x * edge.y);
                    }
                    last = t;
                    t *= 1.27;
                }
                return 0;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = i.positionWS;
                #if defined(_ALPHATEST_ON)
                ClearTheView(i.positionWS, i.positionCS.xy);
                #endif
                half3 n = normalize(i.normalWS);
                half3 view = GetWorldSpaceNormalizeViewDir(p);
                half3 an = abs(n);
                bool top = an.y > .6;
                float2 flat2 = top ? p.xz : an.x > an.z ? p.zy : p.xy;
                half smooth = _Smoothness, ao = 1, mirrorBoost = 0;
                half3 glow = 0, albedo;

                if (_Vehicle > .5)
                {
                    half kind = i.color.a;
                    albedo = i.color.rgb;
                    if (_Vehicle > 1.5) albedo *= SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * (kind > .9 ? _BaseColor.rgb : 1); // a detailed car
                    if (kind > .9)      { smooth = .92; mirrorBoost = .13; }           // paint
                    else if (kind > .7) { smooth = .12; }                              // rubber
                    else if (kind > .5) { smooth = .95; mirrorBoost = .30; }           // glass
                    else if (kind > .3) { smooth = .8;  mirrorBoost = .30; }           // chrome
                    else                { smooth = .5; glow = albedo * (kind > .1 ? 3.2 : 2.2); } // lamps
                    ao = lerp(.55, 1, saturate((p.y - .1) * 1.6));
                }
                else if (_Facade.x > 0 && !top)
                {
                    float2 block = floor(p.xz / LAMP_CELL);
                    float seed = Hash(block * 3.7 + 11);
                    float2 uv = float2(flat2.x + floor(seed * 9) * _Facade.z / _Facade.x, flat2.y) / _Facade.zw;
                    half4 wall = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                    albedo = wall.rgb * lerp(_BaseColor.rgb, 1, wall.a);
                    half glass = wall.a;
                    float2 room = floor(uv * _Facade.xy);
                    // whole floors tend to be on or off together
                    float r = Hash(room + block * 5 + an.x * 50), storey = Hash(float2(room.y, block.x + block.y * 7) + 90);
                    half on = step(1 - _ChaseNight * lerp(.12, .62, storey), r);
                    half3 lamp = RoomLight(Hash(room * 3.1 + 7)) * lerp(.35, 1, _ChaseNight);
                    half below = frac(uv.y * _Facade.y);              // brighter near the ceiling
                    glow = glass * on * lamp * (albedo * 5.5 + .10) * (.45 + .9 * below) * (.6 + .8 * frac(r * 61));
                    smooth = lerp(.2, .95, glass);
                    mirrorBoost = glass * .22 * (1 - on);
                    ao = lerp(.45, 1, saturate(p.y / 9));

                    if (p.y < 3.05) // the street level: lit shop windows under a sign
                    {
                        float shop = floor(flat2.x / 3.9);
                        float s = Hash(float2(shop, seed * 60) + an.x * 20), x = frac(flat2.x / 3.9);
                        half open = step(.34, s) * (.25 + .75 * _ChaseNight);
                        half3 tint = lerp(RoomLight(s), Neon(s), step(.72, frac(s * 23)) * .7);
                        half edge = step(.05, x) * step(x, .95);
                        half pane = edge * step(.35, p.y) * step(p.y, 2.2) * step(.035, abs(frac(x * 3) - .5) * -1 + .5);
                        // inside: a bright ceiling, and shelves of goods that melt into a plain glow far away
                        float2 item = float2(flat2.x * 5.5, (p.y - .35) * 2.2);
                        half far = saturate(max(fwidth(item.x), fwidth(item.y)) * 1.6);
                        half tall = .35 + .55 * Hash(floor(item) + shop), kindOf = Hash(floor(item) * 3.3 + 5);
                        half inItem = step(frac(item.y), tall) * step(.12, frac(item.x));
                        half3 wares = lerp(half3(.22, .19, .15), lerp(half3(.75, .3, .2), half3(.3, .55, .7), kindOf) * (.35 + .6 * frac(kindOf * 9)), inItem);
                        wares *= step(.08, frac(item.y));
                        wares = lerp(wares, half3(.3, .27, .24), far);
                        wares = lerp(wares, half3(1.1, 1.05, 1), smoothstep(1.85, 2.15, p.y));
                        half band = edge * step(2.42, p.y) * step(p.y, 2.96);
                        float pick = floor(frac(s * 57) * 16);
                        float2 suv = float2((x + fmod(pick, 2)) * .5, (saturate((p.y - 2.42) / .54) + floor(pick / 2)) / 8);
                        bool mirrored = an.x > an.z ? n.x < 0 : n.z > 0; // seen from its own side, the wall runs right to left
                        if (mirrored) suv.x = ((1 - x) + fmod(pick, 2)) * .5;
                        half letters = SAMPLE_TEXTURE2D_LOD(_ChaseSigns, sampler_BaseMap, suv, saturate(fwidth(flat2.x) * 30 - .6) * 2).r;
                        // closed shops have a ribbed shutter
                        albedo = open > 0 ? half3(.045, .045, .05) : half3(.12, .125, .13) * (.75 + .5 * abs(frac(p.y * 5) - .5) * (1 - far));
                        smooth = lerp(.25, .9, pane);
                        mirrorBoost = pane * .12;
                        glow = pane * open * tint * wares * 1.5 + band * open * Neon(s) * (.05 + 2.4 * letters);
                        ao = .7;
                    }
                }
                else
                {
                    float2 uv = _WorldTile > 0 ? flat2 / _WorldTile : i.uv;
                    half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv);
                    #if defined(_ALPHATEST_ON)
                    clip(tex.a - .4);
                    n = normalize(n + view * .15);
                    #endif
                    albedo = tex.rgb * _BaseColor.rgb;
                    if (_Facade.x > 0) { albedo = dot(albedo, .33).xxx * .5; }
                    if (_Road > .5)
                    {
                        albedo *= .35 + .65 * SAMPLE_TEXTURE2D(_ChaseAsphalt, sampler_BaseMap, p.xz / 3.7).r / .32;
                        half puddle = smoothstep(.45, .8, tex.a) * _ChaseWet;
                        smooth = lerp(tex.a * .6 + .15, lerp(.62, .97, puddle), _ChaseWet);
                        albedo *= lerp(1, lerp(.75, .4, puddle), _ChaseWet);
                        float2 r = p.xz * 2.2;
                        half2 ripple = half2(sin(r.x * 3.1 + _Time.y * 9 + sin(r.y * 2.3) * 2), cos(r.y * 2.9 - _Time.y * 8 + sin(r.x * 2.7) * 2));
                        n = normalize(n + half3(ripple.x, 0, ripple.y) * .007 * _ChaseWet);
                        half2 grain = SAMPLE_TEXTURE2D(_ChaseAsphaltNormal, sampler_BaseMap, p.xz / 2.6).rg * 2 - 1;
                        n = normalize(n + half3(grain.x, 0, grain.y) * lerp(.35, .05, max(puddle, _ChaseWet * .75)));
                        mirrorBoost = puddle * .22 + _ChaseWet * .07;
                    }
                    else if (_Joints > 0 && top)
                    {
                        float2 q = p.xz / _Joints, w = max(fwidth(q), 1e-4), d = abs(frac(q) - .5);
                        float2 joint = saturate((d - .475) / w + .5) * saturate(.25 / max(w.x, w.y));
                        albedo *= (.88 + .24 * Hash(floor(q) + 71)) * (1 - .55 * max(joint.x, joint.y));
                        smooth = lerp(smooth, .7, _ChaseWet);
                        albedo *= lerp(1, .7, _ChaseWet);
                    }
                }

                // moon or sun
                Light sun = GetMainLight(TransformWorldToShadowCoord(p));
                half shade = sun.shadowAttenuation * sun.distanceAttenuation;
                half3 light = sun.color * (saturate(dot(n, sun.direction)) * shade) + SampleSH(n) * ao;
                half power = exp2(3 + smooth * 7);
                half3 spec = sun.color * (pow(saturate(dot(n, normalize(sun.direction + view))), power) * smooth * smooth * 1.6 * shade);
                half3 r = reflect(-view, n);

                // the nearest street lamp
                float2 post = round((p.xz - LAMP_AT) / LAMP_CELL) * LAMP_CELL + LAMP_AT;
                float3 toLamp = float3(post.x, LAMP_Y, post.y) - p;
                float dist2 = dot(toLamp, toLamp);
                half fall = saturate(1 - dist2 / 150); fall *= fall;
                half3 dir = toLamp * rsqrt(max(dist2, .01));
                half cone = smoothstep(-.1, .55, dir.y);
                half3 lampLight = _ChaseLamp.rgb * (fall * cone * (_Vehicle > .5 ? .35 : 1));
                light += lampLight * (saturate(dot(n, dir)) * 1.15 + .10);
                spec += lampLight * (pow(saturate(dot(n, normalize(dir + view))), power) * smooth * smooth * 3);
                if (_Road > .5 && r.y > .05)
                {
                    // where the mirrored view passes lamp height, and the lamp nearest to that; drawn out along the view
                    float2 hit = p.xz + r.xz * ((LAMP_Y - p.y) / r.y);
                    float2 q = hit - (round((hit - LAMP_AT) / LAMP_CELL) * LAMP_CELL + LAMP_AT);
                    float2 along = normalize(r.xz + 1e-4);
                    float da = dot(q, along), dc = dot(q, float2(-along.y, along.x));
                    half streak = (exp(-dc * dc * .9 - da * da * .045) + .8 * exp(-dot(q, q) * 2.5)) * saturate(1.3 - distance(hit, p.xz) / 70);
                    spec += _ChaseLamp.rgb * streak * smooth * smooth * lerp(.05, .3, _ChaseWet);
                }

                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                for (uint k = 0u; k < count; k++)
                {
                    Light l = GetAdditionalLight(k, p);
                    half3 c = l.color * l.distanceAttenuation;
                    light += c * saturate(dot(n, l.direction));
                    spec += c * (pow(saturate(dot(n, normalize(l.direction + view))), power) * smooth * smooth);
                }
                #endif

                // the sky mirrored in glass, car paint and wet asphalt; the city glows along its horizon
                half3 sky = lerp(_ChaseSkyLow.rgb, _ChaseSkyTop.rgb, saturate(r.y * 1.25));
                if (_Road > .5)
                {
                    if (_ChaseMirror > .5 && _ChaseWet > .05)
                    {
                        half4 seen = MirrorScene(p, reflect(-view, normalize(lerp(half3(0, 1, 0), n, .35))), i.positionCS.xy);
                        sky = lerp(sky, seen.rgb, seen.a);
                    }
                }
                else if (_ChaseCityReady > .5 && smooth > .6)
                    sky = SAMPLE_TEXTURECUBE_LOD(_ChaseCity, sampler_ChaseCity, r, (1 - smooth) * 5).rgb * 1.3;
                half fresnel = .04 + .96 * pow(1 - saturate(dot(n, view)), 5);
                half mirror = saturate(fresnel + mirrorBoost) * smooth;
                half3 color = albedo * light * (1 - mirror) + sky * mirror * lerp(1, ao, .5) + spec + glow;
                if (_Vehicle > .5 && i.color.a > .5)
                {
                    // street lights sliding over the paint and glass as you drive
                    half sweep = saturate(sin(r.x * 5 + p.x * .5) * sin(r.z * 5 + p.z * .5));
                    color += _ChaseLamp.rgb * (sweep * sweep * sweep * (.03 + .25 * fresnel) * smooth * saturate(r.y * 2 + .4));
                }
                if (_Vehicle > .5) color += albedo * _ChaseNight * .16 + sky * .05 * pow(1 - saturate(dot(n, view)), 2); // cars stand out from the street
                return half4(MixFog(color, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 p = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.normalOS), _LightDirection)));
                o.uv = v.uv;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - .4);
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings Vert(Attributes v) { Varyings o; UNITY_SETUP_INSTANCE_ID(v); o.positionWS = TransformObjectToWorld(v.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.uv = v.uv; return o; }
            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - .4);
                ClearTheView(i.positionWS, i.positionCS.xy);
                #endif
                return i.positionCS.z;
            }
            ENDHLSL
        }
    }
}
