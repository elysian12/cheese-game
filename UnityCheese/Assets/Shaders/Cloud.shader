Shader "Cheese/Cloud"
{
    Properties { _Lit ("Lit", Color) = (1,.94,.88,1) _Shade ("Shade", Color) = (.60,.62,.80,1) _Horizon ("Horizon", Color) = (1,.74,.52,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ CHEESE_LITE
            #include "Noise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Lit, _Shade, _Horizon;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; };
            V vert(float3 p : POSITION, float3 n : NORMAL) { V o; o.w = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(n); o.pos = TransformWorldToHClip(o.w); return o; }
            half4 frag(V i) : SV_Target
            {
                float3 to = i.w - _WorldSpaceCameraPos; float dist = length(to); to /= dist;
                float3 n = normalize(i.n);
                float puff = FBM4(i.w.xy * .9 + i.w.z * .7);
                float a = smoothstep(.12, 1.0, saturate(dot(n, -to)) + (puff - .5) * .7);   // wispy silhouettes
                float l = saturate(dot(n, _MainLightPosition.xyz) * .5 + .5 + (puff - .5) * .35 + n.y * .15);
                float s = saturate(dot(to, _MainLightPosition.xyz));
                float3 c = lerp(_Shade.rgb, _Lit.rgb, l) + float3(1, .6, .3) * pow(s, 5) * .4
                         + float3(1, .74, .52) * pow(1 - saturate(dot(n, -to)), 2) * l * .25;      // bright rims, brighter towards the sun
                return half4(lerp(c, _Horizon.rgb, 1 - exp(-pow(dist * .004, 2))), a * .95);
            }
            ENDHLSL
        }
    }
}
