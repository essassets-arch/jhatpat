using System;
using System.Collections.Generic;
using UnityEngine;

namespace Jhatpat
{
    public enum PowerupKind { None, Chai, Turbo, Belt, Chappal, Bomb, Kesari, Nimbu, Wings, Rocket }
    public enum GameModeState { Menu, Setup, Countdown, Race, End }

    [Serializable]
    public class JhatpatSetupData
    {
        public string name = "";
        public int brand = 0;
        public int day = 0;
        public bool keep = false;       // false = Race, true = Deathmatch (Keep-away)
        public int route = 2;           // Default: Lake Circuit (HSR Layout -> Bellandur)
        public int arena = 0;           // Deathmatch area index (0..5)
        public int matchLenIdx = 0;     // 0=2:30, 1=5 min, 2=7 min, 3=10 min
        public bool trafOn = true;
        public bool musicOn = true;
    }

    public readonly struct RouteDef
    {
        public readonly string Name;
        public readonly string From;
        public readonly string Dest;
        public readonly float Km;
        public readonly int LedIndex;
        public readonly float Goal;
        public readonly float Parcel;
        public readonly bool Lake;
        public readonly Vector2[] Segments; // (length, turnDeg)

        public RouteDef(string name, string from, string dest, float km, int led, float goal, float parcel, bool lake, float[,] segs)
        {
            Name = name;
            From = from;
            Dest = dest;
            Km = km;
            LedIndex = led;
            Goal = goal;
            Parcel = parcel;
            Lake = lake;
            int n = segs.GetLength(0);
            Segments = new Vector2[n];
            for (int i = 0; i < n; i++) Segments[i] = new Vector2(segs[i, 0], segs[i, 1]);
        }
    }

    public readonly struct CrewDef
    {
        public readonly string DefaultRiderName;
        public readonly string BrandName;
        public readonly string ScooterCol;
        public readonly string SecondCol;
        public readonly string RiderCol;
        public readonly int BrandIndex;
        public readonly string PortraitBg;
        public readonly string Skin;
        public readonly string Hair;
        public readonly string Acc;

        public CrewDef(string rn, string bn, string sc, string s2, string rc, int bi, string pbg, string sk, string hr, string acc)
        {
            DefaultRiderName = rn; BrandName = bn; ScooterCol = sc; SecondCol = s2; RiderCol = rc;
            BrandIndex = bi; PortraitBg = pbg; Skin = sk; Hair = hr; Acc = acc;
        }
    }

    public readonly struct ItemDef
    {
        public readonly PowerupKind Kind;
        public readonly string Key;
        public readonly string Name;
        public readonly string DescDesktop;
        public readonly string DescTouch;
        public readonly string GuideDesc;
        public readonly string AccentHex;
        public readonly bool IsInstant;
        public readonly bool IsTrap;

        public ItemDef(PowerupKind kind, string key, string name, string descD, string descT, string guideDesc, string accent, bool isInstant = false, bool isTrap = false)
        {
            Kind = kind; Key = key; Name = name; DescDesktop = descD; DescTouch = descT;
            GuideDesc = guideDesc; AccentHex = accent; IsInstant = isInstant; IsTrap = isTrap;
        }
    }

    public static class JhatpatConfig
    {
        public const float W = 9f;
        public const float S0 = -120f;
        public const float STEP = 2f;
        public const float SEND = 6480f;
        public const int N = 3301; // (SEND - S0)/STEP + 1
        public const int CH = 80;
        public const int CMIN = -1;  // floor(-120/80)+1
        public const int CMAX = 79;  // floor(6470/80)-1

        // Official timing rules (Race vs Deathmatch)
        public const float RACE_HOLD_SEC = 6f;
        public const float RACE_EFFECT_SEC = 5f;
        public const float DM_HOLD_SEC = 2f;
        public const float DM_EFFECT_SEC = 3f;

        public static readonly string[] Arenas =
        {
            "HSR Layout", "Bellandur", "Koramangala", "Indiranagar", "Whitefield", "Basavanagudi"
        };

        public static readonly float[] MatchLengthSeconds = { 150f, 300f, 420f, 600f };
        public static readonly string[] MatchLengthLabels = { "2:30", "5m", "7m", "10m" };

        // All 8 Bengaluru routes (4.0 km to 6.0 km)
        public static readonly RouteDef[] Routes =
        {
            new RouteDef("Market Road", "Jayanagar", "Koramangala", 4.0f, 2, 4000f, 1100f, false, new float[,] {
                {240,0},{180,-34},{160,34},{200,0},{110,66},{340,0},{120,-72},{360,0},{180,-30},{200,40},
                {280,0},{190,52},{240,0},{220,-50},{260,0},{180,32},{220,-28},{300,0},{200,24},{240,0}
            }),
            new RouteDef("Museum Mile", "MG Road", "Indiranagar", 4.55f, 0, 4550f, 1250f, false, new float[,] {
                {220,0},{150,28},{170,-44},{180,38},{140,0},{120,-68},{320,0},{160,42},{200,-36},{160,0},
                {130,64},{280,0},{180,-48},{220,0},{150,30},{180,-26},{240,0},{140,56},{300,0},{180,-34},{260,0},{200,18},{240,0}
            }),
            new RouteDef("Lake Circuit", "HSR Layout", "Bellandur", 5.0f, 3, 5000f, 1375f, true, new float[,] {
                {270,0},{120,14},{120,-22},{110,8},{60,0},{115,76},{375,0},{150,-30},{220,0},{95,-46},
                {275,0},{150,20},{140,-20},{20,0},{115,-62},{415,0},{180,48},{160,0},{150,-24},{150,30},
                {170,0},{115,64},{305,0},{200,-60},{260,0},{160,26},{160,-26},{260,0},{200,20},{240,0}
            }),
            new RouteDef("Silicon Loop", "Brookefield", "Whitefield", 5.11f, 1, 5110f, 1405f, false, new float[,] {
                {200,0},{180,46},{190,-62},{180,50},{170,-34},{220,70},{200,0},{115,-76},{115,0},{180,40},
                {180,-46},{115,72},{125,0},{180,-30},{200,-36},{180,44},{200,-52},{200,40},{220,-60},{220,58},
                {240,0},{180,-40},{220,38},{260,0},{220,-28},{240,0}
            }),
            new RouteDef("Flower Bazaar", "KR Market", "Basavanagudi", 4.89f, 0, 4890f, 1345f, false, new float[,] {
                {180,0},{140,-54},{150,48},{130,-42},{180,0},{110,74},{250,0},{140,-58},{160,52},{190,0},
                {120,-66},{280,0},{150,44},{170,-38},{150,34},{260,0},{120,62},{240,0},{160,-46},{200,32},
                {220,0},{160,-30},{240,26},{260,0},{220,0}
            }),
            new RouteDef("Garden Road", "Cubbon Park", "Malleshwaram", 5.45f, 2, 5450f, 1500f, true, new float[,] {
                {260,0},{190,26},{210,-32},{180,28},{220,0},{140,-58},{340,0},{180,46},{220,-42},{200,0},
                {130,68},{310,0},{170,-52},{240,0},{160,36},{200,-34},{240,0},{140,62},{300,0},{190,-48},
                {240,0},{170,40},{220,-36},{280,0},{220,24},{240,0}
            }),
            new RouteDef("Orchard Run", "BTM Layout", "JP Nagar", 5.67f, 1, 5670f, 1560f, false, new float[,] {
                {210,0},{160,-42},{170,56},{150,-48},{200,0},{120,70},{290,0},{160,-52},{180,44},{210,0},
                {130,-64},{270,0},{160,50},{170,-44},{190,38},{250,0},{125,68},{280,0},{170,-54},{200,42},
                {230,0},{150,-46},{190,52},{260,0},{170,-38},{220,30},{260,0},{240,0}
            }),
            new RouteDef("Outer Ring", "Marathahalli", "Sarjapur Road", 6.0f, 3, 6000f, 1650f, true, new float[,] {
                {300,0},{160,24},{180,-30},{220,0},{120,72},{380,0},{160,-42},{240,0},{110,-62},{320,0},
                {180,36},{160,-32},{240,0},{120,66},{360,0},{180,-48},{220,0},{160,40},{180,-36},{260,0},
                {130,64},{340,0},{190,-56},{260,0},{170,34},{180,-34},{280,0},{160,42},{260,-30},{320,0}
            })
        };

        public static readonly Vector2[] Flyovers =
        {
            new Vector2(760f, 1220f),
            new Vector2(2330f, 2860f),
            new Vector2(3720f, 4180f),
            new Vector2(5120f, 5580f)
        };

        public static readonly float[] Crossings = { 8f, 400f, 1530f, 2060f, 3080f, 3400f, 4420f, 5060f, 5620f };

        public static readonly Vector2[] Medians =
        {
            new Vector2(372f, 398f),
            new Vector2(1500f, 1524f),
            new Vector2(2030f, 2056f),
            new Vector2(3054f, 3076f),
            new Vector2(3374f, 3398f),
            new Vector2(4392f, 4416f),
            new Vector2(5030f, 5054f),
            new Vector2(5590f, 5614f)
        };

        public static readonly float[] Bridges =
        {
            150f, 330f, 640f, 1300f, 1720f, 1960f, 2240f, 2960f, 3240f, 3600f, 4300f, 4600f, 4840f, 5400f, 5820f
        };

        public static readonly (float s, int led)[] Gantries =
        {
            (70f, 0), (1480f, 1), (3020f, 2), (4720f, 3), (5760f, 0)
        };

        public static readonly (float s, int side, int idx)[] Billboards =
        {
            (245f, -1, 0), (590f, -1, 2), (655f, 1, 1), (1290f, -1, 3),
            (1650f, 1, 0), (2130f, -1, 1), (2920f, 1, 3), (3300f, -1, 0),
            (3560f, 1, 2), (4250f, -1, 3), (4660f, 1, 1), (4900f, -1, 0),
            (5320f, 1, 2), (5700f, -1, 3)
        };

        // 24 pickup rows across the full 6 km road covering ALL 9 powerups + Nimbu Mirchi road traps
        public static readonly (float s, PowerupKind kind)[] PickupRows =
        {
            (170f,  PowerupKind.Chai),
            (420f,  PowerupKind.Wings),
            (680f,  PowerupKind.Belt),
            (920f,  PowerupKind.Nimbu),
            (1150f, PowerupKind.Chappal),
            (1420f, PowerupKind.Bomb),
            (1680f, PowerupKind.Kesari),
            (1940f, PowerupKind.Turbo),
            (2200f, PowerupKind.Rocket),
            (2450f, PowerupKind.Nimbu),
            (2700f, PowerupKind.Wings),
            (2960f, PowerupKind.Chappal),
            (3220f, PowerupKind.Belt),
            (3480f, PowerupKind.Kesari),
            (3740f, PowerupKind.Chai),
            (4000f, PowerupKind.Bomb),
            (4260f, PowerupKind.Nimbu),
            (4520f, PowerupKind.Rocket),
            (4780f, PowerupKind.Turbo),
            (5040f, PowerupKind.Wings),
            (5300f, PowerupKind.Kesari),
            (5540f, PowerupKind.Belt),
            (5760f, PowerupKind.Rocket),
            (5920f, PowerupKind.Chappal)
        };

        public static readonly float[] PickupLanes = { -5.4f, -1.9f, 1.9f, 5.4f };

        public static readonly float[] CowS = { 930f, 2480f, 3180f, 3900f, 4500f, 5260f, 5720f };
        public static readonly float[] CowX = { 3f, -5f, 2f, -3f, 5f, -4f, 3.5f };

        public static readonly CrewDef[] Crews =
        {
            new CrewDef("You",   "Jhatpat", "#5b3f9e", "#8f70d8", "#ffdd1f", 0, "#ff9d1c", "#b9744c", "#23141c", "goggles"),
            new CrewDef("Rocky", "Tadka",   "#c2322e", "#e86a4a", "#ff7a1c", 1, "#5b2bb0", "#8f5536", "#17111a", "beard"),
            new CrewDef("Meera", "Laddoo",  "#c81e52", "#ff5a86", "#f8246f", 2, "#2f2a86", "#c98a5e", "#3a1a20", "braid"),
            new CrewDef("Kabir", "Sabzi",   "#1a7d5a", "#3fbf8a", "#18a863", 3, "#ffd23a", "#a4653f", "#d9d4de", "uncle"),
            new CrewDef("Pooja", "Dabba",   "#2a55b8", "#5f8ff0", "#3672f4", 4, "#ffb43a", "#c4835a", "#1b1320", "glasses"),
            new CrewDef("Arjun", "Pataka",  "#5a22b0", "#9a62f0", "#7f3aea", 5, "#ff5a9c", "#7f4a32", "#5a22b0", "visor")
        };

        public static readonly string[] RivalNames = { "Rocky", "Meera", "Kabir", "Pooja", "Arjun" };

        public static readonly string[] TrafficOrder =
        {
            "auto","car1","auto2","car2","truck","civ","auto","bus","car3",
            "auto2","car4","civ","car1","auto","car2","truck","auto2","civ"
        };

        public static readonly string[] Shouts =
        {
            "ARRE BHAI!", "AIYYO!", "SEEDHA ZAMEEN PE!", "GADDI GAYI!", "OH TERI!"
        };

        public static readonly string[] CamNames = { "Chase", "Side", "Bonnet" };
        public static readonly string[] ZoomNames = { "Near", "Mid", "Far" };
        public static readonly float[] ZoomDistances = { 0.78f, 1.0f, 1.35f };

        public static readonly PowerupKind[] AllPowerupsOrder =
        {
            PowerupKind.Chai, PowerupKind.Turbo, PowerupKind.Belt, PowerupKind.Chappal,
            PowerupKind.Bomb, PowerupKind.Kesari, PowerupKind.Nimbu, PowerupKind.Wings, PowerupKind.Rocket
        };

        public static readonly Dictionary<PowerupKind, ItemDef> Items = new Dictionary<PowerupKind, ItemDef>
        {
            { PowerupKind.Chai, new ItemDef(
                PowerupKind.Chai, "chai", "Garam Chai",
                "Activated on grab! +25 km/h speed boost",
                "Activated on grab! +25 km/h speed boost",
                "Activated on grab.\n+25 km/h boost. Races only.",
                "#ffb347", isInstant: true) },
            { PowerupKind.Turbo, new ItemDef(
                PowerupKind.Turbo, "turbo", "Turbo Dhuan",
                "Activated on grab! +35 km/h mega boost",
                "Activated on grab! +35 km/h mega boost",
                "Activated on grab.\n+35 km/h mega boost. Races only.",
                "#ff6b2b", isInstant: true) },
            { PowerupKind.Belt, new ItemDef(
                PowerupKind.Belt, "belt", "Baap Ka Belt",
                "Tap [Space] to whip nearby riders & traffic",
                "Tap Use to whip nearby riders & traffic",
                "Swing at the nearest rider with Space.\nExtra reach. Can hit traffic too.",
                "#f5a623") },
            { PowerupKind.Chappal, new ItemDef(
                PowerupKind.Chappal, "chappal", "Hawai Chappal",
                "Tap [Space] to swing · Hold & release to throw",
                "Tap Use to swing · Hold & release to throw",
                "Tap Space to swing it. Hold and release to throw it.\nChain hits for a knockdown.",
                "#4fc3ff") },
            { PowerupKind.Bomb, new ItemDef(
                PowerupKind.Bomb, "bomb", "Sutli Bomb",
                "Hold [Space] to aim up to 150 m, release to throw",
                "Hold Use to aim up to 150 m, release to throw",
                "Hold Space to aim farther, up to 150 m.\nRelease to blast riders ahead.",
                "#6bff9a") },
            { PowerupKind.Kesari, new ItemDef(
                PowerupKind.Kesari, "kesari", "Kesari Pichkari",
                "Tap [Space] to splatter the rider ahead",
                "Tap Use to splatter the rider ahead",
                "Tap Space to splatter the screen of the\nrider ahead at any distance.",
                "#ff5a1f") },
            { PowerupKind.Nimbu, new ItemDef(
                PowerupKind.Nimbu, "nimbu", "Nimbu Mirchi",
                "Trap! Flips your steering left & right — dodge it!",
                "Trap! Flips your steering left & right — dodge it!",
                "A road trap. Ride into it and your steering\nflips for 5 s (3 s in Deathmatch). Dodge it!",
                "#c7ff3b", isInstant: true, isTrap: true) },
            { PowerupKind.Wings, new ItemDef(
                PowerupKind.Wings, "wings", "Papa ki Pari",
                "Total immunity! Ride straight through traffic & hits",
                "Total immunity! Ride straight through traffic & hits",
                "Activated on grab.\nPass through traffic, traps and attacks. Mind walls.",
                "#7fffd4", isInstant: true) },
            { PowerupKind.Rocket, new ItemDef(
                PowerupKind.Rocket, "rocket", "Diwali ki Rocket",
                "Tap [Space] to launch a homing firework rocket",
                "Tap Use to launch a homing firework rocket",
                "Tap Space to launch. Homing rocket locks onto\nriders ahead for a bigger blast than Sutli.",
                "#ff3d7f") }
        };

        public static readonly Dictionary<string, Vector4> AtlasCells = BuildAtlasCells();

        private static Dictionary<string, Vector4> BuildAtlasCells()
        {
            const float ATL = 2048f;
            var d = new Dictionary<string, Vector4>(48);
            void Add(string name, float x, float y, float w, float h)
            {
                d[name] = new Vector4(x / ATL, 1f - (y + h) / ATL, w / ATL, h / ATL);
            }

            for (int i = 0; i < 12; i++) Add("shop" + i, (i % 4) * 512, (i >> 2) * 128, 512, 128);
            for (int i = 0; i < 6; i++) Add("brand" + i, (i % 4) * 512, 384 + (i >> 2) * 128, 512, 128);
            Add("plate", 1024, 512, 512, 128);
            Add("barricade", 1536, 512, 512, 128);
            for (int k = 0; k < 4; k++) Add("shelf" + k, k * 512, 768, 512, 256);
            for (int i = 0; i < 8; i++) Add("ban" + i, i * 256, 1024, 256, 512);
            for (int i = 0; i < 4; i++) Add("bill" + i, i * 512, 1536, 512, 256);
            for (int i = 0; i < 4; i++) Add("led" + i, i * 512, 1792, 512, 128);
            return d;
        }
    }
}
