using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HappyHerd
{
    /// <summary>
    /// A picture on the interface that is no plain rectangle: ground that repeats and fades out, a winding road, the
    /// rays of the sun. Points are in the node's own units from its top-left, y down.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class MeshPicture : MaskableGraphic
    {
        Texture picture;
        Action<VertexHelper> draw;

        public override Texture mainTexture => picture != null ? picture : s_WhiteTexture;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            draw?.Invoke(mesh);
        }

        static MeshPicture Make(string name, Transform parent, Texture picture, Action<VertexHelper> draw)
        {
            var mesh = UiKit.Node(name, parent, 0, 0, 0, 0).gameObject.AddComponent<MeshPicture>();
            mesh.raycastTarget = false;
            mesh.picture = picture;
            mesh.draw = draw;
            mesh.SetAllDirty();
            return mesh;
        }

        static int Point(VertexHelper mesh, float x, float y, Color32 colour, float u = 0f, float v = 0f)
        {
            mesh.AddVert(new Vector3(x, -y), colour, new Vector2(u, v));
            return mesh.currentVertCount - 1;
        }

        /// <summary>There and back again between 0 and 1, so a repeated picture meets itself at every join.</summary>
        static float Fold(float t) => Mathf.PingPong(t, 1f);

        /// <summary>A floor picture repeated over <paramref name="area"/>, one of them <paramref name="tile"/> wide, as solid at each point as <paramref name="solid"/> says.</summary>
        public static MeshPicture Ground(string name, Transform parent, Texture floor, Rect area, float tile, Func<Vector2, float> solid = null, bool mirrored = false) =>
            Make(name, parent, floor, mesh =>
            {
                // The squares divide the picture evenly, so its folds fall between two of them.
                float cell = tile / 16f;
                int across = Mathf.CeilToInt(area.width / cell), down = Mathf.CeilToInt(area.height / cell);
                for (int j = 0; j <= down; j++)
                    for (int i = 0; i <= across; i++)
                    {
                        var p = new Vector2(i * cell, j * cell);
                        float alpha = solid == null ? 1f : Mathf.Clamp01(solid(area.position + p));
                        Point(mesh, area.x + p.x, area.y + p.y, new Color(1f, 1f, 1f, alpha), mirrored ? 1f - Fold(p.x / tile) : Fold(p.x / tile), 1f - Fold(p.y / tile));
                    }
                for (int j = 0; j < down; j++)
                    for (int i = 0; i < across; i++)
                    {
                        int a = j * (across + 1) + i, b = a + across + 1;
                        mesh.AddTriangle(a, a + 1, b + 1);
                        mesh.AddTriangle(a, b + 1, b);
                    }
            });

        /// <summary>A round hill across <paramref name="width"/> with its top at <paramref name="top"/>, down to <paramref name="bottom"/>.</summary>
        public static MeshPicture Hill(string name, Transform parent, Texture floor, float width, float bottom, Func<float, float> top, float tile) =>
            Make(name, parent, floor, mesh =>
            {
                float step = tile / 16f, high = top(width / 2f);
                int columns = Mathf.CeilToInt(width / step);
                for (int i = 0; i <= columns; i++)
                {
                    float x = i * step, y = Mathf.Min(top(x), bottom);
                    Point(mesh, x, y, Color.white, Fold(x / tile), 1f - Mathf.Clamp01((y - high) / tile));
                    Point(mesh, x, bottom, Color.white, Fold(x / tile), 1f - Mathf.Clamp01((bottom - high) / tile));
                    if (i == 0) continue;
                    mesh.AddTriangle(i * 2 - 2, i * 2, i * 2 + 1);
                    mesh.AddTriangle(i * 2 - 2, i * 2 + 1, i * 2 - 1);
                }
            });

        /// <summary>A band along a path; <paramref name="profile"/> is a picture one pixel high of what it looks like from side to side.</summary>
        public static MeshPicture Band(string name, Transform parent, IReadOnlyList<Vector2> path, float width, Texture profile) =>
            Make(name, parent, profile, mesh =>
            {
                for (int i = 0; i < path.Count; i++)
                {
                    var along = (path[Mathf.Min(path.Count - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                    var side = new Vector2(-along.y, along.x) * (width / 2f);
                    Point(mesh, path[i].x - side.x, path[i].y - side.y, Color.white, 0f, 0.5f);
                    Point(mesh, path[i].x + side.x, path[i].y + side.y, Color.white, 1f, 0.5f);
                    if (i == 0) continue;
                    mesh.AddTriangle(i * 2 - 2, i * 2 - 1, i * 2 + 1);
                    mesh.AddTriangle(i * 2 - 2, i * 2 + 1, i * 2);
                }
            });

        /// <summary>The sun's rays out from the node itself, two colours in turn, each running from its middle to its rim.</summary>
        public static MeshPicture Rays(string name, Transform parent, int rays, float reach, Color bright, Color brightRim, Color deep, Color deepRim) =>
            Make(name, parent, null, mesh =>
            {
                float half = Mathf.PI / rays, soft = 0.012f;
                for (int i = 0; i < rays; i++)
                    for (int k = 0; k < 4; k++)
                    {
                        // Two corners for each colour, with a narrow blend between them, so no edge is ragged.
                        bool lit = k < 2;
                        float angle = i * half * 2f + (k == 0 ? soft : k == 1 ? half - soft : k == 2 ? half + soft : half * 2f - soft);
                        Point(mesh, 0f, 0f, lit ? bright : deep);
                        Point(mesh, Mathf.Cos(angle) * reach, Mathf.Sin(angle) * reach, lit ? brightRim : deepRim);
                    }
                int all = mesh.currentVertCount;
                for (int i = 0; i < all; i += 2)
                    mesh.AddTriangle(i, i + 1, (i + 3) % all);
            });

        /// <summary>A profile for <see cref="Band"/>: at each distance from the middle (0) to the edge (1), a colour; the last pixels fade out.</summary>
        public static Texture2D Profile(Func<float, Color> colour)
        {
            const int n = 128;
            var texture = new Texture2D(n, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int i = 0; i < n; i++)
            {
                float off = Mathf.Abs((i + 0.5f) / n * 2f - 1f);
                var c = colour(off);
                c.a *= Mathf.Clamp01((1f - off) * n / 6f);
                texture.SetPixel(i, 0, c);
            }
            texture.Apply(false, true);
            return texture;
        }
    }
}
