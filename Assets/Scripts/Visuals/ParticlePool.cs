using UnityEngine;

namespace Jhatpat
{
    public class ParticlePool
    {
        private const int PN = 360;

        private struct Particle
        {
            public float l, m, sz;
            public Vector3 p, v;
            public Color c;
        }

        private readonly Particle[] _pv = new Particle[PN];
        private int _head;
        private readonly Mesh _mesh;
        private readonly Vector3[] _verts = new Vector3[PN * 4];
        private readonly Color[] _cols = new Color[PN * 4];
        private readonly Vector2[] _uvs = new Vector2[PN * 4];
        private readonly int[] _tris = new int[PN * 6];
        public readonly GameObject Root;

        public ParticlePool(Material mat, Transform parent)
        {
            Root = new GameObject("Particles");
            Root.transform.SetParent(parent, false);

            for (int i = 0; i < PN; i++)
            {
                int v = i * 4, t = i * 6;
                _uvs[v + 0] = new Vector2(0, 0);
                _uvs[v + 1] = new Vector2(1, 0);
                _uvs[v + 2] = new Vector2(1, 1);
                _uvs[v + 3] = new Vector2(0, 1);
                _tris[t + 0] = v + 0; _tris[t + 1] = v + 2; _tris[t + 2] = v + 1;
                _tris[t + 3] = v + 0; _tris[t + 4] = v + 3; _tris[t + 5] = v + 2;
            }

            _mesh = new Mesh();
            _mesh.MarkDynamic();
            _mesh.vertices = _verts;
            _mesh.colors = _cols;
            _mesh.uv = _uvs;
            _mesh.triangles = _tris;
            _mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);

            var mf = Root.AddComponent<MeshFilter>();
            mf.sharedMesh = _mesh;
            var mr = Root.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
        }

        public void Clear()
        {
            for (int i = 0; i < PN; i++) _pv[i].l = 0f;
        }

        public void Puff(Vector3 p, int n, string[] hexCols, float sp, float sz, float life, float up = 1f)
        {
            for (int i = 0; i < n; i++)
            {
                _head = (_head + 1) % PN;
                float a = Random.value * 6.283185f;
                float u = Random.value * 2f - 1f;
                float q = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                float k = sp * (0.3f + Random.value * 0.7f);
                string hex = hexCols[Random.Range(0, hexCols.Length)];
                _pv[_head] = new Particle
                {
                    p = p,
                    v = new Vector3(Mathf.Cos(a) * q * k, Mathf.Abs(u) * k * up, Mathf.Sin(a) * q * k),
                    l = life * (0.5f + Random.value * 0.5f),
                    m = life,
                    c = JhatpatMath.HexLinear(hex),
                    sz = sz * (0.5f + Random.value)
                };
            }
        }

        public void Tick(float dt, Camera cam)
        {
            Vector3 right = cam != null ? cam.transform.right : Vector3.right;
            Vector3 up = cam != null ? cam.transform.up : Vector3.up;

            for (int i = 0; i < PN; i++)
            {
                int v = i * 4;
                if (_pv[i].l > 0f)
                {
                    _pv[i].l -= dt;
                    float u = Mathf.Max(0f, _pv[i].l / _pv[i].m);
                    _pv[i].v.y -= 9f * dt;
                    _pv[i].p += _pv[i].v * dt;

                    float hs = _pv[i].sz * 0.45f;
                    Vector3 rx = right * hs;
                    Vector3 uy = up * hs;
                    Vector3 pos = _pv[i].p;
                    _verts[v + 0] = pos - rx - uy;
                    _verts[v + 1] = pos + rx - uy;
                    _verts[v + 2] = pos + rx + uy;
                    _verts[v + 3] = pos - rx + uy;

                    Color col = new Color(_pv[i].c.r * u * 1.4f, _pv[i].c.g * u * 1.4f, _pv[i].c.b * u * 1.4f, 1f);
                    _cols[v + 0] = col;
                    _cols[v + 1] = col;
                    _cols[v + 2] = col;
                    _cols[v + 3] = col;
                }
                else
                {
                    _verts[v + 0] = _verts[v + 1] = _verts[v + 2] = _verts[v + 3] = Vector3.zero;
                    _cols[v + 0] = _cols[v + 1] = _cols[v + 2] = _cols[v + 3] = Color.black;
                }
            }

            _mesh.vertices = _verts;
            _mesh.colors = _cols;
        }
    }
}
