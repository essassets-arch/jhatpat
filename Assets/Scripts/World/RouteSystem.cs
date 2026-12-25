using UnityEngine;

namespace Jhatpat
{
    public class RouteSystem
    {
        public readonly float[] X = new float[JhatpatConfig.N];
        public readonly float[] Z = new float[JhatpatConfig.N];
        public readonly float[] H = new float[JhatpatConfig.N];
        public readonly float[] Y = new float[JhatpatConfig.N];
        public readonly float[] K = new float[JhatpatConfig.N];

        public int ActiveRoute { get; private set; }

        public static float FlyAt(float s)
        {
            for (int i = 0; i < JhatpatConfig.Flyovers.Length; i++)
            {
                float a = JhatpatConfig.Flyovers[i].x;
                float b = JhatpatConfig.Flyovers[i].y;
                if (s > a && s < b)
                    return JhatpatMath.Smoothstep(a, a + 110f, s) * JhatpatMath.Smoothstep(b, b - 110f, s);
            }
            return 0f;
        }

        public void LayRoute(int routeIndex)
        {
            ActiveRoute = Mathf.Clamp(routeIndex, 0, JhatpatConfig.Routes.Length - 1);
            var segs = JhatpatConfig.Routes[ActiveRoute].Segments;

            int i = 0;
            float h = 0f;
            float s = JhatpatConfig.S0;
            float a = JhatpatConfig.S0;
            X[0] = 0f;
            Z[0] = 0f;

            for (int si = 0; si <= segs.Length; si++)
            {
                float len = si < segs.Length ? segs[si].x : 9999f;
                float turnDeg = si < segs.Length ? segs[si].y : 0f;

                for (; s < a + len && i < JhatpatConfig.N; s += JhatpatConfig.STEP, i++)
                {
                    float u = (s - a) / len;
                    float su = Mathf.Sin(Mathf.PI * u);
                    float k = turnDeg * Mathf.PI / 180f * 2f / len * (su * su);
                    h += k * JhatpatConfig.STEP;
                    K[i] = k;
                    H[i] = h;
                    Y[i] = FlyAt(s) * 6.5f;
                    if (i > 0)
                    {
                        // Unity left-handed (+Z forward, +X right): heading h turns clockwise from +Z toward +X
                        X[i] = X[i - 1] + Mathf.Sin(h) * JhatpatConfig.STEP;
                        Z[i] = Z[i - 1] + Mathf.Cos(h) * JhatpatConfig.STEP;
                    }
                }
                a += len;
            }
        }

        public float At(float[] arr, float s)
        {
            float f = Mathf.Clamp((s - JhatpatConfig.S0) / JhatpatConfig.STEP, 0f, JhatpatConfig.N - 1.001f);
            int i = (int)f;
            return arr[i] + (arr[i + 1] - arr[i]) * (f - i);
        }

        public float Heading(float s) => At(H, s);
        public float Elevation(float s) => At(Y, s);
        public float Curvature(float s) => At(K, s);

        public float Slope(float s) => Mathf.Atan2(At(Y, s + 1.2f) - At(Y, s - 1.2f), 2.4f);

        public Vector3 Pos(float s, float x, float y = 0f)
        {
            float h = At(H, s);
            return new Vector3(
                At(X, s) + Mathf.Cos(h) * x,
                At(Y, s) + y,
                At(Z, s) - Mathf.Sin(h) * x
            );
        }

        /// <summary>
        /// Matrix standing along road at (s, x, y) with road heading (+Z forward, +X right).
        /// ryRad rotates clockwise around Y (Unity positive Y Euler).
        /// </summary>
        public Matrix4x4 RoadMatrix(float s, float x, float y = 0f, float ryRad = 0f, Vector3? scale = null, bool ground = true)
        {
            Vector3 p = Pos(s, x, 0f);
            p.y = (ground ? 0f : At(Y, s)) + y;
            float degY = (At(H, s) + ryRad) * Mathf.Rad2Deg;
            return Matrix4x4.TRS(p, Quaternion.Euler(0f, degY, 0f), scale ?? Vector3.one);
        }

        public static Matrix4x4 Local(float x, float y, float z, float rxRad = 0f, float ryRad = 0f, float rzRad = 0f, float sx = 1f, float sy = -999f, float sz = -999f)
        {
            if (sy < -990f) sy = sx;
            if (sz < -990f) sz = sx;
            // Match Three.js Euler(rx, ry, rz, 'YXZ')
            Quaternion q = Quaternion.AngleAxis(ryRad * Mathf.Rad2Deg, Vector3.up)
                         * Quaternion.AngleAxis(rxRad * Mathf.Rad2Deg, Vector3.right)
                         * Quaternion.AngleAxis(rzRad * Mathf.Rad2Deg, Vector3.forward);
            return Matrix4x4.TRS(new Vector3(x, y, z), q, new Vector3(sx, sy, sz));
        }

        public bool NearCross(float s)
        {
            for (int i = 0; i < JhatpatConfig.Crossings.Length; i++)
                if (Mathf.Abs(s - JhatpatConfig.Crossings[i] - 15f) < 15f) return true;
            return false;
        }

        public float MaxK(float s, float w, float side)
        {
            float c = 0f;
            for (float d = -w; d <= w; d += 10f)
            {
                float v = At(K, s + d) * side;
                if (v > c) c = v;
            }
            return c;
        }
    }
}
