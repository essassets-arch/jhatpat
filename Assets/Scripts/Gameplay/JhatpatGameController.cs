using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Jhatpat
{
    /// <summary>
    /// Authoritative 1-to-1 runtime controller for Jhatpat Rush.
    /// Drives the race world, scooter physics, 5 rival AI riders, streaming Bengaluru city,
    /// traffic & cows, powerups, Sutli bomb, URP lighting/post-processing, comic poster stage,
    /// synthesized audio, and full UI.
    /// </summary>
    public class JhatpatGameController : MonoBehaviour
    {
        [Header("Scene Wiring")]
        public Camera MainCamera;
        public Volume GlobalVolume;
        public JhatpatAudioSynth AudioSynth;
        public JhatpatMediaPackLoader MediaPack;
        public JhatpatUIController UI;

        // Core subsystems
        public readonly RouteSystem Route = new RouteSystem();
        public readonly JhatpatMaterials Mats = new JhatpatMaterials();
        public VehicleMeshFactory Factory { get; private set; }
        public CityChunkStreamer City { get; private set; }
        public PosterStageController Poster { get; private set; }
        public ParticlePool Particles { get; private set; }
        public MinimapRenderer Minimap { get; private set; }

        // World roots
        private GameObject _raceRoot;
        private GameObject _skyRoot;
        private GameObject _deliveryGate;
        private GameObject _parcelObj;
        private GameObject _parcelBeam;
        private GameObject _goalBeam;
        private GameObject _bombObj;
        private GameObject _bombRing;
        private Transform[] _arcDots;

        // Actors
        public RiderState[] Riders { get; private set; }
        public RiderState Me => Riders[0];
        private BikeRig[] _crewRigs;
        private TrafficState[] _traffic;
        private TrafficState[] _cows;
        private PickupState[] _pickups;
        private readonly List<TrafficState> _allObstacles = new List<TrafficState>(32);

        // Setup & persisted preferences
        public JhatpatSetupData Setup = new JhatpatSetupData();
        public string MyName { get; private set; } = "Rider";

        // Game state (matching original globals)
        public GameModeState Mode { get; private set; } = GameModeState.Menu;
        public bool SetupOpen { get; private set; }
        public bool Paused { get; private set; }
        public bool SoundOn { get; private set; } = true;
        public bool GlowOn { get; private set; } = true;
        public bool StatsOn { get; private set; } = false;
        public int CamMode { get; private set; } = 0;
        public int ZoomIdx { get; private set; } = 1;
        public bool TouchMode { get; private set; }

        public float GoalS { get; private set; } = 5000f;
        public float ParcelDefaultS { get; private set; } = 1375f;
        public float ParcelS { get; private set; } = 1375f;
        public float ParcelX { get; private set; } = 0f;
        public bool Claimed { get; private set; }
        public RiderState Carrier { get; private set; }
        public ActiveItemState CurrentItem { get; private set; }
        public float Elapsed { get; private set; }
        public int Crashes { get; private set; }

        private float _time;
        private float _cd;
        private float _ghost;
        private float _boost;
        private float _inv;
        private float _stealCd;
        private float _skid;
        private float _aim = -1f;
        private float _topT;
        private float _shoutT;
        private float _shake;
        private float _endT;
        private float _boomV;
        private float _hudT;
        private float _fps = 60f;
        private bool _win;
        private bool _finalStretchSpoken;
        private int _banterIdx;
        private BombState _bomb;
        private CrashState _crash;

        // Camera smooth state
        private Vector3 _camP, _camL;
        private float _camX, _camYaw, _camHold;
        private Vector3 _boomPosWS;

        // Input state (Keyboard + Touch)
        private bool _inUp, _inDn, _inL, _inR, _inSpace;
        private bool _touchL, _touchR, _touchDn, _touchSpace;

        // URP Post-processing overrides
        private Bloom _bloom;
        private Tonemapping _tonemapping;
        private readonly Vector4[] _redLights = new Vector4[8];
        private Color _fogColor;
        private float _fogDensity = 0.0036f;

        // Cached textures for UI
        public Texture2D[] CrewPortraits { get; private set; }
        public Texture2D[] RoutePreviews { get; private set; }

        private void Awake()
        {
            Application.targetFrameRate = 120;
            LoadSetup();

            if (MainCamera == null) MainCamera = Camera.main;
            MainCamera.fieldOfView = 60f;
            MainCamera.nearClipPlane = 0.2f;
            MainCamera.farClipPlane = 1600f;
            var camData = MainCamera.GetComponent<UniversalAdditionalCameraData>();
            if (camData != null) camData.renderPostProcessing = true;

            SetupPostProcessing();

            Mats.Init();
            Factory = new VehicleMeshFactory(Mats);

            _raceRoot = new GameObject("RaceWorld");
            City = new CityChunkStreamer(Route, Mats, Factory, _raceRoot.transform);
            Particles = new ParticlePool(Mats.Particle, _raceRoot.transform);
            Minimap = new MinimapRenderer();

            BuildSkyAndHorizon();
            BuildActors();
            BuildParcelAndBeams();
            BuildBombAndArc();

            Poster = new PosterStageController();
            Poster.Init(Mats, Factory, _parcelObj);

            // Render 6 crew portraits and 3 route previews
            CrewPortraits = Poster.RenderCrewPortraits(Factory);
            RoutePreviews = new Texture2D[3];
            for (int i = 0; i < 3; i++) RoutePreviews[i] = RoutePreviewRenderer.RenderRoute(Route, i);

            TouchMode = Application.isMobilePlatform || Touchscreen.current != null && Keyboard.current == null;

            if (AudioSynth == null) AudioSynth = GetComponent<JhatpatAudioSynth>() ?? gameObject.AddComponent<JhatpatAudioSynth>();
            if (MediaPack == null) MediaPack = GetComponent<JhatpatMediaPackLoader>() ?? gameObject.AddComponent<JhatpatMediaPackLoader>();

            if (UI == null) UI = GetComponent<JhatpatUIController>() ?? gameObject.AddComponent<JhatpatUIController>();
            UI.BuildAndBind(this);

            MediaPack.SetSound(SoundOn);
            MediaPack.SetMusicEnabled(Setup.musicOn);

            ApplySetup();
            ResetRace();
            EnterMenu();
        }

        private void SetupPostProcessing()
        {
            if (GlobalVolume == null) GlobalVolume = FindFirstObjectByType<Volume>();
            if (GlobalVolume == null)
            {
                var vGo = new GameObject("GlobalVolume");
                GlobalVolume = vGo.AddComponent<Volume>();
                GlobalVolume.isGlobal = true;
                GlobalVolume.profile = ScriptableObject.CreateInstance<VolumeProfile>();
            }
            if (GlobalVolume.profile == null)
                GlobalVolume.profile = ScriptableObject.CreateInstance<VolumeProfile>();

            if (!GlobalVolume.profile.TryGet(out _tonemapping))
                _tonemapping = GlobalVolume.profile.Add<Tonemapping>(true);
            _tonemapping.mode.overrideState = true;
            _tonemapping.mode.value = TonemappingMode.Neutral;

            if (!GlobalVolume.profile.TryGet(out _bloom))
                _bloom = GlobalVolume.profile.Add<Bloom>(true);
            _bloom.threshold.overrideState = true;
            _bloom.threshold.value = 0.82f;
            _bloom.intensity.overrideState = true;
            _bloom.intensity.value = 0.42f;
            _bloom.scatter.overrideState = true;
            _bloom.scatter.value = 0.55f;
        }

        private void BuildSkyAndHorizon()
        {
            _skyRoot = new GameObject("SkyRig");
            _skyRoot.transform.SetParent(_raceRoot.transform, false);

            // Sky dome sphere (radius 1300)
            var dome = new GameObject("SkyDome");
            dome.transform.SetParent(_skyRoot.transform, false);
            var sm = new MeshBuilder();
            sm.Add(Primitives.BuildSphere(1300f, 32, 20), Matrix4x4.identity, Color.white);
            dome.AddComponent<MeshFilter>().sharedMesh = sm.ToMesh(false);
            dome.AddComponent<MeshRenderer>().sharedMaterial = Mats.Sky;

            // Far skyline open cylinder (radius 900, height 260, centered at y=112)
            var cyl = new GameObject("Skyline");
            cyl.transform.SetParent(_skyRoot.transform, false);
            cyl.transform.localPosition = new Vector3(0f, 112f, 0f);
            var cm = new MeshBuilder();
            // Flip inside-out so it renders from inside
            cm.Add(Primitives.BuildCylinder(900f, 900f, 260f, 48, true), Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)), Color.white);
            cyl.AddComponent<MeshFilter>().sharedMesh = cm.ToMesh(false);
            cyl.AddComponent<MeshRenderer>().sharedMaterial = Mats.Skyline;
        }

        private void BuildActors()
        {
            var actorsParent = new GameObject("Actors").transform;
            actorsParent.SetParent(_raceRoot.transform, false);

            // 6 Crew scooter rigs
            _crewRigs = new BikeRig[6];
            Riders = new RiderState[6];
            for (int i = 0; i < 6; i++)
            {
                var c = JhatpatConfig.Crews[i];
                _crewRigs[i] = Factory.BuildBike("Rider_" + c.BrandName, c.ScooterCol, c.SecondCol, c.RiderCol, c.BrandIndex, true);
                _crewRigs[i].Root.transform.SetParent(actorsParent, false);
                Riders[i] = new RiderState
                {
                    Name = c.DefaultRiderName,
                    Index = i,
                    ColHex = c.RiderCol,
                    Rig = _crewRigs[i],
                    Shadow = Factory.CreateShadow(1.3f, 2.7f, actorsParent)
                };
            }

            // 18 Streaming traffic vehicles
            _traffic = new TrafficState[JhatpatConfig.TrafficOrder.Length];
            for (int i = 0; i < _traffic.Length; i++)
            {
                string k = JhatpatConfig.TrafficOrder[i];
                GameObject g;
                float w, l, bv;
                switch (k)
                {
                    case "auto":  g = Factory.BuildAuto("#ffc21c", "#127a52"); w = 1.5f; l = 2.8f; bv = 10f; break;
                    case "auto2": g = Factory.BuildAuto("#ff8420", "#12706a"); w = 1.5f; l = 2.8f; bv = 10f; break;
                    case "car1":  g = Factory.BuildCar("#ece6f2", false);      w = 1.8f; l = 4.2f; bv = 13f; break;
                    case "car2":  g = Factory.BuildCar("#b8243c", false);      w = 1.8f; l = 4.2f; bv = 14f; break;
                    case "car3":  g = Factory.BuildCar("#3a63a8", true);       w = 1.8f; l = 4.2f; bv = 13f; break;
                    case "car4":  g = Factory.BuildCar("#5c2a4c", true);       w = 1.8f; l = 4.2f; bv = 12f; break;
                    case "truck": g = Factory.BuildTruck("#a3323c", "#3264a8");w = 2.4f; l = 6.6f; bv = 9f;  break;
                    case "bus":   g = Factory.BuildBus();                      w = 2.5f; l = 8.8f; bv = 9f;  break;
                    default:      g = Factory.BuildBike("CivBike_" + i, "#4f9fc0", "#bfe3ee", "#e8b9a4", 0, false, "#23304e").Root; w = 0.9f; l = 2.0f; bv = 12f; break;
                }
                g.transform.SetParent(actorsParent, false);
                _traffic[i] = new TrafficState
                {
                    Kind = k, Root = g, Shadow = Factory.CreateShadow(w * 1.5f, l * 1.35f, actorsParent),
                    w = w, l = l, bv = bv, s = -999f, dir = 1
                };
            }

            // 5 Street cows
            _cows = new TrafficState[JhatpatConfig.CowS.Length];
            for (int i = 0; i < _cows.Length; i++)
            {
                var g = Factory.BuildCow();
                g.transform.SetParent(actorsParent, false);
                _cows[i] = new TrafficState
                {
                    Kind = "cow", Root = g, Shadow = Factory.CreateShadow(1.6f, 2.2f, actorsParent),
                    w = 1.2f, l = 1.4f, s = JhatpatConfig.CowS[i], s0 = JhatpatConfig.CowS[i],
                    x = JhatpatConfig.CowX[i], x0 = JhatpatConfig.CowX[i], dir = 1, ry = 1.2f + i
                };
            }

            _allObstacles.Clear();
            _allObstacles.AddRange(_traffic);
            _allObstacles.AddRange(_cows);

            // 16 x 4 = 64 world pickup sprites (camera-facing quads)
            var pickParent = new GameObject("Pickups").transform;
            pickParent.SetParent(_raceRoot.transform, false);
            var plist = new List<PickupState>(64);
            var quadMesh = new MeshBuilder().Add(Primitives.Quad, Matrix4x4.identity, Color.white).ToMesh(false);

            foreach (var (s, kind) in JhatpatConfig.PickupRows)
            {
                foreach (float x in JhatpatConfig.PickupLanes)
                {
                    var pgo = new GameObject($"Pickup_{kind}_{s}_{x}");
                    pgo.transform.SetParent(pickParent, false);
                    pgo.transform.localScale = Vector3.one * 1.7f;
                    pgo.AddComponent<MeshFilter>().sharedMesh = quadMesh;
                    pgo.AddComponent<MeshRenderer>().sharedMaterial = Mats.PickupMats[kind];
                    plist.Add(new PickupState { s = s, x = x, Kind = kind, Root = pgo });
                }
            }
            _pickups = plist.ToArray();
        }

        private void BuildParcelAndBeams()
        {
            _parcelObj = Factory.BuildParcel();
            _parcelObj.transform.SetParent(_raceRoot.transform, false);

            GameObject MakeBeam(string name, Material mat, float r, float h)
            {
                var go = new GameObject(name);
                go.transform.SetParent(_raceRoot.transform, false);
                var mb = new MeshBuilder();
                mb.Add(Primitives.BuildCylinder(r, r, h, 24, true), Matrix4x4.Translate(new Vector3(0f, h * 0.5f, 0f)), Color.white);
                go.AddComponent<MeshFilter>().sharedMesh = mb.ToMesh(false);
                go.AddComponent<MeshRenderer>().sharedMaterial = mat;
                return go;
            }

            _parcelBeam = MakeBeam("ParcelBeam", Mats.ParcelBeam, 1.6f, 46f);
            _goalBeam   = MakeBeam("GoalBeam",   Mats.GoalBeam,   6.0f, 60f);
        }

        private void BuildBombAndArc()
        {
            _bombObj = Factory.BuildBomb();
            _bombObj.transform.SetParent(_raceRoot.transform, false);
            _bombObj.SetActive(false);

            // 24 aiming arc dots
            var arcRoot = new GameObject("BombArc");
            arcRoot.transform.SetParent(_raceRoot.transform, false);
            var dotMesh = new MeshBuilder().Add(Primitives.BuildSphere(0.14f, 8, 6), Matrix4x4.identity, Color.white).ToMesh(false);
            _arcDots = new Transform[24];
            for (int i = 0; i < 24; i++)
            {
                var d = new GameObject("ArcDot_" + i);
                d.transform.SetParent(arcRoot.transform, false);
                d.AddComponent<MeshFilter>().sharedMesh = dotMesh;
                d.AddComponent<MeshRenderer>().sharedMaterial = Mats.BombArc;
                d.SetActive(false);
                _arcDots[i] = d.transform;
            }

            // Landing ring (4.6 to 5.2 radius)
            _bombRing = new GameObject("BombRing");
            _bombRing.transform.SetParent(_raceRoot.transform, false);
            var rm = BuildRingMesh(4.6f, 5.2f, 40);
            _bombRing.AddComponent<MeshFilter>().sharedMesh = rm;
            _bombRing.AddComponent<MeshRenderer>().sharedMaterial = Mats.BombRing;
            _bombRing.SetActive(false);
        }

        private static Mesh BuildRingMesh(float rIn, float rOut, int segs)
        {
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[(segs + 1) * 2];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float a = (float)i / segs * Mathf.PI * 2f;
                float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                verts[i * 2]     = new Vector3(ca * rIn, 0f, sa * rIn);
                verts[i * 2 + 1] = new Vector3(ca * rOut, 0f, sa * rOut);
                uvs[i * 2]       = new Vector2((float)i / segs, 0f);
                uvs[i * 2 + 1]   = new Vector2((float)i / segs, 1f);
                if (i < segs)
                {
                    int o = i * 2, t = i * 6;
                    tris[t] = o; tris[t + 1] = o + 2; tris[t + 2] = o + 1;
                    tris[t + 3] = o + 1; tris[t + 4] = o + 2; tris[t + 5] = o + 3;
                }
            }
            var m = new Mesh { vertices = verts, uv = uvs, triangles = tris };
            m.RecalculateNormals();
            return m;
        }

        /* ==================== Setup & Persistence ==================== */

        public void LoadSetup()
        {
            try
            {
                string raw = PlayerPrefs.GetString("jhatpat-setup", "");
                if (!string.IsNullOrEmpty(raw))
                {
                    var loaded = JsonUtility.FromJson<JhatpatSetupData>(raw);
                    if (loaded != null) Setup = loaded;
                }
            }
            catch { /* keep defaults */ }

            Setup.name = (Setup.name ?? "").Length > 14 ? Setup.name.Substring(0, 14) : (Setup.name ?? "");
            Setup.brand = Mathf.Clamp(Setup.brand, 0, 5);
            Setup.day = Setup.day != 0 ? 1 : 0;
            Setup.route = Mathf.Clamp(Setup.route, 0, 2);
            MyName = string.IsNullOrWhiteSpace(Setup.name) ? "Rider" : Setup.name.Trim();
        }

        public void SaveSetup()
        {
            Setup.name = (Setup.name ?? "").Length > 14 ? Setup.name.Substring(0, 14) : (Setup.name ?? "");
            MyName = string.IsNullOrWhiteSpace(Setup.name) ? "Rider" : Setup.name.Trim();
            PlayerPrefs.SetString("jhatpat-setup", JsonUtility.ToJson(Setup));
            PlayerPrefs.Save();
        }

        private void WearBrand()
        {
            for (int i = 0; i < 6; i++)
            {
                int src = i == 0 ? Setup.brand : (i == Setup.brand ? 0 : i);
                Riders[i].Rig = _crewRigs[src];
                Riders[i].ColHex = JhatpatConfig.Crews[src].RiderCol;
                Riders[i].Name = i == 0 ? MyName : JhatpatConfig.RivalNames[i - 1];
            }
        }

        public void ApplySetup()
        {
            var rDef = JhatpatConfig.Routes[Setup.route];
            GoalS = Setup.keep ? JhatpatConfig.SEND - 80f : rDef.Goal;
            ParcelDefaultS = Setup.keep ? 320f : rDef.Parcel;

            Route.LayRoute(Setup.route);
            City.Clear();

            if (_deliveryGate != null) Destroy(_deliveryGate);
            _deliveryGate = City.BuildDeliveryGate(GoalS, rDef.LedIndex);
            _deliveryGate.SetActive(!Setup.keep);
            _goalBeam.transform.position = Route.Pos(GoalS, 0f, 0f);

            WearBrand();

            bool isDay = Setup.day != 0;
            _fogColor = JhatpatMath.HexSrgb(isDay ? "#e9d3c4" : "#43208a");
            _fogDensity = isDay ? 0.0026f : 0.0036f;

            Shader.SetGlobalFloat("_JhatpatDay", isDay ? 1f : 0f);
            Shader.SetGlobalColor("_JhatpatFogColor", _fogColor);
            Shader.SetGlobalFloat("_JhatpatFogDensity", _fogDensity);
            Shader.SetGlobalColor("_JhatpatHemiSky", JhatpatMath.HexSrgb(isDay ? "#ffffff" : "#a596ff"));
            Shader.SetGlobalColor("_JhatpatHemiGround", JhatpatMath.HexSrgb(isDay ? "#e0b49a" : "#a05a96"));
            Shader.SetGlobalFloat("_JhatpatHemiIntensity", isDay ? 3.1f : 1.7f);
            Shader.SetGlobalColor("_JhatpatSunColor", JhatpatMath.HexSrgb("#ffe9dc"));
            Shader.SetGlobalFloat("_JhatpatSunIntensity", 2.1f);
            Shader.SetGlobalFloat("_JhatpatHeadlightIntensity", isDay ? 0f : 60f);

            Mats.Facade.SetTexture("_MainTex", isDay ? Mats.FacadeDayTex : Mats.FacadeNightTex);
            Mats.Skyline.SetTexture("_MainTex", isDay ? Mats.SkylineDayTex : Mats.SkylineNightTex);

            if (_bloom != null)
            {
                _bloom.active = GlowOn;
                _bloom.intensity.value = isDay ? 0.12f : 0.42f;
            }
            UI?.SetVignetteAlpha(isDay ? 0.25f : 1f);
        }

        private void ResetRace()
        {
            Vector2[] grid = { new Vector2(0, 2), new Vector2(-5.4f, 3), new Vector2(5.4f, 3), new Vector2(-6, -4), new Vector2(6, -4), new Vector2(0, -9) };
            for (int i = 0; i < Riders.Length; i++)
            {
                var r = Riders[i];
                r.x = grid[i].x; r.s = grid[i].y; r.v = 0f; r.yaw = 0f; r.lean = 0f; r.st = 0f;
                r.tx = grid[i].x; r.down = 0f; r.ghost = 0f; r.boost = 0f; r.inv = 0f; r.itemAt = 0f;
                r.skill = 0.94f + i * 0.017f; r.think = 0f; r.bombT = 0f; r.bmp = 0f; r.hold = 0f;
                r.fall = null;
                r.Rig.SwapMaterial(null);
                RestBike(r);
            }

            for (int i = 0; i < _traffic.Length; i++)
            {
                _traffic[i].hit = 0f;
                SpawnTraffic(_traffic[i], 60f + i * 26f);
            }
            for (int i = 0; i < _cows.Length; i++)
            {
                _cows[i].hit = 0f;
                _cows[i].near = false;
                _cows[i].s = _cows[i].s0;
                _cows[i].x = _cows[i].x0;
            }
            for (int i = 0; i < _pickups.Length; i++) _pickups[i].Off = false;

            CurrentItem = null;
            _ghost = _boost = _inv = _stealCd = Elapsed = _shake = _boomV = 0f;
            _finalStretchSpoken = false;
            Crashes = 0;
            Carrier = null;
            Claimed = false;
            _bomb = null;
            _aim = -1f;
            _crash = null;
            ParcelS = ParcelDefaultS;
            ParcelX = 0f;

            _bombObj.SetActive(false);
            _bombRing.SetActive(false);
            foreach (var d in _arcDots) d.gameObject.SetActive(false);
            Particles.Clear();

            UI?.ClearRaceOverlays();
            City.Stream(0f, true);
        }

        private static void RestBike(RiderState r)
        {
            r.Rig.BodyRoot.transform.localPosition = Vector3.zero;
            r.Rig.BodyRoot.transform.localRotation = Quaternion.identity;
            r.Rig.RiderRoot.transform.localPosition = Vector3.zero;
            r.Rig.RiderRoot.transform.localRotation = Quaternion.identity;
            r.Rig.Root.SetActive(true);
        }

        private void SpawnTraffic(TrafficState c, float? ahead = null)
        {
            if (!Setup.trafOn) { c.s = -9999f; c.v = 0f; c.dir = 1; return; }
            bool opp = UnityEngine.Random.value < 0.5f;
            float far = ahead ?? (210f + UnityEngine.Random.value * 150f);
            c.dir = opp ? -1 : 1;
            float lane = UnityEngine.Random.value < 0.5f ? 2.5f : 6.6f;
            c.x = (opp ? 1f : -1f) * lane;
            c.s = Me.s + far;
            c.v = c.bv * (0.85f + UnityEngine.Random.value * 0.3f);
            c.hit = 0f; c.vx = 0f; c.vy = 0f; c.y = 0f; c.rz = 0f; c.near = false;

            for (int t = 0; t < 8; t++)
            {
                TrafficState block = null;
                for (int i = 0; i < _traffic.Length; i++)
                {
                    var o = _traffic[i];
                    if (o != c && Mathf.Abs(o.x - c.x) < 2f && Mathf.Abs(o.s - c.s) < (o.l + c.l) * 0.5f + 7f)
                    {
                        block = o; break;
                    }
                }
                if (block == null) break;
                c.s = block.s + (block.l + c.l) * 0.5f + 9f;
            }
            if (c.s > GoalS - 20f) c.s = -9999f;
        }

        /* ==================== Public Screen & Action API ==================== */

        public void EnterMenu()
        {
            Mode = GameModeState.Menu;
            SetupOpen = false;
            SetPause(false);
            _raceRoot.SetActive(false);
            Poster.Root.SetActive(true);
            MainCamera.enabled = false;
            Poster.PosterCam.enabled = true;
            AudioSynth.SetEngine(0f, 0f);
            AudioSynth.SetMusic(Setup.musicOn, false);
            MediaPack?.StopDialogue();
            MediaPack?.SetMusicEnabled(Setup.musicOn);
            MediaPack?.PlayMusic("menu_bengaluru_funk", true);
            UI.ShowMenu();
        }

        public void OpenSetup()
        {
            SetupOpen = true;
            Mode = GameModeState.Setup;
            Poster.Root.SetActive(false);
            Poster.PosterCam.enabled = false;
            MainCamera.enabled = false;
            UI.ShowSetup();
        }

        public void CloseSetup()
        {
            EnterMenu();
        }

        public void StartRace()
        {
            SaveSetup();
            SetupOpen = false;
            ApplySetup();
            ResetRace();

            Mode = GameModeState.Countdown;
            _cd = 3.999f;
            _camYaw = 0f;
            Me.st = 0f;
            SetPause(false);

            Poster.Root.SetActive(false);
            Poster.PosterCam.enabled = false;
            _raceRoot.SetActive(true);
            MainCamera.enabled = true;

            string title = Setup.keep
                ? "Grab the parcel and hold it longer than anyone else."
                : $"Pick up the parcel before other riders and deliver at {JhatpatConfig.Routes[Setup.route].Dest}.";
            string sub = $"Distance to parcel is <b>{Mathf.RoundToInt(ParcelDefaultS)} m</b>";

            UI.ShowRaceHud(TouchMode);
            UI.SetInfoVisible(false);
            ShowTopBanner(title, sub, null, 99f);
            AudioSynth.SetMusic(Setup.musicOn, true);
            MediaPack?.StopDialogue();
            MediaPack?.SetMusicEnabled(Setup.musicOn);
            MediaPack?.PlayMusic(Setup.day != 0 ? "race_sunny_dash" : "race_neon_night", true);
        }

        public void OnMusicPrefChanged()
        {
            MediaPack?.SetMusicEnabled(Setup.musicOn);
            if (Setup.musicOn && (Mode == GameModeState.Menu || Mode == GameModeState.Setup))
                MediaPack?.PlayMusic("menu_bengaluru_funk", true);
        }

        public void SetPause(bool pause)
        {
            Paused = pause;
            UI?.ShowPause(pause);
            MediaPack?.SetPaused(pause);
            if (pause)
            {
                _inSpace = _touchSpace = false;
                _aim = -1f;
                AudioSynth?.SetEngine(0f, 0f);
                AudioSynth?.SetMusic(Setup.musicOn, false);
                UI?.RefreshPauseLabels();
            }
            else if (Mode == GameModeState.Race || Mode == GameModeState.Countdown)
            {
                AudioSynth?.SetMusic(Setup.musicOn, true);
            }
        }

        public void ToggleSound()
        {
            SoundOn = !SoundOn;
            AudioSynth.SetSound(SoundOn);
            MediaPack?.SetSound(SoundOn);
            UI?.RefreshPauseLabels();
        }

        public void CycleCamera()
        {
            CamMode = (CamMode + 1) % 3;
            UI?.RefreshPauseLabels();
        }

        public void CycleZoom()
        {
            ZoomIdx = (ZoomIdx + 1) % 3;
            UI?.RefreshPauseLabels();
        }

        public void ToggleGlow()
        {
            GlowOn = !GlowOn;
            if (_bloom != null) _bloom.active = GlowOn;
            UI?.RefreshPauseLabels();
        }

        public void ToggleStats()
        {
            StatsOn = !StatsOn;
            UI?.SetStatsVisible(StatsOn);
            UI?.RefreshPauseLabels();
        }

        public void HonkHorn()
        {
            if (MediaPack == null || !MediaPack.PlaySfx("horn_scooter", 0.9f))
                AudioSynth.PlayHorn();
        }

        public void SetTouchInput(string control, bool down)
        {
            switch (control)
            {
                case "l": _touchL = down; break;
                case "r": _touchR = down; break;
                case "dn": _touchDn = down; break;
                case "space":
                    if (down && !_touchSpace) UseItem(true);
                    else if (!down && _touchSpace) UseItem(false);
                    _touchSpace = down;
                    break;
            }
        }

        /* ==================== Powerups, Bomb & Parcel ==================== */

        private void ShowTopBanner(string boldTitle, string subtitle, PowerupKind? itemIcon, float dur)
        {
            _topT = dur;
            UI?.ShowTopMessage(boldTitle, subtitle, itemIcon);
        }

        private void ShowShout(string text, float dur = 1.6f)
        {
            _shoutT = dur;
            UI?.ShowShout(text);
        }

        public void GiveItem(PowerupKind kind)
        {
            var def = JhatpatConfig.Items[kind];
            if (kind == PowerupKind.Wings)
            {
                _ghost = def.Duration;
                Me.Rig.SwapMaterial(Mats.Ghost);
                CurrentItem = new ActiveItemState { Kind = kind, TimeLeft = _ghost, MaxTime = _ghost };
            }
            else
            {
                CurrentItem = new ActiveItemState { Kind = kind, TimeLeft = def.Duration, MaxTime = def.Duration };
            }

            ShowTopBanner(def.Name, TouchMode ? def.DescTouch : def.DescDesktop, kind, 3.2f);
            UI?.SetPowerupSlot(kind, 1f);
            if (MediaPack == null || !MediaPack.PlaySfx("powerup_pickup", 0.9f))
            {
                float[] notes = { 660f, 880f, 1320f };
                for (int i = 0; i < notes.Length; i++) AudioSynth.PlayTone(notes[i], 0.12f, "triangle", 0.12f, notes[i], i * 0.06f);
            }
            if (MediaPack != null)
            {
                if (kind == PowerupKind.Wings)
                {
                    MediaPack.PlaySfx("pari_activate", 0.85f);
                    MediaPack.PlayDialogue("papa_ki_pari", true);
                }
                else if (kind == PowerupKind.Bomb)
                {
                    MediaPack.PlayDialogue(UnityEngine.Random.value < 0.7f ? "sutli_bomb" : "diwali_rocket", true);
                }
                else if (kind == PowerupKind.Kaapi)
                {
                    MediaPack.PlayDialogue(UnityEngine.Random.value < 0.65f ? "filter_kaapi" : "garam_chai", true);
                }
            }
        }

        private void DropItem()
        {
            CurrentItem = null;
            UI?.SetPowerupSlot(PowerupKind.None, 0f);
            _aim = -1f;
            _bombRing.SetActive(false);
            foreach (var d in _arcDots) d.gameObject.SetActive(false);
        }

        public void UseItem(bool down)
        {
            if (Mode != GameModeState.Race || _crash != null || CurrentItem == null) return;
            if (CurrentItem.Kind == PowerupKind.Kaapi && down)
            {
                _boost = 3.2f;
                DropItem();
                if (MediaPack == null || !MediaPack.PlaySfx("kaapi_boost", 1f))
                {
                    AudioSynth.PlayNoise(0.7f, 1400f, 0.2f);
                    AudioSynth.PlayTone(200f, 0.6f, "sawtooth", 0.08f, 700f);
                }
                MediaPack?.PlayDialogue("sutta_boost", false);
            }
            else if (CurrentItem.Kind == PowerupKind.Bomb)
            {
                if (down) _aim = 0f;
                else if (_aim >= 0f)
                {
                    ThrowBomb(Me, AimRange(), null);
                    DropItem();
                }
            }
        }

        private float AimRange() => 14f + Mathf.Min(_aim, 1.3f) / 1.3f * 42f;

        private void ThrowBomb(RiderState r, float range, float? targetX)
        {
            float t = 0.55f + range / 60f;
            float tx = targetX ?? (r.x + r.yaw * range * 0.6f);
            _bomb = new BombState
            {
                s = r.s, x = r.x, y = 1.6f,
                vs = r.v + range / t,
                vx = (tx - r.x) / t,
                vy = (0.5f * 18f * t * t - 1.6f) / t,
                By = r
            };
            _bombObj.SetActive(true);
            if (MediaPack == null || !MediaPack.PlaySfx("sutli_throw", 0.95f))
                AudioSynth.PlayTone(500f, 0.2f, "sine", 0.12f, 900f);
        }

        private void ExplodeBomb(BombState b)
        {
            Vector3 p = Route.Pos(b.s, b.x, 0.8f);
            Particles.Puff(p, 70, new[] { "#ffd23a", "#ff8a2a", "#ff4a2a", "#fff2c0" }, 15f, 0.8f, 0.8f);
            Particles.Puff(p, 30, new[] { "#4aff9a", "#ff5ac0" }, 20f, 0.35f, 1.1f);
            Particles.Puff(p, 24, new[] { "#5a4a80", "#7a5a90" }, 5f, 2.2f, 1.7f, 1.6f);
            _boomPosWS = p;
            _boomV = 1f;
            Shader.SetGlobalVector("_JhatpatBoom", new Vector4(b.x, b.s, 1f, 0f));
            _shake = Mathf.Max(_shake, Mathf.Clamp01(1.3f - Mathf.Abs(b.s - Me.s) / 60f));
            if (MediaPack == null || !MediaPack.PlaySfx("sutli_explosion", 1f))
            {
                AudioSynth.PlayNoise(0.8f, 420f, 0.6f);
                AudioSynth.PlayTone(110f, 0.5f, "sine", 0.4f, 32f);
            }

            foreach (var r in Riders)
            {
                if (r == b.By || r.down > 0f) continue;
                bool immune = r == Me ? (_ghost > 0f || _inv > 0f) : (r.ghost > 0f);
                if (!immune && Vector2.Distance(new Vector2(r.s, r.x), new Vector2(b.s, b.x)) < 6.5f)
                {
                    if (r == Me) TriggerWreck(null, "Bombed by " + b.By.Name);
                    else KnockRival(r, b.By);
                }
            }
            foreach (var c in _allObstacles)
            {
                if (c.Kind != "cow" && c.hit <= 0f && Vector2.Distance(new Vector2(c.s, c.x), new Vector2(b.s, b.x)) < 5.5f)
                    TossVehicle(c, 6f);
            }
            _bomb = null;
            _bombObj.SetActive(false);
        }

        private static void TossVehicle(TrafficState c, float power)
        {
            c.hit = 0.01f;
            c.vx = (c.x > 0f ? 1f : -1f) * power * 0.5f;
            c.vy = power;
            c.y = 0f;
            c.rz = UnityEngine.Random.Range(-2f, 2f);
        }

        private void SetCarrier(RiderState r, string customHow = null)
        {
            bool wasMe = Carrier == Me;
            Carrier = r;
            _stealCd = 2.5f;
            if (r == Me)
            {
                string sub = Setup.keep
                    ? "Hold on to it as long as you can"
                    : $"Ride to {JhatpatConfig.Routes[Setup.route].Dest} and don't get bumped";
                ShowTopBanner(customHow ?? "You have the parcel!", sub, null, 3f);
                if (MediaPack == null || !MediaPack.PlaySfx("parcel_fanfare", 0.95f))
                {
                    float[] notes = { 523f, 659f, 784f, 1046f };
                    for (int i = 0; i < notes.Length; i++) AudioSynth.PlayTone(notes[i], 0.18f, "square", 0.09f, notes[i], i * 0.09f);
                }
                MediaPack?.PlayDialogue(customHow != null ? "parcel_snatch" : "parcel_grab", true);
            }
            else if (r != null)
            {
                ShowTopBanner($"{r.Name} has the parcel", $"Ride up beside {r.Name} or throw a bomb to snatch it", null, 3.4f);
                AudioSynth.PlayTone(300f, 0.3f, "square", 0.09f, 160f);
                if (wasMe) MediaPack?.PlayDialogue("parcel_stolen", true);
            }
        }

        private RiderState NearestOtherRival(RiderState exclude)
        {
            RiderState best = null;
            float bestD = float.MaxValue;
            for (int i = 1; i < Riders.Length; i++)
            {
                var o = Riders[i];
                if (o == exclude || o.down > 0f) continue;
                float d = Mathf.Abs(o.s - exclude.s);
                if (d < bestD) { bestD = d; best = o; }
            }
            return best;
        }

        private void KnockRival(RiderState r, RiderState by)
        {
            r.down = 2.6f;
            r.fall = new FallState { t = 0f, y = 1f, vy = 6f, sp = r.v };
            Particles.Puff(Route.Pos(r.s, r.x, 1f), 14, new[] { "#ffe7b0", "#c8b0e0" }, 7f, 0.4f, 0.6f);
            if (by == Me)
            {
                ShowShout(r.Name + " is down!");
                if (MediaPack != null)
                {
                    string[] banter = { "kesari_pichkari", "baap_ka_belt", "hawai_chappal", "nimbu_mirchi", "rival_down" };
                    string[] banterSfx = { "kesari_splat", "belt_whip", "chappal_slap", null, null };
                    int pick = _banterIdx++ % banter.Length;
                    if (!string.IsNullOrEmpty(banterSfx[pick])) MediaPack.PlaySfx(banterSfx[pick], 0.9f);
                    MediaPack.PlayDialogue(banter[pick], true);
                }
            }
            if (Carrier == r)
            {
                if (by == Me && Mathf.Abs(r.s - Me.s) < 70f)
                    SetCarrier(Me, "Snatched it from " + r.Name + "!");
                else
                {
                    var n = NearestOtherRival(r);
                    if (n != null) SetCarrier(n);
                    else { Carrier = null; Claimed = false; ParcelS = Mathf.Min(r.s + 15f, GoalS - 30f); ParcelX = r.x; }
                }
            }
        }

        public void TriggerWreck(TrafficState hitVehicle = null, string msg = null)
        {
            if (_crash != null || Mode != GameModeState.Race) return;
            Crashes++;
            _crash = new CrashState
            {
                t = 0f, sp = Me.v, s = Me.s, x = Me.x,
                ry = UnityEngine.Random.value < 0.5f ? 1f : -1f,
                y = 1.2f, vy = 7.5f, rs = 0f, bv = Me.v * 0.5f,
                side = Me.x > 0f ? -1f : 1f
            };
            ShowShout(msg ?? JhatpatConfig.Shouts[UnityEngine.Random.Range(0, JhatpatConfig.Shouts.Length)], 2f);
            _shake = 1f;
            if (MediaPack == null || !MediaPack.PlaySfx("crash_impact", 1f))
            {
                AudioSynth.PlayNoise(0.5f, 900f, 0.55f);
                AudioSynth.PlayNoise(0.25f, 3500f, 0.25f, 0.05f);
                AudioSynth.PlayTone(160f, 0.35f, "sawtooth", 0.2f, 45f);
            }
            string[] crashLines = { "crash_1", "crash_2", "crash_3" };
            MediaPack?.PlayDialogue(crashLines[UnityEngine.Random.Range(0, crashLines.Length)], true);
            Particles.Puff(Route.Pos(Me.s, Me.x, 0.8f), 40, new[] { "#ffe7b0", "#ffb04a", "#cbb8e8" }, 10f, 0.4f, 0.7f);
            if (hitVehicle != null && hitVehicle.Kind != "cow") TossVehicle(hitVehicle, 2.2f);
            if (CurrentItem != null && CurrentItem.Kind != PowerupKind.Wings) DropItem();
            _aim = -1f;

            if (Carrier == Me)
            {
                var n = NearestOtherRival(Me);
                if (n != null && n.s > Me.s - 120f) SetCarrier(n);
                else { Carrier = null; Claimed = false; ParcelS = Mathf.Min(Me.s + 12f, GoalS - 30f); ParcelX = Me.x; }
            }
        }

        /* ==================== Simulation Loop ==================== */

        private void PollInput()
        {
            var kb = Keyboard.current;
            bool inRace = Mode == GameModeState.Race || Mode == GameModeState.Countdown;

            if (kb != null)
            {
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (UI.IsInfoDialogOpen) UI.CloseInfoDialog();
                    else if (inRace) SetPause(!Paused);
                }
                else if (inRace && kb.pKey.wasPressedThisFrame) SetPause(!Paused);

                if (inRace)
                {
                    if (kb.vKey.wasPressedThisFrame) CycleZoom();
                    if (kb.cKey.wasPressedThisFrame) CycleCamera();
                    if (kb.gKey.wasPressedThisFrame) ToggleGlow();
                    if (kb.iKey.wasPressedThisFrame) ToggleStats();
                    if (kb.mKey.wasPressedThisFrame) ToggleSound();
                    if (kb.hKey.wasPressedThisFrame) HonkHorn();
                }

                if (inRace && !Paused)
                {
                    _inUp = kb.wKey.isPressed || kb.upArrowKey.isPressed;
                    _inDn = kb.sKey.isPressed || kb.downArrowKey.isPressed;
                    _inL  = kb.aKey.isPressed || kb.leftArrowKey.isPressed;
                    _inR  = kb.dKey.isPressed || kb.rightArrowKey.isPressed;
                    bool spNow = kb.spaceKey.isPressed;
                    if (spNow && !_inSpace) UseItem(true);
                    else if (!spNow && _inSpace) UseItem(false);
                    _inSpace = spNow;
                }
                else
                {
                    _inUp = _inDn = _inL = _inR = _inSpace = false;
                }
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus && Mode == GameModeState.Race && !Paused && !Application.isEditor)
            {
                _inUp = _inDn = _inL = _inR = _inSpace = false;
                SetPause(true);
            }
        }

        private void Update()
        {
            if (Riders == null || Poster == null) return;
            PollInput();

            float raw = Time.unscaledDeltaTime;
            if (raw > 0f && raw < 0.5f) _fps = Mathf.Lerp(_fps, 1f / raw, 0.05f);
            float dt = Mathf.Clamp(raw, 0f, 0.05f);

            _time += dt;
            Shader.SetGlobalFloat("_JhatpatTime", _time % 1000f);
            AudioSynth?.SetMusicSuppressed(MediaPack != null && MediaPack.IsPlayingMusic);

            if (Paused) return;

            if (Mode == GameModeState.Menu)
            {
                if (!SetupOpen) Poster.Tick(dt, Setup.brand);
                return;
            }
            if (Mode == GameModeState.Setup) return;

            if (Mode == GameModeState.Countdown)
            {
                int prev = Mathf.FloorToInt(_cd);
                _cd -= dt;
                int now = Mathf.FloorToInt(_cd);
                if (now != prev && now > 0)
                {
                    if (MediaPack == null || !MediaPack.PlaySfx("countdown_beep", 0.9f))
                        AudioSynth.PlayTone(440f, 0.15f, "square", 0.12f);
                }
                UI.SetCountdown(now > 0 ? now.ToString() : "GO!");
                if (_cd <= 1f)
                {
                    Mode = GameModeState.Race;
                    _topT = 0f;
                    UI.HideTopMessage();
                    UI.SetInfoVisible(true);
                    if (MediaPack == null || !MediaPack.PlaySfx("countdown_go", 1f))
                        AudioSynth.PlayTone(880f, 0.4f, "square", 0.14f);
                    MediaPack?.PlayDialogue("race_start", true);
                }
            }
            else if (Mode == GameModeState.Race)
            {
                StepSimulation(dt);
                if (Elapsed > 1.1f) UI.SetCountdown("");
            }
            else if (Mode == GameModeState.End)
            {
                _endT += dt;
                foreach (var r in Riders)
                {
                    r.v = Mathf.Max(0f, r.v - 9f * dt);
                    r.s = Mathf.Min(r.s + r.v * dt, JhatpatConfig.SEND - 90f);
                    r.lean *= 0.95f;
                }
                if (_crash != null) { _crash = null; RestBike(Me); }
                if (_endT > 1.6f && !UI.IsResultsOpen) ShowResultsModal();
            }

            City.Stream(Me.s, false);
            UpdateVisualsAndCamera(dt);
            UpdateHud(dt);

            bool engOn = Mode == GameModeState.Race && _crash == null;
            float targetGain = engOn ? (0.1f + Me.v * 0.0022f) : (Mode == GameModeState.Countdown ? 0.06f : 0f);
            AudioSynth.SetEngine(targetGain, Me.v);
        }

        private void StepRivalAI(RiderState r, float dt)
        {
            if (r.down > 0f)
            {
                r.down -= dt;
                r.v = Mathf.Max(0f, r.v - 28f * dt);
                r.s += r.v * dt;
                var f = r.fall;
                f.t += dt; f.vy -= 18f * dt; f.y = Mathf.Max(0.1f, f.y + f.vy * dt);
                // Rider tumbles forward (+Z in Unity!)
                r.Rig.RiderRoot.transform.localPosition = new Vector3(0f, f.y - 0.9f, f.t * 3f);
                r.Rig.RiderRoot.transform.localRotation = Quaternion.Euler(Mathf.Min(f.t * 6f, Mathf.PI * 1.5f) * Mathf.Rad2Deg, 0f, 0f);
                r.Rig.BodyRoot.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Min(f.t * 5f, Mathf.PI * 0.5f) * Mathf.Rad2Deg);
                r.Rig.BodyRoot.transform.localPosition = new Vector3(0f, 0.15f, 0f);
                if (r.down <= 0f) { r.down = 0f; RestBike(r); r.v = 9f; r.inv = 2f; }
                return;
            }

            r.inv = Mathf.Max(0f, r.inv - dt);
            r.boost = Mathf.Max(0f, r.boost - dt);
            if (r.ghost > 0f && (r.ghost -= dt) <= 0f) r.Rig.SwapMaterial(null);

            float gap = r.s - Me.s;
            float top = 26.2f * r.skill;
            if (gap > 25f) top -= Mathf.Clamp((gap - 25f) * 0.07f, 0f, (Claimed && Carrier != r) ? 8f : 6.5f);
            else if (gap < -15f) top += Mathf.Clamp((-gap - 15f) * 0.09f, 0f, 7f);
            if (Carrier == r) top = Mathf.Min(top, 23.6f) - (gap > 60f ? 3f : 0f);
            if (r.boost > 0f) top += 8f;
            float curv = Mathf.Max(Mathf.Abs(Route.Curvature(r.s)), Mathf.Abs(Route.Curvature(r.s + 18f)));
            if (curv > 0.009f) top = Mathf.Min(top, Mathf.Sqrt(12.5f / curv));

            r.v += Mathf.Clamp(top - r.v, -14f * dt, 9f * dt);

            if ((r.think -= dt) <= 0f)
            {
                r.think = 0.22f + UnityEngine.Random.value * 0.2f;
                float best = 1e9f, bx = r.x;
                float[] lanes = { -7.6f, -4.6f, -1.2f, 1.2f, 4.6f, 7.6f };
                foreach (float lx in lanes)
                {
                    float c = Mathf.Abs(lx - r.x) * 0.5f + (lx > 0f ? 1.6f : 0f) + UnityEngine.Random.value * 0.9f;
                    foreach (var o in _allObstacles)
                    {
                        if (o.hit > 0f) continue;
                        float d = o.s - r.s, rel = r.v - o.v * o.dir;
                        if (d > -3f && d < Mathf.Max(16f, rel * 1.7f) && Mathf.Abs(o.x - lx) < o.w * 0.5f + 1f) c += 60f - d * 0.5f;
                    }
                    foreach (var o in Riders)
                        if (o != r && !(r == Carrier && o == Me) && Mathf.Abs(o.s - r.s) < 5f && Mathf.Abs(o.x - lx) < 1.5f) c += 5f;
                    if (Carrier == Me && Mathf.Abs(gap) < 16f) c += Mathf.Abs(lx - Me.x) * 0.7f;
                    foreach (var med in JhatpatConfig.Medians)
                        if (r.s > med.x - 14f && r.s < med.y && lx * r.x < 0f) c += 80f;
                    if (c < best) { best = c; bx = lx; }
                }
                r.tx = bx;
            }

            float vx = Mathf.Clamp((r.tx - r.x) * 2.2f, -6.5f, 6.5f);
            r.x = Mathf.Clamp(r.x + vx * dt, -8.4f, 8.4f);
            r.yaw = Mathf.Lerp(r.yaw, vx / Mathf.Max(r.v, 8f), dt * 6f);
            r.lean = Mathf.Lerp(r.lean, Mathf.Clamp(-vx * 0.07f - Route.Curvature(r.s) * r.v * r.v * 0.03f, -0.65f, 0.65f), dt * 6f);
            r.s += r.v * dt;

            if (r.ghost <= 0f && r.inv <= 0f)
            {
                foreach (var o in _allObstacles)
                {
                    if (o.hit <= 0f && Mathf.Abs(o.s - r.s) < o.l * 0.5f + 0.8f && Mathf.Abs(o.x - r.x) < o.w * 0.5f + 0.25f)
                    {
                        if (Mathf.Abs(gap) < 140f) KnockRival(r, null);
                        break;
                    }
                }
            }

            foreach (var (ps, pk) in JhatpatConfig.PickupRows)
            {
                if (ps > r.itemAt && r.s > ps)
                {
                    r.itemAt = ps;
                    if (UnityEngine.Random.value < 0.45f)
                    {
                        if (pk == PowerupKind.Wings) { r.ghost = 5f; r.Rig.SwapMaterial(Mats.Ghost); }
                        else if (pk == PowerupKind.Kaapi) r.boost = 2.5f;
                        else r.bombT = 1f + UnityEngine.Random.value * 3f;
                    }
                }
            }

            if (r.bombT > 0f && (r.bombT -= dt) <= 0f)
            {
                RiderState target = null;
                foreach (var o in Riders)
                {
                    if (o == r || o.down > 0f) continue;
                    float ds = o.s - r.s;
                    if (ds > 12f && ds < 48f)
                    {
                        if (target == null || o == Carrier) target = o;
                    }
                }
                if (target != null && _bomb == null && Mathf.Abs(gap) < 130f)
                {
                    float d = target.s - r.s;
                    float tm = 0.55f + d / 60f;
                    ThrowBomb(r, d + (target.v - r.v) * tm + (UnityEngine.Random.value - 0.5f) * 7f, target.x + (UnityEngine.Random.value - 0.5f) * 4f);
                }
            }
        }

        private void StepSimulation(float dt)
        {
            Elapsed += dt;

            // Player scooter physics
            if (_crash == null)
            {
                bool dn = _inDn || _touchDn;
                bool gas = _inUp || (TouchMode && !dn);
                float st = ((_inR || _touchR) ? 1f : 0f) - ((_inL || _touchL) ? 1f : 0f);

                float vm = _boost > 0f ? 39f : 28.5f;
                float accel = dn ? -24f : (gas ? (Me.v < vm ? (_boost > 0f ? 22f : 11f * (1f - Me.v / (vm * 1.25f))) : -9f) : -5f);
                Me.v = Mathf.Clamp(Me.v + accel * dt, 0f, 42f);
                Me.st = Mathf.Lerp(Me.st, st, 1f - Mathf.Exp(-dt * (Mathf.Abs(st) > 0.01f ? 7f : 11f)));

                float kr = Route.Curvature(Me.s);
                float ds = Me.v * Mathf.Cos(Me.yaw) / (1f - Mathf.Clamp(kr * Me.x, -0.5f, 0.5f));
                bool brk = dn && Me.v > 9f;
                float rate = 2.05f * Mathf.Min(1f, Me.v / 7f) / (1f + Me.v / 24f) * (brk ? 1.35f : 1f);
                float free = 1f - Mathf.Min(1f, Mathf.Abs(Me.st) * 1.4f);
                float turn = Me.st * rate;

                Me.yaw += (turn - kr * ds * (1f - 0.28f * free)) * dt;
                Me.yaw *= Mathf.Exp(-dt * (0.3f + 1.9f * free));
                Me.yaw = Mathf.Clamp(Me.yaw, -0.85f, 0.85f);

                bool hard = Mathf.Abs(Me.st) > 0.8f && Me.v > 17f;
                float worldTurn = turn + kr * ds * 0.28f * free;
                Me.lean = Mathf.Lerp(Me.lean, Mathf.Clamp(-worldTurn * Me.v * 0.028f, -0.72f, 0.72f), 1f - Mathf.Exp(-dt * 7f));
                if (hard) Me.v -= 2.2f * dt;

                _skid = Mathf.Max(0f, _skid - dt);
                if (((brk && Mathf.Abs(Me.st) > 0.5f) || (hard && Mathf.Abs(kr) > 0.012f)) && _skid <= 0f)
                {
                    _skid = 0.07f;
                    Particles.Puff(Route.Pos(Me.s - 0.7f, Me.x, 0.15f), 2, new[] { "#cdbbe0", "#8f7bb0" }, 1.6f, 0.35f, 0.6f);
                    AudioSynth.PlayNoise(0.09f, 2600f, 0.05f, 0f, "bandpass");
                }

                float ps = Me.s;
                Me.x += Me.v * Mathf.Sin(Me.yaw) * dt;
                Me.s += ds * dt;

                // Kerb wall bounce & sparks
                if (Mathf.Abs(Me.x) > 8.35f)
                {
                    float o = Mathf.Sign(Me.x);
                    float hit = Me.v * Mathf.Sin(Me.yaw) * o;
                    Me.x = o * 8.35f;
                    if (hit > 0f)
                    {
                        if (hit > 6f)
                        {
                            _shake = Mathf.Max(_shake, Mathf.Min(0.5f, hit * 0.035f));
                            AudioSynth.PlayNoise(0.14f, 900f, 0.3f);
                            Me.v *= 1f - Mathf.Min(0.35f, hit * 0.022f);
                        }
                        Me.yaw = -o * Mathf.Min(0.1f, hit * 0.012f);
                    }
                    if (Me.v > 13f)
                    {
                        Me.v -= 14f * dt;
                        if (UnityEngine.Random.value < 0.5f)
                            Particles.Puff(Route.Pos(Me.s, Me.x + o * 0.4f, 0.4f), 2, new[] { "#ffd27a", "#ffffff" }, 5f, 0.16f, 0.35f);
                    }
                }

                // Medians
                foreach (var med in JhatpatConfig.Medians)
                {
                    if (Me.s > med.x - 1f && Me.s < med.y + 0.5f && Mathf.Abs(Me.x) < 0.75f && _ghost <= 0f)
                    {
                        if (ps <= med.x - 1f && _inv <= 0f && Me.v > 9f) { TriggerWreck(); return; }
                        Me.x = Me.x < 0f ? -0.75f : 0.75f;
                        Me.v -= 8f * dt;
                    }
                }

                // Obstacles collision
                if (_ghost <= 0f && _inv <= 0f)
                {
                    foreach (var o in _allObstacles)
                    {
                        if (o.hit <= 0f && Mathf.Abs(o.s - Me.s) < o.l * 0.5f + 0.75f && Mathf.Abs(o.x - Me.x) < o.w * 0.5f + 0.26f)
                        {
                            float rel = Mathf.Abs(Me.v - o.v * o.dir);
                            if (rel < 7f)
                            {
                                if (o.s > Me.s) Me.v = Mathf.Min(Me.v, Mathf.Max(0f, o.v * o.dir - 1f));
                                Me.x += (Me.x > o.x ? 1f : -1f) * 3f * dt;
                            }
                            else { TriggerWreck(o); break; }
                        }
                    }
                }

                // Near-miss honks
                foreach (var o in _traffic)
                {
                    float d = o.s - Me.s;
                    if (!o.near && Mathf.Abs(d) < 2f && Mathf.Abs(o.x - Me.x) < o.w * 0.5f + 1.3f && Me.v > 20f && _ghost <= 0f && o.hit <= 0f)
                    {
                        o.near = true;
                        if (UnityEngine.Random.value < 0.6f) HonkHorn();
                    }
                    if (Mathf.Abs(d) > 30f) o.near = false;
                }

                // Near-miss cow reaction
                foreach (var c in _cows)
                {
                    float d = c.s - Me.s;
                    if (!c.near && Mathf.Abs(d) < 6f && Mathf.Abs(c.x - Me.x) < 3.6f && Me.v > 12f)
                    {
                        c.near = true;
                        MediaPack?.PlayDialogue("near_miss_cow", false);
                    }
                    if (Mathf.Abs(d) > 40f) c.near = false;
                }

                // Final 500m sprint encouragement
                if (!Setup.keep && !_finalStretchSpoken && Carrier == Me && (GoalS - Me.s) <= 500f && (GoalS - Me.s) > 100f)
                {
                    _finalStretchSpoken = true;
                    MediaPack?.PlayDialogue("final_stretch", false);
                }

                // Rider bumps
                for (int i = 1; i < Riders.Length; i++)
                {
                    var r = Riders[i];
                    if (r.down <= 0f && Mathf.Abs(r.s - Me.s) < 1.9f && Mathf.Abs(r.x - Me.x) < 0.95f && _ghost <= 0f && r.ghost <= 0f)
                    {
                        float d = Me.x > r.x ? 1f : -1f;
                        Me.x += d * 4f * dt;
                        r.x -= d * 5f * dt;
                        if (r.bmp < Elapsed) { r.bmp = Elapsed + 0.6f; AudioSynth.PlayNoise(0.1f, 1500f, 0.2f); }
                        if (_stealCd <= 0f && Carrier == Me) SetCarrier(r);
                    }
                }

                // Snatch parcel from rival carrier
                if (Carrier != null && Carrier != Me && _stealCd <= 0f && Carrier.down <= 0f
                    && Mathf.Abs(Carrier.s - Me.s) < 3.4f && Mathf.Abs(Carrier.x - Me.x) < 1.9f)
                {
                    string n = Carrier.Name;
                    AudioSynth.PlayNoise(0.12f, 1500f, 0.25f);
                    SetCarrier(Me, "Snatched it from " + n + "!");
                    _stealCd = 4f;
                }

                // Pickups
                foreach (var p in _pickups)
                {
                    if (!p.Off && Mathf.Abs(p.s - Me.s) < 1.6f && Mathf.Abs(p.x - Me.x) < 1.35f)
                    {
                        p.Off = true;
                        if (CurrentItem == null || CurrentItem.Kind != PowerupKind.Wings)
                        {
                            GiveItem(p.Kind);
                            Particles.Puff(Route.Pos(p.s, p.x, 1.4f), 16, new[] { JhatpatConfig.Items[p.Kind].AccentHex, "#ffffff" }, 6f, 0.3f, 0.5f);
                        }
                    }
                }
            }
            else
            {
                var c = _crash;
                c.t += dt;
                c.vy -= 16f * dt;
                c.y += c.vy * dt;
                if (c.y < 0.25f)
                {
                    if (c.vy < -3f)
                    {
                        Particles.Puff(Route.Pos(c.s + c.rs, c.x, 0.2f), 8, new[] { "#bba4d0", "#ffe7b0" }, 4f, 0.35f, 0.5f);
                        AudioSynth.PlayNoise(0.12f, 500f, 0.3f);
                    }
                    c.y = 0.25f; c.vy *= -0.32f; c.sp *= 0.6f;
                }
                c.sp = Mathf.Max(0f, c.sp - 9f * dt);
                c.rs += c.sp * 0.55f * dt;
                c.bv = Mathf.Max(0f, c.bv - 13f * dt);
                Me.s += c.bv * dt;
                Me.v = 0f;

                if (c.t > 2.7f)
                {
                    Me.s = Mathf.Max(Me.s, c.s);
                    Me.x = -4.6f; Me.v = 8f; Me.st = Me.yaw = Me.lean = 0f;
                    _crash = null; _inv = 2.4f;
                    RestBike(Me);
                }
            }

            _inv = Mathf.Max(0f, _inv - dt);
            _boost = Mathf.Max(0f, _boost - dt);
            _stealCd -= dt;

            if (_ghost > 0f && (_ghost -= dt) <= 0f)
            {
                _ghost = 0f;
                Me.Rig.SwapMaterial(null);
                if (CurrentItem?.Kind == PowerupKind.Wings) DropItem();
                _inv = Mathf.Max(_inv, 0.8f);
                AudioSynth.PlayTone(700f, 0.3f, "triangle", 0.1f, 300f);
            }

            if (CurrentItem != null)
            {
                CurrentItem.TimeLeft -= dt;
                UI?.SetPowerupSlot(CurrentItem.Kind, Mathf.Clamp01(CurrentItem.TimeLeft / CurrentItem.MaxTime));
                if (CurrentItem.TimeLeft <= 0f && CurrentItem.Kind != PowerupKind.Wings && _aim < 0f) DropItem();
            }

            if (_aim >= 0f) _aim += dt;

            // Rivals AI
            for (int i = 1; i < Riders.Length; i++) StepRivalAI(Riders[i], dt);

            // Traffic vehicles
            foreach (var c in _traffic)
            {
                if (c.hit > 0f)
                {
                    c.hit += dt;
                    c.vy -= 16f * dt;
                    c.y = Mathf.Max(0f, c.y + c.vy * dt);
                    c.x += c.vx * dt;
                    c.vx *= 0.985f;
                    c.v *= 0.97f;
                    c.s += c.v * c.dir * dt;
                    c.ry = c.y > 0f ? c.ry + c.rz * dt : c.ry * 0.9f;
                    if (c.hit > 3.5f && Mathf.Abs(c.s - Me.s) > 40f) SpawnTraffic(c);
                    continue;
                }
                float v = c.v;
                foreach (var o in _traffic)
                {
                    if (o != c && o.dir == c.dir && Mathf.Abs(o.x - c.x) < 1.6f)
                    {
                        float d = (o.s - c.s) * c.dir;
                        if (d > 0f && d < (o.l + c.l) * 0.5f + 4f) v = Mathf.Min(v, o.v * 0.95f);
                    }
                }
                c.s += v * c.dir * dt;
                if (Setup.trafOn && (c.s < Me.s - 55f || c.s > Me.s + 420f)) SpawnTraffic(c);
            }

            // Swaying cows
            foreach (var c in _cows)
                if (Mathf.Abs(c.s - Me.s) < 150f) c.x = c.x0 + Mathf.Sin(Elapsed * 0.25f + c.s0) * 1.6f;

            // Parcel claim
            if (!Claimed)
            {
                var sorted = new List<RiderState>(Riders);
                sorted.Sort((a, b) => b.s.CompareTo(a.s));
                foreach (var r in sorted)
                {
                    if (r.down <= 0f && !(r == Me && _crash != null) && r.s >= ParcelS)
                    {
                        Claimed = true;
                        Particles.Puff(Route.Pos(ParcelS, ParcelX, 1.5f), 40, new[] { "#ffd21f", "#ffffff" }, 9f, 0.4f, 0.9f);
                        SetCarrier(r);
                        break;
                    }
                }
            }

            // Finish conditions
            if (Setup.keep)
            {
                if (Carrier != null) Carrier.hold += dt;
                if (Elapsed >= JhatpatConfig.KEEP_DURATION)
                {
                    RiderState best = Riders[0];
                    for (int i = 1; i < Riders.Length; i++) if (Riders[i].hold > best.hold) best = Riders[i];
                    FinishRace(best == Me, best);
                    return;
                }
            }
            else if (Carrier != null && Carrier.s >= GoalS)
            {
                FinishRace(Carrier == Me, Carrier);
                return;
            }

            // Flying Sutli bomb
            if (_bomb != null)
            {
                var b = _bomb;
                b.s += b.vs * dt;
                b.x = Mathf.Clamp(b.x + b.vx * dt, -9f, 9f);
                b.vy -= 18f * dt;
                b.y += b.vy * dt;
                _bombObj.transform.position = Route.Pos(b.s, b.x, b.y);
                _bombObj.transform.Rotate(9f * Mathf.Rad2Deg * dt, 0f, 0f, Space.Self);
                Particles.Puff(_bombObj.transform.position, 1, new[] { "#ffd23a", "#ff8a2a" }, 1f, 0.22f, 0.4f);
                if (b.y <= 0.2f) ExplodeBomb(b);
            }
        }

        private RiderState _winnerRef;
        private void FinishRace(bool won, RiderState who)
        {
            _win = won;
            _winnerRef = who;
            Mode = GameModeState.End;
            _endT = 0f;
            if (won)
            {
                MediaPack?.PlayMusic("victory_dhol_bhangra", false);
                if (MediaPack == null || !MediaPack.PlaySfx("win_fanfare", 0.95f))
                {
                    float[] notes = { 523f, 659f, 784f, 1046f, 1318f };
                    for (int i = 0; i < notes.Length; i++) AudioSynth.PlayTone(notes[i], 0.3f, "square", 0.1f, notes[i], i * 0.12f);
                }
                MediaPack?.PlayDialogue("race_win", true);
                for (int i = 0; i < 5; i++)
                    Particles.Puff(Route.Pos(GoalS + i * 4f, (i - 2) * 4f, 4f), 30, new[] { "#ffd21f", "#ff5ac0", "#4affc0", "#8b7bff" }, 12f, 0.4f, 1.8f);
            }
            else
            {
                MediaPack?.StopMusic();
                if (MediaPack == null || !MediaPack.PlaySfx("lose_wah", 0.95f))
                    AudioSynth.PlayTone(300f, 0.8f, "sawtooth", 0.12f, 90f);
                MediaPack?.PlayDialogue("race_lose", true);
            }
            UI.SetInfoVisible(false);
            UI.SetPowerupSlot(PowerupKind.None, 0f);
            UI.SetPickupLabel(false, "", Vector2.zero);
        }

        private void ShowResultsModal()
        {
            var sorted = new List<RiderState>(Riders);
            sorted.Sort((a, b) => b.s.CompareTo(a.s));
            int rank = sorted.IndexOf(Me) + 1;
            int pay = _win
                ? (Setup.keep ? Mathf.FloorToInt(Me.hold * 3f) : Mathf.Max(40, Mathf.FloorToInt(320f - Elapsed * 0.6f - Crashes * 15f)))
                : 0;

            float best = 0f;
            if (!Setup.keep)
            {
                string bk = "jhatpat-best-" + Setup.route;
                best = PlayerPrefs.GetFloat(bk, 0f);
                if (_win && (best <= 0f || Elapsed < best))
                {
                    best = Elapsed;
                    PlayerPrefs.SetFloat(bk, best);
                    PlayerPrefs.Save();
                }
            }

            string h = Setup.keep ? (_win ? "Parcel king!" : "Time up!") : (_win ? "Delivered!" : "Too late!");
            string sub = Setup.keep
                ? (_win ? $"Nobody held on like {MyName}" : $"{_winnerRef.Name} held it longest")
                : (_win ? $"Five stars for {MyName}" : $"{_winnerRef.Name} delivered it first");

            var rows = new List<(string, string)>();
            if (Setup.keep)
            {
                float bestRival = 0f;
                for (int i = 1; i < Riders.Length; i++) bestRival = Mathf.Max(bestRival, Riders[i].hold);
                rows.Add(("You held it", JhatpatMath.FormatClock(Me.hold)));
                rows.Add(("Best rival", JhatpatMath.FormatClock(bestRival)));
            }
            else
            {
                rows.Add(("Time", JhatpatMath.FormatClock(Elapsed)));
            }
            rows.Add(("Road position", $"{rank} of 6"));
            rows.Add(("Crashes", Crashes.ToString()));
            rows.Add(("Earned", $"₹{pay}"));
            if (best > 0f) rows.Add(("Best delivery", JhatpatMath.FormatClock(best)));

            UI.ShowResults(h, sub, rows);
        }

        /* ==================== Visual Placement & Camera ==================== */

        private bool PlaceOnRoad(float s, float x, float y, GameObject root, GameObject shadow)
        {
            bool vis = s > Me.s - 60f && s < Me.s + 430f && s < JhatpatConfig.SEND - 20f;
            root.SetActive(vis);
            shadow.SetActive(vis && y <= 2f);
            if (vis)
            {
                root.transform.position = Route.Pos(s, x, y);
                shadow.transform.position = Route.Pos(s, x, 0.04f);
                shadow.transform.rotation = Quaternion.Euler(-Route.Slope(s) * Mathf.Rad2Deg, Route.Heading(s) * Mathf.Rad2Deg, 0f);
            }
            return vis;
        }

        private void UpdateVisualsAndCamera(float dt)
        {
            // Riders
            foreach (var r in Riders)
            {
                PlaceOnRoad(r.s, r.x, 0f, r.Rig.Root, r.Shadow);
                float pitchDeg = -Route.Slope(r.s) * Mathf.Rad2Deg;
                float yawDeg   = (Route.Heading(r.s) + r.yaw) * Mathf.Rad2Deg;
                float rollDeg  = r.lean * Mathf.Rad2Deg;
                r.Rig.Root.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f) * Quaternion.Euler(pitchDeg, 0f, rollDeg);
            }

            if (_crash != null)
            {
                var c = _crash;
                Me.Rig.Root.transform.rotation = Quaternion.Euler(0f, Route.Heading(Me.s) * Mathf.Rad2Deg, 0f);
                float f = Mathf.Min(1f, c.t * 3f);
                Me.Rig.BodyRoot.transform.localRotation = Quaternion.Euler(0f, -c.ry * Mathf.Min(c.t * 4f, 2.2f) * Mathf.Rad2Deg, f * 90f);
                Me.Rig.BodyRoot.transform.localPosition = new Vector3(0f, 0.22f * f, 0f);
                float rs = c.s + c.rs - Me.s;
                Me.Rig.RiderRoot.transform.localPosition = new Vector3(0f, c.t > 1.8f ? Mathf.Lerp(c.y - 0.6f, -0.45f, JhatpatMath.Smoothstep(1.8f, 2.4f, c.t)) : c.y - 0.6f * f, Mathf.Max(0f, rs));
                float tumble = c.t < 1.8f ? Mathf.Min(c.t * 5f, Mathf.PI * 2f - 1.35f) : Mathf.Lerp(Mathf.PI * 2f - 1.35f, Mathf.PI * 2f, JhatpatMath.Smoothstep(1.8f, 2.4f, c.t));
                Me.Rig.RiderRoot.transform.localRotation = Quaternion.Euler(tumble * Mathf.Rad2Deg, 0f, 0f);
            }
            else
            {
                bool blinkHide = _inv > 0f && _ghost <= 0f && (Mathf.FloorToInt(_time * 12f) & 1) != 0;
                Me.Rig.Root.SetActive(!blinkHide);
                Me.Rig.RiderRoot.transform.localRotation = Quaternion.Euler(0f, Me.st * 0.12f * Mathf.Rad2Deg, Me.lean * 0.28f * Mathf.Rad2Deg);
            }

            foreach (var r in Riders)
            {
                float targetForkRad = r == Me
                    ? (_crash != null ? -0.5f : Me.st * 0.42f / (1f + Me.v * 0.03f))
                    : (r.down > 0f ? -0.5f : Mathf.Clamp(-r.lean * 0.4f, -0.3f, 0.3f));
                var fk = r.Rig.ForkRoot.transform;
                float cur = Mathf.DeltaAngle(0f, fk.localEulerAngles.y) * Mathf.Deg2Rad;
                fk.localRotation = Quaternion.Euler(0f, Mathf.Lerp(cur, targetForkRad, Mathf.Min(1f, dt * 12f)) * Mathf.Rad2Deg, 0f);
            }

            // Traffic & Cows
            foreach (var c in _traffic)
            {
                if (PlaceOnRoad(c.s, c.x, c.y, c.Root, c.Shadow))
                {
                    float pitch = -Route.Slope(c.s) * c.dir * Mathf.Rad2Deg;
                    float yaw = Route.Heading(c.s) * Mathf.Rad2Deg + (c.dir < 0 ? 180f : 0f);
                    c.Root.transform.rotation = Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(pitch, 0f, c.ry * Mathf.Rad2Deg);
                }
            }
            foreach (var c in _cows)
            {
                if (PlaceOnRoad(c.s, c.x, 0f, c.Root, c.Shadow))
                    c.Root.transform.rotation = Quaternion.Euler(0f, (Route.Heading(c.s) - c.ry) * Mathf.Rad2Deg, 0f);
            }

            // Pickups (billboarded toward camera)
            PickupState nearPick = null;
            foreach (var p in _pickups)
            {
                bool v = !p.Off && p.s > Me.s - 5f && p.s < Me.s + 330f;
                p.Root.SetActive(v);
                if (v)
                {
                    p.Root.transform.position = Route.Pos(p.s, p.x, 1.5f + Mathf.Sin(_time * 3f + p.x) * 0.13f);
                    if (nearPick == null && p.s > Me.s + 6f) nearPick = p;
                }
            }

            // Parcel & Beams
            bool parcelVis = Mode != GameModeState.End || Carrier != null;
            if (!Claimed)
            {
                _parcelObj.SetActive(parcelVis);
                _parcelObj.transform.position = Route.Pos(ParcelS, ParcelX, 1.5f + Mathf.Sin(_time * 2.5f) * 0.2f);
                _parcelObj.transform.localScale = Vector3.one * 1.3f;
            }
            else if (Carrier != null)
            {
                bool show = parcelVis && !(_crash != null && Carrier == Me);
                _parcelObj.SetActive(show);
                float hOff = Carrier == Me ? 2.3f : 2.9f + Mathf.Sin(_time * 4f) * 0.12f;
                _parcelObj.transform.position = Route.Pos(Carrier.s, Carrier.x, hOff);
                _parcelObj.transform.localScale = Vector3.one * (Carrier == Me ? 0.42f : 0.75f);
            }
            else _parcelObj.SetActive(false);

            _parcelObj.transform.rotation = Quaternion.Euler(0f, _time * 1.6f * Mathf.Rad2Deg, 0f);
            bool pbVis = !Claimed || (Carrier != null && Carrier != Me);
            _parcelBeam.SetActive(pbVis);
            _parcelBeam.transform.position = _parcelObj.transform.position - new Vector3(0f, 1.3f, 0f);
            _parcelBeam.transform.localScale = Claimed ? new Vector3(0.35f, 0.4f, 0.35f) : Vector3.one;

            _goalBeam.SetActive(!Setup.keep && Me.s > GoalS - 700f);
            float gAlpha = 0.05f + 0.25f * JhatpatMath.Smoothstep(30f, 220f, GoalS - Me.s);
            Mats.GoalBeam.SetColor("_Color", JhatpatMaterials.WithAlpha(JhatpatMath.HexSrgb("#3dffb0"), gAlpha));

            // Bomb aiming arc
            bool aiming = _aim >= 0f;
            _bombRing.SetActive(aiming);
            for (int i = 0; i < _arcDots.Length; i++) _arcDots[i].gameObject.SetActive(aiming);
            if (aiming)
            {
                float R = AimRange(), t = 0.55f + R / 60f, vy = (0.5f * 18f * t * t - 1.6f) / t;
                for (int i = 0; i < 24; i++)
                {
                    float u = (i / 23f) * t;
                    _arcDots[i].position = Route.Pos(Me.s + R * u / t, Mathf.Clamp(Me.x + Me.yaw * R * 0.6f * u / t, -9f, 9f), 1.6f + vy * u - 9f * u * u);
                }
                _bombRing.transform.position = Route.Pos(Me.s + R, Mathf.Clamp(Me.x + Me.yaw * R * 0.6f, -9f, 9f), 0.15f);
            }

            // Road & actor shader lights
            Shader.SetGlobalVector("_JhatpatPlayerLight", new Vector4(Me.x, Me.s, Me.yaw * 1.1f, _crash != null ? 0f : 1f));
            float curGho = Shader.GetGlobalFloat("_JhatpatGhost");
            Shader.SetGlobalFloat("_JhatpatGhost", Mathf.Lerp(curGho, _ghost > 0f ? 1f : 0f, Mathf.Min(1f, dt * 6f)));
            Shader.SetGlobalVector("_JhatpatHeadlightPos", Route.Pos(Me.s + 4f, Me.x, 2f));
            Shader.SetGlobalColor("_JhatpatHeadlightColor", JhatpatMath.HexSrgb(_ghost > 0f ? "#55ffff" : "#fff0d8"));

            for (int i = 0; i < 6; i++)
            {
                var r = Riders[i];
                _redLights[i] = new Vector4(r.x, r.s, r == Me ? ((_inDn || _touchDn) ? 1.1f : 0.55f) : 0.7f, 0f);
            }
            var nearTraf = new List<TrafficState>();
            foreach (var c in _traffic)
                if (c.dir > 0 && c.s > Me.s - 10f && c.s < Me.s + 90f) nearTraf.Add(c);
            nearTraf.Sort((a, b) => a.s.CompareTo(b.s));
            for (int i = 6; i < 8; i++)
            {
                if (i - 6 < nearTraf.Count)
                {
                    var c = nearTraf[i - 6];
                    _redLights[i] = new Vector4(c.x, c.s - c.l * 0.5f + 1f, 0.8f, 0f);
                }
                else _redLights[i] = new Vector4(0f, -999f, 0f, 0f);
            }
            Shader.SetGlobalVectorArray("_JhatpatRedLights", _redLights);

            _boomV = Mathf.Max(0f, _boomV - dt * 1.8f);
            Shader.SetGlobalVector("_JhatpatBoomPos", _boomPosWS);
            Shader.SetGlobalFloat("_JhatpatBoomIntensity", _boomV);
            var bv = Shader.GetGlobalVector("_JhatpatBoom");
            bv.z = _boomV;
            Shader.SetGlobalVector("_JhatpatBoom", bv);

            // Camera positioning (exact Chase / Side / Bonnet + Crash + End orbit)
            Vector3 tP, tL;
            float zd = JhatpatConfig.ZoomDistances[ZoomIdx];
            if (_crash != null)
            {
                var c = _crash;
                tP = Route.Pos(Me.s - 1.5f + c.t * 0.6f, Me.x + c.side * 7.8f, 2.3f);
                tL = Route.Pos(c.s + c.rs * 0.5f + (Me.s - c.s) * 0.5f, Me.x, 1.2f);
            }
            else if (Mode == GameModeState.End)
            {
                float a = _endT * 0.35f + 0.5f;
                tP = Route.Pos(Me.s + Mathf.Cos(a) * 7f, Mathf.Clamp(Me.x + Mathf.Sin(a) * 6f, -8f, 8f), 2.4f);
                tL = Route.Pos(Me.s, Me.x, 1.3f);
            }
            else
            {
                float u = Mode == GameModeState.Countdown ? JhatpatMath.Smoothstep(3.6f, 0.6f, _cd) : 1f;
                float fast = Me.v / 40f;
                _camX = Mathf.Lerp(_camX, Me.x * 0.9f, 1f - Mathf.Exp(-dt * 7f));
                _camYaw = Mathf.Lerp(_camYaw, Me.yaw, 1f - Mathf.Exp(-dt * 5.5f));
                float CS = Mathf.Cos(_camYaw), SN = Mathf.Sin(_camYaw);

                if (CamMode == 0)
                {
                    float D = Mathf.Lerp(17f, 5.6f * zd + fast * 1.1f, u);
                    tP = Route.Pos(Me.s - D * CS, Mathf.Clamp(Me.x - D * SN * 0.85f, -10f, 10f), Mathf.Lerp(8.6f, 2.75f + (zd - 1f) * 1.3f, u));
                    float A = Mathf.Lerp(3f, 9f, u);
                    tL = Route.Pos(Me.s + A * CS, Me.x + A * SN, Mathf.Lerp(1f, 1.55f, u));
                }
                else if (CamMode == 1)
                {
                    tP = Route.Pos(Me.s - 2.5f * zd, Me.x + (Me.x > 0f ? -5.5f : 5.5f) * zd, 2f);
                    tL = Route.Pos(Me.s + 3f, Me.x, 1.3f);
                }
                else
                {
                    tP = Route.Pos(Me.s - 0.1f, Me.x, 1.95f);
                    tL = Route.Pos(Me.s + 14f * Mathf.Cos(Me.yaw), Me.x + 14f * Mathf.Sin(Me.yaw), 1.2f);
                }
            }

            float smK = _crash != null ? 1f - Mathf.Exp(-dt * 3.2f)
                      : (Mode == GameModeState.End ? 1f - Mathf.Exp(-dt * 2.5f)
                      : (_camHold > 0f ? 1f - Mathf.Exp(-dt * 7f) : 1f));
            _camP = Vector3.Lerp(_camP, tP, smK);
            _camL = Vector3.Lerp(_camL, tL, smK);
            _camHold = (_crash != null || Mode == GameModeState.End) ? 0.9f : Mathf.Max(0f, _camHold - dt);

            Vector3 finalCamP = _camP;
            if (_shake > 0f)
            {
                _shake = Mathf.Max(0f, _shake - dt * 1.7f);
                finalCamP.x += (UnityEngine.Random.value - 0.5f) * _shake * 0.5f;
                finalCamP.y += (UnityEngine.Random.value - 0.5f) * _shake * 0.5f;
            }
            float minY = Route.Elevation(Me.s) + 0.6f;
            if (finalCamP.y < minY) finalCamP.y = minY;

            MainCamera.transform.position = finalCamP;
            MainCamera.transform.LookAt(_camL);
            if (CamMode == 0 && _crash == null && Mode == GameModeState.Race)
                MainCamera.transform.Rotate(0f, 0f, Me.lean * 0.16f * Mathf.Rad2Deg, Space.Self);

            float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
            float port = aspect < 1f ? 16f : 0f;
            float fv = 57f + port + (Mode == GameModeState.Race ? Me.v * 0.27f : 4f) + (_boost > 0f ? 9f : 0f);
            MainCamera.fieldOfView = Mathf.Lerp(MainCamera.fieldOfView, fv, Mathf.Min(1f, dt * 4f));

            // Hide rider in Bonnet view
            Me.Rig.RiderRoot.SetActive(!(CamMode == 2 && _crash == null));

            // Face pickups cleanly toward camera
            Quaternion camRot = MainCamera.transform.rotation;
            foreach (var p in _pickups)
                if (p.Root.activeSelf) p.Root.transform.rotation = camRot;

            // Sky & sun follow camera (sun shining slightly from behind-above camera matching Three.js sun)
            _skyRoot.transform.position = new Vector3(finalCamP.x, 0f, finalCamP.z);
            Vector3 sunDir = (-MainCamera.transform.forward + new Vector3(0.25f, 0.9f, 0f)).normalized;
            Shader.SetGlobalVector("_JhatpatSunDir", new Vector4(sunDir.x, sunDir.y, sunDir.z, 0f));

            // World-projected pickup name label
            bool showLab = nearPick != null && Mode == GameModeState.Race && (nearPick.s - Me.s) < 150f && _crash == null;
            if (showLab)
            {
                Vector3 sp = MainCamera.WorldToScreenPoint(Route.Pos(nearPick.s, nearPick.x, 3f));
                if (sp.z > 0f) UI.SetPickupLabel(true, JhatpatConfig.Items[nearPick.Kind].Name, new Vector2(sp.x, sp.y));
                else UI.SetPickupLabel(false, "", Vector2.zero);
            }
            else UI.SetPickupLabel(false, "", Vector2.zero);

            Particles.Tick(dt, MainCamera);
        }

        private void UpdateHud(float dt)
        {
            if (_topT > 0f && (_topT -= dt) <= 0f) UI.HideTopMessage();
            if (_shoutT > 0f && (_shoutT -= dt) <= 0f) UI.HideShout();

            if ((_hudT -= dt) > 0f) return;
            _hudT = 0.06f;

            // Upcoming sharp turn indicator
            float turnK = 0f;
            int turnD = 0;
            if (Mode == GameModeState.Race && _crash == null)
            {
                for (turnD = 0; turnD < 120; turnD += 6)
                {
                    turnK = Route.Curvature(Me.s + turnD);
                    if (Mathf.Abs(turnK) > 0.0115f) break;
                }
            }
            bool showTurn = Mathf.Abs(turnK) > 0.0115f;
            UI.SetTurnIndicator(showTurn, turnK > 0f, showTurn ? (turnK > 0f ? "Right" : "Left") + " turn" + (turnD > 12 ? $" · {turnD} m" : "") : "");

            // Minimap + Speedometer
            Minimap.Render(Route, Me, Riders, Carrier, Claimed, ParcelS, ParcelX, GoalS);
            UI.SetSpeed(Mathf.RoundToInt(Me.v * 2.9f));

            // Race Info Cards
            string i1, i2, i3, i4, i5, i8;
            if (!Claimed)
            {
                i1 = "Find the parcel";
                i2 = "Unclaimed";
                i3 = "Parcel";
                i4 = JhatpatMath.FormatMeters(ParcelS - Me.s);
            }
            else
            {
                bool mine = Carrier == Me;
                i1 = mine ? (Setup.keep ? "Guard the parcel" : "Deliver the parcel") : "Get the parcel back";
                i2 = mine ? "You have it" : ((Carrier?.Name ?? "") + " has it");
                i3 = mine ? "Riders behind" : "Carrier";
                if (mine)
                {
                    int behind = 0;
                    for (int i = 1; i < Riders.Length; i++) if (Riders[i].s < Me.s) behind++;
                    i4 = $"{behind} of 5";
                }
                else i4 = JhatpatMath.FormatMeters(Mathf.Abs((Carrier?.s ?? 0f) - Me.s));
            }
            i8 = Setup.keep ? "You held it" : "Delivery";
            i5 = Setup.keep ? JhatpatMath.FormatClock(Me.hold) : JhatpatMath.FormatMeters(GoalS - Me.s);
            if (Setup.keep) i1 += " · " + JhatpatMath.FormatClock(JhatpatConfig.KEEP_DURATION - Elapsed) + " left";

            RiderState nearest = Claimed && Carrier != null && Carrier != Me ? Carrier : null;
            if (nearest == null)
            {
                float bestD = float.MaxValue;
                for (int i = 1; i < Riders.Length; i++)
                {
                    float d0 = Mathf.Abs(Riders[i].s - Me.s);
                    if (d0 < bestD) { bestD = d0; nearest = Riders[i]; }
                }
            }
            int gapM = Mathf.RoundToInt(Me.s - nearest.s);
            string gapStr = (gapM > 0 ? "+" : (gapM < 0 ? "−" : "")) + Mathf.Abs(gapM) + " m";

            UI.SetRaceInfo(i1, i2, i3, i4, i8, i5, nearest.Name, gapStr);

            if (StatsOn)
                UI.SetStatsText($"{_fps:F0} fps · URP · {(GlowOn ? "Bloom" : "Raw")}");
        }
    }
}
