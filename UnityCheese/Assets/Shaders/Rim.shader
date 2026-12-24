// Turbo Roll: light on the edges of the wheel. The mesh's vertex colour says how bright, streaks run round it. Added to the picture, so it can only get brighter.
Shader "Cheese/Rim"
{
    Properties { [HDR] _Color ("Glow", Color) = (2.2,1.05,.22,1) _Glow ("Strength", Range(0,1.5)) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "RenderType"="Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color; float _Glow;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; half b : TEXCOORD0; float2 yz : TEXCOORD1; };
            V vert(float3 p : POSITION, half4 c : COLOR) { V o; o.pos = TransformObjectToHClip(p); o.b = c.r; o.yz = p.yz; return o; }
            half4 frag(V i) : SV_Target
            {
                half run = .65 + .35 * sin(atan2(i.yz.x, i.yz.y + 1e-5) * 4 + _Time.y * 9);      // forwards, as the wheel rolls
                return half4(_Color.rgb * (i.b * i.b * run * _Glow), 0);
            }
            ENDHLSL
        }
    }
}
