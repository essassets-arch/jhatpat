using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Jhatpat
{
    public class RawMeshData
    {
        public Vector3[] Verts;
        public Vector3[] Norms;
        public Vector2[] Uvs;
        public int[] Tris;
    }

    /// <summary>
    /// Exact C# equivalent of Three.js GB (GeometryBuilder) with vertex colors, UVs,
    /// height-based city shading, rounded boxes, capsules, extruded shapes, and torus primitives.
    /// </summary>
    public class MeshBuilder
    {
        private readonly List<Vector3> _p = new List<Vector3>(256);
        private readonly List<Vector3> _n = new List<Vector3>(256);
        private readonly List<Color> _c = new List<Color>(256);
        private readonly List<Vector2> _u = new List<Vector2>(256);
        public bool Shade;

        public int VertexCount => _p.Count;

        public MeshBuilder(bool shade = false)
        {
            Shade = shade;
        }

        public MeshBuilder Add(RawMeshData src, Matrix4x4 M, string hexColor, Vector4? uvRect = null)
        {
            return Add(src, M, JhatpatMath.HexLinear(hexColor), uvRect);
        }

        public MeshBuilder Add(RawMeshData src, Matrix4x4 M, Color linearCol, Vector4? uvRect = null)
        {
            bool flip = M.determinant < 0f;
            Matrix4x4 normalMat = M.inverse.transpose;
            int[] tris = src.Tris;
            Vector3[] verts = src.Verts;
            Vector3[] norms = src.Norms;
            Vector2[] uvs = src.Uvs;
            bool hasUv = uvRect.HasValue;
            Vector4 rect = hasUv ? uvRect.Value : Vector4.zero;

            for (int k = 0; k < tris.Length; k += 3)
            {
                int i0 = tris[k];
                int i1 = flip ? tris[k + 2] : tris[k + 1];
                int i2 = flip ? tris[k + 1] : tris[k + 2];

                PushVert(verts[i0], norms[i0], uvs != null ? uvs[i0] : Vector2.zero, M, normalMat, linearCol, hasUv, rect);
                PushVert(verts[i1], norms[i1], uvs != null ? uvs[i1] : Vector2.zero, M, normalMat, linearCol, hasUv, rect);
                PushVert(verts[i2], norms[i2], uvs != null ? uvs[i2] : Vector2.zero, M, normalMat, linearCol, hasUv, rect);
            }
            return this;
        }

        private void PushVert(Vector3 v, Vector3 n, Vector2 uv, Matrix4x4 M, Matrix4x4 normalMat, Color col, bool hasUv, Vector4 rect)
        {
            Vector3 wp = M.MultiplyPoint3x4(v);
            Vector3 wn = normalMat.MultiplyVector(n).normalized;
            float r = col.r, g = col.g, b = col.b;
            if (Shade)
            {
                float yy = Mathf.Max(wp.y, 0f);
                float k = 0.5f + 0.75f * Mathf.Exp(-yy / 7f);
                float e = Mathf.Exp(-yy / 4f);
                r *= k * (1f + 0.35f * e);
                g *= k;
                b *= k * (1.1f - 0.1f * e);
            }
            _p.Add(wp);
            _n.Add(wn);
            _c.Add(new Color(r, g, b, 1f));
            _u.Add(hasUv ? new Vector2(rect.x + uv.x * rect.z, rect.y + uv.y * rect.w) : uv);
        }

        public MeshBuilder Copy(MeshBuilder other, Matrix4x4 M)
        {
            bool flip = M.determinant < 0f;
            Matrix4x4 normalMat = M.inverse.transpose;
            int count = other._p.Count;
            for (int k = 0; k < count; k += 3)
            {
                int i0 = k;
                int i1 = flip ? k + 2 : k + 1;
                int i2 = flip ? k + 1 : k + 2;
                CopyOne(other, i0, M, normalMat);
                CopyOne(other, i1, M, normalMat);
                CopyOne(other, i2, M, normalMat);
            }
            return this;
        }

        private void CopyOne(MeshBuilder o, int idx, Matrix4x4 M, Matrix4x4 normalMat)
        {
            Vector3 wp = M.MultiplyPoint3x4(o._p[idx]);
            Vector3 wn = normalMat.MultiplyVector(o._n[idx]).normalized;
            Color col = o._c[idx];
            float r = col.r, g = col.g, b = col.b;
            if (Shade)
            {
                float yy = Mathf.Max(wp.y, 0f);
                float k = 0.5f + 0.75f * Mathf.Exp(-yy / 7f);
                float e = Mathf.Exp(-yy / 4f);
                r *= k * (1f + 0.35f * e);
                g *= k;
                b *= k * (1.1f - 0.1f * e);
            }
            _p.Add(wp);
            _n.Add(wn);
            _c.Add(new Color(r, g, b, 1f));
            _u.Add(o._u[idx]);
        }

        public MeshBuilder AddLimb(Vector3 a, Vector3 b, float radius, string hexColor)
        {
            Vector3 d = b - a;
            float len = d.magnitude;
            if (len < 0.0001f) return this;
            Quaternion q = Quaternion.FromToRotation(Vector3.up, d / len);
            Vector3 mid = (a + b) * 0.5f;
            var cap = Primitives.Capsule(radius, len, 4, 10);
            return Add(cap, Matrix4x4.TRS(mid, q, Vector3.one), hexColor);
        }

        /// <summary>
        /// Converts the accumulated geometry (optionally mirrored across Z to map Three.js -Z forward -> Unity +Z forward) into a Unity Mesh.
        /// </summary>
        public Mesh ToMesh(bool mirrorZForUnity = false)
        {
            MeshBuilder src = this;
            if (mirrorZForUnity)
            {
                src = new MeshBuilder(false);
                src.Copy(this, Matrix4x4.Scale(new Vector3(1f, 1f, -1f)));
            }

            var mesh = new Mesh();
            if (src._p.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(src._p);
            mesh.SetNormals(src._n);
            mesh.SetColors(src._c);
            mesh.SetUVs(0, src._u);
            int[] indices = new int[src._p.Count];
            for (int i = 0; i < indices.Length; i++) indices[i] = i;
            mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }

    public static class Primitives
    {
        public static readonly RawMeshData Box = BuildBox(1f, 1f, 1f);
        public static readonly RawMeshData Quad = BuildQuad(1f, 1f);
        public static readonly RawMeshData Cylinder = BuildCylinder(1f, 1f, 1f, 10);
        public static readonly RawMeshData Cone = BuildCylinder(0.55f, 1f, 1f, 7);
        public static readonly RawMeshData Sphere = BuildSphere(1f, 18, 12);
        public static readonly RawMeshData TorusWheel = RotateY(BuildTorus(0.24f, 0.085f, 10, 24), Mathf.PI * 0.5f);

        private static readonly Dictionary<string, RawMeshData> _rbCache = new Dictionary<string, RawMeshData>();

        public static RawMeshData RoundedBox(float w, float h, float d, float r = 0.08f)
        {
            string key = $"{w:F3}_{h:F3}_{d:F3}_{r:F3}";
            if (_rbCache.TryGetValue(key, out var cached)) return cached;
            var res = BuildRoundedBox(w, h, d, r, 3);
            _rbCache[key] = res;
            return res;
        }

        public static RawMeshData BuildBox(float w, float h, float d)
        {
            float hx = w * 0.5f, hy = h * 0.5f, hz = d * 0.5f;
            var verts = new List<Vector3>(24);
            var norms = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            void Face(Vector3 n, Vector3 a, Vector3 b, Vector3 c, Vector3 e)
            {
                int o = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(e);
                norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
                uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 1);
                tris.Add(o); tris.Add(o + 3); tris.Add(o + 2);
            }

            // Standard Unity CW winding when viewed from outside
            Face(Vector3.forward, new Vector3(hx, -hy, hz), new Vector3(-hx, -hy, hz), new Vector3(-hx, hy, hz), new Vector3(hx, hy, hz));
            Face(Vector3.back,    new Vector3(-hx, -hy, -hz), new Vector3(hx, -hy, -hz), new Vector3(hx, hy, -hz), new Vector3(-hx, hy, -hz));
            Face(Vector3.right,   new Vector3(hx, -hy, -hz), new Vector3(hx, -hy, hz), new Vector3(hx, hy, hz), new Vector3(hx, hy, -hz));
            Face(Vector3.left,    new Vector3(-hx, -hy, hz), new Vector3(-hx, -hy, -hz), new Vector3(-hx, hy, -hz), new Vector3(-hx, hy, hz));
            Face(Vector3.up,      new Vector3(-hx, hy, -hz), new Vector3(hx, hy, -hz), new Vector3(hx, hy, hz), new Vector3(-hx, hy, hz));
            Face(Vector3.down,    new Vector3(-hx, -hy, hz), new Vector3(hx, -hy, hz), new Vector3(hx, -hy, -hz), new Vector3(-hx, -hy, -hz));

            return new RawMeshData { Verts = verts.ToArray(), Norms = norms.ToArray(), Uvs = uvs.ToArray(), Tris = tris.ToArray() };
        }

        /// <summary>
        /// Quad on XY plane facing -Z (when viewed from -Z looking toward +Z, -X is left UV=0, +X is right UV=1).
        /// For Three.js local models that get Z-mirrored, we also provide QuadPosZ facing +Z.
        /// </summary>
        public static RawMeshData BuildQuad(float w, float h)
        {
            float hx = w * 0.5f, hy = h * 0.5f;
            return new RawMeshData
            {
                Verts = new[]
                {
                    new Vector3(-hx, -hy, 0f),
                    new Vector3( hx, -hy, 0f),
                    new Vector3( hx,  hy, 0f),
                    new Vector3(-hx,  hy, 0f)
                },
                Norms = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back },
                Uvs = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) },
                Tris = new[] { 0, 2, 1, 0, 3, 2 }
            };
        }

        public static RawMeshData BuildCylinder(float rTop, float rBot, float height, int segs, bool openEnded = false)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float hh = height * 0.5f;
            float slope = (rBot - rTop) / height;

            for (int y = 0; y <= 1; y++)
            {
                float vy = y == 0 ? -hh : hh;
                float r = y == 0 ? rBot : rTop;
                for (int i = 0; i <= segs; i++)
                {
                    float u = (float)i / segs;
                    float a = u * Mathf.PI * 2f;
                    float sa = Mathf.Sin(a), ca = Mathf.Cos(a);
                    verts.Add(new Vector3(r * sa, vy, r * ca));
                    norms.Add(new Vector3(sa, slope, ca).normalized);
                    uvs.Add(new Vector2(u, y));
                }
            }
            int stride = segs + 1;
            for (int i = 0; i < segs; i++)
            {
                int a = i, b = i + 1, c = stride + i, d = stride + i + 1;
                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }

            if (!openEnded)
            {
                // Top cap
                int tc = verts.Count;
                verts.Add(new Vector3(0, hh, 0)); norms.Add(Vector3.up); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= segs; i++)
                {
                    float a = (float)i / segs * Mathf.PI * 2f;
                    verts.Add(new Vector3(rTop * Mathf.Sin(a), hh, rTop * Mathf.Cos(a)));
                    norms.Add(Vector3.up);
                    uvs.Add(new Vector2(0.5f + 0.5f * Mathf.Sin(a), 0.5f + 0.5f * Mathf.Cos(a)));
                }
                for (int i = 0; i < segs; i++) { tris.Add(tc); tris.Add(tc + 2 + i); tris.Add(tc + 1 + i); }

                // Bottom cap
                int bc = verts.Count;
                verts.Add(new Vector3(0, -hh, 0)); norms.Add(Vector3.down); uvs.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= segs; i++)
                {
                    float a = (float)i / segs * Mathf.PI * 2f;
                    verts.Add(new Vector3(rBot * Mathf.Sin(a), -hh, rBot * Mathf.Cos(a)));
                    norms.Add(Vector3.down);
                    uvs.Add(new Vector2(0.5f + 0.5f * Mathf.Sin(a), 0.5f + 0.5f * Mathf.Cos(a)));
                }
                for (int i = 0; i < segs; i++) { tris.Add(bc); tris.Add(bc + 1 + i); tris.Add(bc + 2 + i); }
            }

            return new RawMeshData { Verts = verts.ToArray(), Norms = norms.ToArray(), Uvs = uvs.ToArray(), Tris = tris.ToArray() };
        }

        public static RawMeshData BuildSphere(float radius, int wSegs, int hSegs, float phiStart = 0f, float phiLen = Mathf.PI * 2f, float thetaStart = 0f, float thetaLen = Mathf.PI)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int iy = 0; iy <= hSegs; iy++)
            {
                float v = (float)iy / hSegs;
                float theta = thetaStart + v * thetaLen;
                float st = Mathf.Sin(theta), ct = Mathf.Cos(theta);
                for (int ix = 0; ix <= wSegs; ix++)
                {
                    float u = (float)ix / wSegs;
                    float phi = phiStart + u * phiLen;
                    // Match Three.js SphereGeometry orientation: x = -cos(phi)*sin(theta), y = cos(theta), z = sin(phi)*sin(theta)
                    Vector3 n = new Vector3(-Mathf.Cos(phi) * st, ct, Mathf.Sin(phi) * st);
                    verts.Add(n * radius);
                    norms.Add(n.normalized);
                    uvs.Add(new Vector2(u, 1f - v));
                }
            }
            int stride = wSegs + 1;
            for (int iy = 0; iy < hSegs; iy++)
            {
                for (int ix = 0; ix < wSegs; ix++)
                {
                    int a = iy * stride + ix;
                    int b = a + 1;
                    int c = (iy + 1) * stride + ix;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            return new RawMeshData { Verts = verts.ToArray(), Norms = norms.ToArray(), Uvs = uvs.ToArray(), Tris = tris.ToArray() };
        }

        public static RawMeshData BuildTorus(float radius, float tube, int radialSegs, int tubularSegs, float arc = Mathf.PI * 2f)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int j = 0; j <= radialSegs; j++)
            {
                float v = (float)j / radialSegs * Mathf.PI * 2f;
                float cv = Mathf.Cos(v), sv = Mathf.Sin(v);
                for (int i = 0; i <= tubularSegs; i++)
                {
                    float u = (float)i / tubularSegs * arc;
                    float cu = Mathf.Cos(u), su = Mathf.Sin(u);
                    float x = (radius + tube * cv) * cu;
                    float y = (radius + tube * cv) * su;
                    float z = tube * sv;
                    Vector3 center = new Vector3(radius * cu, radius * su, 0f);
                    Vector3 p = new Vector3(x, y, z);
                    verts.Add(p);
                    norms.Add((p - center).normalized);
                    uvs.Add(new Vector2((float)i / tubularSegs, (float)j / radialSegs));
                }
            }
            int stride = tubularSegs + 1;
            for (int j = 0; j < radialSegs; j++)
            {
                for (int i = 0; i < tubularSegs; i++)
                {
                    int a = j * stride + i;
                    int b = (j + 1) * stride + i;
                    int c = (j + 1) * stride + i + 1;
                    int d = j * stride + i + 1;
                    tris.Add(a); tris.Add(d); tris.Add(b);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            return new RawMeshData { Verts = verts.ToArray(), Norms = norms.ToArray(), Uvs = uvs.ToArray(), Tris = tris.ToArray() };
        }

        public static RawMeshData RotateY(RawMeshData src, float rad)
        {
            Quaternion q = Quaternion.AngleAxis(rad * Mathf.Rad2Deg, Vector3.up);
            var v = new Vector3[src.Verts.Length];
            var n = new Vector3[src.Norms.Length];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = q * src.Verts[i];
                n[i] = q * src.Norms[i];
            }
            return new RawMeshData { Verts = v, Norms = n, Uvs = src.Uvs, Tris = src.Tris };
        }

        public static RawMeshData Capsule(float radius, float length, int capSegs, int radSegs)
        {
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            float hh = length * 0.5f;
            int totalRings = capSegs * 2 + 2;

            for (int iy = 0; iy <= totalRings; iy++)
            {
                float yOff, theta;
                if (iy <= capSegs)
                {
                    yOff = hh;
                    theta = (float)iy / capSegs * (Mathf.PI * 0.5f);
                }
                else
                {
                    yOff = -hh;
                    theta = Mathf.PI * 0.5f + (float)(iy - capSegs - 1) / capSegs * (Mathf.PI * 0.5f);
                }
                float st = Mathf.Sin(theta), ct = Mathf.Cos(theta);
                for (int ix = 0; ix <= radSegs; ix++)
                {
                    float u = (float)ix / radSegs;
                    float phi = u * Mathf.PI * 2f;
                    Vector3 n = new Vector3(Mathf.Sin(phi) * st, ct, Mathf.Cos(phi) * st);
                    verts.Add(new Vector3(n.x * radius, yOff + n.y * radius, n.z * radius));
                    norms.Add(n.normalized);
                    uvs.Add(new Vector2(u, (float)iy / totalRings));
                }
            }
            int stride = radSegs + 1;
            for (int iy = 0; iy < totalRings; iy++)
            {
                for (int ix = 0; ix < radSegs; ix++)
                {
                    int a = iy * stride + ix;
                    int b = a + 1;
                    int c = (iy + 1) * stride + ix;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            return new RawMeshData { Verts = verts.ToArray(), Norms = norms.ToArray(), Uvs = uvs.ToArray(), Tris = tris.ToArray() };
        }

        private static RawMeshData BuildRoundedBox(float w, float h, float d, float radius, int segs)
        {
            float r = Mathf.Min(radius, Mathf.Min(w, Mathf.Min(h, d)) * 0.49f);
            float ix = Mathf.Max(0.0001f, w * 0.5f - r);
            float iy = Mathf.Max(0.0001f, h * 0.5f - r);
            float iz = Mathf.Max(0.0001f, d * 0.5f - r);

            // Build subdivided unit cube and project each corner smoothly onto rounded box surface
            int n = Mathf.Max(2, segs * 2);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddFace(Vector3 origin, Vector3 right, Vector3 up)
            {
                int baseIdx = verts.Count;
                for (int y = 0; y <= n; y++)
                {
                    float fy = (float)y / n;
                    for (int x = 0; x <= n; x++)
                    {
                        float fx = (float)x / n;
                        Vector3 p = origin + right * (fx * 2f - 1f) + up * (fy * 2f - 1f);
                        // Map cube point onto rounded box
                        Vector3 inner = new Vector3(
                            Mathf.Clamp(p.x * (ix + r), -ix, ix),
                            Mathf.Clamp(p.y * (iy + r), -iy, iy),
                            Mathf.Clamp(p.z * (iz + r), -iz, iz)
                        );
                        Vector3 raw = new Vector3(p.x * (ix + r), p.y * (iy + r), p.z * (iz + r));
                        Vector3 delta = raw - inner;
                        Vector3 norm = delta.sqrMagnitude > 1e-8f ? delta.normalized : Vector3.Cross(up, right).normalized;
                        verts.Add(inner + norm * r);
                        norms.Add(norm);
                        uvs.Add(new Vector2(fx, fy));
                    }
                }
                int stride = n + 1;
                for (int y = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        int a = baseIdx + y * stride + x;
                        int b = a + 1;
                        int c = a + stride;
                        int e = c + 1;
                        tris.Add(a); tris.Add(c); tris.Add(b);
                        tris.Add(b); tris.Add(c); tris.Add(e);
                    }
                }
            }

            AddFace(Vector3.forward, Vector3.left,    Vector3.up);
            AddFace(Vector3.back,    Vector3.right,   Vector3.up);
            AddFace(Vector3.right,   Vector3.forward, Vector3.up);
            AddFace(Vector3.left,    Vector3.back,    Vector3.up);
            AddFace(Vector3.up,      Vector3.right,   Vector3.forward);
            AddFace(Vector3.down,    Vector3.right,   Vector3.back);

            return new RawMeshData { Verts = verts.ToArray(), Norms = norms.ToArray(), Uvs = uvs.ToArray(), Tris = tris.ToArray() };
        }

        /// <summary>
        /// Exact equivalent of Three.js extr(pts, w, bev):
        /// Extrudes a 2D polygon in (x,y) along Z, centers, and rotates Y by +90 deg so the profile lies in the YZ plane
        /// (with Three.js profile X mapping to -Z, Y mapping to +Y, and extrusion width along X).
        /// </summary>
        public static RawMeshData Extrude(Vector2[] pts, float width, float bev = 0.09f)
        {
            int n = pts.Length;
            float halfW = width * 0.5f;
            float b = Mathf.Min(bev, halfW * 0.45f);
            float innerW = halfW - b;

            // Ensure CCW winding for ear clipping
            float area = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = pts[i], p1 = pts[(i + 1) % n];
                area += (p0.x * p1.y - p1.x * p0.y);
            }
            Vector2[] poly = new Vector2[n];
            if (area < 0f)
                for (int i = 0; i < n; i++) poly[i] = pts[n - 1 - i];
            else
                Array.Copy(pts, poly, n);

            // Compute centroid and slightly inset rings for smooth 2-step chamfer/bevel
            Vector2 ctr = Vector2.zero;
            for (int i = 0; i < n; i++) ctr += poly[i];
            ctr /= n;

            // Compute outward edge normals for bevel expansion/contraction
            Vector2[] vNorm = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = poly[(i - 1 + n) % n];
                Vector2 curr = poly[i];
                Vector2 next = poly[(i + 1) % n];
                Vector2 e0 = (curr - prev).normalized;
                Vector2 e1 = (next - curr).normalized;
                Vector2 n0 = new Vector2(e0.y, -e0.x);
                Vector2 n1 = new Vector2(e1.y, -e1.x);
                Vector2 avg = n0 + n1;
                vNorm[i] = avg.sqrMagnitude > 1e-5f ? avg.normalized : n0;
            }

            // Build 4 rings across width: [-halfW (inset b), -innerW (full), +innerW (full), +halfW (inset b)]
            // Using Three.js rotateY(+PI/2): (x, y, z) -> (z, y, -x)
            Vector3 Map(Vector2 p2, float zExtrude) => new Vector3(zExtrude, p2.y, -p2.x);

            Vector2[] outerRing = poly;
            Vector2[] bevelRing = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 shifted = poly[i] - vNorm[i] * (b * 0.65f);
                // Keep from collapsing past centroid
                if (Vector2.Dot(shifted - ctr, poly[i] - ctr) < 0f) shifted = Vector2.Lerp(poly[i], ctr, 0.25f);
                bevelRing[i] = shifted;
            }

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            void AddQuad(Vector3 a, Vector3 b0, Vector3 c, Vector3 d)
            {
                Vector3 nm = Vector3.Cross(c - a, b0 - a).normalized;
                int o = verts.Count;
                verts.Add(a); verts.Add(b0); verts.Add(c); verts.Add(d);
                norms.Add(nm); norms.Add(nm); norms.Add(nm); norms.Add(nm);
                uvs.Add(Vector2.zero); uvs.Add(Vector2.right); uvs.Add(Vector2.one); uvs.Add(Vector2.up);
                tris.Add(o); tris.Add(o + 2); tris.Add(o + 1);
                tris.Add(o); tris.Add(o + 3); tris.Add(o + 2);
            }

            // Side bands
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                // Left bevel (-halfW -> -innerW)
                AddQuad(Map(bevelRing[i], -halfW), Map(outerRing[i], -innerW), Map(outerRing[j], -innerW), Map(bevelRing[j], -halfW));
                // Center body (-innerW -> +innerW)
                AddQuad(Map(outerRing[i], -innerW), Map(outerRing[i], innerW), Map(outerRing[j], innerW), Map(outerRing[j], -innerW));
                // Right bevel (+innerW -> +halfW)
                AddQuad(Map(outerRing[i], innerW), Map(bevelRing[i], halfW), Map(bevelRing[j], halfW), Map(outerRing[j], innerW));
            }

            // Triangulate 2D caps via Ear Clipping
            List<int> capTris = Triangulate2D(bevelRing);
            // Right cap (+halfW, normal +X)
            int rBase = verts.Count;
            for (int i = 0; i < n; i++) { verts.Add(Map(bevelRing[i], halfW)); norms.Add(Vector3.right); uvs.Add(bevelRing[i]); }
            for (int k = 0; k < capTris.Count; k += 3)
            {
                tris.Add(rBase + capTris[k]);
                tris.Add(rBase + capTris[k + 1]);
                tris.Add(rBase + capTris[k + 2]);
            }
            // Left cap (-halfW, normal -X)
            int lBase = verts.Count;
            for (int i = 0; i < n; i++) { verts.Add(Map(bevelRing[i], -halfW)); norms.Add(Vector3.left); uvs.Add(bevelRing[i]); }
            for (int k = 0; k < capTris.Count; k += 3)
            {
                tris.Add(lBase + capTris[k]);
                tris.Add(lBase + capTris[k + 2]);
                tris.Add(lBase + capTris[k + 1]);
            }

            return new RawMeshData { Verts = verts.ToArray(), Norms = norms.ToArray(), Uvs = uvs.ToArray(), Tris = tris.ToArray() };
        }

        private static List<int> Triangulate2D(Vector2[] poly)
        {
            var res = new List<int>();
            int n = poly.Length;
            if (n < 3) return res;
            var idx = new List<int>(n);
            for (int i = 0; i < n; i++) idx.Add(i);

            int guard = n * n * 2;
            while (idx.Count > 3 && guard-- > 0)
            {
                bool cut = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    int i0 = idx[(i - 1 + idx.Count) % idx.Count];
                    int i1 = idx[i];
                    int i2 = idx[(i + 1) % idx.Count];
                    Vector2 a = poly[i0], b = poly[i1], c = poly[i2];
                    if (Cross2(b - a, c - a) <= 1e-6f) continue;

                    bool anyInside = false;
                    for (int j = 0; j < idx.Count; j++)
                    {
                        int ij = idx[j];
                        if (ij == i0 || ij == i1 || ij == i2) continue;
                        if (PointInTri(poly[ij], a, b, c)) { anyInside = true; break; }
                    }
                    if (!anyInside)
                    {
                        res.Add(i0); res.Add(i1); res.Add(i2);
                        idx.RemoveAt(i);
                        cut = true;
                        break;
                    }
                }
                if (!cut) break;
            }
            if (idx.Count == 3)
            {
                res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]);
            }
            return res;
        }

        private static float Cross2(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;

        private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float c1 = Cross2(b - a, p - a);
            float c2 = Cross2(c - b, p - b);
            float c3 = Cross2(a - c, p - c);
            return c1 >= -1e-5f && c2 >= -1e-5f && c3 >= -1e-5f;
        }
    }
}
