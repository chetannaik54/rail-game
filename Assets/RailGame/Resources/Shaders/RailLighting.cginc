#ifndef RAIL_LIGHTING_INCLUDED
#define RAIL_LIGHTING_INCLUDED

// Set every frame by Atmosphere.cs
float4 _RGSunDir;        // xyz towards the sun or moon
float4 _RGSun;           // rgb
float4 _RGSky;           // rgb ambient from above
float4 _RGGround;        // rgb ambient from below
float4 _RGFog;           // rgb haze, a density
float4 _RGFogSun;        // rgb haze looking towards the sun
float4 _RGParams;        // x night 0..1, y wetness 0..1
float4 _RGHeadPos;       // xyz headlight, w strength
float4 _RGHeadDir;

float3 RailHaze(float3 col, float3 toPoint, float dist)
{
    float f = 1 - exp(-pow(dist * _RGFog.a, 1.6));
    float s = pow(saturate(dot(toPoint, _RGSunDir.xyz)), 6);
    return lerp(col, lerp(_RGFog.rgb, _RGFogSun.rgb, s), f);
}

float3 RailShade(float3 albedo, float glow, float window, float gloss, float lamp, float sky, float3 n, float3 world, float shadow)
{
    float night = _RGParams.x, wet = _RGParams.y;
    float3 ray = world - _WorldSpaceCameraPos;
    float dist = max(length(ray), 0.001);
    ray /= dist;

    // Rain darkens surfaces and makes anything facing the sky reflective
    float puddle = wet * saturate(n.y) * smoothstep(0.3, 0.9, sky);
    float3 base = albedo * (1 - 0.32 * wet * smoothstep(0.2, 0.8, sky));
    gloss = max(gloss, puddle * 0.5);

    float open = smoothstep(0.12, 0.75, sky);
    float sun = saturate(dot(n, _RGSunDir.xyz)) * shadow * open;
    float3 light = lerp(_RGGround.rgb, _RGSky.rgb, n.y * 0.5 + 0.5) * sky + _RGSun.rgb * sun;
    light += float3(1.0, 0.80, 0.52) * lamp * max(night * 0.85, 1 - smoothstep(0.02, 0.3, sky)) * (0.65 + 0.35 * n.y);

    // Headlight, worked out here so it costs no extra pass
    float3 h = world - _RGHeadPos.xyz;
    float hd = max(length(h), 0.5);
    h /= hd;
    float cone = smoothstep(0.86, 0.996, dot(h, _RGHeadDir.xyz));
    light += float3(1.0, 0.95, 0.82) * cone * _RGHeadPos.w * (0.25 + 0.75 * saturate(dot(n, -h) * 2.2)) / (1 + hd * hd * 0.00022);

    float3 col = base * light;

    // Reflections of sky and sun
    float3 r = reflect(ray, n);
    float fres = 0.04 + 0.96 * pow(1 - saturate(dot(n, -ray)), 5);
    float3 env = lerp(_RGGround.rgb * 0.6, _RGFog.rgb, smoothstep(-0.15, 0.1, r.y));
    env = lerp(env, _RGSky.rgb, smoothstep(0.1, 0.8, r.y));
    col = lerp(col, env * sky, saturate(gloss * fres * 0.9 + gloss * gloss * 0.10));
    col += _RGSun.rgb * pow(saturate(dot(r, _RGSunDir.xyz)), 90) * gloss * sun * 1.4;

    // Glow: up to 0.5 is lit at night only, above that always
    float always = saturate(glow * 2 - 1), dark = saturate(glow * 2) * night;
    col += albedo * (always * 1.3 + dark * 1.5);
    col += float3(1.0, 0.74, 0.40) * window * night * 0.85;

    return RailHaze(col, ray, dist);
}
#endif
