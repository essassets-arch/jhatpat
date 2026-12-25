using System;
using System.Collections.Generic;
using UnityEngine;

namespace Jhatpat
{
    public enum PowerupKind { None, Wings, Bomb, Kaapi }
    public enum GameModeState { Menu, Setup, Countdown, Race, End }

    [Serializable]
    public class JhatpatSetupData
    {
        public string name = "";
        public int brand = 0;
        public int day = 0;
        public bool keep = false;
        public int route = 0;
        public bool trafOn = true;
        public bool musicOn = true;
    }

    public readonly struct RouteDef
    {
        public readonly string Name;
        public readonly string Dest;
        public readonly int LedIndex;
        public readonly float Goal;
        public readonly float Parcel;
        public readonly bool Lake;
        public readonly Vector2[] Segments; // (length, turnDeg)

        public RouteDef(string name, string dest, int led, float goal, float parcel, bool lake, float[,] segs)
        {
            Name = name;
            Dest = dest;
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
        public readonly string AccentHex;
        public readonly float Duration;

        public ItemDef(PowerupKind kind, string key, string name, string descD, string descT, string accent, float dur)
        {
            Kind = kind; Key = key; Name = name; DescDesktop = descD; DescTouch = descT; AccentHex = accent; Duration = dur;
        }
    }

    public static class JhatpatConfig
    {
        public const float W = 9f;
        public const float S0 = -120f;
        public const float STEP = 2f;
        public const float SEND = 5480f;
        public const int N = 2801; // (SEND - S0)/STEP + 1
        public const int CH = 80;
        public const float KEEP_DURATION = 150f;
        public const int CMIN = -1;  // floor(-120/80)+1 = -2+1 = -1
        public const int CMAX = 67;  // floor(5470/80)-1 = 68-1 = 67

        public static readonly RouteDef[] Routes =
        {
            new RouteDef("Ring Road Run", "Bellandur", 3, 5000f, 1375f, false, new float[,] {
                {270,0},{120,14},{120,-22},{110,8},{60,0},{115,76},{375,0},{150,-30},{220,0},{95,-46},
                {275,0},{150,20},{140,-20},{20,0},{115,-62},{415,0},{180,48},{160,0},{150,-24},{150,30},
                {170,0},{115,64},{305,0},{200,-60},{260,0},{160,26},{160,-26},{260,0}
            }),
            new RouteDef("Lakeside Dash", "Koramangala", 2, 3000f, 900f, true, new float[,] {
                {240,0},{180,-34},{160,34},{200,0},{110,66},{350,0},{120,-76},{400,0},{180,-30},{200,40},
                {300,0},{200,50},{260,0},{220,-50}
            }),
            new RouteDef("Tech Park Twist", "Silk Board", 1, 4000f, 1150f, false, new float[,] {
                {200,0},{180,46},{190,-62},{180,50},{170,-34},{220,70},{200,0},{115,-76},{115,0},{180,40},
                {180,-46},{115,72},{125,0},{180,-30},{200,-36},{180,44},{200,-52},{200,40},{220,-60},{220,58}
            })
        };

        public static readonly Vector2[] Flyovers =
        {
            new Vector2(760f, 1220f),
            new Vector2(2330f, 2860f),
            new Vector2(3720f, 4180f)
        };

        public static readonly float[] Crossings = { 8f, 400f, 1530f, 2060f, 3080f, 3400f, 4420f };

        public static readonly Vector2[] Medians =
        {
            new Vector2(372f, 398f),
            new Vector2(1500f, 1524f),
            new Vector2(2030f, 2056f),
            new Vector2(3054f, 3076f),
            new Vector2(3374f, 3398f),
            new Vector2(4392f, 4416f)
        };

        public static readonly float[] Bridges =
        {
            150f, 330f, 640f, 1300f, 1720f, 1960f, 2240f, 2960f, 3240f, 3600f, 4300f, 4600f, 4840f
        };

        public static readonly (float s, int led)[] Gantries =
        {
            (70f, 0), (1480f, 1), (3020f, 2), (4720f, 3)
        };

        public static readonly (float s, int side, int idx)[] Billboards =
        {
            (245f, -1, 0), (590f, -1, 2), (655f, 1, 1), (1290f, -1, 3),
            (1650f, 1, 0), (2130f, -1, 1), (2920f, 1, 3), (3300f, -1, 0),
            (3560f, 1, 2), (4250f, -1, 3), (4660f, 1, 1), (4900f, -1, 0)
        };

        public static readonly (float s, PowerupKind kind)[] PickupRows =
        {
            (170f, PowerupKind.Wings), (520f, PowerupKind.Kaapi), (830f, PowerupKind.Bomb), (1110f, PowerupKind.Wings),
            (1420f, PowerupKind.Bomb), (1760f, PowerupKind.Kaapi), (2000f, PowerupKind.Wings), (2300f, PowerupKind.Bomb),
            (2620f, PowerupKind.Kaapi), (2950f, PowerupKind.Bomb), (3260f, PowerupKind.Wings), (3560f, PowerupKind.Kaapi),
            (3860f, PowerupKind.Bomb), (4140f, PowerupKind.Wings), (4400f, PowerupKind.Kaapi), (4680f, PowerupKind.Bomb)
        };

        public static readonly float[] PickupLanes = { -5.4f, -1.9f, 1.9f, 5.4f };

        public static readonly float[] CowS = { 930f, 2480f, 3180f, 3900f, 4500f };
        public static readonly float[] CowX = { 3f, -5f, 2f, -3f, 5f };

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

        public static readonly Dictionary<PowerupKind, ItemDef> Items = new Dictionary<PowerupKind, ItemDef>
        {
            { PowerupKind.Wings, new ItemDef(PowerupKind.Wings, "wings", "Pari Power",   "Nothing can touch you! Ride through traffic",       "Nothing can touch you! Ride through traffic", "#7fffd4", 7f) },
            { PowerupKind.Bomb,  new ItemDef(PowerupKind.Bomb,  "bomb",  "Sutli Bomb",   "Hold [Space] and release to throw",                 "Hold Use and release to throw",               "#6bff9a", 14f) },
            { PowerupKind.Kaapi, new ItemDef(PowerupKind.Kaapi, "kaapi", "Filter Kaapi", "Press [Space] for a caffeine boost",                "Press Use for a caffeine boost",              "#ffc15c", 14f) }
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
