Shader "Breakout/FoxBurnDissolve"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Blackness ("Blackness", Range(0,1)) = 0
        _Dissolve ("Dissolve", Range(0,1)) = 0
        _Bottom ("Bottom", Float) = 0
        _Height ("Height", Float) = 1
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
            struct v2f { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 color:COLOR; float2 world:TEXCOORD1; };
            sampler2D _MainTex;
            float _Blackness, _Dissolve, _Bottom, _Height;
            v2f vert(appdata v)
            {
                v2f o; o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.uv;o.color=v.color;
                o.world=mul(unity_ObjectToWorld,v.vertex).xy;return o;
            }
            fixed4 frag(v2f i):SV_Target
            {
                fixed4 c=tex2D(_MainTex,i.uv)*i.color;
                c.rgb=lerp(c.rgb,float3(0.015,0.015,0.015),_Blackness);
                float y=(i.world.y-_Bottom)/max(_Height,0.001);
                float noise=sin(i.world.x*31+_Time.y*5)*sin(i.world.y*23-i.world.x*13);
                float cutoff=1.2-_Dissolve*1.5;
                c.a*=smoothstep(-0.10,0.10,cutoff-y+noise*0.07);
                return c;
            }
            ENDCG
        }
    }
}
