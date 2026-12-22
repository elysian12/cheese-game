// All matte scenery in one material: vertex colour is the palette colour, vertex alpha picks what is painted on it
// (0 nothing, .25 rock, .5 grass, .75 wood). Lit exactly like URP Lit with its shine switched off.
Shader "Cheese/Scenery"
{
    Properties
    {
        [NoScaleOffset] _Rock ("Rock", 2D) = "white" {} [NoScaleOffset] _Grass ("Grass", 2D) = "white" {} [NoScaleOffset] _Wood ("Wood", 2D) = "white" {}
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #define _SPECULARHIGHLIGHTS_OFF
        #define _ENVIRONMENTREFLECTIONS_OFF
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        CBUFFER_END
        float4 _CheeseBall;                                                      // the wheel as a ball: xyz centre, w radius squared (set by Quality)
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ LOD_FADE_CROSSFADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/LODCrossFade.hlsl"
            TEXTURE2D(_Rock); SAMPLER(sampler_Rock); TEXTURE2D(_Grass); SAMPLER(sampler_Grass); TEXTURE2D(_Wood); SAMPLER(sampler_Wood);
            struct A { float3 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; half4 c : COLOR; float fog : TEXCOORD3; };
            V vert(A v)
            {
                V o; o.w = TransformObjectToWorld(v.p); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv;
                o.c = half4(SRGBToLinear(v.c.rgb), v.c.a); o.pos = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.pos.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                #ifdef LOD_FADE_CROSSFADE
                LODFadeCrossFade(i.pos);
                #endif
                float2 dx = ddx(i.uv), dy = ddy(i.uv); half3 paint = 1; half4 c = i.c;
                UNITY_BRANCH if (c.a > .125)
                {
                    UNITY_BRANCH if (c.a < .375) paint = SAMPLE_TEXTURE2D_GRAD(_Rock, sampler_Rock, i.uv, dx, dy).rgb;
                    else if (c.a < .625) paint = SAMPLE_TEXTURE2D_GRAD(_Grass, sampler_Grass, i.uv, dx, dy).rgb;
                    else paint = SAMPLE_TEXTURE2D_GRAD(_Wood, sampler_Wood, i.uv, dx, dy).rgb;
                }
                InputData d = (InputData)0;
                d.positionWS = i.w; d.positionCS = i.pos; d.normalWS = normalize(i.n); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.w);
                d.shadowCoord = TransformWorldToShadowCoord(i.w); d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos); d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0;
                float3 ball = _CheeseBall.xyz - i.w; float far = dot(ball, ball) + 1e-4;
                s.occlusion = 1 - .72 * saturate(dot(d.normalWS, ball) * rsqrt(far) * _CheeseBall.w / far);  // sky hidden by the cheese: soft contact shade
                s.albedo = c.rgb * paint * lerp(.4, 1, s.occlusion); s.smoothness = .1; s.alpha = 1;
                return half4(MixFog(UniversalFragmentPBR(d, s).rgb, i.fog), 1);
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
            float4 vert(float3 p : POSITION, float3 n : NORMAL) : SV_POSITION { return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(p), TransformObjectToWorldNormal(n), _LightDirection))); }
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
            float4 vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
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
