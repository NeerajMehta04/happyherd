// How a standing pig's drawing bends, for "Pig Body" (the field) and "Pig Picture" (the menus). Places are in heights of
// the picture: x from its middle (she faces left), y up from her feet.
float4 _Legs, _Ears, _Head, _Low;

float2 turn (float2 p, float2 joint, float angle)
{
    float s = sin(angle), c = cos(angle);
    p -= joint;
    return joint + float2(c * p.x - s * p.y, s * p.x + c * p.y);
}
float between (float x, float from, float to, float soft) { return smoothstep(from - soft, from + soft, x) * (1 - smoothstep(to - soft, to + soft, x)); }

float2 bend (float2 p)
{
    float2 q = p;
    // Her eyes shut: what is round them closes over a line a little below their middle.
    float eye = max(1 - smoothstep(0.55, 1.0, length((p - float2(-0.206, 0.668)) / float2(0.1, 0.1))),
                    1 - smoothstep(0.55, 1.0, length((p - float2(0.092, 0.664)) / float2(0.1, 0.1))));
    q.y = lerp(q.y, 0.645 + (q.y - 0.645) * 0.1, eye * _Ears.w);
    // Her ears swing where they join her head.
    float left = smoothstep(0.0, 0.10, -0.255 - p.x) * smoothstep(0.70, 0.76, p.y);
    float right = smoothstep(0.0, 0.10, p.x - 0.235) * smoothstep(0.67, 0.73, p.y);
    q = turn(q, float2(-0.255, 0.87), _Ears.x * left);
    q = turn(q, float2(0.235, 0.87), _Ears.y * right);
    // Her head on her neck. The neck's line rises towards her back.
    float neck = 0.285 + 0.1 * smoothstep(0.02, 0.27, p.x);
    float head = smoothstep(neck - 0.05, neck + 0.05, p.y);
    q = turn(q, float2(0.06, 0.34), _Head.x * head) + _Head.yz * head;
    // Her tail, and her sides as she breathes.
    float tail = smoothstep(0.295, 0.335, p.x) * between(p.y, 0.285, 0.41, 0.012);
    q = turn(q, float2(0.3, 0.325), _Ears.z * tail);
    float side = (1 - head) * smoothstep(0.1, 0.2, p.y);
    q.x += (p.x - 0.07) * side * _Head.w;
    // Her legs, in pairs across: one in front with the far one behind.
    float leg = 1 - smoothstep(0.03, 0.19, p.y);
    float one = max(between(p.x, -0.3, -0.045, 0.02), between(p.x, 0.178, 0.5, 0.008)) * leg;
    float two = between(p.x, -0.045, 0.178, 0.012) * leg;
    q += _Legs.xy * one + _Legs.zw * two;
    // Sinking on them, she grows a little wider.
    q.y -= _Low.x * smoothstep(0.0, 0.17, p.y);
    q.x += p.x * _Low.x * 0.35 * (1 - head);
    return q;
}
