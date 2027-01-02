// The one drawing of a standing pig, bent as if she had bones: ears, tail, head and four legs move, and she can blink,
// breathe and sink on her legs. Every mood and every coat shares that drawing, so this fits all of them. Places are in
// heights of the picture: x from its middle (she faces left), y up from her feet. See PigBody and PigMotion.
Shader "Happy Herd/Pig Body"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Cell ("Cell: middle and foot in the texture, and its size in heights", Vector) = (0.5, 0, 1, 1)
        _Across ("One height to the right in the world", Vector) = (1, 0, 0, 0)
        _Up ("One height up in the world", Vector) = (0, 1, 0, 0)
        _Legs ("Two pairs of legs: forward and up, forward and up", Vector) = (0, 0, 0, 0)
        _Ears ("Ears: left, right; tail; blink", Vector) = (0, 0, 0, 0)
        _Head ("Head: turn, right, up; breath", Vector) = (0, 0, 0, 0)
        _Low ("How far she sinks on her legs, and the share of her cut off below", Vector) = (0, 0, 0, 0)
        _Mud ("Mud", Range(0, 1)) = 0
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
            #include "PigBend.cginc"
            sampler2D _MainTex;
            float4 _Cell, _Across, _Up;
            float _Mud;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };

            v2f vert (appdata v)
            {
                v2f o;
                float2 p = (v.uv - _Cell.xy) * _Cell.zw, d = bend(p) - p;
                float3 world = mul(unity_ObjectToWorld, float4(v.vertex.xyz, 1)).xyz;
                world.xy += d.x * _Across.xy + d.y * _Up.xy;
                o.pos = mul(UNITY_MATRIX_VP, float4(world, 1));
                o.color = v.color;
                o.uv = v.uv;
                o.at = float2(p.x / 0.97, (p.y - _Low.y) / (1 - _Low.y));
                return o;
            }

            // The mud of "Muddy", on her body, so it moves with her.
            float dab (float2 p, float2 at, float2 size) { return 1 - smoothstep(0.75, 1.0, length((p - at) / size) + 0.12 * sin(p.x * 41 + p.y * 23)); }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
                if (_Mud > 0)
                {
                    float2 p = i.at;
                    float top = 0.30 + 0.03 * sin(p.x * 15 + 1) + 0.018 * sin(p.x * 37);
                    float mud = 1 - smoothstep(top - 0.02, top + 0.02, p.y);
                    mud = max(mud, dab(p, float2(0.16, 0.37), float2(0.07, 0.05)));
                    mud = max(mud, dab(p, float2(-0.20, 0.36), float2(0.05, 0.035)));
                    mud = max(mud, dab(p, float2(0.34, 0.47), float2(0.05, 0.035)));
                    mud = max(mud, dab(p, float2(-0.35, 0.50), float2(0.035, 0.028)));
                    mud = max(mud, dab(p, float2(0.07, 0.87), float2(0.07, 0.04)));
                    float bright = dot(c.rgb, float3(0.3, 0.55, 0.15));
                    fixed3 brown = fixed3(0.21, 0.082, 0.034) * (0.5 + 1.1 * bright);
                    c.rgb = lerp(c.rgb, brown, mud * _Mud * 0.92 * smoothstep(0.05, 0.2, bright));
                }
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
