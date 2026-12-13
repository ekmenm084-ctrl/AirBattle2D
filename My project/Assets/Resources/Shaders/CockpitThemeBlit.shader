Shader "Hidden/CockpitThemeBlit"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _ThemeMode ("Theme Mode", Float) = 0
    }

    SubShader
    {
        Pass
        {
            Name "BlitRemap"
            Cull Off
            Lighting Off
            ZWrite Off
            ZTest Always
            Blend Off

            CGPROGRAM
            #pragma vertex vertBlit
            #pragma fragment fragBlit
            #pragma target 3.0

            #include "UnityCG.cginc"

            struct appdata_blit
            {
                float4 vertex   : POSITION;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f_blit
            {
                float4 vertex   : SV_POSITION;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            float4 _MainTex_ST;
            float _ThemeMode;

            float3 RgbToHsvB(float3 c)
            {
                float4 K = float4(0.0, -1.0 / 3.0, 2.0 / 3.0, -1.0);
                float4 p = lerp(float4(c.bg, K.wz), float4(c.gb, K.xy), step(c.b, c.g));
                float4 q = lerp(float4(p.xyw, c.r), float4(c.r, p.yzx), step(p.x, c.r));
                float d = q.x - min(q.w, q.y);
                float e = 1.0e-6;
                return float3(abs(q.z + (q.w - q.y) / (6.0 * d + e)), d / (q.x + e), q.x);
            }

            float3 HsvToRgbB(float3 c)
            {
                float4 K = float4(1.0, 2.0 / 3.0, 1.0 / 3.0, 3.0);
                float3 p = abs(frac(c.xxx + K.xyz) * 6.0 - K.www);
                return c.z * lerp(K.xxx, saturate(p - K.xxx), c.y);
            }

            v2f_blit vertBlit(appdata_blit v)
            {
                v2f_blit o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.texcoord = TRANSFORM_TEX(v.texcoord, _MainTex);
                return o;
            }

            fixed4 fragBlit(v2f_blit i) : SV_Target
            {
                half4 color = tex2D(_MainTex, i.texcoord);
                if (_ThemeMode > 0.5 && color.a > 0.001)
                {
                    bool linearSpace = !IsGammaSpace();
                    float3 srgb = linearSpace ? LinearToGammaSpace(max(color.rgb, 0.0)) : color.rgb;

                    float3 hsv = RgbToHsvB(saturate(srgb));
                    float h = hsv.x;
                    float s = hsv.y;
                    float v = hsv.z;

                    float isRedHue = max(smoothstep(0.915, 0.955, h), 1.0 - smoothstep(0.035, 0.068, h));
                    float redProtect = isRedHue * smoothstep(0.32, 0.52, s);
                    float isGoldHue = smoothstep(0.095, 0.120, h) * (1.0 - smoothstep(0.155, 0.180, h));
                    float goldProtect = isGoldHue * smoothstep(0.55, 0.75, s) * smoothstep(0.58, 0.78, v);
                    float whiteProtect = smoothstep(0.86, 0.97, v) * (1.0 - smoothstep(0.04, 0.12, s));
                    float protectMask = saturate(max(redProtect, max(goldProtect * 0.85, whiteProtect)));

                    float blueBand = smoothstep(0.375, 0.435, h) * (1.0 - smoothstep(0.715, 0.785, h));
                    float ambientWeight = lerp(0.68, 1.0, blueBand) * (1.0 - protectMask);

                    if (ambientWeight > 0.002)
                    {
                        float brightFactor = smoothstep(0.12, 0.74, v);
                        float midTone = sin(saturate(v) * 3.14159);
                        float bandOffset = clamp((h - 0.545) * 0.18, -0.020, 0.020);
                        float3 targetHsv = hsv;

                        if (_ThemeMode < 1.5)
                        {
                            targetHsv.x = frac(lerp(0.415, 0.390, brightFactor) + bandOffset * 0.45 + 1.0);
                            float ambientSatFloor = lerp(0.26, 0.44, midTone) * smoothstep(0.02, 0.18, v);
                            float boostedSat = max(s * lerp(0.85, 1.05, brightFactor), ambientSatFloor);
                            targetHsv.y = saturate(lerp(boostedSat * 0.80, boostedSat, blueBand));
                            targetHsv.z = saturate(v * lerp(0.95, 1.04, brightFactor));
                        }
                        else
                        {
                            targetHsv.x = frac(lerp(0.088, 0.106, brightFactor) + bandOffset * 0.35 + 1.0);
                            float ambientSatFloor = lerp(0.22, 0.46, brightFactor) * smoothstep(0.03, 0.22, v);
                            float darkCarbonSat = s * lerp(0.45, 1.05, brightFactor);
                            float boostedSat = max(darkCarbonSat, ambientSatFloor);
                            targetHsv.y = saturate(lerp(boostedSat * 0.82, boostedSat, blueBand));
                            targetHsv.z = saturate(v * lerp(0.92, 1.06, brightFactor));
                        }

                        srgb = lerp(srgb, HsvToRgbB(targetHsv), ambientWeight);
                    }

                    color.rgb = linearSpace ? GammaToLinearSpace(max(srgb, 0.0)) : srgb;
                }
                return color;
            }
            ENDCG
        }
    }
}
