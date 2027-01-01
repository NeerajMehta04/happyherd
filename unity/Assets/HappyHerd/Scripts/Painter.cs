using System;
using System.Collections.Generic;
using UnityEngine;

namespace HappyHerd
{
    /// <summary>
    /// Paints sprites from simple shapes, in field pixels with y down like the web game.
    /// </summary>
    public class Painter
    {
        const int Scale = 3;      // texture pixels per field pixel
        const int Samples = 3;    // anti-aliasing grid per texture pixel

        readonly Rect area;
        readonly int width, height;
        readonly Color[] pixels;
        Color[] target, layer;
        Vector2 origin;
        float zoom = 1f;
        int minX, minY, maxX, maxY;   // what the current outlined layer has touched

        /// <param name="area">Region to paint, relative to the sprite's pivot at (0, 0).</param>
        public Painter(Rect area)
        {
            this.area = area;
            width = Mathf.CeilToInt(area.width * Scale);
            height = Mathf.CeilToInt(area.height * Scale);
            pixels = target = new Color[width * height];
        }

        /// <summary>Shapes drawn from here on are scaled by <paramref name="scale"/> and moved to (x, y).</summary>
        public void Place(float x, float y, float scale)
        {
            origin = new Vector2(x, y);
            zoom = scale;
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
            float half = thickness / 2f, sweep = end - start;
            Fill(ArcBounds(x, y, r, half, start, sweep), color, p =>
            {
                float dx = p.x - x, dy = p.y - y;
                if (Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r) > half) return false;
                return Mathf.Repeat(Mathf.Atan2(dy, dx) - start, Mathf.PI * 2f) <= sweep;
            });
        }

        /// <summary>
        /// The box round an arc alone, not round its whole circle: a wide ring of many short dashes would otherwise look
        /// at every pixel of the picture once for each dash (it stopped the game for 8 seconds).
        /// </summary>
        static Rect ArcBounds(float x, float y, float r, float half, float start, float sweep)
        {
            float reach = r + half;
            if (sweep >= Mathf.PI * 2f) return new Rect(x - reach, y - reach, reach * 2f, reach * 2f);
            Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
            void Take(float angle)
            {
                var way = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                foreach (float at in new[] { r - half, reach })
                {
                    min = Vector2.Min(min, way * at);
                    max = Vector2.Max(max, way * at);
                }
            }
            Take(start);
            Take(start + sweep);
            // Where it passes the right, bottom, left or top of the circle it reaches further than its ends.
            const float quarter = Mathf.PI / 2f;
            for (float turn = Mathf.Ceil(start / quarter) * quarter; turn < start + sweep; turn += quarter) Take(turn);
            const float spare = 0.5f;
            return Rect.MinMaxRect(x + min.x - spare, y + min.y - spare, x + max.x + spare, y + max.y + spare);
        }

        /// <summary>Fills any outline (even-odd rule).</summary>
        public void Polygon(Color color, params Vector2[] points)
        {
            Vector2 min = points[0], max = points[0];
            foreach (var point in points)
            {
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            Fill(Rect.MinMaxRect(min.x, min.y, max.x, max.y), color, p =>
            {
                bool inside = false;
                for (int i = 0, j = points.Length - 1; i < points.Length; j = i++)
                {
                    Vector2 a = points[i], b = points[j];
                    if ((a.y > p.y) != (b.y > p.y) && p.x < a.x + (b.x - a.x) * (p.y - a.y) / (b.y - a.y))
                        inside = !inside;
                }
                return inside;
            });
        }

        /// <summary>A line through every point, with rounded joints.</summary>
        public void Stroke(Color color, float thickness, params Vector2[] points)
        {
            for (int i = 1; i < points.Length; i++)
                Line(points[i - 1].x, points[i - 1].y, points[i].x, points[i].y, thickness, color);
        }

        /// <summary>
        /// Points along a path that starts at <paramref name="start"/>; each pair that follows is
        /// the control point and end of one curve.
        /// </summary>
        public static Vector2[] Curve(Vector2 start, params Vector2[] pairs)
        {
            const int steps = 12;
            var points = new List<Vector2> { start };
            var from = start;
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                for (int s = 1; s <= steps; s++)
                {
                    float t = s / (float)steps, u = 1f - t;
                    points.Add(u * u * from + 2f * u * t * pairs[i] + t * t * pairs[i + 1]);
                }
                from = pairs[i + 1];
            }
            return points.ToArray();
        }

        /// <summary>Draws the shapes with a border of the given thickness around them as a group.</summary>
        public void Outlined(Color ink, float thickness, Action draw)
        {
            layer ??= new Color[pixels.Length];
            target = layer;
            minX = width; minY = height; maxX = maxY = -1;
            draw();
            target = pixels;
            if (maxX < 0) return;

            float radius = thickness * zoom * Scale;
            int reach = Mathf.CeilToInt(radius);
            var offsets = new List<Vector2Int>();
            for (int dy = -reach; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++)
                if (dx * dx + dy * dy <= radius * radius + 0.5f) offsets.Add(new Vector2Int(dx, dy));

            for (int y = Mathf.Max(0, minY - reach); y <= Mathf.Min(height - 1, maxY + reach); y++)
            for (int x = Mathf.Max(0, minX - reach); x <= Mathf.Min(width - 1, maxX + reach); x++)
            {
                float cover = 0f;
                foreach (var offset in offsets)
                {
                    int sx = x + offset.x, sy = y + offset.y;
                    if (sx < 0 || sy < 0 || sx >= width || sy >= height) continue;
                    cover = Mathf.Max(cover, layer[sy * width + sx].a);
                    if (cover >= 1f) break;
                }
                int index = y * width + x;
                if (cover > 0f) Blend(pixels, index, ink, ink.a * cover);
                if (layer[index].a > 0f) Blend(pixels, index, layer[index], layer[index].a);
            }

            for (int y = minY; y <= maxY; y++) Array.Clear(layer, y * width + minX, maxX - minX + 1);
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

        /// <summary>Fills a rectangle with a colour worked out for each pixel, such as a picture's.</summary>
        public void Picture(Rect bounds, Func<Vector2, Color> colourAt)
        {
            float left = origin.x + bounds.xMin * zoom, right = origin.x + bounds.xMax * zoom;
            float top = origin.y + bounds.yMin * zoom, bottom = origin.y + bounds.yMax * zoom;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((left - area.xMin) * Scale));
            int x1 = Mathf.Min(width, Mathf.CeilToInt((right - area.xMin) * Scale));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((top - area.yMin) * Scale));
            int y1 = Mathf.Min(height, Mathf.CeilToInt((bottom - area.yMin) * Scale));
            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                var world = new Vector2(area.xMin + (x + 0.5f) / Scale, area.yMin + (y + 0.5f) / Scale);
                var p = (world - origin) / zoom;
                if (!bounds.Contains(p)) continue;
                var color = colourAt(p);
                int row = height - 1 - y;
                Blend(target, row * width + x, color, color.a);
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, row);
                maxY = Mathf.Max(maxY, row);
            }
        }

        static void Blend(Color[] onto, int index, Color color, float a)
        {
            Color below = onto[index];
            float outA = a + below.a * (1f - a);
            Color result = (color * a + below * (below.a * (1f - a))) / outA;
            result.a = outA;
            onto[index] = result;
        }

        void Fill(Rect bounds, Color color, Func<Vector2, bool> inside)
        {
            float left = origin.x + bounds.xMin * zoom, right = origin.x + bounds.xMax * zoom;
            float top = origin.y + bounds.yMin * zoom, bottom = origin.y + bounds.yMax * zoom;
            int x0 = Mathf.Max(0, Mathf.FloorToInt((left - area.xMin) * Scale));
            int x1 = Mathf.Min(width, Mathf.CeilToInt((right - area.xMin) * Scale));
            int y0 = Mathf.Max(0, Mathf.FloorToInt((top - area.yMin) * Scale));
            int y1 = Mathf.Min(height, Mathf.CeilToInt((bottom - area.yMin) * Scale));

            for (int y = y0; y < y1; y++)
            for (int x = x0; x < x1; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < Samples; sy++)
                for (int sx = 0; sx < Samples; sx++)
                {
                    var world = new Vector2(
                        area.xMin + (x + (sx + 0.5f) / Samples) / Scale,
                        area.yMin + (y + (sy + 0.5f) / Samples) / Scale);
                    var p = (world - origin) / zoom;
                    if (bounds.Contains(p) && inside(p)) hits++;
                }
                if (hits == 0) continue;

                int row = height - 1 - y;  // textures start at the bottom row
                Blend(target, row * width + x, color, color.a * hits / (Samples * Samples));
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, row);
                maxY = Mathf.Max(maxY, row);
            }
        }
    }
}
