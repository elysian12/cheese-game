// Mouse and cheese. URP Lit plus three cheap terms so the hero always reads against the sun: soft fill from the camera side,
// light that wraps past the shadow edge, and a warm rim. Vertex colour is baked ambient occlusion; the map's alpha scales the gloss.
Shader "Cheese/Hero"
{
    Properties
    {
        _BaseColor ("Color", Color) = (1,1,1,1) [NoScaleOffset] _BaseMap ("Map", 2D) = "white" {} [NoScaleOffset] _BumpMap ("Normal", 2D) = "bump" {}
        _Smoothness ("Smoothness", Float) = .2 _Cull ("Cull", Float) = 2
        _Fill ("Fill", Color) = (.42,.43,.50,1) _Rim ("Rim", Color) = (1,.80,.55,1) _Wrap ("Wrap", Float) = .30
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _BaseColor, _Fill, _Rim; half _Smoothness, _Cull, _Wrap;
        CBUFFER_END
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fog
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            struct A { float3 p : POSITION; float3 n : NORMAL; float4 t : TANGENT; float2 uv : TEXCOORD0; half4 c : COLOR; };
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; half ao : TEXCOORD4;
                #ifdef _NORMALMAP
                half4 t : TEXCOORD5;
                #endif
            };
            V vert(A v)
            {
                V o = (V)0; o.w = TransformObjectToWorld(v.p); o.n = TransformObjectToWorldNormal(v.n); o.uv = v.uv; o.ao = v.c.r;
                #ifdef _NORMALMAP
                o.t = half4(TransformObjectToWorldDir(v.t.xyz), v.t.w * GetOddNegativeScale());
                #endif
                o.pos = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.pos.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                InputData d = (InputData)0;
                d.normalWS = normalize(i.n);
                #ifdef _NORMALMAP
                half3 b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv)), side = cross(i.n, i.t.xyz) * i.t.w;
                d.normalWS = normalize(b.x * i.t.xyz + b.y * side + b.z * i.n);
                #endif
                d.positionWS = i.w; d.positionCS = i.pos; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.w);
                d.shadowCoord = TransformWorldToShadowCoord(i.w); d.bakedGI = SampleSH(d.normalWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.pos); d.shadowMask = 1;
                SurfaceData s = (SurfaceData)0;
                half4 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv); s.albedo = paint.rgb * _BaseColor.rgb * i.ao;   // holes stay deep in full sun too
                s.smoothness = _Smoothness * paint.a; s.occlusion = i.ao; s.alpha = 1;
                half nl = dot(d.normalWS, _MainLightPosition.xyz), nv = saturate(dot(d.normalWS, d.viewDirectionWS));
                half edge = 1 - nv; edge *= edge * edge;
                s.emission = i.ao * (s.albedo * (_Fill.rgb * (.4 + .6 * nv) * (1 - .7 * saturate(nl)) + _MainLightColor.rgb * _Wrap * saturate(1 - abs(nl)))
                           + _Rim.rgb * edge * saturate(nl * .5 + .6) * saturate(d.normalWS.y * .5 + .6));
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
            float4 vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
    }
}
