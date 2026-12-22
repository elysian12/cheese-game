#ifndef CHEESE_NOISE
#define CHEESE_NOISE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * f * (f * (f * 6 - 15) + 10);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}
float3 NoiseD(float2 p)                                                          // noise and its slope in one go
{
    float2 i = floor(p), f = frac(p), u = f * f * f * (f * (f * 6 - 15) + 10), du = 30 * f * f * (f - 1) * (f - 1);
    float a = Hash(i), b = Hash(i + float2(1, 0)), c = Hash(i + float2(0, 1)), d = Hash(i + 1), k = a - b - c + d;
    return float3(a + (b - a) * u.x + (c - a) * u.y + k * u.x * u.y, du * float2(b - a + k * u.y, c - a + k * u.x));
}
#ifdef CHEESE_LITE                                                               // phones: half the detail, same average
#define FBM4(p) (Fbm(p, 2) + .094)
#else
#define FBM4(p) Fbm(p, 4)
#endif
float Fbm(float2 p, int octaves)
{
    float v = 0, a = .5;
    for (int k = 0; k < octaves; k++) { v += a * Noise(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 7.3; a *= .5; }
    return v;
}
#endif
