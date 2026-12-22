// Leaves and blades of a whole island in one draw: vertex colour is the leaf colour, vertex alpha how freely it moves.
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
        struct A { float3 p : POSITION; float3 n : NORMAL; half4 c : COLOR; };
        float3 Sway(A v)                                                         // three sines and no noise: cheap enough for every blade
        {
            float3 w = TransformObjectToWorld(v.p); float t = _Time.y * 1.6;
            float gust = 1.1 + .4 * sin(w.x * .37 + w.z * .29 - _Time.y * 1.1);
            w += float3(sin(t + w.x * .8 + w.y), sin(t * 2.3 + w.z * 3) * .3, cos(t * .8 + w.z * .8 + w.y)) * _Wind * gust * v.c.a;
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
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; half3 sun : TEXCOORD1; half3 sky : TEXCOORD2; float fog : TEXCOORD3; };
            V vert(A v)                                                          // every leaf has one normal, so light it per vertex
            {
                V o; o.w = Sway(v); o.pos = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.pos.z);
                Light l = GetMainLight(); float3 n = TransformObjectToWorldNormal(v.n), view = normalize(_WorldSpaceCameraPos - o.w);
                half3 c = _BaseColor.rgb * SRGBToLinear(v.c.rgb);
                half wrap = saturate(dot(n, l.direction) * .65 + .35);
                half glow = pow(saturate(dot(-view, l.direction)), 3) * .35;     // sun through the leaves
                o.sun = c * l.color * (wrap + glow); o.sky = c * SampleSH(n); return o;
            }
            half4 frag(V i) : SV_Target
            {
                #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(i.pos);
                #endif
                half shade = GetMainLight(TransformWorldToShadowCoord(i.w)).shadowAttenuation;
                return half4(MixFog(i.sun * lerp(.25, 1, shade) + i.sky, i.fog), 1);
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
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            float4 vert(A v) : SV_POSITION { return TransformWorldToHClip(Sway(v)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target
            {
                #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(p);
                #endif
                return p.z;
            }
            ENDHLSL
        }
    }
}
