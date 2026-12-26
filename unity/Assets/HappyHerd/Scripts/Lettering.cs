using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>How big words are drawn: a colour that runs from the top of the letters to the bottom, and a thick edge.</summary>
    public struct Look
    {
        public Color top, bottom, edge;

        public Look(string top, string bottom, string edge = "#4A2A20")
        {
            this.top = Painter.Hex(top);
            this.bottom = Painter.Hex(bottom);
            this.edge = Painter.Hex(edge);
        }

        public static readonly Look Cream = new Look("#FFFFFF", "#FFE8B2");
        public static readonly Look Gold = new Look("#FFF28C", "#FFB024");
        public static readonly Look Blush = new Look("#FFFFFF", "#FFD6CE");
        public static readonly Look Leaf = new Look("#F2FFC9", "#A6DB62");
        /// <summary>For the end of a life: no shine.</summary>
        public static readonly Look Sorrow = new Look("#E9CFC6", "#C79B8F");
        /// <summary>Danger: red with a cream edge, as on her pink and on dark planks a brown one is lost.</summary>
        public static readonly Look Alarm = new Look("#FF6A4D", "#DB241A", "#FFFAF0");
    }

    /// <summary>
    /// Turns a plain line of words into storybook lettering: a thick dark edge that is deeper below, a colour that runs
    /// down the letters, a light upper rim, and each letter turned a little. The letters can drop in one by one
    /// (<see cref="Since"/>). Only the words' alpha is used of their own colour.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class Lettering : BaseMeshEffect
    {
        /// <summary>Seconds between one letter and the next, and how long one takes to come to rest.</summary>
        public const float Stagger = 0.07f, Rest = 0.6f;
        const float Edge = 0.085f, Lip = 0.075f;   // of the letters' size

        Look look = Look.Cream;
        /// <summary>How far the letters are turned at most, in degrees; none for small words.</summary>
        float tilt = 3f;
        float since = float.MaxValue;

        static readonly List<UIVertex> letters = new List<UIVertex>(), drawn = new List<UIVertex>();

        public Lettering Dress(Look words, float turned = 3f)
        {
            look = words;
            tilt = turned;
            if (graphic != null) graphic.SetVerticesDirty();
            return this;
        }

        /// <summary>Seconds since the first letter began to drop in; at first they simply stand there.</summary>
        public float Since
        {
            set
            {
                float all = ((Text)graphic).text.Length * Stagger + Rest;
                if (Mathf.Min(value, all) == Mathf.Min(since, all)) return;
                since = value;
                graphic.SetVerticesDirty();
            }
        }

        /// <summary>A letter's size as it lands, so many seconds after it began to drop: past its size, back, and still.</summary>
        public static float Spring(float t) => t <= 0f ? 0f : t >= Rest ? 1f : 1f - Mathf.Exp(-6f * t) * Mathf.Cos(11f * t);

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount == 0) return;
            letters.Clear();
            drawn.Clear();
            mesh.GetUIVertexStream(letters);

            float size = ((Text)graphic).fontSize, bottom = float.MaxValue, top = float.MinValue;
            foreach (var v in letters)
            {
                bottom = Mathf.Min(bottom, v.position.y);
                top = Mathf.Max(top, v.position.y);
            }
            float height = Mathf.Max(0.01f, top - bottom);
            int count = letters.Count / 6;
            int around = size >= 60f ? 24 : size >= 30f ? 16 : 10;
            float edge = Mathf.Max(1.4f, size * Edge), lip = Mathf.Max(1f, size * Lip);

            // Every edge first, so none lies over the letter before it.
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0, at = 0; i < count; i++)
                {
                    int first = i * 6;
                    Vector3 min = letters[first].position, max = min;
                    for (int k = 1; k < 6; k++)
                    {
                        min = Vector3.Min(min, letters[first + k].position);
                        max = Vector3.Max(max, letters[first + k].position);
                    }
                    if (max.x - min.x < 0.01f) continue;   // a space
                    float t = since - at * Stagger, grown = Spring(t);
                    float turn = (Mathf.Repeat((at + 1) * 0.6180f + count * 0.37f, 1f) * 2f - 1f) * tilt;
                    at++;
                    if (grown <= 0f) continue;
                    float drop = (1f - Mathf.Clamp01(t / 0.16f)) * size * 0.8f;
                    var foot = new Vector3((min.x + max.x) / 2f, min.y, 0f);
                    float wide = grown > 1f ? 2f - grown : grown, small = Mathf.Min(1f, grown);
                    float sin = Mathf.Sin(turn * Mathf.Deg2Rad), cos = Mathf.Cos(turn * Mathf.Deg2Rad);

                    void Copy(float dx, float dy, int colour)
                    {
                        for (int k = 0; k < 6; k++)
                        {
                            var v = letters[first + k];
                            float x = (v.position.x - foot.x) * wide, y = (v.position.y - foot.y) * grown;
                            Color32 c = colour == 0 ? look.edge : colour == 1 ? Color.white
                                : Color.Lerp(look.bottom, look.top, (v.position.y - bottom) / height);
                            c.a = v.color.a;
                            v.color = c;
                            v.position = new Vector3(foot.x + x * cos - y * sin + dx, foot.y + x * sin + y * cos + drop + dy, 0f);
                            drawn.Add(v);
                        }
                    }

                    if (pass == 0)
                        for (int a = 0; a < around; a++)
                        {
                            float angle = a * Mathf.PI * 2f / around;
                            float dx = Mathf.Cos(angle) * edge * small, dy = Mathf.Sin(angle) * edge * small;
                            if (dy >= -0.01f) Copy(dx, dy, 0);
                            if (dy <= 0.01f) Copy(dx, dy - lip * small, 0);
                        }
                    else
                    {
                        Copy(0f, size * 0.03f, 1);
                        Copy(0f, 0f, 2);
                    }
                }
            }
            mesh.Clear();
            mesh.AddUIVertexTriangleStream(drawn);
        }
    }
}
