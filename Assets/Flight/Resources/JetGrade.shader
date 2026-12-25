Shader "Hidden/Jet/Grade" {
    Properties {
        _MainTex ("Source", 2D) = "white" {}
        _BloomTex ("Bloom", 2D) = "black" {}
        _Threshold ("Threshold", Float) = 0.82
        _BloomIntensity ("Bloom Intensity", Float) = 0.42
        _Exposure ("Exposure", Float) = 1.04
        _Contrast ("Contrast", Float) = 1.07
        _Saturation ("Saturation", Float) = 1.10
        _Warmth ("Warmth", Float) = 0.08
        _Vignette ("Vignette", Float) = 0.26
        _Grain ("Grain", Float) = 0.012
        _Chromatic ("Chromatic", Float) = 0.0009
        _Tonemap ("Tonemap", Float) = 0.22
    }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Threshold;
            half4 frag(v2f_img i) : SV_Target {
                float2 t = _MainTex_TexelSize.xy;
                half3 c = tex2D(_MainTex, i.uv + float2(-t.x,-t.y)).rgb
                        + tex2D(_MainTex, i.uv + float2( t.x,-t.y)).rgb
                        + tex2D(_MainTex, i.uv + float2(-t.x, t.y)).rgb
                        + tex2D(_MainTex, i.uv + float2( t.x, t.y)).rgb;
                c *= 0.25;
                half lum = dot(c, half3(0.2126,0.7152,0.0722));
                half knee = saturate((lum - _Threshold) * 2.4);
                return half4(c * knee, 1);
            }
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _BlurDir;
            half4 frag(v2f_img i) : SV_Target {
                float2 d = _BlurDir.xy * _MainTex_TexelSize.xy;
                half3 c = tex2D(_MainTex, i.uv).rgb * 0.227027;
                c += (tex2D(_MainTex, i.uv + d * 1.384615).rgb + tex2D(_MainTex, i.uv - d * 1.384615).rgb) * 0.316216;
                c += (tex2D(_MainTex, i.uv + d * 3.230769).rgb + tex2D(_MainTex, i.uv - d * 3.230769).rgb) * 0.070270;
                return half4(c, 1);
            }
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _BloomTex;
            float _BloomIntensity, _Exposure, _Contrast, _Saturation, _Warmth, _Vignette, _Grain, _Chromatic, _Tonemap;
            float3 aces(float3 x) {
                return saturate((x * (2.51 * x + 0.03)) / (x * (2.43 * x + 0.59) + 0.14));
            }
            float hash(float2 p) {
                return frac(sin(dot(p, float2(12.9898,78.233))) * 43758.5453);
            }
            half4 frag(v2f_img i) : SV_Target {
                float2 d = i.uv - 0.5;
                float r2 = dot(d, d);
                float ca = _Chromatic * r2;
                half3 c;
                c.r = tex2D(_MainTex, i.uv + d * ca).r;
                c.g = tex2D(_MainTex, i.uv).g;
                c.b = tex2D(_MainTex, i.uv - d * ca).b;
                c += tex2D(_BloomTex, i.uv).rgb * _BloomIntensity;
                c *= _Exposure;
                c = lerp(c, aces(c), _Tonemap);
                float lum = dot(c, float3(0.2126,0.7152,0.0722));
                c = (c - 0.5) * _Contrast + 0.5;
                c = lerp(float3(lum,lum,lum), c, _Saturation);
                c.r += saturate(lum) * _Warmth * 0.045;
                c.b += (1 - saturate(lum)) * _Warmth * 0.035;
                float vig = smoothstep(0.84, 0.24, sqrt(r2 * 1.75));
                c *= lerp(1.0 - _Vignette, 1.0, vig);
                float n = hash(i.uv * _ScreenParams.xy + frac(_Time.y) * 97.0) - 0.5;
                c += n * _Grain;
                return half4(saturate(c), 1);
            }
            ENDCG
        }
    }
}
