// A standing pig on the interface, bent like the ones on the field (PigBend). See PigPicture.
Shader "Happy Herd/Pig Picture"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Cell ("Cell: middle and foot in the texture, and its size in heights", Vector) = (0.5, 0, 1, 1)
        _Across ("One height to the right on the canvas", Vector) = (1, 0, 0, 0)
        _Up ("One height up on the canvas", Vector) = (0, 1, 0, 0)
        _Legs ("Two pairs of legs: forward and up, forward and up", Vector) = (0, 0, 0, 0)
        _Ears ("Ears: left, right; tail; blink", Vector) = (0, 0, 0, 0)
        _Head ("Head: turn, right, up; breath", Vector) = (0, 0, 0, 0)
        _Low ("How far she sinks on her legs", Vector) = (0, 0, 0, 0)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off ZWrite Off Lighting Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            #include "PigBend.cginc"
            sampler2D _MainTex;
            float4 _Cell, _Across, _Up;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                float2 p = (v.uv - _Cell.xy) * _Cell.zw, d = bend(p) - p;
                o.pos = UnityObjectToClipPos(float4(v.vertex.xyz + d.x * _Across.xyz + d.y * _Up.xyz, 1));
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
