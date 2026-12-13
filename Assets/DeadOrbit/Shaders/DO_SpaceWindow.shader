// Dead Orbit - a window glass that shows space: samples a cubemap baked from the station centre along the
// view direction, so the stars and the Earth sit "infinitely far" behind the hull at no extra render cost.
// An iris shutter is drawn in the same pass: _Open 0 = closed metal blades, 1 = fully open.
Shader "DeadOrbit/SpaceWindow"
{
    Properties
    {
        _Cube ("Space cubemap", Cube) = "" {}
        _Exposure ("Exposure", Range(0, 3)) = 1.2
        _Tint ("Glass tint", Color) = (0.8, 0.88, 1, 1)
        _Edge ("Edge darkening", Range(0, 1)) = 0.5
        _Open ("Shutter open", Range(0, 1)) = 0
        _Blade ("Blade colour", Color) = (0.16, 0.17, 0.19, 1)
        _Lit ("Blade light", Range(0, 2)) = 1
        _Bias ("View bias (added to the look direction)", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURECUBE(_Cube); SAMPLER(sampler_Cube);
            CBUFFER_START(UnityPerMaterial)
                float _Exposure; float4 _Tint; float _Edge; float _Open; float4 _Blade; float _Lit; float4 _Bias;
            CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float3 wpos : TEXCOORD0; float2 uv : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V vert(A v)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.wpos = TransformObjectToWorld(v.pos.xyz);
                o.pos = TransformWorldToHClip(o.wpos);
                o.uv = v.uv;
                return o;
            }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.uv * 2.0 - 1.0;
                float r = length(p);
                float aa = fwidth(r) * 1.5;

                float3 dir = normalize(normalize(i.wpos - GetCameraPositionWS()) + _Bias.xyz);
                half3 sky = SAMPLE_TEXTURECUBE(_Cube, sampler_Cube, dir).rgb * _Exposure;
                half3 glass = sky * _Tint.rgb * (1.0 - _Edge * smoothstep(0.55, 1.0, r));
                glass += 0.03 * saturate(1.0 - r) * _Tint.rgb;                  // faint sheen: glass, not a hole

                // iris: 8 curved blades; the aperture grows with _Open and the blades twist as they retract
                float open = saturate(_Open);
                float ap = open * 1.08;
                float ang = atan2(p.y, p.x) + r * 2.2 + open * 1.4;
                float f = frac(ang * 8.0 / 6.2831853);
                float seam = abs(f - 0.5);
                float seamLine = smoothstep(0.03, 0.0, (0.5 - seam) * (0.6 + r));
                float bladeShade = 0.75 + 0.25 * f;                              // each blade darker towards its seam
                half3 blade = _Blade.rgb * _Lit * bladeShade * (1.0 - 0.6 * seamLine);
                blade *= 0.7 + 0.3 * smoothstep(1.0, 0.2, r);
                float lip = smoothstep(ap - 0.03, ap, r) * smoothstep(ap + 0.05, ap, r);   // bright edge of the aperture
                blade += lip * 0.12 * _Lit;
                float bladeMask = smoothstep(ap - aa, ap + aa, r);
                return half4(lerp(glass, blade, bladeMask), 1);
            }
            ENDHLSL
        }
    }
}
