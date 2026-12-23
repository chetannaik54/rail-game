// One shader for the whole world. Colour comes from vertices; lighting, wetness, night and haze from
// global values set by Atmosphere.cs. Deliberately has very few variants, so builds stay quick and small.
Shader "RailGame/Surface"
{
    Properties
    {
        _MainTex ("Facade", 2D) = "white" {}
        _NoiseTex ("Noise", 2D) = "gray" {}
        _Facade ("Use facade texture", Float) = 0
        _Detail ("Ground detail", Float) = 0
        _Shade ("Sky seen by a moving object", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #include "UnityCG.cginc"
            #include "AutoLight.cginc"
            #include "RailLighting.cginc"

            sampler2D _MainTex, _NoiseTex;
            float _Facade, _Detail, _Shade;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float2 extra : TEXCOORD1;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float4 color : COLOR0;
                float4 uv : TEXCOORD0;      // xy facade / gloss, zw lamp and sky
                float3 world : TEXCOORD1;
                float3 normal : TEXCOORD2;
                SHADOW_COORDS(3)
            };

            v2f vert (appdata v)
            {
                v2f o;
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                o.color = v.color;
                o.uv = float4(v.uv, v.extra.x, v.extra.y * _Shade);
                TRANSFER_SHADOW(o);
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                float shadow = SHADOW_ATTENUATION(i);
                float3 n = normalize(i.normal);
                float3 albedo = i.color.rgb;
                float window = 0;
                float gloss = i.uv.x;
                if (_Facade > 0.5)
                {
                    float4 t = tex2D(_MainTex, i.uv.xy * 0.25);
                    albedo *= t.rgb * 1.176;
                    window = t.a;
                    gloss = t.a * 0.5;
                }
                else if (_Detail > 0.5)
                {
                    float2 p = n.y > 0.6 ? i.world.xz : float2(i.world.x + i.world.z, i.world.y * 1.7);
                    float fine = tex2D(_NoiseTex, p * 0.43).r * 0.6 + tex2D(_NoiseTex, p * 0.13).r * 0.4;
                    float broad = tex2D(_NoiseTex, p * 0.031).g;
                    albedo *= 0.50 + 0.62 * fine + 0.38 * broad;
                }
                else if (gloss > 0.95 && n.y > 0.95)
                {
                    // Water: two drifting ripple layers
                    float2 a = tex2D(_NoiseTex, i.world.xz * 0.045 + _Time.x * 0.35).rg, b = tex2D(_NoiseTex, i.world.zx * 0.021 - _Time.x * 0.2).gr;
                    n = normalize(n + float3(a.x + b.x - 1, 0, a.y + b.y - 1) * 0.16);
                }
                return float4(RailShade(albedo, i.color.a, window, gloss, i.uv.z, i.uv.w, n, i.world, shadow), 1);
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2f { V2F_SHADOW_CASTER; };

            v2f vert (appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag (v2f i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
