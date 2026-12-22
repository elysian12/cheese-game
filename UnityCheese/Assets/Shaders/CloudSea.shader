Shader "Cheese/Cloud Sea"
{
    Properties
    {
        _Lit ("Lit", Color) = (1,.88,.76,1)
        _Shade ("Shade", Color) = (.36,.40,.68,1)
        _Horizon ("Horizon", Color) = (1,.74,.52,1)
        _Height ("Height", Float) = 13
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+10" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ CHEESE_LITE
            #include "Noise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Lit, _Shade, _Horizon; float _Height;
            CBUFFER_END
            float Billow(float2 p, int oct)                                      // rounded tops, creased valleys
            {
                p = p * .030 + _Time.y * float2(.006, .003);
                float v = 0, a = .55;
                for (int k = 0; k < oct; k++) { float n = Noise(p) * 2 - 1; v += a * (1 - n * n); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + _Time.y * .008; a *= .46; }
                return v;
            }
            float3 BillowD(float2 p)                                             // height and slope from 4 noise lookups instead of 18
            {
                p = p * .030 + _Time.y * float2(.006, .003);
                float2x2 m = float2x2(1.6, 1.2, -1.2, 1.6), j = float2x2(.030, 0, 0, .030);
                float3 v = float3(.029, 0, 0); float a = .55;                    // .029: the average of the two octaves left out
                for (int k = 0; k < 4; k++)
                {
                    float3 d = NoiseD(p); float n = d.x * 2 - 1;
                    v += a * float3(1 - n * n, -4 * n * mul(d.yz, j));
                    p = mul(m, p) + _Time.y * .008; j = mul(m, j); a *= .46;
                }
                return v;
            }
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; };
            V vert(float3 p : POSITION)
            {
                V o; o.w = TransformObjectToWorld(p); o.w.y += (Billow(o.w.xz, 4) - .7) * _Height;
                o.pos = TransformWorldToHClip(o.w); return o;
            }
            half4 frag(V i) : SV_Target
            {
                #ifdef CHEESE_LITE
                float3 b = BillowD(i.w.xz); float h = b.x;
                float3 n = normalize(float3(-b.y, 1 / _Height, -b.z));
                #else
                float e = 1.1, h = Billow(i.w.xz, 6);
                float3 n = normalize(float3(h - Billow(i.w.xz + float2(e, 0), 6), e / _Height, h - Billow(i.w.xz + float2(0, e), 6)));
                #endif
                float l = saturate(dot(n, _MainLightPosition.xyz) * .75 + .30) * smoothstep(.35, 1.0, h);
                float3 c = lerp(_Shade.rgb, _Lit.rgb, saturate(l * 1.25));
                float3 to = i.w - _WorldSpaceCameraPos; float dist = length(to);
                float s = saturate(dot(to / dist, _MainLightPosition.xyz));
                c += float3(1, .55, .25) * pow(s, 5) * .35 * h;
                c = lerp(c, _Horizon.rgb + float3(1, .72, .4) * pow(s, 6) * .22, 1 - exp(-pow(dist * .0036, 1.8)));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
