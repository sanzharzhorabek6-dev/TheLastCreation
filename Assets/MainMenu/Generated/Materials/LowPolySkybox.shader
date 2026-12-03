Shader "Custom/LowPolySkybox"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.15, 0.25, 0.55, 1)
        _HorizonColor ("Horizon Color", Color) = (0.95, 0.65, 0.45, 1)
        _BottomColor ("Bottom Color", Color) = (0.2, 0.15, 0.25, 1)
        _Steps ("Banding Steps (0 = Smooth)", Range(0, 15)) = 6
        _Exponent ("Gradient Curve", Range(0.1, 5.0)) = 1.0
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            fixed4 _TopColor, _HorizonColor, _BottomColor;
            float _Steps, _Exponent;

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float y = normalize(i.dir).y;
                float t = pow(saturate(y), _Exponent);
                
                // Разбиение на ступеньки для лоу-поли эффекта
                if (_Steps > 0)
                    t = floor(t * _Steps) / _Steps;

                fixed4 sky = lerp(_HorizonColor, _TopColor, t);
                fixed4 ground = lerp(_HorizonColor, _BottomColor, saturate(-y * 5.0));
                return y >= 0 ? sky : ground;
            }
            ENDCG
        }
    }
}

