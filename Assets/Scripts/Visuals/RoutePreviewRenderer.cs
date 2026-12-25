using System.Collections.Generic;
using UnityEngine;

namespace Jhatpat
{
    /// <summary>
    /// Renders the exact 200x110 2D Bengaluru route preview thumbnails shown in Rider Setup.
    /// </summary>
    public static class RoutePreviewRenderer
    {
        public static Texture2D RenderRoute(RouteSystem route, int routeIndex)
        {
            const int W = 200, H = 110;
            int prevRoute = route.ActiveRoute;
            route.LayRoute(routeIndex);
            var def = JhatpatConfig.Routes[routeIndex];

            var pts = new List<Vector2>();
            for (float s = 0f; s <= def.Goal; s += 20f)
                pts.Add(new Vector2(route.At(route.Z, s), route.At(route.X, s)));

            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (var p in pts)
            {
                if (p.x < x0) x0 = p.x; if (p.x > x1) x1 = p.x;
                if (p.y < y0) y0 = p.y; if (p.y > y1) y1 = p.y;
            }
            float k = Mathf.Min(172f / Mathf.Max(1f, x1 - x0), 76f / Mathf.Max(1f, y1 - y0));
            float ox = (W - k * (x1 - x0)) * 0.5f;
            float oy = (H - k * (y1 - y0)) * 0.5f;

            Vector2 Map(Vector2 a) => new Vector2(ox + (a.x - x0) * k, H - (oy + (a.y - y0) * k));

            Color32 To32(string hex) { Color c = JhatpatMath.HexSrgb(hex); return new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), 255); }
            var pixels = new Color32[W * H];
            Color32 bg = To32("#ff9d1c");
            for (int i = 0; i < pixels.Length; i++) pixels[i] = bg;

            void DrawSeg(Vector2 a, Vector2 b, float w, Color32 col)
            {
                float rad = w * 0.5f, r2 = rad * rad;
                int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - rad - 1));
                int maxX = Mathf.Min(W - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + rad + 1));
                int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - rad - 1));
                int maxY = Mathf.Min(H - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + rad + 1));
                Vector2 ab = b - a;
                float ls = ab.sqrMagnitude;
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        float t = ls > 1e-4f ? Mathf.Clamp01(Vector2.Dot(new Vector2(x, y) - a, ab) / ls) : 0f;
                        Vector2 p = a + ab * t;
                        if ((x - p.x) * (x - p.x) + (y - p.y) * (y - p.y) <= r2) pixels[y * W + x] = col;
                    }
            }

            void DrawDot(Vector2 c, float r, Color32 fill, Color32 stroke, float sw)
            {
                float ro = r + sw;
                int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - ro - 1));
                int maxX = Mathf.Min(W - 1, Mathf.CeilToInt(c.x + ro + 1));
                int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - ro - 1));
                int maxY = Mathf.Min(H - 1, Mathf.CeilToInt(c.y + ro + 1));
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        float d = Mathf.Sqrt((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y));
                        if (d <= r) pixels[y * W + x] = fill;
                        else if (d <= ro) pixels[y * W + x] = stroke;
                    }
            }

            Color32 colDark = To32("#2a1145");
            Color32 colLine = To32("#ffdd1f");
            for (int i = 0; i < pts.Count - 1; i++) DrawSeg(Map(pts[i]), Map(pts[i + 1]), 11f, colDark);
            for (int i = 0; i < pts.Count - 1; i++) DrawSeg(Map(pts[i]), Map(pts[i + 1]), 5f, colLine);

            int parcelIdx = Mathf.Clamp(Mathf.FloorToInt(def.Parcel / 20f), 0, pts.Count - 1);
            DrawDot(Map(pts[0]), 7f, To32("#ffffff"), colDark, 3f);
            DrawDot(Map(pts[parcelIdx]), 7f, To32("#ff5a9c"), colDark, 3f);
            DrawDot(Map(pts[pts.Count - 1]), 7f, To32("#17c98a"), colDark, 3f);

            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply(false);

            route.LayRoute(prevRoute);
            return tex;
        }
    }
}
