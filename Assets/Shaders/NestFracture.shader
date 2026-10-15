Shader "Breakout/NestFracture"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Color", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off Lighting Off ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct appdata { float4 vertex:POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; };
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; float3 world:TEXCOORD1; };
            sampler2D _MainTex;
            float4 _Color;
            float4x4 _WorldToNest;
            float4 _NestBounds;
            float4 _FragmentOffset;
            float _Side, _CrackWidth, _CrackSegments;
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex); o.uv=v.uv;
                o.color=v.color*_Color; o.world=mul(unity_ObjectToWorld,v.vertex).xyz; return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                float2 p=mul(_WorldToNest,float4(i.world-_FragmentOffset.xyz,1)).xy;
                float y=(p.y-_NestBounds.y)/max(_NestBounds.w,0.0001);
                float zigzag=1-4*abs(frac(y*_CrackSegments)-0.5);
                float boundary=_NestBounds.x+_NestBounds.z*(0.5+zigzag*_CrackWidth);
                clip(_Side*(p.x-boundary));
                return tex2D(_MainTex,i.uv)*i.color;
            }
            ENDCG
        }
    }
}
