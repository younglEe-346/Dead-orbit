// Dead Orbit - the Earth: NASA Blue Marble day map, a sun-lit terminator, drifting clouds,
// ocean glint and a blue atmosphere rim. One unlit pass, no realtime lights (Quest friendly).
Shader "DeadOrbit/Earth"
{
    Properties
    {
        _MainTex ("Day map", 2D) = "white" {}
        _Clouds ("Clouds (alpha)", 2D) = "black" {}
        _SunDir ("Direction to the sun (world)", Vector) = (-0.5, 0.45, -0.75, 0)
        _Atmo ("Atmosphere colour", Color) = (0.35, 0.6, 1, 1)
        _Night ("Night tint", Color) = (0.01, 0.015, 0.04, 1)
        _CloudDrift ("Cloud drift (uv / s)", Float) = 0.0012
        _Brightness ("Brightness", Float) = 1.15
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry-999" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_Clouds);  SAMPLER(sampler_Clouds);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST, _Clouds_ST, _SunDir, _Atmo, _Night;
                float _CloudDrift, _Brightness;
            CBUFFER_END

            struct A { float4 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 nW : TEXCOORD1; float3 pW : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };

            V vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pW = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.pW);
                o.nW = TransformObjectToWorldNormal(v.n);
                o.uv = v.uv;
                return o;
            }

            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 N = normalize(i.nW);
                float3 L = normalize(_SunDir.xyz);
                float3 Vd = normalize(GetCameraPositionWS() - i.pW);
                float ndl = dot(N, L);
                float day = smoothstep(-0.12, 0.35, ndl);

                half3 ground = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                float ocean = saturate((ground.b - ground.r) * 5.0);
                float2 cuv = i.uv + float2(_Time.y * _CloudDrift, 0);
                float cloud = SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, cuv).a;
                // cloud shadows: sample a little towards the sun
                float shade = SAMPLE_TEXTURE2D(_Clouds, sampler_Clouds, cuv + float2(0.002, -0.001)).a;

                half3 col = ground * _Brightness * (1.0 - shade * 0.35);
                float3 H = normalize(L + Vd);
                col += ocean * pow(saturate(dot(N, H)), 80.0) * 0.8 * (1.0 - cloud);
                col = lerp(col, half3(1, 1, 1), cloud * 0.92);
                col = col * day + _Night.rgb * (1.0 - day);
                // warm band along the terminator
                float dusk = saturate(1.0 - abs(ndl) * 6.0);
                col += half3(0.35, 0.12, 0.03) * dusk * 0.25;
                // atmosphere: brighter towards the limb, on the lit side
                float fres = pow(1.0 - saturate(dot(N, Vd)), 3.0);
                col += _Atmo.rgb * fres * (0.15 + 1.1 * saturate(ndl + 0.25));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
