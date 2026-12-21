Shader "BridgeViz/StylizedLit"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _EmissionColor ("Emission Color", Color) = (0,0,0,1)
        _Smoothness ("Smoothness", Range(0,1)) = 0.3
        _Metallic ("Metallic", Range(0,1)) = 0.0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
            };

            fixed4 _BaseColor;
            fixed4 _EmissionColor;
            float _Smoothness;
            float _Metallic;
            float4 _BridgeSunDir;
            fixed4 _BridgeSunColor;
            fixed4 _BridgeAmbient;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float3 n = normalize(i.worldNormal);
                float3 l = normalize(_BridgeSunDir.xyz + float3(0.0001, 0.0001, 0.0001));
                float ndl = saturate(dot(n, l));
                float3 viewDir = normalize(_WorldSpaceCameraPos.xyz - i.worldPos);
                float3 h = normalize(l + viewDir);
                float gloss = lerp(4.0, 96.0, saturate(_Smoothness));
                float spec = pow(saturate(dot(n, h)), gloss) * saturate(_Smoothness) * 0.55;
                float3 lit = _BaseColor.rgb * (_BridgeAmbient.rgb + _BridgeSunColor.rgb * ndl);
                lit += _BridgeSunColor.rgb * spec;
                lit += _EmissionColor.rgb;
                return fixed4(lit, _BaseColor.a);
            }
            ENDCG
        }
    }
    Fallback Off
}