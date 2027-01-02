// Someone who has been in the mud: it covers her legs and belly up to a wavy line, with some dabs higher up, and leaves
// her face and her own colour above. _Body is the middle of her feet and her size in the world, _Mud how muddy she is.
Shader "Happy Herd/Muddy"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Body ("Body", Vector) = (0, 0, 1, 1)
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
            sampler2D _MainTex;
            float4 _Body;
            float _Mud;
            struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; };
            struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };
            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.color = v.color;
                o.uv = v.uv;
                o.at = (mul(unity_ObjectToWorld, v.vertex).xy - _Body.xy) / _Body.zw;
                return o;
            }
            float dab (float2 p, float2 at, float2 size) { return 1 - smoothstep(0.75, 1.0, length((p - at) / size) + 0.12 * sin(p.x * 41 + p.y * 23)); }
            fixed4 frag (v2f i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv) * i.color;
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
                c.rgb *= c.a;
                return c;
            }
            ENDCG
        }
    }
}
