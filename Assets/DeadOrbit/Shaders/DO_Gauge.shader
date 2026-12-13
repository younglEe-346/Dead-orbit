// Dead Orbit - wrist gauges and hologram parts: an unlit quad that draws a ring, a bar, an icon or a plain panel.
// _Mode 5 = full-colour picture from the atlas.
// _Mode 0 = ring (fills clockwise from the top), 1 = bar (fills left to right), 2 = icon (texture alpha), 3 = rounded panel, 4 = disc.
Shader "DeadOrbit/Gauge"
{
    Properties
    {
        _MainTex ("Icon atlas", 2D) = "white" {}
        _Cell ("Atlas cell (x, y, size)", Vector) = (0, 0, 0.25, 0)
        _Color ("Fill colour", Color) = (0.3, 1, 0.5, 1)
        _BackColor ("Empty colour", Color) = (1, 1, 1, 0.15)
        _Fill ("Fill", Range(0, 1)) = 1
        _Mode ("Mode", Float) = 0
        _Thickness ("Ring thickness", Range(0.02, 0.5)) = 0.16
        _Alpha ("Alpha", Range(0, 1)) = 1
        [Enum(UnityEngine.Rendering.CompareFunction)] _ZTest ("ZTest", Float) = 4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite Off
            ZTest [_ZTest]
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST; float4 _Cell; float4 _Color; float4 _BackColor;
                float _Fill; float _Mode; float _Thickness; float _Alpha;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos = TransformObjectToHClip(v.pos.xyz);
                o.uv = v.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.uv * 2.0 - 1.0;
                float aa = fwidth(p.x) * 1.5;
                half4 c = 0;
                if (_Mode < 0.5)
                {
                    float r = length(p);
                    float band = smoothstep(1.0, 1.0 - aa, r) * smoothstep(1.0 - _Thickness - aa, 1.0 - _Thickness, r);
                    float ang = atan2(p.x, p.y) / 6.2831853 + 0.5;          // 0 at the bottom, going round
                    ang = frac(ang + 0.5);                                    // 0 at the top, clockwise
                    float on = step(ang, _Fill);
                    c = lerp(_BackColor, _Color, on);
                    c.a *= band;
                }
                else if (_Mode < 1.5)
                {
                    float2 q = abs(p) - float2(1.0, 1.0) + 0.25;
                    float d = length(max(q, 0.0)) - 0.25;
                    float inside = smoothstep(aa, -aa, d);
                    float on = step(i.uv.x, _Fill);
                    c = lerp(_BackColor, _Color, on);
                    c.a *= inside;
                }
                else if (_Mode < 2.5)
                {
                    float2 uv = _Cell.xy + i.uv * float2(_Cell.z, _Cell.w > 0 ? _Cell.w : _Cell.z);
                    half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                    c = half4(_Color.rgb, _Color.a * t.a);
                }
                else if (_Mode > 4.5)
                {
                    // full-colour picture from the atlas cell (tutorial)
                    float2 uv = _Cell.xy + i.uv * float2(_Cell.z, _Cell.w > 0 ? _Cell.w : _Cell.z);
                    half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
                    c = half4(t.rgb * _Color.rgb, t.a * _Color.a);
                }
                else if (_Mode > 3.5)
                {
                    // soft-edged disc with a glow
                    float r = length(p);
                    c = _Color;
                    c.a *= smoothstep(1.0, 1.0 - aa, r) * (0.55 + 0.45 * smoothstep(0.75, 0.55, r));
                }
                else
                {
                    float2 q = abs(p) - float2(1.0, 1.0) + 0.18;
                    float d = length(max(q, 0.0)) - 0.18;
                    float inside = smoothstep(aa, -aa, d);
                    float edge = smoothstep(aa * 3.0, 0.0, abs(d + 0.03));
                    c = _BackColor;
                    c.rgb = lerp(c.rgb, _Color.rgb, edge);
                    c.a = inside * max(_BackColor.a, edge * _Color.a);
                }
                c.a *= _Alpha;
                return c;
            }
            ENDHLSL
        }
    }
}
