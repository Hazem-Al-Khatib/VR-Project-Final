Shader "Custom/PaintShader"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BrushSize ("Brush Size", Float) = 0.02
        _From ("From", Vector) = (0,0,0,0)
        _To ("To", Vector) = (0,0,0,0)
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _From;
            float4 _To;
            float _BrushSize;

            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float2 uv : TEXCOORD0; float4 vertex : SV_POSITION; };

            v2f vert (appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            float distToLine(float2 p, float2 a, float2 b)
            {
                float2 pa = p - a;
                float2 ba = b - a;
                float h = clamp(dot(pa, ba) / dot(ba, ba), 0.0, 1.0);
                return length(pa - ba * h);
            }

            fixed4 frag (v2f i) : SV_Target
            {
                float d = distToLine(i.uv, _From.xy, _To.xy);
                float lineMask = 1.0 - smoothstep(_BrushSize, _BrushSize * 0.5, d);

                fixed4 baseColor = tex2D(_MainTex, i.uv);
                fixed4 paintColor = fixed4(0,0,0,1);

                return baseColor + paintColor * lineMask;
            }
            ENDCG
        }
    }
}
