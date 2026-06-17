Shader "Custom/MapBorders"
{
    Properties
    {
        _MainTex ("Voronoi Data", 2D) = "white" {}
        _BorderColor ("Border Color", Color) = (0,0,0,1)
        _FillColor ("Fill Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct v2f {
                float2 uv : TEXCOORD0;
                float4 vertex : SV_POSITION;
            };

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _BorderColor;
            float4 _FillColor;

            v2f vert (appdata_base v) {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float center = tex2D(_MainTex, i.uv).r;
                
                // Смещение на 1 пиксель для детекции границ
                float2 d = _MainTex_TexelSize.xy;
                float r = tex2D(_MainTex, i.uv + float2(d.x, 0)).r;
                float u = tex2D(_MainTex, i.uv + float2(0, d.y)).r;

                float isBorder = 0;
                if (abs(center - r) > 0.001 || abs(center - u) > 0.001) {
                    isBorder = 1;
                }

                return lerp(_FillColor, _BorderColor, isBorder);
            }
            ENDCG
        }
    }
}