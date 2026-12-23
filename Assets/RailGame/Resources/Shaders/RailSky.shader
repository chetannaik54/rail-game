Shader "RailGame/Sky"
{
    Properties { _NoiseTex ("Noise", 2D) = "gray" {} }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "RailLighting.cginc"

            sampler2D _NoiseTex;
            float4 _RGZenith;     // rgb, a cloud cover

            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (float4 vertex : POSITION)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(vertex);
                o.dir = vertex.xyz;
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float up = saturate(d.y);
                float s = saturate(dot(d, _RGSunDir.xyz));
                float3 haze = lerp(_RGFog.rgb, _RGFogSun.rgb, pow(s, 6));
                float3 col = lerp(haze, _RGZenith.rgb, 1 - exp(-up * 3.6));

                float2 p = d.xz / (d.y + 0.16);
                float c = tex2D(_NoiseTex, p * 0.055 + _Time.x * 0.012).g * 0.62 + tex2D(_NoiseTex, p * 0.17 - _Time.x * 0.02).g * 0.38;
                float cover = _RGZenith.a;
                float cloud = smoothstep(0.62 - cover * 0.42, 0.86 - cover * 0.30, c) * smoothstep(0.02, 0.22, d.y);
                float3 cloudCol = _RGSky.rgb * 0.75 + _RGSun.rgb * (0.38 + 0.4 * pow(s, 4)) * (1 - 0.55 * cover) + _RGFog.rgb * 0.15;
                col = lerp(col, cloudCol, cloud * 0.85);

                float clear = 1 - cloud;
                col += _RGSun.rgb * (smoothstep(0.9993, 0.9997, s) * 3 + pow(s, 350) * 0.5) * clear * (1 - cover * 0.8);
                float star = step(0.9965, frac(sin(dot(floor(d * 190), float3(12.99, 78.23, 37.72))) * 43758.55));
                col += star * smoothstep(0.6, 1, _RGParams.x) * clear * up * 0.7;
                return float4(col, 1);
            }
            ENDCG
        }
    }
}
