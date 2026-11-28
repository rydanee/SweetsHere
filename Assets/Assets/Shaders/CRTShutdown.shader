Shader "UI/CRTShutdown"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _Shutdown ("Shutdown Progress", Range(0, 1)) = 0
        _FlashIntensity ("Flash Intensity", Range(0, 5)) = 2.0
        
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }

    SubShader
    {
        Tags
        {
            "Queue"="Transparent"
            "IgnoreProjector"="True"
            "RenderType"="Transparent"
            "PreviewType"="Plane"
            "CanUseSpriteAtlas"="True"
        }

        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }

        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata_t
            {
                float4 vertex : POSITION;
                float4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                fixed4 color : COLOR;
                float2 texcoord : TEXCOORD0;
            };

            sampler2D _MainTex;
            fixed4 _Color;
            float _Shutdown;
            float _FlashIntensity;

            v2f vert(appdata_t v)
            {
                v2f OUT;
                OUT.vertex = UnityObjectToClipPos(v.vertex);
                OUT.texcoord = v.texcoord;
                OUT.color = v.color * _Color;
                return OUT;
            }

            fixed4 frag(v2f IN) : SV_Target
            {
                if (_Shutdown <= 0.001)
                    return tex2D(_MainTex, IN.texcoord) * IN.color;

                float2 uv = IN.texcoord - 0.5;

                float squeezeY = smoothstep(0.0, 0.55, _Shutdown);
                float scaleY = lerp(1.0, 0.004, squeezeY);

                float squeezeX = smoothstep(0.50, 0.95, _Shutdown);
                float scaleX = lerp(1.0, 0.004, squeezeX);

                uv.y /= scaleY;
                uv.x /= scaleX;

                float2 finalUV = uv + 0.5;

                if (finalUV.x < 0.0 || finalUV.x > 1.0 || finalUV.y < 0.0 || finalUV.y > 1.0)
                {
                    return fixed4(0, 0, 0, 1);
                }

                fixed4 col = tex2D(_MainTex, finalUV) * IN.color;

                float flash = sin(squeezeY * 3.14159) * _FlashIntensity;
                col.rgb += flash;

                float fadeOut = 1.0 - smoothstep(0.90, 1.0, _Shutdown);
                col.rgb *= fadeOut;
                col.a = 1.0;

                return col;
            }
            ENDCG
        }
    }
}
