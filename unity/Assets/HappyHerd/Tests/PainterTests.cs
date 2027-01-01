using NUnit.Framework;
using UnityEngine;

namespace HappyHerd.Tests
{
    public class PainterTests
    {
        const float Radius = 20f, Thickness = 4f;

        /// <summary>Every pixel well inside the arc is painted and every pixel well outside it is not.</summary>
        [Test]
        public void AnArcIsPaintedWholeWhereverItLies([Values(0f, 0.7f, 1.5f, 3f, 4.6f, -0.9f, 6.1f)] float start,
            [Values(0.12f, 1f, 2.4f, 4.5f, 6.2831855f)] float sweep)
        {
            var p = new Painter(new Rect(-24, -24, 48, 48));
            p.Arc(0, 0, Radius, Thickness, start, start + sweep, Color.white);
            var sprite = p.ToSprite(1f);
            var pixels = sprite.texture.GetPixels();
            int w = sprite.texture.width, h = sprite.texture.height, inside = 0;
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var at = new Vector2((x + 0.5f) / w * 48f - 24f, 24f - (y + 0.5f) / h * 48f);   // y down, as painted
                float off = Mathf.Abs(at.magnitude - Radius) - Thickness / 2f;
                float turn = Mathf.Repeat(Mathf.Atan2(at.y, at.x) - start, Mathf.PI * 2f), edge = 0.5f / at.magnitude;
                float alpha = pixels[y * w + x].a;
                bool whole = sweep > 6.28f;
                if (off < -0.5f && (whole || turn > edge && turn < sweep - edge)) { inside++; Assert.AreEqual(1f, alpha, 0.01f, $"missing at {at}"); }
                else if (off > 0.5f || !whole && turn > sweep + edge && turn < Mathf.PI * 2f - edge) Assert.AreEqual(0f, alpha, 0.01f, $"too much at {at}");
            }
            Assert.Greater(inside, 0);
            Object.DestroyImmediate(sprite.texture);
            Object.DestroyImmediate(sprite);
        }
    }
}
