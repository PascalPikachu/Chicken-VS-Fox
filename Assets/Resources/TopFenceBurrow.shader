Shader "Breakout/TopFenceBurrow"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _GroundY ("Ground Y", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; };
            struct v2f { float4 vertex:SV_POSITION; float2 uv:TEXCOORD0; fixed4 color:COLOR; float worldY:TEXCOORD1; };
            sampler2D _MainTex;
            float _GroundY;
            v2f vert(appdata v)
            {
                v2f o;
                o.vertex = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.color = v.color;
                o.worldY = mul(unity_ObjectToWorld, v.vertex).y;
                return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                clip(i.worldY - _GroundY);
                return tex2D(_MainTex, i.uv) * i.color;
            }
            ENDCG
        }
    }
}
