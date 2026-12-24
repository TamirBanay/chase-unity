// Soft see-through shapes with no textures: light pools, rings, beams, smoke, and dark patches under cars and houses.
Shader "Chase/Soft"
{
    Properties
    {
        [HDR] _Color("Colour", Color) = (1,1,1,1)
        _Shape("0 disc, 1 ring, 2 beam, 3 puff, 4 box, 5 wash", Float) = 0
        _Particle("Use the particle's colour", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _Dst("Blend with: One adds light, OneMinusSrcAlpha covers", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha [_Dst]
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Shape, _Particle, _Dst;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; half fog : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = _Particle > .5 ? v.color * _Color : _Color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                half d = length(p), a;
                if (_Shape < .5) { a = saturate(1 - d); a *= a; }
                else if (_Shape < 1.5) a = smoothstep(1, .93, d) * (smoothstep(.72, .86, d) + .16 * d);
                else if (_Shape < 2.5) { a = saturate(1 - i.uv.y) * smoothstep(1, 0, abs(p.x)); }
                else if (_Shape < 3.5) a = smoothstep(1, .35, d + .13 * sin(atan2(p.y, p.x) * 5));
                else if (_Shape > 4.5) { a = saturate(1 - i.uv.y); a *= a * a * smoothstep(1, .75, abs(p.x)); } // light falling out of a window
                else { half2 e = smoothstep(1, .55, abs(p)); a = e.x * e.y; }
                half4 c = i.color;
                c.a *= a;
                half clearness = ComputeFogIntensity(i.fog);
                #if defined(FOG_LINEAR) || defined(FOG_EXP) || defined(FOG_EXP2)
                c.a *= clearness;
                #endif
                return c;
            }
            ENDHLSL
        }
    }
}
