using System.Collections.Generic;
using UnityEngine;

namespace Jhatpat
{
    public class JhatpatMaterials
    {
        public Texture2D AtlasTex;
        public Texture2D FacadeNightTex;
        public Texture2D FacadeDayTex;
        public Texture2D SkylineNightTex;
        public Texture2D SkylineDayTex;
        public Texture2D ShadowBlobTex;
        public readonly Dictionary<PowerupKind, Texture2D> IconTex = new Dictionary<PowerupKind, Texture2D>();
        public readonly Dictionary<PowerupKind, Texture2D> PickupTex = new Dictionary<PowerupKind, Texture2D>();

        public Material Solid;
        public Material Actor;
        public Material Glow;
        public Material GlowNoFog;
        public Material Sign;
        public Material SignNoFog;
        public Material Facade;
        public Material Ghost;
        public Material Road;
        public Material Sky;
        public Material Skyline;
        public Material Toon;
        public Material ToonPortrait;
        public Material Outline;
        public Material PosterBg;
        public Material ParcelBeam;
        public Material GoalBeam;
        public Material Shadow;
        public Material Particle;
        public Material BombArc;
        public Material BombRing;
        public readonly Dictionary<PowerupKind, Material> PickupMats = new Dictionary<PowerupKind, Material>();

        private static Material MakeMat(string shaderName)
        {
            Shader s = Shader.Find(shaderName);
            if (s == null)
            {
                Debug.LogError($"[JhatpatMaterials] Missing shader: {shaderName}");
                s = Shader.Find("Universal Render Pipeline/Unlit");
            }
            return new Material(s);
        }

        private static Texture2D LoadTex(string name, TextureWrapMode wrap = TextureWrapMode.Clamp, int aniso = 4)
        {
            Texture2D t = Resources.Load<Texture2D>("Textures/" + name);
            if (t == null) Debug.LogError($"[JhatpatMaterials] Missing texture Resources/Textures/{name}");
            else
            {
                t.wrapMode = wrap;
                t.anisoLevel = aniso;
            }
            return t;
        }

        public void Init()
        {
            AtlasTex        = LoadTex("atlas", TextureWrapMode.Clamp, 8);
            FacadeNightTex  = LoadTex("facade_night", TextureWrapMode.Repeat, 8);
            FacadeDayTex    = LoadTex("facade_day", TextureWrapMode.Repeat, 8);
            SkylineNightTex = LoadTex("skyline_night", TextureWrapMode.Repeat, 4);
            SkylineDayTex   = LoadTex("skyline_day", TextureWrapMode.Repeat, 4);
            ShadowBlobTex   = LoadTex("shadow_blob", TextureWrapMode.Clamp, 1);

            IconTex[PowerupKind.Wings] = LoadTex("icon_wings");
            IconTex[PowerupKind.Bomb]  = LoadTex("icon_bomb");
            IconTex[PowerupKind.Kaapi] = LoadTex("icon_kaapi");

            PickupTex[PowerupKind.Wings] = LoadTex("pickup_wings");
            PickupTex[PowerupKind.Bomb]  = LoadTex("pickup_bomb");
            PickupTex[PowerupKind.Kaapi] = LoadTex("pickup_kaapi");

            Solid = MakeMat("Jhatpat/Solid");
            Actor = MakeMat("Jhatpat/Actor");

            Glow = MakeMat("Jhatpat/Glow");
            Glow.SetFloat("_UseFog", 1f);

            GlowNoFog = MakeMat("Jhatpat/Glow");
            GlowNoFog.SetFloat("_UseFog", 0f);

            Sign = MakeMat("Jhatpat/Sign");
            Sign.SetTexture("_MainTex", AtlasTex);
            Sign.SetFloat("_UseFog", 1f);

            SignNoFog = MakeMat("Jhatpat/Sign");
            SignNoFog.SetTexture("_MainTex", AtlasTex);
            SignNoFog.SetFloat("_UseFog", 0f);

            Facade = MakeMat("Jhatpat/Sign");
            Facade.SetTexture("_MainTex", FacadeNightTex);
            Facade.SetFloat("_UseFog", 1f);

            Ghost = MakeMat("Jhatpat/Ghost");
            Road = MakeMat("Jhatpat/Road");
            Sky = MakeMat("Jhatpat/Sky");

            Skyline = MakeMat("Jhatpat/UnlitAlpha");
            Skyline.SetTexture("_MainTex", SkylineNightTex);
            Skyline.SetTextureScale("_MainTex", new Vector2(3f, 1f));
            Skyline.SetColor("_Color", Color.white);
            Skyline.renderQueue = 1500;

            Toon = MakeMat("Jhatpat/Toon");
            Toon.SetVector("_LightDir", new Vector4(-3f, 5f, -6f, 0f));

            ToonPortrait = MakeMat("Jhatpat/Toon");
            ToonPortrait.SetVector("_LightDir", new Vector4(-2f, 3f, 5f, 0f));

            Outline = MakeMat("Jhatpat/Outline");
            Outline.SetFloat("_OutlineWidth", 0.026f);

            PosterBg = MakeMat("Jhatpat/PosterBg");

            ParcelBeam = MakeMat("Jhatpat/Beam");
            ParcelBeam.SetColor("_Color", WithAlpha(JhatpatMath.HexSrgb("#ffd21f"), 0.30f));

            GoalBeam = MakeMat("Jhatpat/Beam");
            GoalBeam.SetColor("_Color", WithAlpha(JhatpatMath.HexSrgb("#3dffb0"), 0.30f));

            Shadow = MakeMat("Jhatpat/UnlitAlpha");
            Shadow.SetTexture("_MainTex", ShadowBlobTex);
            Shadow.SetColor("_Color", Color.white);
            Shadow.renderQueue = 2460;

            Particle = MakeMat("Jhatpat/Particle");

            BombArc = MakeMat("Jhatpat/UnlitAlpha");
            BombArc.SetColor("_Color", JhatpatMath.HexSrgb("#ffd21f"));
            BombArc.renderQueue = 3010;

            BombRing = MakeMat("Jhatpat/UnlitAlpha");
            BombRing.SetColor("_Color", WithAlpha(JhatpatMath.HexSrgb("#ff7a2a"), 0.75f));
            BombRing.renderQueue = 3005;

            foreach (var kv in PickupTex)
            {
                var m = MakeMat("Jhatpat/UnlitAlpha");
                m.SetTexture("_MainTex", kv.Value);
                m.SetColor("_Color", Color.white);
                m.renderQueue = 2990;
                PickupMats[kv.Key] = m;
            }
        }

        public static Color WithAlpha(Color c, float a)
        {
            c.a = a;
            return c;
        }
    }
}
