using UnityEngine;

namespace Jhatpat
{
    public class FallState
    {
        public float t, y, vy, sp;
    }

    public class RiderState
    {
        public string Name;
        public int Index;
        public string ColHex;
        public BikeRig Rig;
        public GameObject Shadow;

        public float s, x, v, yaw, lean, st;
        public float tx;
        public float down, ghost, boost, inv, itemAt, skill, think, bombT, bmp, hold;
        public FallState fall;
    }

    public class TrafficState
    {
        public string Kind;
        public GameObject Root;
        public GameObject Shadow;
        public float w, l, bv;
        public float s, s0, x, x0, v, y, vx, vy, rz, ry;
        public int dir;
        public float hit;
        public bool near;
    }

    public class PickupState
    {
        public float s, x;
        public PowerupKind Kind;
        public GameObject Root;
        public bool Off;
    }

    public class ActiveItemState
    {
        public PowerupKind Kind;
        public float TimeLeft;
        public float MaxTime;
    }

    public class BombState
    {
        public float s, x, y, vs, vx, vy;
        public RiderState By;
    }

    public class CrashState
    {
        public float t, sp, s, x, ry, y, vy, rs, bv, side;
    }
}
