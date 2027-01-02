// The light of the hour over the field: every colour under it is multiplied (half grey leaves it as it is, lighter
// brightens it), so dark lines stay dark and night is a colour, never a veil. With One and One it adds a glow instead.
Shader "Happy Herd/Sky Light"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        // Its own picture and colour, as sprites that share a material can be given each other's.
        _Light ("Light", 2D) = "gray" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _From ("From", Float) = 2
        _To ("To", Float) = 3
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Lighting Off
        Blend [_From] [_To]
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Light;
            float4 _Tint;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_Light, i.uv) * _Tint;
                return fixed4(c.rgb * c.a, 1);
            }
            ENDCG
        }
    }
}
