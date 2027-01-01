// A sprite whose middle turns see-through round a point of the world, softly: the leaves in front of someone who walks
// behind a tree. _Window is that point and how far it reaches (x, y, across, down), _Open how far it has opened.
Shader "Happy Herd/See Through"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Window ("Window", Vector) = (0, 0, 1, 1)
        _Open ("Open", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _Window;
            float _Open;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 off : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                // Measured from the window, so that small numbers stay exact far from the middle of the world.
                o.off = (mul(unity_ObjectToWorld, v.vertex).xy - _Window.xy) / _Window.zw;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                // Clear in the middle with some of the leaves left, whole again at the rim.
                c.a *= 1 - 0.78 * _Open * (1 - smoothstep(0.45, 1.0, length(i.off)));
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
