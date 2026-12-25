using System.Collections.Generic;
using UnityEngine;

namespace Jhatpat
{
    /// <summary>
    /// Exact 1-to-1 cel-shaded comic poster stage and 6-crew portrait renderer.
    /// </summary>
    public class PosterStageController
    {
        public GameObject Root;
        public Camera PosterCam;
        private Transform _worldTilt;
        private GameObject[] _heroes;
        private GameObject _rival;
        private GameObject _auto;
        private GameObject _parcel;
        private readonly List<Transform> _dashes = new List<Transform>();
        private readonly List<Transform> _palms = new List<Transform>();
        private readonly List<(Transform t, Vector4 o)> _flyers = new List<(Transform, Vector4)>();
        private readonly List<Transform> _puffs = new List<Transform>();
        private float _pt;
        private JhatpatMaterials _mats;

        private static readonly Vector3 StageOrigin = new Vector3(0f, -600f, 0f);

        public void Init(JhatpatMaterials mats, VehicleMeshFactory factory, GameObject parcelSrc)
        {
            _mats = mats;
            Root = new GameObject("PosterStage");
            Root.transform.position = StageOrigin;

            // Poster camera (no URP post-processing so flat cel colors stay exact)
            var camGo = new GameObject("PosterCamera");
            camGo.transform.SetParent(Root.transform, false);
            PosterCam = camGo.AddComponent<Camera>();
            PosterCam.fieldOfView = 32f;
            PosterCam.nearClipPlane = 0.1f;
            PosterCam.farClipPlane = 200f;
            PosterCam.clearFlags = CameraClearFlags.Depth;
            PosterCam.depth = 1f;

            // Fullscreen sunburst + halftone background quad (drawn first via Background queue)
            var bgGo = new GameObject("PosterBg");
            bgGo.transform.SetParent(Root.transform, false);
            var bgMesh = new Mesh();
            bgMesh.vertices = new[] { new Vector3(-1, -1, 0), new Vector3(1, -1, 0), new Vector3(1, 1, 0), new Vector3(-1, 1, 0) };
            bgMesh.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            bgMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 10000f);
            bgGo.AddComponent<MeshFilter>().sharedMesh = bgMesh;
            bgGo.AddComponent<MeshRenderer>().sharedMaterial = mats.PosterBg;

            // Tilted comic panel world group
            var wGo = new GameObject("PosterWorld");
            wGo.transform.SetParent(Root.transform, false);
            _worldTilt = wGo.transform;

            Material FlatMat(string hex)
            {
                var m = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                m.SetColor("_BaseColor", JhatpatMath.HexSrgb(hex));
                return m;
            }

            // Note: In Three.js poster, camera sits at +Z looking toward -Z; we mirror Z here so
            // camera sits at -Z looking toward +Z (or keep camera at +Z looking toward -Z with exact coordinates!).
            // Keeping camera at -Z looking toward +Z matches Unity's +Z forward actors cleanly:
            // Let's check: Three.js hero rotation.y = PI/2 + 0.62 faces LEFT-and-TOWARD camera (+Z in Three.js).
            // If we place PosterCam at (-0.3 - off, 1.45, -D) looking at (-off, 1.72, 0), camera looks toward +Z!
            // Then "behind hero" (skyline/palms/auto) is at +Z (z = +19, +7.5, +4.2), and hero is at z = -1!
            // Let's verify left/right: camera looking toward +Z has +X on the RIGHT and -X on the LEFT! Exact match!

            var roadGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(roadGo.GetComponent<Collider>());
            roadGo.name = "PosterRoad";
            roadGo.transform.SetParent(_worldTilt, false);
            roadGo.transform.localPosition = new Vector3(0f, -0.02f, -2.8f);
            roadGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            roadGo.transform.localScale = new Vector3(90f, 16f, 1f);
            roadGo.GetComponent<MeshRenderer>().sharedMaterial = FlatMat("#3a1a63");

            Material kerbMat = FlatMat("#fff0d8");
            foreach (float z in new[] { 5.3f, -4.1f })
            {
                var k = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(k.GetComponent<Collider>());
                k.transform.SetParent(_worldTilt, false);
                k.transform.localPosition = new Vector3(0f, 0.05f, z);
                k.transform.localScale = new Vector3(90f, 0.18f, 0.22f);
                k.GetComponent<MeshRenderer>().sharedMaterial = kerbMat;
            }

            Material dashMat = FlatMat("#ffdd1f");
            for (int i = 0; i < 14; i++)
            {
                var d = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.Destroy(d.GetComponent<Collider>());
                d.transform.SetParent(_worldTilt, false);
                d.transform.localPosition = new Vector3(i * 5f - 35f, 0.01f, 1.6f);
                d.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                d.transform.localScale = new Vector3(2.6f, 0.2f, 1f);
                d.GetComponent<MeshRenderer>().sharedMaterial = dashMat;
                _dashes.Add(d.transform);
            }

            // Skyline silhouette (flat red/pink buildings with yellow windows)
            var rng = new DeterministicRng(12);
            var city = new MeshBuilder();
            string[] cpal = { "#e8336d", "#d42463", "#f0527f" };
            for (int i = 0; i < 34; i++)
            {
                float h = 3f + rng.Next() * 9f;
                float bw = 2.2f + rng.Next();
                city.Add(Primitives.Box, RouteSystem.Local(-40f + i * 2.5f, h * 0.5f - 1f, 19f + rng.Next() * 5f, 0, 0, 0, bw, h, 2f), rng.Pick(cpal));
                for (int k = 0; k < 5; k++)
                    city.Add(Primitives.Box, RouteSystem.Local(-40.6f + i * 2.5f + (k % 2) * 1.1f, h * 0.25f + k * h * 0.12f, 16.9f, 0, 0, 0, 0.4f, 0.5f, 0.05f), "#ffc93a");
            }
            var cityGo = new GameObject("PosterCity");
            cityGo.transform.SetParent(_worldTilt, false);
            cityGo.AddComponent<MeshFilter>().sharedMesh = city.ToMesh(false);
            cityGo.AddComponent<MeshRenderer>().sharedMaterial = mats.GlowNoFog;

            // Cel-shaded scrolling palms
            for (int i = 0; i < 5; i++)
            {
                var src = new GameObject("PalmSrc");
                src.AddComponent<MeshFilter>().sharedMesh = factory.TreesPalm[i % 2].ToMesh(false);
                src.AddComponent<MeshRenderer>().sharedMaterial = mats.Solid;
                var t = factory.ConvertToToon(src, mats.Toon, 0);
                Object.Destroy(src);
                t.transform.SetParent(_worldTilt, false);
                t.transform.localPosition = new Vector3(i * 9f - 20f, 0f, 7.5f);
                t.transform.localScale = Vector3.one * 0.8f;
                _palms.Add(t.transform);
            }

            // 6 Heroes (toggled by selected brand)
            _heroes = new GameObject[6];
            for (int i = 0; i < 6; i++)
            {
                var h = factory.BuildHeroToon(i, true, mats.Toon, 0);
                h.transform.SetParent(_worldTilt, false);
                h.SetActive(false);
                _heroes[i] = h;
            }

            // Rival (Meera, crew 2)
            _rival = factory.BuildHeroToon(2, true, mats.Toon, 0);
            _rival.transform.SetParent(_worldTilt, false);
            _rival.transform.localPosition = new Vector3(6.2f, 0f, 3.2f);
            _rival.transform.localRotation = Quaternion.Euler(0f, -(Mathf.PI * 0.5f + 0.3f) * Mathf.Rad2Deg, 0f);

            // Auto-rickshaw
            var autoSrc = factory.BuildAuto("#ffdd1f", "#127a52");
            _auto = factory.ConvertToToon(autoSrc, mats.Toon, 0);
            Object.Destroy(autoSrc);
            _auto.transform.SetParent(_worldTilt, false);
            _auto.transform.localPosition = new Vector3(-5.4f, 0f, 3.6f);
            _auto.transform.localRotation = Quaternion.Euler(0f, -(Mathf.PI * 0.5f + 0.42f) * Mathf.Rad2Deg, 0f);

            // Floating comic parcel
            _parcel = factory.ConvertToToon(parcelSrc, mats.Toon, 0);
            _parcel.transform.SetParent(_worldTilt, false);
            _parcel.transform.localPosition = new Vector3(-3.1f, 3.6f, -0.2f);

            // Flying paper flyers
            for (int i = 0; i < 9; i++)
            {
                var fb = new MeshBuilder();
                fb.Add(Primitives.Box, Matrix4x4.identity, i % 3 != 0 ? "#fff6e2" : "#ff5a9c");
                var fSrc = new GameObject("FlySrc");
                fSrc.AddComponent<MeshFilter>().sharedMesh = fb.ToMesh(false);
                fSrc.AddComponent<MeshRenderer>().sharedMaterial = mats.Solid;
                var ft = factory.ConvertToToon(fSrc, mats.Toon, 0);
                Object.Destroy(fSrc);
                ft.transform.SetParent(_worldTilt, false);
                ft.transform.localScale = new Vector3(0.42f, 0.02f, 0.3f);
                _flyers.Add((ft.transform, new Vector4(Random.value * 14f - 7f, 1f + Random.value * 4f, -(Random.value * 3f - 2f), Random.value * 6f)));
            }

            // Comic exhaust puffs
            var pb = new MeshBuilder();
            pb.Add(Primitives.Sphere, Matrix4x4.identity, "#fff3df");
            var pSrc = new GameObject("PuffSrc");
            pSrc.AddComponent<MeshFilter>().sharedMesh = pb.ToMesh(false);
            pSrc.AddComponent<MeshRenderer>().sharedMaterial = mats.Actor;
            for (int i = 0; i < 12; i++)
            {
                var pt = factory.ConvertToToon(pSrc, mats.Toon, 0);
                pt.transform.SetParent(_worldTilt, false);
                _puffs.Add(pt.transform);
            }
            Object.Destroy(pSrc);

            UpdateCameraSize();
        }

        public void UpdateCameraSize()
        {
            if (PosterCam == null) return;
            float A = (float)Screen.width / Mathf.Max(1, Screen.height);
            bool vertical = A < 1f;
            PosterCam.fieldOfView = vertical ? 44f : 32f;
            float D = vertical ? 10.2f : 7.6f;
            float off = vertical ? -0.55f : 1.25f * Mathf.Min(A / 2.05f, 1.15f);
            PosterCam.transform.localPosition = new Vector3(-0.3f - off, vertical ? 3.3f : 1.45f, -D);
            PosterCam.transform.LookAt(StageOrigin + new Vector3(-off, vertical ? 3.35f : 1.72f, 0f));
            _mats.PosterBg.SetVector("_Center", new Vector4(vertical ? 0.5f : 0.68f, vertical ? 0.3f : 0.45f, 0f, 0f));
        }

        public void Tick(float dt, int brand)
        {
            _pt += dt;
            float t = _pt;
            UpdateCameraSize();

            for (int i = 0; i < _heroes.Length; i++)
                _heroes[i].SetActive(i == brand);

            var g = _heroes[brand].transform;
            g.localPosition = new Vector3(0.75f + Mathf.Sin(t * 1.3f) * 0.12f, Mathf.Abs(Mathf.Sin(t * 9f)) * 0.03f, -1f);
            // Facing left-forward in wheelie pitch (-X pitch raises front +Z nose!)
            float yawDeg = -(Mathf.PI * 0.5f + 0.62f) * Mathf.Rad2Deg;
            float pitchDeg = -(0.3f + Mathf.Sin(t * 2.1f) * 0.05f) * Mathf.Rad2Deg;
            float rollDeg = Mathf.Sin(t * 1.7f) * 0.04f * Mathf.Rad2Deg;
            g.localRotation = Quaternion.Euler(0f, yawDeg, 0f) * Quaternion.Euler(pitchDeg, 0f, rollDeg);
            g.localScale = Vector3.one * 1.32f;

            var rp = _rival.transform.localPosition;
            rp.y = Mathf.Abs(Mathf.Sin(t * 8f + 1f)) * 0.04f;
            _rival.transform.localPosition = rp;
            _rival.transform.localRotation = Quaternion.Euler(0f, -(Mathf.PI * 0.5f + 0.3f) * Mathf.Rad2Deg, Mathf.Sin(t * 2f) * 0.05f * Mathf.Rad2Deg);
            _rival.SetActive(brand != 2);

            _auto.transform.localPosition = new Vector3(-2.5f + Mathf.Sin(t * 0.8f) * 0.4f, Mathf.Abs(Mathf.Sin(t * 11f)) * 0.05f, 4.2f);
            _auto.transform.localRotation = Quaternion.Euler(0f, -(Mathf.PI * 0.5f + 0.42f) * Mathf.Rad2Deg, Mathf.Sin(t * 3f) * 0.04f * Mathf.Rad2Deg);

            _parcel.transform.localPosition = new Vector3(-1.75f, 3.05f + Mathf.Sin(t * 2f) * 0.15f, -0.2f);
            _parcel.transform.localScale = Vector3.one * 0.75f;
            _parcel.transform.localRotation = Quaternion.Euler((t * 0.7f + 0.4f) * Mathf.Rad2Deg, (t * 0.9f + 0.5f) * Mathf.Rad2Deg, 0f);

            for (int i = 0; i < _dashes.Count; i++)
            {
                var p = _dashes[i].localPosition;
                p.x = ((i * 5f + t * 13f) % 70f) - 35f;
                _dashes[i].localPosition = p;
            }
            for (int i = 0; i < _palms.Count; i++)
            {
                var p = _palms[i].localPosition;
                p.x = ((i * 9f + t * 4f + 13f) % 45f) - 22f;
                _palms[i].localPosition = p;
            }

            _worldTilt.localRotation = Quaternion.Euler(0f, 0f, -0.035f * Mathf.Rad2Deg);

            foreach (var (tr, o) in _flyers)
            {
                tr.localPosition = new Vector3(((o.x + t * 5f + 7f) % 16f) - 8f, o.y + Mathf.Sin(t * 2f + o.w) * 0.4f, o.z);
                tr.localRotation = Quaternion.Euler((t * 2f + o.w) * Mathf.Rad2Deg, t * 1.4f * Mathf.Rad2Deg, o.w * Mathf.Rad2Deg);
            }

            for (int i = 0; i < _puffs.Count; i++)
            {
                float u = (t * 0.9f + (float)i / _puffs.Count) % 1f;
                _puffs[i].localPosition = new Vector3(2.1f + u * 3.4f, 0.2f + u * 0.8f + Mathf.Sin(i * 4f) * 0.2f, -(0.3f + Mathf.Cos(i * 7f) * 0.7f));
                _puffs[i].localScale = Vector3.one * (0.12f + Mathf.Sin(u * Mathf.PI) * 0.42f);
            }
        }

        public Texture2D[] RenderCrewPortraits(VehicleMeshFactory factory)
        {
            const int W = 420, H = 200;
            var results = new Texture2D[6];
            bool wasPosterActive = Root != null && Root.activeSelf;
            if (Root != null) Root.SetActive(false);

            var stage = new GameObject("PortraitStage");
            stage.transform.position = new Vector3(0f, -1200f, 0f);

            var camGo = new GameObject("PortraitCam");
            camGo.transform.SetParent(stage.transform, false);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 24f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.aspect = (float)W / H;

            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.antiAliasing = 4;
            cam.targetTexture = rt;

            RenderTexture prev = RenderTexture.active;
            for (int i = 0; i < 6; i++)
            {
                var hero = factory.BuildHeroToon(i, false, _mats.ToonPortrait, 0);
                hero.transform.SetParent(stage.transform, false);
                cam.backgroundColor = JhatpatMath.HexSrgb(JhatpatConfig.Crews[i].PortraitBg);
                // Hero faces +Z in Unity, so portrait camera sits in front at +Z = +1.75 looking back at head
                cam.transform.localPosition = new Vector3(-0.55f + (i % 3) * 0.4f, 1.78f, 1.75f);
                cam.transform.LookAt(stage.transform.position + new Vector3(0f, 1.8f, -0.05f));

                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, W, H), 0, 0);
                tex.Apply();
                results[i] = tex;
                hero.SetActive(false);
                Object.DestroyImmediate(hero);
            }

            RenderTexture.active = prev;
            cam.targetTexture = null;
            rt.Release();
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(stage);
            if (Root != null) Root.SetActive(wasPosterActive);
            return results;
        }
    }
}
