// Stream and waterfall ribbon. UV x: across (edges 0 and 1), UV y: metres travelled. One draw, two noise samples, no texture.
Shader "Cheese/Waterfall"
{
    Properties { _Color ("Lit", Color) = (.50,.77,.84,1) _Deep ("Deep", Color) = (.36,.64,.77,1) }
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
            #pragma multi_compile_fog
            #include "Noise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Deep;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float fall : TEXCOORD1; float fog : TEXCOORD2; };
            V vert(float3 p : POSITION, float2 uv : TEXCOORD0)
            {
                V o; o.pos = TransformObjectToHClip(p); o.uv = uv; o.fog = ComputeFogFactor(o.pos.z);
                o.fall = smoothstep(3, 6, uv.y); return o;                       // calm stream, then falling
            }
            half4 frag(V i) : SV_Target
            {
                float edge = abs(i.uv.x * 2 - 1), t = _Time.y;
                // Two layers at different speeds: broad ripples or strands, and finer ones sliding over them. Falling water is stretched along its path.
                float a = Noise(float2(i.uv.x * 7, i.uv.y * 1.9 - t * 1.0)), b = Noise(float2(i.uv.x * 15 + 3, i.uv.y * 3.4 - t * 1.6));
                if (i.fall > 0) { float2 q = float2(i.uv.x, i.uv.y - t * 5); a = lerp(a, Noise(float2(q.x * 9, q.y * .30)), i.fall); b = lerp(b, Noise(float2(q.x * 21 + 3, q.y * .5 - t * 1.5)), i.fall); }
                half n = a * .6 + b * .4, body = smoothstep(.25, .75, a);
                half lip = 1 - saturate(abs(i.uv.y - 4.6) * .9);                 // foam where the stream tips over the rim
                half foam = smoothstep(.65, .73, n + edge * edge * .20 + lip * .22 + i.fall * .17);      // crisp, painted edge
                half3 c = lerp(lerp(_Deep.rgb, _Color.rgb, body), half3(1, .97, .93), foam * .9);
                half alpha = smoothstep(1.02, .86, edge + (n - .5) * .5 * (.35 + i.fall)) * smoothstep(21, 11, i.uv.y + n * 5) * lerp(.90, .96, foam);
                return half4(MixFog(c, i.fog), alpha);
            }
            ENDHLSL
        }
    }
}
