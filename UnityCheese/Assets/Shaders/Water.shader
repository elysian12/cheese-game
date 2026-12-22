Shader "Cheese/Waterfall"
{
    Properties { _Color ("Color", Color) = (.30,.62,.78,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ CHEESE_LITE
            #include "Noise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            V vert(float3 p : POSITION, float2 uv : TEXCOORD0) { V o; o.pos = TransformObjectToHClip(p); o.uv = uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float fall = smoothstep(2.5, 7, i.uv.y);                         // calm stream, then falling
                float t = _Time.y * lerp(1.0, 3.2, fall);
                float n = FBM4(float2(i.uv.x * 9, i.uv.y * lerp(1.4, .55, fall) - t));
                float edge = abs(i.uv.x * 2 - 1);
                float foam = saturate(smoothstep(.48, .72, n + edge * .22) + fall * .25);
                float a = lerp(.75, .9, foam) * smoothstep(1.0, .72, edge + (n - .5) * .4) * smoothstep(21, 12, i.uv.y);
                return half4(lerp(_Color.rgb, float3(1, .97, .94), foam), a);
            }
            ENDHLSL
        }
    }
}
