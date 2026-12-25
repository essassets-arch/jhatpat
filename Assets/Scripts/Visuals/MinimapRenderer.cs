using UnityEngine;

namespace Jhatpat
{
    /// <summary>
    /// Exact 292x292 circular dynamic minimap matching the HTML canvas minimap().
    /// </summary>
    public class MinimapRenderer
    {
        private const int SIZE = 292;
        private const int HALF = 146;
        public readonly Texture2D Texture;
        private readonly Color32[] _pixels = new Color32[SIZE * SIZE];
        private readonly Color32[] _baseDisc = new Color32[SIZE * SIZE];

        private static readonly Color32 ColBg      = To32("#131f27");
        private static readonly Color32 ColRim     = To32("#e8efe0");
        private static readonly Color32 ColCross   = To32("#22333d");
        private static readonly Color32 ColRoadOut = To32("#8b9aa6");
        private static readonly Color32 ColRoadIn  = To32("#46545f");
        private static readonly Color32 ColGold    = To32("#ffd21f");
        private static readonly Color32 ColParcel  = To32("#fff3a8");
        private static readonly Color32 ColGoal    = To32("#3dffb0");
        private static readonly Color32 ColOutline = To32("#0c1318");
        private static readonly Color32 ColWhite   = new Color32(255, 255, 255, 255);
        private static readonly Color32 ColClear   = new Color32(0, 0, 0, 0);

        private static Color32 To32(string hex)
        {
            Color c = JhatpatMath.HexSrgb(hex);
            return new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), 255);
        }

        public MinimapRenderer()
        {
            Texture = new Texture2D(SIZE, SIZE, TextureFormat.RGBA32, false);
            Texture.wrapMode = TextureWrapMode.Clamp;
            Texture.filterMode = FilterMode.Bilinear;

            // Precompute circular disc mask
            for (int y = 0; y < SIZE; y++)
            {
                for (int x = 0; x < SIZE; x++)
                {
                    float d = Mathf.Sqrt((x - HALF) * (x - HALF) + (y - HALF) * (y - HALF));
                    if (d <= 141.5f) _baseDisc[y * SIZE + x] = ColBg;
                    else if (d <= 144.5f) _baseDisc[y * SIZE + x] = ColRim;
                    else _baseDisc[y * SIZE + x] = ColClear;
                }
            }
        }

        private static bool InsideDisc(int x, int y)
        {
            float dx = x - HALF, dy = y - HALF;
            return dx * dx + dy * dy <= 141f * 141f;
        }

        private void DrawLine(Vector2 a, Vector2 b, float width, Color32 col)
        {
            float rad = width * 0.5f;
            float r2 = rad * rad;
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, b.x) - rad - 1));
            int maxX = Mathf.Min(SIZE - 1, Mathf.CeilToInt(Mathf.Max(a.x, b.x) + rad + 1));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, b.y) - rad - 1));
            int maxY = Mathf.Min(SIZE - 1, Mathf.CeilToInt(Mathf.Max(a.y, b.y) + rad + 1));
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (!InsideDisc(x, y)) continue;
                    float t = lenSq > 1e-4f ? Mathf.Clamp01(Vector2.Dot(new Vector2(x, y) - a, ab) / lenSq) : 0f;
                    Vector2 p = a + ab * t;
                    float d2 = (x - p.x) * (x - p.x) + (y - p.y) * (y - p.y);
                    if (d2 <= r2) _pixels[y * SIZE + x] = col;
                }
            }
        }

        private void DrawDot(Vector2 c, float r, Color32 fill, Color32 stroke, float sw = 1.5f)
        {
            float rOut = r + sw;
            int minX = Mathf.Max(0, Mathf.FloorToInt(c.x - rOut - 1));
            int maxX = Mathf.Min(SIZE - 1, Mathf.CeilToInt(c.x + rOut + 1));
            int minY = Mathf.Max(0, Mathf.FloorToInt(c.y - rOut - 1));
            int maxY = Mathf.Min(SIZE - 1, Mathf.CeilToInt(c.y + rOut + 1));
            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    if (!InsideDisc(x, y)) continue;
                    float d = Mathf.Sqrt((x - c.x) * (x - c.x) + (y - c.y) * (y - c.y));
                    if (d <= r) _pixels[y * SIZE + x] = fill;
                    else if (d <= rOut) _pixels[y * SIZE + x] = stroke;
                }
            }
        }

        private void DrawTriangle(Vector2 a, Vector2 b, Vector2 c, Color32 col)
        {
            int minX = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))));
            int maxX = Mathf.Min(SIZE - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))));
            int minY = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))));
            int maxY = Mathf.Min(SIZE - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))));

            float Edge(Vector2 p0, Vector2 p1, Vector2 p) => (p.x - p0.x) * (p1.y - p0.y) - (p.y - p0.y) * (p1.x - p0.x);

            for (int y = minY; y <= maxY; y++)
            {
                for (int x = minX; x <= maxX; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float e0 = Edge(a, b, p), e1 = Edge(b, c, p), e2 = Edge(c, a, p);
                    if ((e0 >= 0 && e1 >= 0 && e2 >= 0) || (e0 <= 0 && e1 <= 0 && e2 <= 0))
                        _pixels[y * SIZE + x] = col;
                }
            }
        }

        public void Render(RouteSystem route, RiderState me, RiderState[] riders, RiderState carrier, bool claimed, float parcelS, float parcelX, float goalS)
        {
            System.Array.Copy(_baseDisc, _pixels, _pixels.Length);

            float h = route.Heading(me.s);
            Vector3 mp = route.Pos(me.s, me.x, 0f);
            float cosH = Mathf.Cos(h), sinH = Mathf.Sin(h);
            const float K = 1.15f;

            // Project world (wx, wz) to minimap pixel coordinates (Y=up in Texture2D!)
            // Forward along heading (sinH, cosH) points UP (+Y on texture), Right (cosH, -sinH) points RIGHT (+X on texture)
            Vector2 ToMap(Vector3 wp)
            {
                float dx = wp.x - mp.x;
                float dz = wp.z - mp.z;
                float right = dx * cosH - dz * sinH;
                float fwd   = dx * sinH + dz * cosH;
                return new Vector2(HALF + right * K, (HALF - 6f) + fwd * K);
            }

            // Cross streets
            for (int c = -1; c < 56; c++)
            {
                float s = c * 100f + 23f;
                if (Mathf.Abs(s - me.s) > 280f) continue;
                DrawLine(ToMap(route.Pos(s, -170f)), ToMap(route.Pos(s + 25f, 170f)), 10f, ColCross);
            }

            void DrawRoadStrip(float s0, float s1, float w, Color32 col)
            {
                float a = Mathf.Max(s0, JhatpatConfig.S0);
                float b = Mathf.Min(s1, JhatpatConfig.SEND);
                if (b <= a) return;
                Vector2 prev = ToMap(route.Pos(a, 0f));
                for (float s = a + 8f; s <= b; s += 8f)
                {
                    Vector2 cur = ToMap(route.Pos(s, 0f));
                    DrawLine(prev, cur, w, col);
                    prev = cur;
                }
            }

            DrawRoadStrip(me.s - 260f, me.s + 260f, 20f, ColRoadOut);
            DrawRoadStrip(me.s - 260f, me.s + 260f, 15f, ColRoadIn);
            DrawRoadStrip(me.s, Mathf.Min(me.s + 260f, !claimed ? parcelS : goalS), 6f, ColGold);

            if (!claimed) DrawDot(ToMap(route.Pos(parcelS, parcelX)), 9f, ColParcel, ColOutline);
            DrawDot(ToMap(route.Pos(goalS, 0f)), 9f, ColGoal, ColOutline);

            for (int i = 1; i < riders.Length; i++)
            {
                var r = riders[i];
                Color32 rc = To32(r.ColHex);
                DrawDot(ToMap(route.Pos(r.s, r.x * 1.4f)), r == carrier ? 8f : 5.5f, rc, ColOutline);
            }

            // Player arrow centered at (HALF, HALF - 6), rotated by me.yaw
            float cy = Mathf.Cos(me.yaw), sy = Mathf.Sin(me.yaw);
            Vector2 PArrow(float lx, float ly) => new Vector2(HALF + lx * cy + ly * sy, (HALF - 6f) - lx * sy + ly * cy);
            Vector2 tip = PArrow(0, 15f), rWing = PArrow(11f, -13f), notch = PArrow(0, -7f), lWing = PArrow(-11f, -13f);
            // Dark outline slightly larger
            DrawTriangle(PArrow(0, 18f), PArrow(13.5f, -15.5f), PArrow(0, -9.5f), ColBg);
            DrawTriangle(PArrow(0, 18f), PArrow(0, -9.5f), PArrow(-13.5f, -15.5f), ColBg);
            DrawTriangle(tip, rWing, notch, ColWhite);
            DrawTriangle(tip, notch, lWing, ColWhite);

            // Golden directional chevron at rim
            float sAhead = Mathf.Min(me.s + 112f, goalS);
            Vector3 pa = route.Pos(sAhead, 0f);
            float adx = pa.x - mp.x, adz = pa.z - mp.z;
            float aRight = adx * cosH - adz * sinH;
            float aFwd = adx * sinH + adz * cosH;
            float rimAngle = Mathf.Atan2(aRight, aFwd);
            Vector2 rc2 = new Vector2(HALF + Mathf.Sin(rimAngle) * 122f, HALF + Mathf.Cos(rimAngle) * 122f);
            float chevRot = route.Heading(sAhead) - h;
            float cc = Mathf.Cos(chevRot), cs = Mathf.Sin(chevRot);
            Vector2 Ch(float lx, float ly) => rc2 + new Vector2(lx * cc + ly * cs, -lx * cs + ly * cc);
            DrawLine(Ch(-10f, -7f), Ch(0f, 5f), 6f, ColGold);
            DrawLine(Ch(0f, 5f), Ch(10f, -7f), 6f, ColGold);

            // Crisp outer ring
            for (int y = 0; y < SIZE; y++)
            {
                for (int x = 0; x < SIZE; x++)
                {
                    float d = Mathf.Sqrt((x - HALF) * (x - HALF) + (y - HALF) * (y - HALF));
                    if (d > 141.5f && d <= 144.5f) _pixels[y * SIZE + x] = ColRim;
                }
            }

            Texture.SetPixels32(_pixels);
            Texture.Apply(false);
        }
    }
}
