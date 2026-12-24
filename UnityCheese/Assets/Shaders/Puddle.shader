// Slippery Cheese: a melted puddle on the deck. A flat dome whose outline is bent here, so each trap looks poured. Solid, so nothing shines through and MSAA smooths its edge;
// drawn among the see-through things, after the decks have filled the depth buffer. It dissolves from the edge inwards with a glowing rim.
Shader "Cheese/Puddle"
{
    Properties
    {
        _Color ("Cheese", Color) = (1,.78,.25,1) _Deep ("Deep", Color) = (.93,.55,.12,1) [HDR] _Edge ("Edge", Color) = (1,.35,.1,1)
        _Fade ("Dissolved", Range(0,1)) = 0 _Pulse ("Pulse", Range(0,1)) = 0 _Seed ("Shape", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" "RenderType"="Transparent" }
        Pass
        {
            ZWrite On Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Noise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color, _Deep, _Edge; float _Fade, _Pulse, _Seed;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; float3 w : TEXCOORD0; half3 n : TEXCOORD1; float2 at : TEXCOORD2; float fog : TEXCOORD3; };
            V vert(float3 p : POSITION, float3 n : NORMAL)
            {
                V o; o.at = p.xz; float r = length(p.xz), a = atan2(p.z, p.x + 1e-5);      // at: place on the round puddle, 1 at the rim
                p.xz *= 1 + r * r * (.11 * sin(3 * a + _Seed) + .08 * sin(5 * a + _Seed * 2.3) + .04 * sin(8 * a - _Seed));
                o.w = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(n); o.pos = TransformWorldToHClip(o.w); o.fog = ComputeFogFactor(o.pos.z); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y, r = length(i.at); float3 lumps = NoiseD(i.at * 3.1 + _Seed + float2(t * .12, 0));
                float left = lumps.x * .55 + (1 - r) * .6 + .02 - _Fade * 1.2; clip(left);
                half3 n = normalize(i.n - half3(lumps.y, 0, lumps.z) * .13), v = GetWorldSpaceNormalizeViewDir(i.w), sun = _MainLightPosition.xyz;
                half3 c = lerp(_Deep.rgb, _Color.rgb, smoothstep(.15, .7, lumps.x + .35 - r * .35));
                c *= .52 * SampleSH(n) + _MainLightColor.rgb * (.28 + .30 * saturate(dot(n, sun)));                                    // light also comes through cheese: never quite dark
                c += _MainLightColor.rgb * .55 * smoothstep(.93, .97, dot(n, normalize(sun + v)));                                     // one painted highlight, like on the wheel
                half rim = smoothstep(.80, .92, r), wave = _Pulse * smoothstep(.16, 0, abs(frac(t * .8) * 1.1 - r)) * .55;             // wave: runs outwards, less than once a second
                c = lerp(c, _Edge.rgb, saturate(rim * .85 + wave)) + _Edge.rgb * smoothstep(.09, 0, left) * step(.001, _Fade) * 1.2;
                return half4(MixFog(c, i.fog), 1);
            }
            ENDHLSL
        }
    }
}
