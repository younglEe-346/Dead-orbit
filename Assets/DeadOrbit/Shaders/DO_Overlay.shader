// Dead Orbit - one quad in front of the eyes: the comfort vignette while walking, and the frost that
// creeps in from the edges as the air turns bad. One draw call, and the renderer is off when both are 0.
Shader "DeadOrbit/Overlay"
{
    Properties
    {
        _Vignette ("Vignette", Range(0, 1)) = 0
        _Frost ("Frost", Range(0, 1)) = 0
        _FrostColor ("Frost colour", Color) = (0.72, 0.86, 1, 1)
        _Size ("Quad size / distance", Float) = 5.33
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Overlay" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Off ZWrite Off ZTest Always
            Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Vignette; float _Frost; float4 _FrostColor; float _Size;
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
            float hash(float2 p) { float3 q = frac(p.xyx * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
            float noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(hash(i), hash(i + float2(1, 0)), f.x), lerp(hash(i + float2(0, 1)), hash(i + 1), f.x), f.y);
            }
            half4 frag(V i) : SV_Target
            {
                float2 p = (i.uv - 0.5) * _Size;          // tangent of the view angle
                float r = length(p);
                float dark = smoothstep(0.52, 1.05, r) * _Vignette;
                float2 q = float2(p.x * 0.8 - p.y * 0.6, p.x * 0.6 + p.y * 0.8);   // turned, so the cells do not line up
                float crystals = noise(p * 6) * 0.5 + noise(q * 13) * 0.33 + noise(p * 27) * 0.17;
                float ice = smoothstep(1.55 - _Frost * 0.65, 1.85, r + (crystals - 0.5) * 0.8) * saturate(_Frost * 2) * 0.62;
                float a = saturate(dark + ice * (1 - dark));
                float3 c = a > 0.001 ? _FrostColor.rgb * (0.7 + 0.5 * crystals) * ice * (1 - dark) / a : 0;
                return half4(c, a);
            }
            ENDHLSL
        }
    }
}
