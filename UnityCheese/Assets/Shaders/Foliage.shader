Shader "Cheese/Foliage"
{
    Properties { _BaseColor ("Color", Color) = (.3,.5,.1,1) _Wind ("Wind", Float) = .06 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Cull Off
        HLSLINCLUDE
        #include "Noise.hlsl"
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseColor; float _Wind;
        CBUFFER_END
        struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
        float3 Sway(A v)                                                         // uv.y is how freely a vertex moves
        {
            float3 w = TransformObjectToWorld(v.p); float t = _Time.y * 1.6;
            float gust = .6 + Noise(w.xz * .12 - _Time.y * .35);
            w += float3(sin(t + w.x * .8 + w.y), sin(t * 2.3 + w.z * 3) * .3, cos(t * .8 + w.z * .8 + w.y)) * _Wind * gust * v.uv.y;
            return w;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; };
            V vert(A v) { V o; o.w = Sway(v); o.n = TransformObjectToWorldNormal(v.n); o.pos = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.pos.z); return o; }
            half4 frag(V i) : SV_Target
            {
                Light l = GetMainLight(TransformWorldToShadowCoord(i.w));
                float3 n = normalize(i.n), view = normalize(_WorldSpaceCameraPos - i.w);
                float wrap = saturate(dot(n, l.direction) * .65 + .35);
                float glow = pow(saturate(dot(-view, l.direction)), 3) * .35;      // sun through the leaves
                float3 c = _BaseColor.rgb * (l.color * (wrap + glow) * lerp(.25, 1, l.shadowAttenuation) + SampleSH(n));
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(A v) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(Sway(v), TransformObjectToWorldNormal(v.n), _LightDirection))); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 vert(A v) : SV_POSITION { return TransformWorldToHClip(Sway(v)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
