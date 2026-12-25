using UnityEngine;

namespace Jhatpat
{
    public enum ProjectileKind { Chappal, Rocket }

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
        public float down, ghost, boost, turboBoost, inv, itemAt, skill, think, bombT, bmp, hold;
        public float reversed;      // Nimbu Mirchi Bhulaa flipped steering
        public float kesariBlind;   // Kesari Pichkari splatter vision impairment
        public int hitCombo;        // Chappal / Punch chained hit count
        public float hitComboTimer;
        public float punchCd;
        public PowerupKind aiHeld;
        public float aiUseT;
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
        public PowerupKind BaseKind;
        public PowerupKind Kind;
        public GameObject Root;
        public MeshRenderer Renderer;
        public bool Off;
        public float RespawnTimer;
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

    public class ProjectileState
    {
        public ProjectileKind Kind;
        public float s, x, y, vs, vx, vy, life;
        public RiderState By;
        public RiderState Target;
        public GameObject Root;
    }

    public class CrashState
    {
        public float t, sp, s, x, ry, y, vy, rs, bv, side;
    }
}
