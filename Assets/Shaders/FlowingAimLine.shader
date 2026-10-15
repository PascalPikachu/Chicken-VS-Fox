Shader "Breakout/FlowingAimLine"
{
    Properties
    {
        _MainTex ("Dash Texture", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _DashRatio ("Ellipse Length Ratio", Range(0.01,1)) = 0.6
        _FixedDots ("Fixed Dot Geometry", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off ZWrite Off Lighting Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_ST, _Color;
            float _DashRatio;
            float _FixedDots;
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            v2f vert(appdata v)
            {
                v2f o;o.pos=UnityObjectToClipPos(v.vertex);
                o.uv=lerp(TRANSFORM_TEX(v.uv,_MainTex),v.uv,_FixedDots);o.color=v.color*_Color;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float x=lerp(frac(i.uv.x),i.uv.x,_FixedDots);
                float2 ellipse = float2((x-0.5)/max(lerp(_DashRatio,1.0,_FixedDots)*0.5,0.001),
                    (i.uv.y-0.5)*2.0);
                float distance = length(ellipse);
                float edge = max(fwidth(distance),0.015);
                fixed4 color = i.color;
                color.a *= 1.0-smoothstep(1.0-edge,1.0+edge,distance);
                return color;
            }
            ENDCG
        }
    }
}
