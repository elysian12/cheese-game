Shader "Cheese/Sky"
{
    Properties
    {
        _Zenith ("Zenith", Color) = (.10,.26,.58,1)
        _Mid ("Mid", Color) = (.38,.60,.82,1)
        _Blush ("Blush", Color) = (.93,.62,.66,1)
        _Horizon ("Horizon", Color) = (1,.74,.52,1)
        [HDR] _Sun ("Sun", Color) = (1,.72,.40,1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Noise.hlsl"
            float4 _Zenith, _Mid, _Blush, _Horizon, _Sun;
            struct V { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.pos = TransformObjectToHClip(p); o.dir = p; return o; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = saturate(d.y), s = saturate(dot(d, _MainLightPosition.xyz));
                float3 c = lerp(_Horizon.rgb, _Blush.rgb, smoothstep(0, .12, y) * .7);
                c = lerp(c, _Mid.rgb, smoothstep(.03, .24, y));
                c = lerp(c, _Zenith.rgb, smoothstep(.12, .65, y));
                float2 uv = d.xz / (y + .12);                                    // high thin cloud
                float w = Fbm(uv * float2(1.1, 2.6) + _Time.y * .004, 5);
                float cirrus = smoothstep(.48, .80, w) * smoothstep(.03, .22, y) * .75;
                c = lerp(c, lerp(float3(1, .90, .84), _Sun.rgb * 1.3, pow(s, 4)), cirrus);
                c += _Sun.rgb * (pow(s, 6) * .22 + pow(s, 60) * .45 + pow(s, 700) * 1.5 + smoothstep(.99935, .99965, s) * 8);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
