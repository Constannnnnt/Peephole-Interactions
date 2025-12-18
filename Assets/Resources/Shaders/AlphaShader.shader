Shader "Custom/AlphaShader"
{
    Properties
    {
        _Color("Color", Color) = (1, 1, 1, 1)
        _MainTex("Texture", 2D) = "white" {}
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        LOD 300
        ZWrite Off // Disable writing to the depth buffer
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM

            #pragma vertex vert
            #pragma fragment frag Standard fullforwardshadows alpha:fade
            #pragma target 3.0
            #pragma exclude_renderers gles xbox360 ps3

            #include "UnityCG.cginc"

            StructuredBuffer<float> alphaBuffer;

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                float4 color : COLOR0;
                uint vertexID : SV_VertexID;
            };

            struct v2f
            {
                float2 uv : TEXCOORD0;
                float4 color : COLOR0;
                float4 vertex : POSITION;
                uint vertexID : TEXCOORD1;
            };
        
            StructuredBuffer<float> _AlphaBuffer;
            sampler2D _MainTex;
            fixed4 _Color;
        
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                o.vertexID = v.vertexID;
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * _Color;
                float alpha = _AlphaBuffer[i.vertexID]; // Access the alpha value from the buffer
                return float4(c.rgb, c.a * alpha); // Set the transparency based on the alpha value
            }
            ENDCG
        }
    }
}