// The Sanctuary's green ground, as far as it has grown: _Cover says where (white: green), _Area is the land's corner and
// its size in the world. Its edge fades softly into the wild grass under it.
Shader "Happy Herd/Ground"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        // Its own picture, as sprites that share a shader can be given each other's.
        _Ground ("Ground", 2D) = "white" {}
        _Cover ("Cover", 2D) = "white" {}
        _Area ("Area", Vector) = (0, 0, 1, 1)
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
            sampler2D _Ground, _Cover;
            float4 _Area;
            struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.at = (mul(unity_ObjectToWorld, v.vertex).xy - _Area.xy) / _Area.zw;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_Ground, i.uv);
                c.a *= smoothstep(0.1, 0.9, tex2D(_Cover, i.at).a);
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
