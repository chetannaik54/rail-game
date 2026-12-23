// Rain streaks: a box of thin quads that wraps around the camera, animated on the GPU.
Shader "RailGame/Rain"
{
    Properties { _Box ("Box size", Float) = 26 }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "RailLighting.cginc"

            float _Box;
            float4 _RGRainWind;     // xyz velocity of the drops relative to the camera, w strength
            float4 _RGRainShift;    // xyz distance fallen so far, wrapped to the box

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float fade : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                float3 cam = _WorldSpaceCameraPos;
                float3 p = v.vertex.xyz * _Box + _RGRainShift.xyz;
                p = frac(p / _Box) * _Box - _Box * 0.5;
                float3 dir = normalize(_RGRainWind.xyz);
                float len = 0.35 + length(_RGRainWind.xyz) * 0.018;
                float3 side = normalize(cross(dir, normalize(p + 0.001)));
                float3 w = cam + p + dir * (v.uv.y - 0.5) * len + side * (v.uv.x - 0.5) * 0.013;
                o.pos = mul(UNITY_MATRIX_VP, float4(w, 1));
                o.uv = v.uv;
                float d = length(p);
                o.fade = smoothstep(0.9, 3.0, d) * (1 - smoothstep(_Box * 0.32, _Box * 0.5, d)) * _RGRainWind.w;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float a = i.fade * 0.32 * smoothstep(0, 0.35, i.uv.y) * smoothstep(1, 0.65, i.uv.y);
                return float4(_RGFog.rgb * 0.75 + _RGSky.rgb * 0.5 + 0.06, a);
            }
            ENDCG
        }
    }
}
