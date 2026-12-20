using System;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Paints placeholder sprites using the same shapes and coordinates (y down) as the
    /// web game's canvas code. To be replaced by real art later.
    /// </summary>
    public class Painter
    {
        const int Scale = 3;      // texture pixels per field pixel
        const int Samples = 3;    // anti-aliasing grid per texture pixel

        readonly Rect area;
        readonly int width, height;
        readonly Color[] pixels;

        /// <param name="area">Region to paint, relative to the sprite's pivot at (0, 0).</param>
        public Painter(Rect area)
        {
            this.area = area;
            width = Mathf.CeilToInt(area.width * Scale);
            height = Mathf.CeilToInt(area.height * Scale);
            pixels = new Color[width * height];
        }

        public static Color Hex(string hex, float alpha = 1f)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            color.a = alpha;
            return color;
        }

        public void Rectangle(float x, float y, float w, float h, Color color) =>
            Fill(new Rect(x, y, w, h), color, p => true);

        public void RoundRect(float x, float y, float w, float h, float radius, Color color)
        {
            var rect = new Rect(x, y, w, h);
            Fill(rect, color, p =>
            {
                var nearest = new Vector2(
                    Mathf.Clamp(p.x, rect.xMin + radius, rect.xMax - radius),
                    Mathf.Clamp(p.y, rect.yMin + radius, rect.yMax - radius));
                return (p - nearest).sqrMagnitude <= radius * radius;
            });
        }

        public void Circle(float x, float y, float r, Color color) => Ellipse(x, y, r, r, color);

        public void Ellipse(float x, float y, float rx, float ry, Color color, float rotation = 0f)
        {
            float reach = Mathf.Max(rx, ry), cos = Mathf.Cos(rotation), sin = Mathf.Sin(rotation);
            Fill(new Rect(x - reach, y - reach, reach * 2f, reach * 2f), color, p =>
            {
                float dx = p.x - x, dy = p.y - y;
                float u = (dx * cos + dy * sin) / rx, v = (dy * cos - dx * sin) / ry;
                return u * u + v * v <= 1f;
            });
        }

        public void Line(float x1, float y1, float x2, float y2, float thickness, Color color)
        {
            Vector2 a = new Vector2(x1, y1), ab = new Vector2(x2, y2) - a;
            float half = thickness / 2f;
            var bounds = Rect.MinMaxRect(
                Mathf.Min(x1, x2) - half, Mathf.Min(y1, y2) - half,
                Mathf.Max(x1, x2) + half, Mathf.Max(y1, y2) + half);
            Fill(bounds, color, p =>
            {
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                return (p - (a + ab * t)).sqrMagnitude <= half * half;
            });
        }

        public void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            var bounds = Rect.MinMaxRect(
                Mathf.Min(a.x, b.x, c.x), Mathf.Min(a.y, b.y, c.y),
                Mathf.Max(a.x, b.x, c.x), Mathf.Max(a.y, b.y, c.y));
            float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            Fill(bounds, color, p =>
            {
                float s1 = Side(a, b, p), s2 = Side(b, c, p), s3 = Side(c, a, p);
                return (s1 >= 0 && s2 >= 0 && s3 >= 0) || (s1 <= 0 && s2 <= 0 && s3 <= 0);
            });
        }

        /// <summary>Stroked arc; angles in radians, clockwise on screen, end greater than start.</summary>
        public void Arc(float x, float y, float r, float thickness, float start, float end, Color color)
        {
            float half = thickness / 2f, reach = r + half, sweep = end - start;
            Fill(new Rect(x - reach, y - reach, reach * 2f, reach * 2f), color, p =>
            {
                float dx = p.x - x, dy = p.y - y;
                if (Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r) > half) return false;
                return Mathf.Repeat(Mathf.Atan2(dy, dx) - start, Mathf.PI * 2f) <= sweep;
            });
        }

        public Sprite ToSprite(float pixelsPerUnit)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            texture.SetPixels(pixels);
            texture.Apply();
            var pivot = new Vector2(-area.xMin / area.width, 1f + area.yMin / area.height);
            return Sprite.Create(texture, new Rect(0, 0, width, height), pivot, pixelsPerUnit * Scale);
        }

        void Fill(Rect bounds, Color color, Func<Vector2, bool> inside)
        {
            int x0 = Mathf.Max(0, Mathf.FloorToInt((bounds.xMin - area.xMin) * Scale));
            int x1 = Mathf.Min(width, Mathf.CeilToInt((bounds.xMax - area.xMin) * Scale));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((bounds.yMin - area.yMin) * Scale));
            int y1 = Mathf.Min(height, Mathf.CeilToInt((bounds.yMax - area.yMin) * Scale));

            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < Samples; sy++)
                for (int sx = 0; sx < Samples; sx++)
                {
                    var p = new Vector2(
                        area.xMin + (x + (sx + 0.5f) / Samples) / Scale,
                        area.yMin + (y + (sy + 0.5f) / Samples) / Scale);
                    if (bounds.Contains(p) && inside(p)) hits++;
                }
                if (hits == 0) continue;

                int index = (height - 1 - y) * width + x;  // textures start at the bottom row
                float a = color.a * hits / (Samples * Samples);
                Color below = pixels[index];
                float outA = a + below.a * (1f - a);
                Color result = (color * a + below * (below.a * (1f - a))) / outA;
                result.a = outA;
                pixels[index] = result;
            }
        }
    }
}
