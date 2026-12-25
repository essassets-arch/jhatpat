using System.Collections.Generic;
using UnityEngine;

namespace Jhatpat
{
    public class MeshPartTag : MonoBehaviour
    {
        public Material OriginalMaterial;
        public bool IsSign;
        public bool IsGlow;
    }

    public class BikeRig
    {
        public GameObject Root;
        public GameObject BodyRoot;
        public GameObject ForkRoot;
        public GameObject RiderRoot;
        public readonly List<MeshRenderer> Renderers = new List<MeshRenderer>();
        public readonly List<Material> OriginalMaterials = new List<Material>();

        public void SwapMaterial(Material overrideMat)
        {
            for (int i = 0; i < Renderers.Count; i++)
            {
                if (Renderers[i] != null)
                    Renderers[i].sharedMaterial = overrideMat != null ? overrideMat : OriginalMaterials[i];
            }
        }
    }

    public class VehicleMeshFactory
    {
        private readonly JhatpatMaterials _mats;
        private readonly RawMeshData _scooterBody;
        private readonly RawMeshData _autoLow;
        private readonly RawMeshData _autoTop;
        private readonly RawMeshData _carBody;
        private readonly RawMeshData _carBodySuv;
        private readonly RawMeshData _carCabin;
        private readonly RawMeshData _carCabinSuv;
        private readonly RawMeshData _carRoof;
        private readonly RawMeshData _carRoofSuv;
        private readonly RawMeshData _truckCab;

        public MeshBuilder[] TreesPink;
        public MeshBuilder[] TreesGreen;
        public MeshBuilder[] TreesRed;
        public MeshBuilder[] TreesDark;
        public MeshBuilder[] TreesPalm;
        public MeshBuilder Hedge;
        public MeshBuilder[] People;
        public Mesh ShadowMesh;

        public VehicleMeshFactory(JhatpatMaterials mats)
        {
            _mats = mats;
            _scooterBody = Primitives.Extrude(new[] {
                new Vector2(-0.78f,0.42f), new Vector2(-0.86f,0.72f), new Vector2(-0.7f,0.86f), new Vector2(-0.1f,0.8f),
                new Vector2(0.12f,0.5f), new Vector2(0.42f,0.44f), new Vector2(0.5f,0.5f), new Vector2(0.62f,1f),
                new Vector2(0.7f,1.02f), new Vector2(0.74f,0.5f), new Vector2(0.55f,0.34f), new Vector2(-0.4f,0.32f)
            }, 0.36f, 0.07f);

            _autoLow = Primitives.Extrude(new[] {
                new Vector2(-1.3f,0.34f), new Vector2(-1.34f,1.1f), new Vector2(0.5f,1.02f),
                new Vector2(1.0f,0.98f), new Vector2(1.22f,0.6f), new Vector2(1.2f,0.34f)
            }, 1.42f, 0.1f);
            _autoTop = Primitives.Extrude(new[] {
                new Vector2(-1.3f,1.78f), new Vector2(-1.2f,1.98f), new Vector2(0.55f,1.98f), new Vector2(0.8f,1.76f)
            }, 1.5f, 0.09f);

            _carBody = BuildCarBody(0f);
            _carBodySuv = BuildCarBody(0.12f);
            _carCabin = BuildCarCabin(0f);
            _carCabinSuv = BuildCarCabin(0.12f);
            _carRoof = BuildCarRoof(0f);
            _carRoofSuv = BuildCarRoof(0.12f);

            _truckCab = Primitives.Extrude(new[] {
                new Vector2(1.35f,0.62f), new Vector2(1.35f,2.5f), new Vector2(2.7f,2.45f),
                new Vector2(2.95f,1.55f), new Vector2(3f,0.62f)
            }, 2.2f, 0.12f);

            BuildFoliageAndPeople();
            ShadowMesh = BuildHorizontalQuadMesh(1f, 1f);
        }

        private static RawMeshData BuildCarBody(float h) => Primitives.Extrude(new[] {
            new Vector2(-2f,0.36f), new Vector2(-2.05f,0.86f+h), new Vector2(-1.6f,0.98f+h),
            new Vector2(1.2f,0.95f+h), new Vector2(1.95f,0.8f+h), new Vector2(2.02f,0.42f)
        }, 1.76f, 0.12f);

        private static RawMeshData BuildCarCabin(float h) => Primitives.Extrude(new[] {
            new Vector2(-1.75f,0.95f+h), new Vector2(-1.35f,1.5f+h), new Vector2(0.35f,1.5f+h), new Vector2(1.12f,0.95f+h)
        }, 1.5f, 0.1f);

        private static RawMeshData BuildCarRoof(float h) => Primitives.Extrude(new[] {
            new Vector2(-1.28f,1.48f+h), new Vector2(-1.2f,1.58f+h), new Vector2(0.22f,1.58f+h), new Vector2(0.36f,1.48f+h)
        }, 1.52f, 0.05f);

        private static Matrix4x4 L(float x, float y, float z, float rx = 0, float ry = 0, float rz = 0, float sx = 1, float sy = -999, float sz = -999)
            => RouteSystem.Local(x, y, z, rx, ry, rz, sx, sy, sz);

        private static void AddWheel(MeshBuilder g, float x, float z, float r, float w, string rimC = "#b9a3c4")
        {
            g.Add(Primitives.Cylinder, L(x, r, z, 0, 0, Mathf.PI * 0.5f, r, w, r), "#15121c");
            g.Add(Primitives.Cylinder, L(x, r, z, 0, 0, Mathf.PI * 0.5f, r * 0.6f, w + 0.02f, r * 0.6f), rimC);
        }

        private static void AddLamps(MeshBuilder l, float w, float z0, float z1, float y)
        {
            foreach (float x in new[] { -1f, 1f })
            {
                l.Add(Primitives.RoundedBox(0.34f, 0.16f, 0.08f, 0.03f), L(x * (w * 0.5f - 0.3f), y, z0), "#fff4d6");
                l.Add(Primitives.RoundedBox(0.32f, 0.14f, 0.08f, 0.03f), L(x * (w * 0.5f - 0.28f), y + 0.06f, z1), "#ff2a3c");
            }
        }

        private GameObject AttachActor(string name, MeshBuilder a, MeshBuilder l, MeshBuilder s, bool mirrorZ = true, List<MeshRenderer> collectR = null, List<Material> collectM = null)
        {
            var go = new GameObject(name);
            void AddPart(string partName, MeshBuilder gb, Material mat, bool isSign, bool isGlow)
            {
                if (gb == null || gb.VertexCount == 0) return;
                var child = new GameObject(partName);
                child.transform.SetParent(go.transform, false);
                var mf = child.AddComponent<MeshFilter>();
                mf.sharedMesh = gb.ToMesh(mirrorZ);
                var mr = child.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                var tag = child.AddComponent<MeshPartTag>();
                tag.OriginalMaterial = mat;
                tag.IsSign = isSign;
                tag.IsGlow = isGlow;
                collectR?.Add(mr);
                collectM?.Add(mat);
            }
            AddPart("Actor", a, _mats.Actor, false, false);
            AddPart("Glow",  l, _mats.Glow,  false, true);
            AddPart("Sign",  s, _mats.Sign,  true,  false);
            return go;
        }

        public GameObject BuildScooter(string col, string second, out GameObject forkOut, List<MeshRenderer> cr = null, List<Material> cm = null)
        {
            var a = new MeshBuilder();
            var l = new MeshBuilder();
            var s = new MeshBuilder();
            var fa = new MeshBuilder();
            var fl = new MeshBuilder();
            const float fz = 0.62f;

            fa.Add(Primitives.TorusWheel, L(0, 0.31f, -0.72f + fz), "#17141f");
            a.Add(Primitives.TorusWheel, L(0, 0.31f, 0.6f), "#17141f");
            fa.Add(Primitives.Cylinder, L(0, 0.31f, -0.72f + fz, 0, 0, Mathf.PI * 0.5f, 0.16f, 0.1f, 0.16f), "#a99bbd");
            a.Add(Primitives.Cylinder, L(0, 0.31f, 0.6f, 0, 0, Mathf.PI * 0.5f, 0.16f, 0.1f, 0.16f), "#a99bbd");

            a.Add(_scooterBody, Matrix4x4.identity, col);
            a.Add(Primitives.Sphere, L(0, 0.66f, 0.5f, 0, 0, 0, 0.27f, 0.25f, 0.47f), col);
            a.Add(Primitives.RoundedBox(0.3f, 0.12f, 0.95f, 0.05f), L(0, 0.93f, 0.32f), "#1a1722");
            fa.Add(Primitives.RoundedBox(0.24f, 0.1f, 0.5f, 0.04f), L(0, 0.6f, -0.74f + fz), col);

            a.Add(Primitives.RoundedBox(0.34f, 0.5f, 0.13f, 0.06f), L(0, 0.78f, -0.6f, 0.16f), second);
            fa.Add(Primitives.Sphere, L(0, 1.08f, -0.62f + fz, 0, 0, 0, 0.17f, 0.15f, 0.16f), col);
            fl.Add(Primitives.Sphere, L(0, 1.08f, -0.72f + fz, 0, 0, 0, 0.1f), "#fff6dd");

            fa.AddLimb(new Vector3(-0.36f, 1.12f, -0.5f + fz), new Vector3(0.36f, 1.12f, -0.5f + fz), 0.028f, "#17141f");
            foreach (float x in new[] { -1f, 1f })
            {
                fa.AddLimb(new Vector3(x * 0.3f, 1.14f, -0.52f + fz), new Vector3(x * 0.42f, 1.36f, -0.56f + fz), 0.014f, "#17141f");
                fa.Add(Primitives.Sphere, L(x * 0.46f, 1.4f, -0.56f + fz, 0, 0, 0, 0.115f, 0.085f, 0.03f), "#9cc4e8");
            }

            l.Add(Primitives.RoundedBox(0.28f, 0.08f, 0.05f, 0.02f), L(0, 0.78f, 0.93f), "#ff2438");
            l.Add(Primitives.RoundedBox(0.34f, 0.05f, 0.05f, 0.02f), L(0, 0.69f, 0.93f), "#ff8a2a");
            foreach (float x in new[] { -0.2f, 0.2f })
                l.Add(Primitives.Sphere, L(x, 0.72f, 0.9f, 0, 0, 0, 0.045f), "#ffb03a");

            a.Add(Primitives.Box, L(0, 0.5f, 0.9f, 0, 0, 0, 0.04f, 0.2f, 0.04f), "#17141f");
            s.Add(Primitives.Quad, L(0, 0.5f, 0.95f, 0, 0, 0, 0.3f, 0.17f, 1f), "#ffffff", JhatpatConfig.AtlasCells["plate"]);
            a.AddLimb(new Vector3(0.2f, 0.32f, 0.3f), new Vector3(0.22f, 0.38f, 0.8f), 0.05f, "#8d86a0");

            var g = AttachActor("Scooter", a, l, s, true, cr, cm);
            var f = AttachActor("Fork", fa, fl, null, true, cr, cm);
            f.transform.SetParent(g.transform, false);
            f.transform.localPosition = new Vector3(0f, 0f, fz); // mirrored from -fz
            forkOut = f;
            return g;
        }

        public GameObject BuildRider(string col, string darkHel, int brandIdx, bool withBox = true, bool bareHead = false, List<MeshRenderer> cr = null, List<Material> cm = null)
        {
            var a = new MeshBuilder();
            var s = new MeshBuilder();

            foreach (float x in new[] { -1f, 1f })
            {
                a.AddLimb(new Vector3(x * 0.13f, 1.02f, 0.22f), new Vector3(x * 0.22f, 0.92f, -0.24f), 0.1f, "#1f2447");
                a.AddLimb(new Vector3(x * 0.22f, 0.92f, -0.24f), new Vector3(x * 0.17f, 0.5f, -0.2f), 0.08f, "#1f2447");
                a.Add(Primitives.RoundedBox(0.13f, 0.12f, 0.28f, 0.05f), L(x * 0.17f, 0.45f, -0.26f), "#14121c");
                a.AddLimb(new Vector3(x * 0.25f, 1.5f, 0.12f), new Vector3(x * 0.38f, 1.24f, -0.08f), 0.075f, col);
                a.AddLimb(new Vector3(x * 0.38f, 1.24f, -0.08f), new Vector3(x * 0.33f, 1.14f, -0.46f), 0.06f, withBox ? "#23203a" : "#8a5a40");
                a.Add(Primitives.Sphere, L(x * 0.33f, 1.14f, -0.48f, 0, 0, 0, 0.07f), "#17141f");
            }
            a.Add(Primitives.RoundedBox(0.46f, 0.62f, 0.32f, 0.13f), L(0, 1.3f, 0.14f, 0.12f), col);
            a.Add(Primitives.Cylinder, L(0, 1.62f, 0.04f, 0, 0, 0, 0.08f, 0.2f, 0.08f), "#8a5a40");

            if (!bareHead)
            {
                a.Add(Primitives.Sphere, L(0, 1.72f, 0.04f, 0, 0, 0, 0.13f), "#8a5a40");
                a.Add(Primitives.Sphere, L(0, 1.82f, 0.03f, 0, 0, 0, 0.2f, 0.2f, 0.225f), string.IsNullOrEmpty(darkHel) ? col : darkHel);
                foreach (float x in new[] { -0.075f, 0f, 0.075f })
                {
                    bool side = Mathf.Abs(x) > 0.001f;
                    a.Add(Primitives.TorusWheel, L(x, 1.82f, 0.03f, 0, 0, 0, side ? 0.12f : 0.16f, side ? 0.625f : 0.66f, side ? 0.7f : 0.745f), "#16131f");
                }
                a.Add(Primitives.RoundedBox(0.3f, 0.12f, 0.1f, 0.04f), L(0, 1.8f, -0.17f), "#141a30");
            }

            if (withBox)
            {
                a.Add(Primitives.RoundedBox(0.6f, 0.5f, 0.44f, 0.05f), L(0, 1.33f, 0.54f), col);
                a.Add(Primitives.RoundedBox(0.64f, 0.09f, 0.48f, 0.04f), L(0, 1.56f, 0.54f), col);
                a.Add(Primitives.Box, L(0, 1.5f, 0.54f, 0, 0, 0, 0.615f, 0.02f, 0.455f), "#16131f");
                foreach (float x in new[] { -0.22f, 0.22f })
                    a.Add(Primitives.Box, L(x, 1.5f, 0.766f, 0, 0, 0, 0.035f, 0.12f, 0.02f), "#16131f");
                s.Add(Primitives.Quad, L(0, 1.31f, 0.763f, 0, 0, 0, 0.56f, 0.2f, 1f), "#ffffff", JhatpatConfig.AtlasCells["brand" + brandIdx]);
            }

            return AttachActor("Rider", a, null, withBox ? s : null, true, cr, cm);
        }

        public BikeRig BuildBike(string name, string col, string second, string rc, int brandIdx, bool withBox = true, string helCol = null)
        {
            var rig = new BikeRig();
            rig.Root = new GameObject(name);
            rig.BodyRoot = BuildScooter(col, second, out rig.ForkRoot, rig.Renderers, rig.OriginalMaterials);
            rig.RiderRoot = BuildRider(rc, helCol, brandIdx, withBox, false, rig.Renderers, rig.OriginalMaterials);
            rig.BodyRoot.transform.SetParent(rig.Root.transform, false);
            rig.RiderRoot.transform.SetParent(rig.Root.transform, false);
            return rig;
        }

        public GameObject BuildAuto(string top, string low)
        {
            var a = new MeshBuilder();
            var l = new MeshBuilder();
            const string g = "#17141f";

            a.Add(_autoLow, Matrix4x4.identity, low);
            a.Add(_autoTop, Matrix4x4.identity, top);
            a.Add(Primitives.Box, L(0, 1.42f, 1.22f, 0, 0, 0, 1.36f, 0.76f, 0.1f), top);
            a.Add(Primitives.Box, L(0, 1.52f, 1.28f, 0, 0, 0, 0.95f, 0.36f, 0.03f), "#1b1733");
            foreach (float x in new[] { -0.67f, 0.67f })
            {
                a.Add(Primitives.Box, L(x, 1.4f, -0.72f, -0.2f, 0, 0, 0.07f, 0.8f, 0.07f), g);
                a.Add(Primitives.Box, L(x, 1.4f,  0.2f,  0f,    0, 0, 0.07f, 0.8f, 0.07f), g);
                a.Add(Primitives.Box, L(x, 1.42f, 0.95f, 0, 0, 0, 0.06f, 0.76f, 0.6f), top);
            }
            a.Add(Primitives.Box, L(0, 1.45f, -0.86f, -0.22f, 0, 0, 1.24f, 0.66f, 0.03f), "#51709c");
            a.Add(Primitives.RoundedBox(1.1f, 0.5f, 0.4f, 0.08f), L(0, 1.1f, 0.85f), "#2b2036");
            AddWheel(a, -0.6f, 0.75f, 0.29f, 0.16f);
            AddWheel(a,  0.6f, 0.75f, 0.29f, 0.16f);
            AddWheel(a,  0f,  -0.95f, 0.27f, 0.14f);
            a.Add(Primitives.RoundedBox(0.36f, 0.24f, 0.6f, 0.1f), L(0, 0.6f, -1f), low);
            a.Add(Primitives.Sphere, L(0, 1.55f, -0.2f, 0, 0, 0, 0.16f), "#8a5a40");
            a.Add(Primitives.RoundedBox(0.42f, 0.5f, 0.26f, 0.1f), L(0, 1.2f, -0.2f), "#c8b38a");
            l.Add(Primitives.Sphere, L(0, 0.92f, -1.24f, 0, 0, 0, 0.13f), "#fff4d6");
            a.Add(Primitives.RoundedBox(1.46f, 0.07f, 2.4f, 0.03f), L(0, 1.04f, 0.02f), top);
            foreach (float x in new[] { -0.55f, 0.55f })
                l.Add(Primitives.Box, L(x, 0.78f, 1.4f, 0, 0, 0, 0.1f, 0.24f, 0.05f), "#ff3a2c");
            l.Add(Primitives.Box, L(0, 0.62f, 1.42f, 0, 0, 0, 0.34f, 0.15f, 0.03f), "#ff9a2a");
            return AttachActor("Auto", a, l, null, true);
        }

        public GameObject BuildCar(string col, bool suv)
        {
            var a = new MeshBuilder();
            var l = new MeshBuilder();
            float h = suv ? 0.12f : 0f;
            a.Add(suv ? _carBodySuv : _carBody, Matrix4x4.identity, col);
            a.Add(suv ? _carCabinSuv : _carCabin, Matrix4x4.identity, "#1d1c3c");
            a.Add(suv ? _carRoofSuv : _carRoof, Matrix4x4.identity, col);
            foreach (float x in new[] { -0.76f, 0.76f })
                a.Add(Primitives.Box, L(x, 1.25f + h, 0.45f, 0, 0, 0, 0.05f, 0.55f, 0.1f), col);
            foreach (float z in new[] { -1.28f, 1.25f })
                foreach (float x in new[] { -0.8f, 0.8f })
                    AddWheel(a, x, z, 0.34f, 0.22f);
            AddLamps(l, 1.76f, -2.12f, 2.13f, 0.72f + h);
            a.Add(Primitives.RoundedBox(1.2f, 0.14f, 0.06f, 0.03f), L(0, 0.5f, -2.1f), "#17141f");
            a.Add(Primitives.RoundedBox(0.5f, 0.14f, 0.04f, 0.02f), L(0, 0.6f + h, 2.15f), "#e9e2ea");
            return AttachActor("Car", a, l, null, true);
        }

        public GameObject BuildTruck(string col, string cab)
        {
            var a = new MeshBuilder();
            var l = new MeshBuilder();
            a.Add(Primitives.RoundedBox(2.3f, 2.1f, 4.6f, 0.08f), L(0, 1.95f, 1f), col);
            for (int i = 0; i < 8; i++)
                foreach (float x in new[] { -1.17f, 1.17f })
                    a.Add(Primitives.Box, L(x, 1.95f, -1.1f + i * 0.6f, 0, 0, 0, 0.05f, 1.9f, 0.09f), "#241c38");
            a.Add(Primitives.Box, L(0, 0.8f, 0.6f, 0, 0, 0, 2.1f, 0.25f, 5.6f), "#17141f");
            a.Add(_truckCab, Matrix4x4.identity, cab);
            a.Add(Primitives.Box, L(0, 1.98f, -2.9f, -0.24f, 0, 0, 1.9f, 0.75f, 0.05f), "#7ea6cf");
            a.Add(Primitives.RoundedBox(1.5f, 0.35f, 0.08f, 0.03f), L(0, 1.1f, -3.1f), "#17141f");
            foreach (float z in new[] { -2.1f, 1f, 2.2f })
                foreach (float x in new[] { -0.98f, 0.98f })
                    AddWheel(a, x, z, 0.46f, 0.3f);
            AddLamps(l, 2.3f, -3.1f, 3.34f, 0.82f);
            for (int i = 0; i < 5; i++)
                l.Add(Primitives.Sphere, L(-0.8f + i * 0.4f, 2.62f, -2.6f, 0, 0, 0, 0.05f), "#ffb52a");
            return AttachActor("Truck", a, l, null, true);
        }

        public GameObject BuildBus()
        {
            var a = new MeshBuilder();
            var l = new MeshBuilder();
            a.Add(Primitives.RoundedBox(2.4f, 1.5f, 8.6f, 0.16f), L(0, 1.15f, 0), "#2b62d8");
            a.Add(Primitives.RoundedBox(2.42f, 1.25f, 8.6f, 0.2f), L(0, 2.35f, 0), "#dfe3f2");
            l.Add(Primitives.Box, L(0, 2.2f, 0, 0, 0, 0, 2.46f, 0.72f, 7.7f), "#d7b06a");
            for (int i = 0; i < 8; i++)
                a.Add(Primitives.Box, L(0, 2.2f, -3.85f + i * 1.1f, 0, 0, 0, 2.5f, 0.76f, 0.12f), "#dfe3f2");
            a.Add(Primitives.Box, L(0, 2.1f, -4.28f, 0, 0, 0, 2.1f, 1f, 0.08f), "#38527e");
            a.Add(Primitives.Box, L(0, 2.2f, 4.3f, 0, 0, 0, 1.9f, 0.7f, 0.06f), "#27365c");
            l.Add(Primitives.Box, L(0, 2.82f, -4.32f, 0, 0, 0, 1.4f, 0.2f, 0.06f), "#ffb52a");
            foreach (float z in new[] { -2.7f, 2.6f })
                foreach (float x in new[] { -1.02f, 1.02f })
                    AddWheel(a, x, z, 0.48f, 0.3f);
            AddLamps(l, 2.4f, -4.33f, 4.33f, 0.78f);
            return AttachActor("Bus", a, l, null, true);
        }

        public GameObject BuildCow()
        {
            var a = new MeshBuilder();
            const string c = "#a4673c";
            a.Add(Primitives.RoundedBox(0.7f, 0.75f, 1.6f, 0.25f), L(0, 1.1f, 0), c);
            a.Add(Primitives.Sphere, L(0, 1.5f, -0.4f, 0, 0, 0, 0.24f, 0.22f, 0.34f), c);
            foreach (float x in new[] { -0.22f, 0.22f })
                foreach (float z in new[] { -0.55f, 0.55f })
                    a.AddLimb(new Vector3(x, 0.12f, z), new Vector3(x, 0.8f, z), 0.08f, "#8a5230");
            a.AddLimb(new Vector3(0, 1.35f, -0.75f), new Vector3(0, 1.5f, -1.05f), 0.17f, c);
            a.Add(Primitives.RoundedBox(0.32f, 0.34f, 0.55f, 0.12f), L(0, 1.55f, -1.25f, 0.35f), c);
            a.Add(Primitives.RoundedBox(0.24f, 0.2f, 0.16f, 0.06f), L(0, 1.44f, -1.5f), "#e6c7a8");
            foreach (float x in new[] { -1f, 1f })
            {
                a.AddLimb(new Vector3(x * 0.12f, 1.72f, -1.1f), new Vector3(x * 0.24f, 1.98f, -1.15f), 0.035f, "#efe3c8");
                a.Add(Primitives.Sphere, L(x * 0.27f, 1.6f, -1.08f, 0, 0, 0, 0.14f, 0.06f, 0.07f), "#8a5230");
            }
            a.Add(Primitives.BuildTorus(0.2f, 0.04f, 6, 14), L(0, 1.45f, -0.95f, -0.4f), "#ff8a1c");
            a.AddLimb(new Vector3(0, 1.35f, 0.8f), new Vector3(0.05f, 0.75f, 0.95f), 0.03f, "#5a3520");
            return AttachActor("Cow", a, null, null, true);
        }

        public GameObject BuildParcel()
        {
            var a = new MeshBuilder();
            var l = new MeshBuilder();
            a.Add(Primitives.RoundedBox(0.9f, 0.7f, 0.9f, 0.04f), Matrix4x4.identity, "#c98a4a");
            l.Add(Primitives.Box, L(0, 0, 0, 0, 0, 0, 0.2f, 0.72f, 0.92f), "#ffe169");
            l.Add(Primitives.Box, L(0, 0, 0, 0, 0, 0, 0.92f, 0.72f, 0.2f), "#ffe169");
            return AttachActor("Parcel", a, l, null, false);
        }

        public GameObject BuildBomb()
        {
            var a = new MeshBuilder();
            a.Add(Primitives.Sphere, L(0, 0, 0, 0, 0, 0, 0.34f), "#12924f");
            a.Add(Primitives.Cylinder, L(0, 0, 0, 0, 0, 0, 0.352f, 0.16f, 0.352f), "#e0302c");
            a.AddLimb(new Vector3(0, 0.3f, 0), new Vector3(0.1f, 0.5f, 0), 0.03f, "#e8cf94");
            return AttachActor("SutliBomb", a, null, null, false);
        }

        public GameObject BuildChappal()
        {
            var a = new MeshBuilder();
            // Crisp flying white & royal-blue rubber flip-flop
            a.Add(Primitives.RoundedBox(0.32f, 0.07f, 0.66f, 0.03f), L(0, 0, 0), "#f4f8ff");
            a.Add(Primitives.RoundedBox(0.24f, 0.08f, 0.56f, 0.02f), L(0, 0.01f, 0), "#1d7df2");
            a.AddLimb(new Vector3(0f, 0.04f, -0.18f), new Vector3(-0.13f, 0.14f, 0.08f), 0.032f, "#0d5bd6");
            a.AddLimb(new Vector3(0f, 0.04f, -0.18f), new Vector3( 0.13f, 0.14f, 0.08f), 0.032f, "#0d5bd6");
            return AttachActor("HawaiChappal", a, null, null, true);
        }

        public GameObject BuildDiwaliRocket()
        {
            var a = new MeshBuilder();
            var l = new MeshBuilder();
            // Pointing forward (-Z mirrored to +Z in AttachActor)
            a.Add(Primitives.Cylinder, L(0, 0, 0.0f, Mathf.PI * 0.5f, 0, 0, 0.14f, 0.72f, 0.14f), "#e6244b");
            a.Add(Primitives.Cylinder, L(0, 0, -0.12f, Mathf.PI * 0.5f, 0, 0, 0.152f, 0.12f, 0.152f), "#ffd21f");
            a.Add(Primitives.Cylinder, L(0, 0, 0.14f, Mathf.PI * 0.5f, 0, 0, 0.152f, 0.1f, 0.152f), "#ffd21f");
            // Pointed cone nose forward
            a.Add(Primitives.Cone, L(0, 0, -0.54f, -Mathf.PI * 0.5f, 0, 0, 0.2f, 0.42f, 0.2f), "#ffd21f");
            // Bamboo tail stick
            a.AddLimb(new Vector3(0, -0.05f, 0.35f), new Vector3(0, -0.05f, 1.35f), 0.024f, "#d4a562");
            // Glowing thruster core
            l.Add(Primitives.Sphere, L(0, 0, 0.4f, 0, 0, 0, 0.16f), "#ff9a2a");
            return AttachActor("DiwaliRocket", a, l, null, true);
        }

        public GameObject BuildBeltWhip()
        {
            var a = new MeshBuilder();
            var l = new MeshBuilder();
            // Sweeping glowing leather arc around the scooter
            a.Add(Primitives.BuildTorus(2.8f, 0.08f, 6, 28, Mathf.PI * 1.15f), L(0, 1.15f, 0, Mathf.PI * 0.5f, -Mathf.PI * 0.55f, 0), "#783818");
            l.Add(Primitives.BuildTorus(2.92f, 0.05f, 6, 28, Mathf.PI * 1.15f), L(0, 1.15f, 0, Mathf.PI * 0.5f, -Mathf.PI * 0.55f, 0), "#ffd21f");
            return AttachActor("BeltWhipFx", a, l, null, false);
        }

        public GameObject BuildHead(int crewIndex)
        {
            var f = JhatpatConfig.Crews[crewIndex];
            string col = f.RiderCol;
            var a = new MeshBuilder();
            const string W = "#fff8ee";
            const string D = "#1a1020";

            void B(float x, float y, float z, float rz, float w, float h, float d, string c)
                => a.Add(Primitives.RoundedBox(1f, 1f, 1f, 0.3f), L(x, y, z, 0, 0, rz, w, h, d), c);
            void E(float x, float y, float z, float sx, float sy, float sz, string c)
                => a.Add(Primitives.Sphere, L(x, y, z, 0, 0, 0, sx, sy, sz), c);

            E(0, -0.05f, 0, 0.84f, 0.98f, 0.84f, f.Skin);
            E(0, -0.12f, -0.88f, 0.13f, 0.17f, 0.16f, f.Skin);
            a.Add(Primitives.BuildSphere(1.1f, 28, 16, 0, Mathf.PI * 2f, 0, Mathf.PI * 0.56f), L(0, 0.06f, 0.06f, 0.42f), col);
            a.Add(Primitives.BuildTorus(1.08f, 0.075f, 8, 36), L(0, -0.12f, -0.02f, Mathf.PI * 0.5f + 0.42f), "#201a2c");
            foreach (float x in new[] { -1f, 1f }) E(x * 0.98f, -0.2f, 0.08f, 0.16f, 0.3f, 0.26f, "#201a2c");
            a.Add(Primitives.BuildTorus(1.1f, 0.05f, 6, 30, Mathf.PI * 0.86f), L(0, 0.08f, 0.06f, 0, Mathf.PI * 0.5f, 0), W);

            if (f.Acc != "visor")
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    E(x * 0.31f, 0.1f, -0.76f, 0.19f, 0.17f, 0.1f, W);
                    E(x * 0.29f, 0.09f, -0.86f, 0.085f, 0.105f, 0.05f, D);
                    E(x * 0.27f, 0.13f, -0.905f, 0.03f, 0.03f, 0.02f, W);
                    B(x * 0.32f, 0.36f, -0.8f, x * (crewIndex == 3 ? -0.1f : 0.28f), 0.38f, 0.08f, 0.1f, f.Hair);
                }
            }
            E(0, -0.48f, -0.68f, crewIndex == 3 ? 0.2f : 0.34f, 0.17f, 0.16f, "#5a1224");
            B(0, -0.41f, -0.8f, 0, crewIndex == 3 ? 0.26f : 0.5f, 0.09f, 0.1f, W);

            if (f.Acc == "goggles")
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    a.Add(Primitives.Cylinder, L(x * 0.36f, 0.78f, -0.86f, Mathf.PI * 0.5f - 0.55f, 0, 0, 0.3f, 0.16f, 0.3f), "#201a2c");
                    a.Add(Primitives.Cylinder, L(x * 0.36f, 0.795f, -0.9f, Mathf.PI * 0.5f - 0.55f, 0, 0, 0.22f, 0.18f, 0.22f), "#53d6e8");
                }
            }
            else if (f.Acc == "beard")
            {
                E(0, -0.72f, -0.32f, 0.66f, 0.42f, 0.52f, f.Hair);
                E(0, -0.5f, -0.76f, 0.32f, 0.13f, 0.14f, "#5a1224");
                B(0, -0.44f, -0.86f, 0, 0.44f, 0.08f, 0.08f, W);
                foreach (float x in new[] { -1f, 1f }) B(x * 0.32f, 0.1f, -0.93f, 0, 0.5f, 0.32f, 0.08f, D);
                B(0, 0.16f, -0.94f, 0, 0.3f, 0.07f, 0.07f, D);
            }
            else if (f.Acc == "braid")
            {
                for (int k = 0; k < 6; k++)
                    E(0.72f + k * 0.1f, -0.55f - k * 0.2f, 0.35f + k * 0.2f, 0.24f - k * 0.018f, 0.2f, 0.24f - k * 0.018f, f.Hair);
                E(1.35f, -1.75f, 1.45f, 0.12f, 0.12f, 0.12f, "#ffdd1f");
                foreach (float x in new[] { -1f, 1f })
                {
                    E(x * 0.72f, -0.34f, -0.4f, 0.1f, 0.24f, 0.2f, f.Hair);
                    a.Add(Primitives.BuildTorus(0.13f, 0.035f, 6, 14), L(x * 0.86f, -0.62f, -0.12f, 0, 0.6f), "#ffdd1f");
                }
            }
            else if (f.Acc == "uncle")
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    a.Add(Primitives.BuildTorus(0.25f, 0.035f, 6, 18), L(x * 0.32f, 0.08f, -0.92f), D);
                    E(x * 0.62f, -0.42f, -0.45f, 0.17f, 0.4f, 0.24f, f.Hair);
                }
                B(0, -0.88f, -0.5f, 0, 0.46f, 0.24f, 0.3f, f.Hair);
            }
            else if (f.Acc == "glasses")
            {
                foreach (float x in new[] { -1f, 1f })
                    a.Add(Primitives.BuildTorus(0.27f, 0.05f, 4, 4), L(x * 0.33f, 0.1f, -0.93f, 0, 0, Mathf.PI * 0.25f), "#ff4f8b");
                B(0, 0.12f, -0.95f, 0, 0.14f, 0.06f, 0.05f, "#ff4f8b");
                for (int k = 0; k < 4; k++)
                    E(-0.4f + k * 0.25f, 0.5f, -0.74f, 0.16f, 0.17f, 0.12f, f.Hair);
            }
            else if (f.Acc == "visor")
            {
                a.Add(Primitives.BuildSphere(1.02f, 22, 8, Mathf.PI * 1.17f, Mathf.PI * 0.66f, Mathf.PI * 0.34f, Mathf.PI * 0.24f), L(0, -0.02f, -0.02f), "#37e0c8");
                foreach (float x in new[] { -1f, 1f }) E(x * 0.7f, -0.6f, -0.1f, 0.2f, 0.3f, 0.3f, f.Hair);
            }

            return AttachActor("Head_" + crewIndex, a, null, null, true);
        }

        public GameObject BuildHeroToon(int crewIndex, bool withWheels, Material toonMat, int layer)
        {
            var cr = JhatpatConfig.Crews[crewIndex];
            var src = new GameObject("HeroSrc_" + crewIndex);
            if (withWheels)
            {
                var sc = BuildScooter(cr.ScooterCol, cr.SecondCol, out _);
                sc.transform.SetParent(src.transform, false);
            }
            var r = BuildRider(cr.RiderCol, null, cr.BrandIndex, true, true);
            r.transform.SetParent(src.transform, false);
            var h = BuildHead(crewIndex);
            h.transform.SetParent(r.transform, false);
            h.transform.localScale = Vector3.one * 0.27f;
            h.transform.localPosition = new Vector3(0f, 1.86f, 0.02f); // mirrored from -0.02

            var toonGo = ConvertToToon(src, toonMat, layer);
            Object.Destroy(src);
            return toonGo;
        }

        public GameObject ConvertToToon(GameObject src, Material toonMat, int layer)
        {
            var root = new GameObject(src.name + "_Toon");
            root.layer = layer;
            Matrix4x4 invRoot = src.transform.worldToLocalMatrix;

            foreach (var mf in src.GetComponentsInChildren<MeshFilter>(true))
            {
                var tag = mf.GetComponent<MeshPartTag>();
                bool isSign = tag != null && tag.IsSign;
                bool isGlow = tag != null && tag.IsGlow;
                Matrix4x4 localM = invRoot * mf.transform.localToWorldMatrix;

                var child = new GameObject(mf.name);
                child.layer = layer;
                child.transform.SetParent(root.transform, false);
                child.transform.localPosition = localM.GetColumn(3);
                child.transform.localRotation = localM.rotation;
                child.transform.localScale = localM.lossyScale;

                var cmf = child.AddComponent<MeshFilter>();
                cmf.sharedMesh = mf.sharedMesh;
                var cmr = child.AddComponent<MeshRenderer>();
                cmr.sharedMaterial = isSign ? _mats.SignNoFog : (isGlow ? _mats.GlowNoFog : toonMat);

                if (!isSign)
                {
                    var ink = new GameObject(mf.name + "_Ink");
                    ink.layer = layer;
                    ink.transform.SetParent(child.transform, false);
                    var imf = ink.AddComponent<MeshFilter>();
                    imf.sharedMesh = mf.sharedMesh;
                    var imr = ink.AddComponent<MeshRenderer>();
                    imr.sharedMaterial = _mats.Outline;
                }
            }
            return root;
        }

        public GameObject CreateShadow(float w, float l, Transform parent)
        {
            var go = new GameObject("Shadow");
            go.transform.SetParent(parent, false);
            go.transform.localScale = new Vector3(w, 1f, l);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = ShadowMesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _mats.Shadow;
            return go;
        }

        private static Mesh BuildHorizontalQuadMesh(float w, float l)
        {
            float hw = w * 0.5f, hl = l * 0.5f;
            var m = new Mesh();
            m.vertices = new[]
            {
                new Vector3(-hw, 0, -hl), new Vector3(hw, 0, -hl),
                new Vector3(hw, 0, hl),   new Vector3(-hw, 0, hl)
            };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            return m;
        }

        private void BuildFoliageAndPeople()
        {
            Vector4[] b1 = {
                new Vector4(0,5,0,1.7f), new Vector4(1.5f,4.7f,0.3f,1.2f), new Vector4(-1.5f,4.8f,-0.4f,1.25f),
                new Vector4(0.2f,4.7f,1.4f,1.1f), new Vector4(-0.2f,5.2f,-1.4f,1.1f), new Vector4(0.3f,6f,0.1f,1.2f)
            };
            Vector4[] bDark = new Vector4[b1.Length];
            for (int i = 0; i < b1.Length; i++)
                bDark[i] = new Vector4(b1[i].x * 1.4f, b1[i].y + 0.7f, b1[i].z * 1.4f, b1[i].w * 1.25f);

            MeshBuilder Leafy(int seed, string[] pal, int n, float sz, Vector4[] bl, string trunk = "#6b3f35", float th = 3.2f)
            {
                var r = new DeterministicRng(seed);
                var g = new MeshBuilder();
                g.Add(Primitives.Cone, L(0, th * 0.5f, 0, 0, 0, 0, 0.27f, th, 0.27f), trunk);
                foreach (var b in bl) g.AddLimb(new Vector3(0, th * 0.8f, 0), new Vector3(b.x * 0.7f, b.y - 0.5f, b.z * 0.7f), 0.09f, trunk);
                for (int i = 0; i < n; i++)
                {
                    var b = r.Pick(bl);
                    float a = r.Next() * 6.283185f;
                    float u = r.Next() * 2f - 1f;
                    float q = Mathf.Sqrt(Mathf.Max(0f, 1f - u * u));
                    float R1 = b.w * (0.65f + r.Next() * 0.42f);
                    float nx = Mathf.Cos(a) * q, ny = u, nz = Mathf.Sin(a) * q;
                    var M = L(b.x + nx * R1, b.y + ny * R1 * 0.72f, b.z + nz * R1, r.Next() * 6f, r.Next() * 6f, r.Next() * 6f, sz * (0.7f + r.Next() * 0.6f));
                    Color lc = JhatpatMath.HexSrgb(r.Pick(pal));
                    float mul = 0.62f + 0.5f * (ny * 0.5f + 0.5f) + r.Next() * 0.12f;
                    lc.r *= mul; lc.g *= mul; lc.b *= mul;
                    g.Add(Primitives.Quad, M, lc.linear);
                }
                return g;
            }

            MeshBuilder Palm(int seed)
            {
                var r = new DeterministicRng(seed);
                var g = new MeshBuilder();
                Vector3 p = Vector3.zero;
                for (int i = 1; i <= 6; i++)
                {
                    Vector3 q = new Vector3(i * i * 0.035f, i * 1.25f, 0);
                    g.AddLimb(p, q, 0.2f - 0.012f * i, "#6a4438");
                    p = q;
                }
                for (int i = 0; i < 11; i++)
                {
                    float a = i * 0.571f + r.Next() * 0.3f;
                    Vector3 q = p;
                    for (int j = 1; j < 5; j++)
                    {
                        Vector3 o = new Vector3(p.x + Mathf.Cos(a) * j * 0.8f, p.y + 0.5f * Mathf.Sin(j * 0.8f) - j * j * 0.11f, p.z + Mathf.Sin(a) * j * 0.8f);
                        Vector3 m = (q + o) * 0.5f;
                        g.Add(Primitives.Box, L(m.x, m.y, m.z, 0, -a, Mathf.Atan2(o.y - q.y, 0.8f), 0.95f, 0.05f, 0.75f - j * 0.12f), j % 2 != 0 ? "#2f7a45" : "#3f9150");
                        q = o;
                    }
                }
                return g;
            }

            string[] pk = { "#ff62b4", "#ff8cca", "#f0409c", "#ffa6d8", "#e8368a" };
            string[] gr = { "#5f8f2e", "#7dae3a", "#4a7a2a", "#94bf46" };
            string[] rd = { "#d42436", "#f03a40", "#a81a34", "#ff5a4a" };
            string[] dg = { "#2f5f36", "#3f7a40", "#27502f" };

            TreesPink  = new[] { Leafy(1, pk, 230, 0.72f, b1), Leafy(2, pk, 230, 0.72f, b1) };
            TreesGreen = new[] { Leafy(3, gr, 210, 0.8f,  b1), Leafy(4, gr, 210, 0.8f,  b1) };
            TreesRed   = new[] { Leafy(5, rd, 200, 0.7f,  b1) };
            TreesDark  = new[] { Leafy(6, dg, 220, 0.95f, bDark, "#4a2f35", 4f), Leafy(7, dg, 220, 0.95f, bDark, "#4a2f35", 4f) };
            TreesPalm  = new[] { Palm(1), Palm(2) };

            var hr = new DeterministicRng(8);
            Hedge = new MeshBuilder();
            Hedge.Add(Primitives.Box, L(0, 0.35f, 0, 0, 0, 0, 1.5f, 0.7f, 8f), "#3b2740");
            Hedge.Add(Primitives.Box, L(0, 0.72f, 0, 0, 0, 0, 1.62f, 0.1f, 8f), "#5a3f5c");
            string[] hpal = { "#3f7a34", "#5d9a3e", "#2f6230", "#78ad48" };
            for (int i = 0; i < 70; i++)
                Hedge.Add(Primitives.Box, L((hr.Next() - 0.5f) * 1.3f, 0.95f + hr.Next() * 0.3f, (hr.Next() - 0.5f) * 7.8f, hr.Next() * 3f, hr.Next() * 3f, hr.Next() * 3f, 0.5f, 0.3f, 0.5f), hr.Pick(hpal));

            string[] shirts = { "#c2387a", "#2f7d8a", "#d8a03a", "#5a48b8" };
            People = new MeshBuilder[shirts.Length];
            for (int i = 0; i < shirts.Length; i++)
            {
                var p = new MeshBuilder();
                p.AddLimb(new Vector3(-0.1f, 0.1f, 0), new Vector3(-0.1f, 0.75f, 0), 0.09f, "#2a2540");
                p.AddLimb(new Vector3( 0.1f, 0.1f, 0), new Vector3( 0.1f, 0.75f, 0.05f), 0.09f, "#2a2540");
                p.Add(Primitives.RoundedBox(0.46f, 0.62f, 0.28f, 0.12f), L(0, 1.12f, 0), shirts[i]);
                p.AddLimb(new Vector3(-0.29f, 1.3f, 0), new Vector3(-0.31f, 0.85f, 0.05f), 0.06f, "#8a5a40");
                p.AddLimb(new Vector3( 0.29f, 1.3f, 0), new Vector3( 0.31f, 0.85f, -0.05f), 0.06f, "#8a5a40");
                p.Add(Primitives.Sphere, L(0, 1.62f, 0, 0, 0, 0, 0.16f), "#8a5a40");
                p.Add(Primitives.Sphere, L(0, 1.68f, 0.02f, 0, 0, 0, 0.17f, 0.13f, 0.17f), "#1a1218");
                People[i] = p;
            }
        }
    }
}
