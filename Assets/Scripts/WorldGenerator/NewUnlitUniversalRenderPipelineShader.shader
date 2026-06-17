Shader "Unlit/TectonicJFA" {
    Properties { _MainTex ("Data", 2D) = "white" {} }
    SubShader {
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (float4 v : POSITION, float2 uv : TEXCOORD0) {
                v2f o; o.pos = UnityObjectToClipPos(v); o.uv = uv; return o;
            }

            float3 idToColor(float id) {
                float3 p3 = frac(float3(id, id, id) * float3(.1031, .1136, .0973));
                p3 += dot(p3, p3.yzx + 33.33);
                return frac((p3.xxy + p3.yzz) * p3.zyx);
            }

            fixed4 frag (v2f i) : SV_Target {
                float id = tex2D(_MainTex, i.uv).r;
                if (id <= 0) return fixed4(0, 0, 0.1, 1); // Пустота - темно-синяя

                float3 col = frac(sin(float3(id, id * 1.5, id * 2.0) * 12.9898) * 43758.5453);
                return float4(col, 1.0);
            }
            ENDCG
        }
    }
}