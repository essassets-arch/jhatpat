using System;
using UnityEngine;

namespace Jhatpat
{
    public struct DeterministicRng
    {
        private uint _s;

        public DeterministicRng(int seed)
        {
            _s = unchecked((uint)seed);
        }

        public float Next()
        {
            unchecked
            {
                _s += 0x6D2B79F5u;
                uint t = (_s ^ (_s >> 15)) * (1u | _s);
                t = (t + ((t ^ (t >> 7)) * (61u | t))) ^ t;
                return (t ^ (t >> 14)) / 4294967296f;
            }
        }

        public T Pick<T>(T[] arr)
        {
            int i = Mathf.FloorToInt(Next() * arr.Length);
            if (i >= arr.Length) i = arr.Length - 1;
            if (i < 0) i = 0;
            return arr[i];
        }
    }

    public static class JhatpatMath
    {
        public static float Smoothstep(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        public static Color HexSrgb(string hex)
        {
            if (ColorUtility.TryParseHtmlString(hex, out Color c))
                return c;
            return Color.magenta;
        }

        public static Color HexLinear(string hex)
        {
            return HexSrgb(hex).linear;
        }

        public static Color HexLinear(string hex, float mul)
        {
            Color c = HexSrgb(hex);
            c.r *= mul;
            c.g *= mul;
            c.b *= mul;
            return c.linear;
        }

        public static string FormatClock(float seconds)
        {
            float s = Mathf.Max(0f, seconds);
            int mins = Mathf.FloorToInt(s / 60f);
            int secs = Mathf.FloorToInt(s % 60f);
            return $"{mins}:{secs:00}";
        }

        public static string FormatMeters(float m)
        {
            return $"{Mathf.Max(0, Mathf.RoundToInt(m))} m";
        }
    }
}
