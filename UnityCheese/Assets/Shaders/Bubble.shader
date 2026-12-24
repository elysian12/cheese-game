// Cheese Shield: a thin golden bubble. Only its rim is strong; the middle stays clear, so neither mouse nor track is hidden. One pass, no picture, no copy of the screen, no depth texture.
Shader "Cheese/Bubble"
{
    Properties
    {
        [HDR] _Rim ("Rim", Color) = (1.7,1.15,.35,1) _Body ("Middle", Range(0,.3)) = .04
        _Open ("Grown", Range(0,1)) = 1 _Glow ("Strength", Range(0,1.5)) = 1 _Hit ("Ripple from (xyz), age 0 to 1 (w)", Vector) = (0,0,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" "RenderType"="Transparent" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off Cull Back
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Noise.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Rim, _Hit; float _Body, _Open, _Glow;
            CBUFFER_END
            struct V { float4 pos : SV_POSITION; float3 p : TEXCOORD0; half3 n : TEXCOORD1; half3 v : TEXCOORD2; };
            V vert(float3 p : POSITION, float3 n : NORMAL)
            {
                V o; o.p = p * 2; float t = _Time.y;                             // the ball of the builder has radius .5
                p *= 1 + .012 * sin(t * 3.1 + o.p.y * 5) + .012 * sin(t * 2.3 + o.p.x * 6);
                float3 w = TransformObjectToWorld(p); o.pos = TransformWorldToHClip(w); o.n = TransformObjectToWorldNormal(n); o.v = GetWorldSpaceNormalizeViewDir(w); return o;
            }
            half4 frag(V i) : SV_Target
            {
                half3 n = normalize(i.n); half nv = saturate(dot(n, normalize(i.v))), f = 1 - nv; float t = _Time.y;
                half rim = f * f * (.35 + .65 * f), silk = .5 + .5 * sin(i.p.y * 7 + 2.2 * sin(i.p.x * 3 + t * .9) + t * 1.3);           // slow bands, as on a soap bubble
                half shine = smoothstep(.955, .985, dot(n, normalize(_MainLightPosition.xyz + normalize(i.v))));
                float far = acos(clamp(dot(normalize(i.p), _Hit.xyz), -1, 1)) * .3183, age = _Hit.w;                                    // far: 0 where it was hit, 1 on the other side
                half ripple = saturate(1 - abs(far - age * 1.1) * 9) * (1 - age), flash = (1 - age) * (1 - age) * .30 * step(age, .999);
                float line_ = i.p.y * .5 + .5, left = _Open * 1.42 - line_ - Noise(i.p.xy * 3.3 + i.p.z * 2) * .33;                    // grows from the wheel upwards, in flakes
                half there = smoothstep(0, .05, left), brim = there * smoothstep(.16, .02, left) * step(_Open, .999);
                half a = _Body * (.6 + .8 * silk) + rim * (.62 + .18 * silk) + shine * .55 + ripple * .75 + flash * (.3 + rim) + brim * .8;
                a = saturate(a * _Glow) * there * smoothstep(-.98, -.55, i.p.y);                                                       // fades out where it meets the deck
                half3 c = lerp(_Rim.rgb, half3(1.5, 1.4, 1.1), saturate(shine + ripple * .7 + brim * .5));
                return half4(c * a, a * .8);
            }
            ENDHLSL
        }
    }
}
