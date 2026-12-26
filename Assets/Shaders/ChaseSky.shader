// The night sky: a glow over the horizon, drifting clouds lit by the city, stars, a moon, and far towers with lit windows
// that hide where the built city ends. Weather.cs sets the _Chase... globals.
Shader "Chase/Sky"
{
    SubShader
    {
        Tags { "RenderType"="Background" "Queue"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _ChaseHaze, _ChaseSkyTop, _ChaseSkyLow;
            half _ChaseWet, _ChaseNight;
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float4 v : POSITION) { Varyings o; o.positionCS = TransformObjectToHClip(v.xyz); o.dir = v.xyz; return o; }
            float Hash(float2 p) { p = frac(p * float2(.1031, .1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                half3 c = lerp(_ChaseHaze.rgb, _ChaseSkyTop.rgb * .55, saturate(up * 2.2));
                c = lerp(c, _ChaseSkyLow.rgb, exp(-up * 9) * (1 - _ChaseWet) * .45);
                float2 q = d.xz / (up + .16) * 1.6 + _Time.y * .012;
                float cloud = Noise(q) * .55 + Noise(q * 2.3 + 7) * .3 + Noise(q * 5.1 + 3) * .15;
                cloud = smoothstep(lerp(.48, .22, _ChaseWet), .8, cloud) * saturate(up * 8);
                float2 s = float2(atan2(d.x, d.z) * 90, d.y * 130);
                float star = step(.985, Hash(floor(s))) * saturate(1 - length(frac(s) - .5) * 3) * saturate(up * 4 - .4);
                c += star * _ChaseNight * (1 - cloud) * .8;
                float moon = dot(d, normalize(float3(.55, .42, .75)));
                c += (smoothstep(.9988, .9992, moon) * half3(1.6, 1.6, 1.45) + pow(saturate(moon), 90) * .10) * (1 - cloud * .9) * _ChaseNight;
                c = lerp(c, _ChaseHaze.rgb * 1.25 + _ChaseSkyLow.rgb * .10, cloud * .75);

                // the skyline
                float az = atan2(d.x, d.z) * 26, el = d.y / max(length(d.xz), .01);
                for (int k = 0; k < 2; k++)
                {
                    float a = az * (k == 0 ? 1.7 : 1) + k * 31, id = floor(a);
                    float h = (k == 0 ? .13 : .09) + (k == 0 ? .10 : .12) * Hash(float2(id, 3 + k * 9));
                    if (el < h && frac(a) > .06)
                    {
                        float2 w = float2(frac(a) * 9, el * 150);
                        float lit = step(.72, Hash(floor(w) + id * 13)) * step(.25, frac(w.x)) * step(.35, frac(w.y));
                        c = _ChaseHaze.rgb * (k == 0 ? .92 : .8) + lit * half3(1, .72, .4) * .22 * _ChaseNight;
                    }
                }
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
