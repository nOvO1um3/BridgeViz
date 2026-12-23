Shader "BridgeViz/Water"
{
    Properties
    {
        _ShallowColor ("Shallow Color", Color) = (0.13,0.40,0.39,1)
        _DeepColor ("Deep Color", Color) = (0.045,0.20,0.23,1)
        _FoamColor ("Foam Color", Color) = (0.64,0.88,0.82,1)
        _FlowDir ("Flow Direction (XZ)", Vector) = (0.18,0,1,0)
        _FlowSpeed ("Flow Speed", Float) = 1.0
        _RippleScale ("Ripple Scale", Float) = 1.35
        _WaveStrength ("Wave Normal Strength", Float) = 1.1
        _FoamAmount ("Foam Amount", Range(0,1)) = 0.65
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+10" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
            };

            fixed4 _ShallowColor;
            fixed4 _DeepColor;
            fixed4 _FoamColor;
            float4 _FlowDir;
            float _FlowSpeed;
            float _RippleScale;
            float _WaveStrength;
            float _FoamAmount;
            float4 _BridgeSunDir;
            fixed4 _BridgeSunColor;
            fixed4 _BridgeAmbient;

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 345.45));
                p += dot(p, p + 34.345);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // 水面高度场：叠加顺流拉伸的噪声与两组交叉波纹，形成持续流动的水纹
            float waterHeight(float2 p, float t)
            {
                float2 flow = normalize(_FlowDir.xz + float2(0.0001, 0.0001));
                float2 q = p * _RippleScale;
                float along = dot(q, flow);
                float across = dot(q, float2(-flow.y, flow.x));

                float h = 0.0;
                h += sin(along * 1.55 - t * 2.15 + sin(across * 0.42) * 0.9) * 0.42;
                h += sin(across * 1.85 + t * 0.85) * 0.20;
                h += sin(along * 2.9 - across * 0.7 - t * 2.7) * 0.16;

                // 顺流拉长的流动波纹（两层不同速度，像水面的流线和反光带）
                float2 q1 = float2(along * 0.42, across * 1.08);
                float2 q2 = float2(along * 0.78 + 7.3, across * 1.75 - 3.1);
                h += (vnoise(q1 - float2(t * 1.42, 0.0)) - 0.5) * 1.75;
                h += (vnoise(q2 - float2(t * 2.15, 0.0)) - 0.5) * 0.95;
                return h;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _FlowSpeed;
                float2 p = i.worldPos.xz;

                float h0 = waterHeight(p, t);
                float eps = 0.22;
                float hx = waterHeight(p + float2(eps, 0.0), t);
                float hz = waterHeight(p + float2(0.0, eps), t);
                float3 n = normalize(float3(-(hx - h0) * _WaveStrength, eps * 0.85, -(hz - h0) * _WaveStrength));

                float3 l = normalize(_BridgeSunDir.xyz + float3(0.0001, 0.0001, 0.0001));
                float3 v = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float ndl = saturate(dot(n, l));
                float fres = pow(1.0 - saturate(dot(n, v)), 3.0);

                // 深浅水色：随高度场缓慢起伏
                float depthMix = saturate(0.5 + h0 * 0.16);
                float3 baseCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, depthMix);

                // 顺流亮带（细小、连续地向下游移动）
                float streakNoise = vnoise(float2(p.x * 1.35 + sin(p.y * 0.5 + t * 0.5) * 0.6, p.y * 0.55 - t * 1.65));
                float streaks = smoothstep(0.72, 0.94, streakNoise) * _FoamAmount;
                streaks *= 0.55 + 0.45 * smoothstep(0.15, 0.75, h0 * 0.35 + 0.5);

                // 浪花泡沫：集中在波峰处，碎而亮
                float foamNoise = vnoise(float2(p.x * 2.6, p.y * 1.15 - t * 1.85)) * 0.62
                                + vnoise(float2(p.x * 5.2 + 4.7, p.y * 2.3 - t * 2.9)) * 0.38;
                float foam = smoothstep(0.78, 0.97, foamNoise) * smoothstep(0.30, 0.85, 0.5 + h0 * 0.3) * _FoamAmount;

                float3 lit = baseCol * (_BridgeAmbient.rgb + _BridgeSunColor.rgb * (0.30 + 0.70 * ndl));
                lit += _FoamColor.rgb * streaks * 0.20;
                lit += _FoamColor.rgb * foam * 0.30;

                // 阳光在水面的碎闪
                float3 hv = normalize(l + v);
                float spec = pow(saturate(dot(n, hv)), 64.0) * 0.55;
                float sparkle = smoothstep(0.82, 0.97, vnoise(float2(p.x * 3.8 + t * 0.15, p.y * 2.2 - t * 2.2)));
                lit += _BridgeSunColor.rgb * (spec + sparkle * 0.08 * _FoamAmount);

                // 掠射角的天空/雾气反光
                lit = lerp(lit, _FoamColor.rgb * (_BridgeAmbient.rgb + 0.26), fres * 0.12);
                return fixed4(lit, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}