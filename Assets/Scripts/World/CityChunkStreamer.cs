using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Jhatpat
{
    public class CityChunkStreamer
    {
        private readonly RouteSystem _route;
        private readonly JhatpatMaterials _mats;
        private readonly VehicleMeshFactory _factory;
        private readonly Transform _parent;
        private readonly Dictionary<int, GameObject> _chunks = new Dictionary<int, GameObject>();

        private static readonly float[] RoadCols = { -1f, -21f, -16f, -9.62f, -9.3f, -9f, -4.5f, 0f, 4.5f, 9f, 9.3f, 9.62f, 16f, 21f, 1f };
        private static readonly string[] ShopTints = { "#8f7a94", "#7d6f9c", "#a07c88", "#6f6590" };
        private static readonly string[] FacadeTints = { "#ffffff", "#e6dcff", "#ffe6f2" };
        private static readonly string[] Awnings = { "#c22a38", "#1d8f7c", "#1d8f7c", "#d8642a", "#7a3bc0", null };
        private static readonly string[] ParkTreeKinds = { "dark", "green", "dark", "pink" };
        private static readonly string[] LakeTreeKinds = { "palm", "palm", "dark", "green" };
        private static readonly string[] StreetTreeKinds = { "pink", "pink", "green", "red", "dark", "palm" };
        private static readonly string[] TrafficLightCols = { "#5a1420", "#5a4210", "#37ffc0" };

        public CityChunkStreamer(RouteSystem route, JhatpatMaterials mats, VehicleMeshFactory factory, Transform parent)
        {
            _route = route;
            _mats = mats;
            _factory = factory;
            _parent = parent;
        }

        public void Clear()
        {
            foreach (var kv in _chunks)
                DestroyChunk(kv.Value);
            _chunks.Clear();
        }

        private static void DestroyChunk(GameObject go)
        {
            if (go == null) return;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh != null) Object.Destroy(mf.sharedMesh);
            }
            Object.Destroy(go);
        }

        public void Stream(float s, bool loadAll)
        {
            int k0 = Mathf.Max(JhatpatConfig.CMIN, Mathf.FloorToInt((s - 70f) / JhatpatConfig.CH));
            int k1 = Mathf.Min(JhatpatConfig.CMAX, Mathf.FloorToInt((s + 560f) / JhatpatConfig.CH));

            var toRemove = new List<int>();
            foreach (var kv in _chunks)
                if (kv.Key < k0 || kv.Key > k1) toRemove.Add(kv.Key);
            foreach (int k in toRemove)
            {
                DestroyChunk(_chunks[k]);
                _chunks.Remove(k);
            }

            for (int k = k0; k <= k1; k++)
            {
                if (!_chunks.ContainsKey(k))
                {
                    _chunks[k] = BuildChunk(k);
                    if (!loadAll) return;
                }
            }
        }

        private string ZoneAt(int k, int side)
        {
            float lk = JhatpatConfig.Routes[_route.ActiveRoute].Lake ? 0.55f : 0.2f;
            float s = (k + 0.5f) * JhatpatConfig.CH;
            float c = 0f;
            for (float d = -200f; d <= 200f; d += 20f)
            {
                float v = _route.Curvature(s + d) * side;
                if (v > c) c = v;
            }
            if (_route.MaxK(s, 60f, side) > 0.011f) return "park";
            if (k <= 4) return side < 0 ? "shop" : (c > 0.004f ? "park" : "lake");
            var r = new DeterministicRng(Mathf.FloorToInt(k / 3f) * 77 + side * 13 + 500 + _route.ActiveRoute * 31);
            float rv = r.Next();
            return (rv < lk && c < 0.003f) ? "lake" : (rv < lk + 0.18f ? "park" : "shop");
        }

        private MeshBuilder PickTree(string kind, ref DeterministicRng r)
        {
            return kind switch
            {
                "pink"  => r.Pick(_factory.TreesPink),
                "green" => r.Pick(_factory.TreesGreen),
                "red"   => r.Pick(_factory.TreesRed),
                "dark"  => r.Pick(_factory.TreesDark),
                _       => r.Pick(_factory.TreesPalm)
            };
        }

        private static Matrix4x4 L(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0, float sx = 1, float sy = -999, float sz = -999)
            => RouteSystem.Local(x, y, z, rx, ry, rz, sx, sy, sz);

        private GameObject BuildChunk(int k)
        {
            var r = new DeterministicRng(k * 991 + 7 + _route.ActiveRoute * 57);
            float a = k * JhatpatConfig.CH;
            float b = a + JhatpatConfig.CH;
            var V = new MeshBuilder(true);
            var Lg = new MeshBuilder(false);
            var S = new MeshBuilder(false);
            var F = new MeshBuilder(false);

            var grp = new GameObject($"Chunk_{k}");
            grp.transform.SetParent(_parent, false);

            string zL = ZoneAt(k, -1);
            string zR = ZoneAt(k, 1);
            bool shpL = _route.MaxK(a + 40f, 170f, -1) > 0.011f;
            bool shpR = _route.MaxK(a + 40f, 170f, 1) > 0.011f;

            void AddSign(string cellName, Matrix4x4 M) => S.Add(Primitives.Quad, M, "#ffffff", JhatpatConfig.AtlasCells[cellName]);
            void AddBox(float s, float x, float y, float w, float h, float d, string col, float ry = 0f, MeshBuilder G = null)
                => (G ?? V).Add(Primitives.Box, _route.RoadMatrix(s, x, y, ry) * L(0, 0, 0, 0, 0, 0, w, h, d), col);
            void AddFlat(Matrix4x4 M, float yy, float hh, float ww, string col)
            {
                V.Shade = false;
                V.Add(Primitives.Box, M * L(0, yy, 0, 0, 0, 0, ww, hh, 2.12f), col);
                V.Shade = true;
            }

            // 1. Ground ribbon mesh with (x, s, fly, lake) in uv0 (Vector4)
            {
                int nc = RoadCols.Length;
                int rows = JhatpatConfig.CH / (int)JhatpatConfig.STEP;
                var verts = new Vector3[(rows + 1) * nc];
                var uvs = new Vector4[(rows + 1) * nc];
                var tris = new int[rows * (nc - 1) * 6];
                int vi = 0;

                for (int i = 0; i <= rows; i++)
                {
                    float s = a + i * JhatpatConfig.STEP;
                    float f = _route.Elevation(s);
                    float fl = f > 0.3f ? 1f : 0f;
                    bool cr = false;
                    for (int ci = 0; ci < JhatpatConfig.Crossings.Length; ci++)
                        if (Mathf.Abs(s - JhatpatConfig.Crossings[ci] - 15f) < 8.9f) { cr = true; break; }

                    for (int j = 0; j < nc; j++)
                    {
                        float x = RoadCols[j];
                        int sd = j < nc / 2 ? -1 : 1;
                        string zt = sd < 0 ? zL : zR;
                        if (j == 0 || j == nc - 1)
                        {
                            float far = zt == "lake" ? 170f : Mathf.Min(46f, 0.82f / Mathf.Max(0.001f, _route.Curvature(s) * sd));
                            x *= far;
                        }
                        float ax = Mathf.Abs(x);
                        float y = ax <= 9.01f ? f : (ax < 9.5f ? f + (cr ? 0f : 0.17f) : (cr ? 0f : 0.17f));
                        if (zt == "lake" && ax >= 21f) y = -0.25f;
                        Vector3 p = _route.Pos(s, x, 0f);
                        p.y = y + (ax > 9.5f && cr ? -0.01f : 0f);
                        verts[vi] = p;
                        uvs[vi] = new Vector4(x, s, fl, zt == "lake" ? 1f : (zt == "shop" ? -1f : 0.2f));
                        vi++;
                    }
                }
                int ti = 0;
                for (int i = 0; i < rows; i++)
                {
                    for (int j = 0; j < nc - 1; j++)
                    {
                        int o = i * nc + j;
                        tris[ti++] = o; tris[ti++] = o + nc; tris[ti++] = o + 1;
                        tris[ti++] = o + 1; tris[ti++] = o + nc; tris[ti++] = o + nc + 1;
                    }
                }
                var rm = new Mesh();
                rm.vertices = verts;
                rm.SetUVs(0, uvs);
                rm.triangles = tris;
                rm.RecalculateNormals();
                rm.RecalculateBounds();
                var rgo = new GameObject("Road");
                rgo.transform.SetParent(grp.transform, false);
                rgo.AddComponent<MeshFilter>().sharedMesh = rm;
                rgo.AddComponent<MeshRenderer>().sharedMaterial = _mats.Road;
            }

            // 2. Both sides of road (shops, parks, lakes, trees, streetlights, pedestrians)
            foreach (int sd in new[] { -1, 1 })
            {
                string zt = sd < 0 ? zL : zR;
                bool shp = sd < 0 ? shpL : shpR;
                // Quad default normal is -Z; rotY(sd * PI/2) faces -sd * X (inward toward the road, reading L->R!)
                float inRot = sd * Mathf.PI * 0.5f;

                if (zt == "shop")
                {
                    for (float s = a + 6.6f; s < b; s += 13.3f)
                    {
                        if (_route.NearCross(s)) continue;
                        float w = 13.2f * Mathf.Max(1f, 1f - _route.Curvature(s) * sd * 16f);
                        float h = 13f + Mathf.Floor(r.Next() * 9f) * 3.6f;
                        const float d = 13f;
                        float x = sd * 16f;
                        float cx = x + sd * d * 0.5f;
                        string tint = r.Pick(ShopTints);
                        float fi = r.Next();

                        AddBox(s, cx, 2.5f, d, 5f, w, tint);

                        Matrix4x4 M = _route.RoadMatrix(s, cx, 5f + h * 0.5f);
                        string tc = r.Pick(FacadeTints);
                        float u0 = Mathf.Floor(r.Next() * 12f) / 12f;
                        float v0 = Mathf.Floor(r.Next() * 12f) / 12f;

                        // Front facade (facing road), back/front end walls (facing -Z and +Z)
                        F.Add(Primitives.Quad, M * L(-sd * d * 0.5f, 0, 0, 0, inRot, 0, w, h, 1f), tc, new Vector4(u0, v0, w / 3.5f / 12f, h / 3.6f / 12f));
                        F.Add(Primitives.Quad, M * L(0, 0, -w * 0.5f, 0, 0f, 0, d, h, 1f), tc, new Vector4(u0, v0, d / 3.5f / 12f, h / 3.6f / 12f));
                        F.Add(Primitives.Quad, M * L(0, 0,  w * 0.5f, 0, Mathf.PI, 0, d, h, 1f), tc, new Vector4(u0, v0, d / 3.5f / 12f, h / 3.6f / 12f));

                        AddBox(s, cx, 5f + h, d + 0.5f, 0.5f, w + 0.3f, "#2c2150");
                        AddBox(s, x - sd * 0.15f, 5.15f, 0.5f, 0.35f, w + 0.1f, "#3a2a5c");
                        AddBox(s, x - sd * 0.45f, 5.05f, 0.12f, 0.1f, w, "#f4ecff", 0f, Lg);

                        if (fi < 0.5f)
                        {
                            for (int i = 0; i < 2; i++)
                                for (int j = 0; j < 3; j++)
                                    if (r.Next() < 0.7f) AddBox(s - 3f + i * 6f, x - sd * 0.35f, 8f + j * 3.6f, 0.7f, 0.9f, 1.5f, "#4d4470");
                        }

                        for (int i = 0; i < 2; i++)
                        {
                            float ss = s + (i - 0.5f) * 6.4f;
                            int n = Mathf.FloorToInt(r.Next() * 12f);
                            int shIdx = Mathf.FloorToInt(r.Next() * 4f);
                            S.Add(Primitives.Quad, _route.RoadMatrix(ss, x - sd * 0.07f, 1.65f, inRot, new Vector3(5.7f, 2.7f, 1f)), "#b59a8c", JhatpatConfig.AtlasCells["shelf" + shIdx]);
                            AddBox(ss, x - sd * 0.12f, 4f, 0.25f, 1.25f, 6f, "#17121f");
                            AddSign("shop" + n, _route.RoadMatrix(ss, x - sd * 0.27f, 4f, inRot, new Vector3(5.5f, 1.12f, 1f)));
                            string aw = r.Pick(Awnings);
                            if (aw != null)
                                V.Add(Primitives.Box, _route.RoadMatrix(ss, x - sd * 0.75f, 3.12f) * L(0, 0, 0, 0, 0, -sd * 0.34f, 1.5f, 0.09f, 5.8f), aw);
                        }

                        if (r.Next() < 0.42f)
                        {
                            int n = Mathf.FloorToInt(r.Next() * 8f);
                            float bs = s + w * 0.5f - 0.4f;
                            AddBox(bs, x - sd * 1.1f, 11f, 2.3f, 6.4f, 0.25f, "#1a1326");
                            Matrix4x4 bm = _route.RoadMatrix(bs, x - sd * 1.1f, 11f);
                            AddSign("ban" + n, bm * L(0, 0, -0.14f, 0, 0, 0, 2.1f, 6f, 1f));
                            AddSign("ban" + n, bm * L(0, 0,  0.14f, 0, Mathf.PI, 0, 2.1f, 6f, 1f));
                        }

                        if (r.Next() < 0.5f && !shp)
                        {
                            float hh = 40f + r.Next() * 50f;
                            float ww = 16f + r.Next() * 8f;
                            float xx = sd * (42f + r.Next() * 14f);
                            Matrix4x4 m2 = _route.RoadMatrix(s, xx, hh * 0.5f, r.Next() * 0.5f);
                            float fu = r.Next(), fv = r.Next();
                            foreach (float ry in new[] { 0f, Mathf.PI, inRot })
                                F.Add(Primitives.Quad, m2 * L(0, 0, 0, 0, ry, 0) * L(0, 0, -ww * 0.5f, 0, 0, 0, ww, hh, 1f), "#b9a6ff", new Vector4(fu, fv, ww / 3.5f / 12f, hh / 3.6f / 12f));
                        }
                    }
                }
                else
                {
                    for (float s = a + 4f; s < b; s += 8f)
                        if (!_route.NearCross(s)) V.Copy(_factory.Hedge, _route.RoadMatrix(s, sd * 17.3f, 0.1f));

                    if (!shp)
                    {
                        for (float s = a + 8f; s < b; s += 26f)
                        {
                            float hh = 34f + r.Next() * 56f;
                            float ww = 16f + r.Next() * 10f;
                            float xx = sd * (zt == "lake" ? 175f + r.Next() * 30f : 62f + r.Next() * 30f);
                            Matrix4x4 m2 = _route.RoadMatrix(s, xx, hh * 0.5f, r.Next());
                            float fu = r.Next(), fv = r.Next();
                            foreach (float ry in new[] { 0f, Mathf.PI, inRot })
                                F.Add(Primitives.Quad, m2 * L(0, 0, 0, 0, ry, 0) * L(0, 0, -ww * 0.5f, 0, 0, 0, ww, hh, 1f), "#b39cff", new Vector4(fu, fv, ww / 3.5f / 12f, hh / 3.6f / 12f));
                        }
                    }

                    if (zt == "park")
                    {
                        for (int i = 0; i < 7; i++)
                        {
                            string tk = r.Pick(ParkTreeKinds);
                            V.Copy(PickTree(tk, ref r), _route.RoadMatrix(a + r.Next() * JhatpatConfig.CH, sd * (22f + r.Next() * 18f), 0f, r.Next() * 6f, Vector3.one * (1f + r.Next() * 0.6f)));
                        }
                    }
                }

                // Roadside trees
                for (float s = a + 5f + r.Next() * 6f; s < b; s += 17f + r.Next() * 10f)
                {
                    if (_route.NearCross(s) || _route.NearCross(s + 4f) || _route.Curvature(s) * sd < -0.009f) continue;
                    string tk = r.Pick(zt == "lake" ? LakeTreeKinds : StreetTreeKinds);
                    V.Copy(PickTree(tk, ref r), _route.RoadMatrix(s, sd * 12.9f, 0.15f, r.Next() * 6f, Vector3.one * (0.95f + r.Next() * 0.4f)));
                    AddBox(s, sd * 12.9f, 0.22f, 1.7f, 0.16f, 1.7f, "#2b1c30");
                }

                // Streetlights every 36m
                float startL = a + (sd < 0 ? 0f : 18f) - ((a % 36f + 36f) % 36f) + 36f;
                for (float s = startL; s < b; s += 36f)
                {
                    if (s < a || _route.NearCross(s)) continue;
                    bool onGround = _route.Elevation(s) < 0.4f;
                    float px = sd * (onGround ? 10.3f : 9.75f);
                    float y0 = onGround ? 0f : _route.Elevation(s);
                    V.Add(Primitives.Cylinder, _route.RoadMatrix(s, px, y0 + 3.6f) * L(0, 0, 0, 0, 0, 0, 0.09f, 7.2f, 0.09f), "#2a2440");
                    V.Add(Primitives.Box, _route.RoadMatrix(s, px - sd * 0.95f, y0 + 7.2f) * L(0, 0, 0, 0, 0, sd * 0.06f, 2f, 0.1f, 0.12f), "#2a2440");
                    Lg.Add(Primitives.Box, _route.RoadMatrix(s, px - sd * 1.75f, y0 + 7.12f) * L(0, 0, 0, 0, 0, 0, 0.95f, 0.1f, 0.34f), "#fff1d2");
                }

                // Pedestrians
                if (zt == "shop")
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float s = a + r.Next() * JhatpatConfig.CH;
                        if (!_route.NearCross(s))
                            V.Copy(r.Pick(_factory.People), _route.RoadMatrix(s, sd * (11.2f + r.Next() * 3.4f), 0.17f, r.Next() * 6f));
                    }
                }
            }

            // 3. Flyover jersey barriers
            for (float s = a + 1f; s < b; s += 2f)
            {
                float y = _route.Elevation(s);
                if (y < 0.3f) continue;
                float pitch = -Mathf.Atan2(_route.Elevation(s + 1f) - _route.Elevation(s - 1f), 2f);
                bool yel = (Mathf.FloorToInt(s / 4f) & 1) != 0;
                foreach (int sd in new[] { -1, 1 })
                {
                    Matrix4x4 M = _route.RoadMatrix(s, sd * 9.32f, y) * L(0, 0, 0, pitch);
                    AddFlat(M, 0.42f, 0.72f, 0.34f, yel ? "#ffc21c" : "#15121f");
                    AddFlat(M, 0.86f, 0.2f,  0.44f, "#cdbccb");
                }
            }

            // 4. Elevated parallel viaduct along flyovers
            foreach (var fl in JhatpatConfig.Flyovers)
            {
                for (float s = a + 4f; s < b; s += 8f)
                {
                    if (s > fl.x + 60f && s < fl.y - 40f)
                    {
                        Matrix4x4 M = _route.RoadMatrix(s, 13.5f, 0f);
                        V.Shade = false;
                        V.Add(Primitives.Box, M * L(-1.5f, 16.6f, 0, 0, 0, 0, 7f, 1f, 8.3f), "#3d3060");
                        V.Add(Primitives.Box, M * L(-1.5f, 15.5f, 0, 0, 0, 0, 3.4f, 1.3f, 8.3f), "#2b2149");
                        V.Add(Primitives.Box, M * L(-5f,   17.5f, 0, 0, 0, 0, 0.25f, 0.9f, 8.3f), "#4f3f78");
                        if (Mathf.FloorToInt(s / 8f) % 4 == 0)
                        {
                            V.Add(Primitives.Cylinder, M * L(0.6f, 7.5f, 0, 0, 0, 0, 1.05f, 15f, 1.05f), "#4a3a70");
                            V.Add(Primitives.Box, M * L(-0.6f, 14.6f, 0, 0, 0, 0, 5.6f, 1.1f, 2f), "#4a3a70");
                        }
                        V.Shade = true;
                    }
                }
            }

            // 5. Overhead cross bridges
            foreach (float c in JhatpatConfig.Bridges)
            {
                if (c < a || c >= b) continue;
                V.Shade = false;
                Matrix4x4 M = _route.RoadMatrix(c, 0f, 0f, -0.12f);
                V.Add(Primitives.Box, M * L(0, 10.6f, 0, 0, 0, 0, 150f, 1.1f, 8f), "#392c60");
                V.Add(Primitives.Box, M * L(0, 9.7f,  0, 0, 0, 0, 150f, 0.9f, 4.6f), "#281e48");
                foreach (float q in new[] { -4f, 4f })
                    V.Add(Primitives.Box, M * L(0, 11.6f, q, 0, 0, 0, 150f, 0.9f, 0.22f), "#4c3d78");
                foreach (float x in new[] { -19.5f, 19.5f, -50f, 50f })
                    V.Add(Primitives.Cylinder, M * L(x, 4.7f, 0, 0, 0, 0, 0.95f, 9.6f, 0.95f), "#463768");
                V.Shade = true;
                for (int i = -9; i < 10; i++)
                    Lg.Add(Primitives.Box, M * L(i * 7f, 12.35f, -4f, 0, 0, 0, 2.4f, 0.08f, 0.08f), "#ffe9c0");
            }

            // 6. Curve chevron signs
            for (float s = a + 5f; s < b; s += 13f)
            {
                float kk = _route.Curvature(s);
                if (Mathf.Abs(kk) < 0.009f || _route.Elevation(s) > 0.3f || _route.NearCross(s)) continue;
                int sd = kk > 0f ? -1 : 1;
                Matrix4x4 M = _route.RoadMatrix(s, sd * 11.2f, 0f, sd * 0.75f);
                Vector4 uv = JhatpatConfig.AtlasCells["bill2"];
                if (kk <= 0f) uv = new Vector4(uv.x + uv.z, uv.y, -uv.z, uv.w);
                V.Add(Primitives.Box, M * L(0, 1.7f, 0, 0, 0, 0, 4.6f, 1.9f, 0.16f), "#1c1730");
                foreach (float x in new[] { -1.7f, 1.7f })
                    V.Add(Primitives.Box, M * L(x, 0.5f, 0, 0, 0, 0, 0.14f, 1.2f, 0.12f), "#2f2850");
                S.Add(Primitives.Quad, M * L(0, 1.7f, -0.1f, 0, 0, 0, 4.4f, 1.7f, 1f), "#ffffff", uv);
            }

            // 7. LED Gantries
            foreach (var (s, i) in JhatpatConfig.Gantries)
            {
                if (s < a || s >= b) continue;
                V.Add(Primitives.Cylinder, _route.RoadMatrix(s, 10.4f, 0f) * L(0, 3.6f, 0, 0, 0, 0, 0.13f, 7.2f, 0.13f), "#2a2440");
                AddBox(s, 6.6f, 6.9f, 7.8f, 0.16f, 0.16f, "#2a2440");
                AddBox(s, 3.6f, 6.3f, 5.5f, 1.5f, 0.2f, "#0a2226");
                AddSign("led" + i, _route.RoadMatrix(s, 3.6f, 6.3f, 0f) * L(0, 0, -0.12f, 0, 0, 0, 5.3f, 1.35f, 1f));
            }

            // 8. Billboards
            foreach (var (s, sd, i) in JhatpatConfig.Billboards)
            {
                if (s < a || s >= b) continue;
                Matrix4x4 M = _route.RoadMatrix(s, sd * 13.6f, 0f, sd * 0.32f);
                float[] poles = i == 2 ? new[] { -2.4f, 2.4f } : new[] { 0f };
                foreach (float px in poles)
                    V.Add(Primitives.Cylinder, M * L(px, i == 2 ? 1.2f : 2.6f, 0, 0, 0, 0, 0.17f, i == 2 ? 2.4f : 5.2f, 0.17f), "#2f2850");
                float y = i == 2 ? 3.1f : 6.6f;
                V.Add(Primitives.Box, M * L(0, y, 0, 0, 0, 0, 7.4f, 3.7f, 0.3f), "#1c1730");
                AddSign("bill" + i, M * L(0, y, -0.17f, 0, 0, 0, 7.1f, i == 2 ? 2.6f : 3.45f, 1f));
            }

            // 9. Crossing Traffic Signals
            foreach (float c in JhatpatConfig.Crossings)
            {
                if (c <= a || c > b || c <= 20f) continue;
                float s = c - 3f;
                V.Add(Primitives.Cylinder, _route.RoadMatrix(s, -9.9f, 0f) * L(0, 3.3f, 0, 0, 0, 0, 0.12f, 6.6f, 0.12f), "#241d3a");
                AddBox(s, -6.4f, 6.4f, 7f, 0.14f, 0.14f, "#241d3a");
                AddBox(s, -3.6f, 6.1f, 2.7f, 0.85f, 0.4f, "#12101c");
                for (int i = 0; i < 3; i++)
                    Lg.Add(Primitives.Sphere, _route.RoadMatrix(s, -4.4f + i * 0.8f, 6.1f) * L(0, 0, -0.2f, 0, 0, 0, 0.25f), TrafficLightCols[i]);
            }

            // 10. Medians
            foreach (var med in JhatpatConfig.Medians)
            {
                float s0 = Mathf.Max(med.x, a);
                float s1 = Mathf.Min(med.y, b);
                for (float s = s0; s < s1; s += 2f)
                {
                    V.Shade = false;
                    Matrix4x4 M = _route.RoadMatrix(s + 1f, 0f, 0f);
                    V.Add(Primitives.Box, M * L(0, 0.45f, 0, 0, 0, 0, 0.5f, 0.9f, 2f), (Mathf.FloorToInt(s / 2f) & 1) != 0 ? "#d42a3c" : "#e6dfe6");
                    V.Add(Primitives.Box, M * L(0, 0.14f, 0, 0, 0, 0, 0.8f, 0.28f, 2f), "#b9adc0");
                    V.Shade = true;
                }
            }

            void Attach(string nm, MeshBuilder gb, Material mat)
            {
                if (gb.VertexCount == 0) return;
                var o = new GameObject(nm);
                o.transform.SetParent(grp.transform, false);
                o.AddComponent<MeshFilter>().sharedMesh = gb.ToMesh(false);
                o.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            Attach("Solid",  V,  _mats.Solid);
            Attach("Glow",   Lg, _mats.Glow);
            Attach("Sign",   S,  _mats.Sign);
            Attach("Facade", F,  _mats.Facade);
            return grp;
        }

        public GameObject BuildDeliveryGate(float goalS, int ledIdx)
        {
            var go = new GameObject("DeliveryGate");
            go.transform.SetParent(_parent, false);
            var V = new MeshBuilder(false);
            var S = new MeshBuilder(false);
            Matrix4x4 M = _route.RoadMatrix(goalS, 0f, 0f);
            foreach (float x in new[] { -9.8f, 9.8f })
                V.Add(Primitives.Box, M * L(x, 4f, 0, 0, 0, 0, 0.6f, 8f, 0.6f), "#17a562");
            V.Add(Primitives.Box, M * L(0, 7.8f, 0, 0, 0, 0, 20f, 2.4f, 0.6f), "#0b2a2c");
            S.Add(Primitives.Quad, M * L(0,  7.8f, -0.32f, 0, 0, 0, 8.6f, 2.1f, 1f), "#ffffff", JhatpatConfig.AtlasCells["led" + ledIdx]);
            S.Add(Primitives.Quad, M * L(-7, 7.8f, -0.32f, 0, 0, 0, 5f,   2f,   1f), "#ffffff", JhatpatConfig.AtlasCells["barricade"]);
            S.Add(Primitives.Quad, M * L( 7, 7.8f, -0.32f, 0, 0, 0, 5f,   2f,   1f), "#ffffff", JhatpatConfig.AtlasCells["barricade"]);

            var vGo = new GameObject("GateSolid");
            vGo.transform.SetParent(go.transform, false);
            vGo.AddComponent<MeshFilter>().sharedMesh = V.ToMesh(false);
            vGo.AddComponent<MeshRenderer>().sharedMaterial = _mats.Solid;

            var sGo = new GameObject("GateSigns");
            sGo.transform.SetParent(go.transform, false);
            sGo.AddComponent<MeshFilter>().sharedMesh = S.ToMesh(false);
            sGo.AddComponent<MeshRenderer>().sharedMaterial = _mats.Sign;
            return go;
        }
    }
}
