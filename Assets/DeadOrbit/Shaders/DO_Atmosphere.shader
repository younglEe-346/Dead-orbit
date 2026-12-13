// Dead Orbit - thin glowing halo just outside the Earth's limb. Back faces of a shell slightly
// bigger than the planet, additive; the planet's depth hides the part behind it.
Shader "DeadOrbit/Atmosphere"
{
    Properties
    {
        _Color ("Colour", Color) = (0.3, 0.55, 1, 1)
        _SunDir ("Direction to the sun (world)", Vector) = (-0.5, 0.45, -0.75, 0)
        _Shell ("Shell radius / planet radius", Float) = 1.025
        _Intensity ("Intensity", Float) = 1.4
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Geometry-998" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Front
            ZWrite Off
            Blend One One
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Color, _SunDir;
                float _Shell, _Intensity;
            CBUFFER_END
            struct A { float4 pos : POSITION; float3 n : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 nW : TEXCOORD0; float3 pW : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pW = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.pW);
                o.nW = TransformObjectToWorldNormal(v.n);
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 N = normalize(i.nW);
                float3 Vd = normalize(GetCameraPositionWS() - i.pW);
                float a = saturate(-dot(N, Vd));
                float limb = sqrt(saturate(1.0 - 1.0 / (_Shell * _Shell)));   // value of a at the planet's limb
                float g = pow(saturate(a / limb), 2.2);
                float sun = saturate(dot(N, normalize(_SunDir.xyz)) * 0.9 + 0.35);
                return half4(_Color.rgb * g * sun * _Intensity, 1);
            }
            ENDHLSL
        }
    }
}
