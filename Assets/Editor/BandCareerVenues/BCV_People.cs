using System;
using System.Collections.Generic;
using UnityEngine;

namespace BandCareerVenues
{
    public enum ArmPose
    {
        Down,
        Raised,
        Fist,
        Drink,
        Clap,
        Hip,
        Phone,
        Point,
        Lap,
        Free,
    }

    /// <summary>What one person looks like. Indices point into <see cref="BCV_Art"/>'s palette rows.</summary>
    public struct Look
    {
        public float Height;
        public float Build;
        public int Skin;
        public int Hair;
        public int HairStyle; // 0 short, 1 long, 2 bald, 3 bun, 4 mohawk, 5 beanie
        public int Top;       // 0-31 (rows 2 and 3)
        public int Trousers;
        public int Shoes;
        public bool LongSleeves;
    }

    /// <summary>Deterministic random numbers, so a venue builds the same every time.</summary>
    public sealed class Rng
    {
        private System.Random _r;
        public Rng(int seed) { _r = new System.Random(seed); }
        public float Value => (float) _r.NextDouble();
        public float Range(float a, float b) => a + (b - a) * Value;
        public int Range(int a, int bExclusive) => _r.Next(a, bExclusive);
        public bool Chance(float p) => Value < p;
        public T Pick<T>(IList<T> list) => list[_r.Next(list.Count)];
    }

    /// <summary>
    /// People made from simple solids: crowds baked into a few big meshes, and band members split into parts
    /// (legs, torso, head, arms) so a small animation can move them. Everyone faces +Z in their own space.
    /// </summary>
    public static class BCV_People
    {
        public enum Part { Legs, Torso, Head, ArmL, ArmR }

        /// <summary>Joint positions for one person, in their own space (feet at 0, facing +Z, right hand at +X).</summary>
        public sealed class Skeleton
        {
            public float H, B;
            public bool Seated;
            public Vector3 Hip, HipL, HipR, KneeL, KneeR, AnkleL, AnkleR, Waist, ShoulderL, ShoulderR, NeckBase, HeadCentre;
            public float ShoulderY;

            public Skeleton(float height, float build, bool seated)
            {
                H = height;
                B = build;
                Seated = seated;
                float hipY = seated ? 0.47f : 0.52f * H;
                Hip = new Vector3(0, hipY, 0);
                HipL = new Vector3(-0.055f * H * B, hipY, 0);
                HipR = new Vector3(0.055f * H * B, hipY, 0);
                if (seated)
                {
                    KneeL = HipL + new Vector3(-0.01f * H, 0.02f, 0.25f * H);
                    KneeR = HipR + new Vector3(0.01f * H, 0.02f, 0.25f * H);
                    AnkleL = new Vector3(KneeL.x, 0.045f * H, KneeL.z + 0.03f * H);
                    AnkleR = new Vector3(KneeR.x, 0.045f * H, KneeR.z + 0.03f * H);
                }
                else
                {
                    KneeL = HipL + new Vector3(0, -0.235f * H, 0.012f * H);
                    KneeR = HipR + new Vector3(0, -0.235f * H, 0.012f * H);
                    AnkleL = new Vector3(HipL.x, 0.045f * H, 0);
                    AnkleR = new Vector3(HipR.x, 0.045f * H, 0);
                }

                ShoulderY = hipY + 0.30f * H;
                Waist = new Vector3(0, hipY + 0.08f * H, 0);
                ShoulderL = new Vector3(-0.112f * H * B, ShoulderY - 0.015f * H, 0);
                ShoulderR = new Vector3(0.112f * H * B, ShoulderY - 0.015f * H, 0);
                NeckBase = new Vector3(0, ShoulderY - 0.01f * H, 0);
                HeadCentre = new Vector3(0, ShoulderY + 0.105f * H, 0.012f * H);
            }

            public float UpperArm => 0.17f * H;
            public float Forearm => 0.155f * H;

            /// <summary>Where a hand goes for a pose, for one side (-1 left, +1 right), and which way the elbow bends.</summary>
            public (Vector3 hand, Vector3 hint) Target(ArmPose pose, int s)
            {
                float H = this.H;
                float sy = ShoulderY;
                switch (pose)
                {
                    case ArmPose.Raised: return (new Vector3(s * 0.2f * H, sy + 0.30f * H, 0.07f * H), new Vector3(s, 0, 0));
                    case ArmPose.Fist: return (new Vector3(s * 0.12f * H, sy + 0.24f * H, 0.15f * H), new Vector3(s, -0.3f, -0.2f));
                    case ArmPose.Drink: return (new Vector3(s * 0.08f * H, sy - 0.1f * H, 0.2f * H), new Vector3(s * 0.3f, -1, 0));
                    case ArmPose.Clap: return (new Vector3(s * 0.03f * H, sy + 0.08f * H, 0.24f * H), new Vector3(s, -0.5f, 0));
                    case ArmPose.Hip: return (new Vector3(s * 0.17f * H, Hip.y + 0.05f * H, -0.01f * H), new Vector3(s, 0, -0.4f));
                    case ArmPose.Phone: return (new Vector3(s * 0.05f * H, sy + 0.13f * H, 0.26f * H), new Vector3(s, -1, 0));
                    case ArmPose.Point: return (new Vector3(s * 0.07f * H, sy + 0.2f * H, 0.3f * H), new Vector3(s, -0.3f, 0));
                    case ArmPose.Lap: return (new Vector3(s * 0.09f * H, Hip.y + 0.04f * H, 0.17f * H), new Vector3(s, 0, -0.5f));
                    case ArmPose.Free: return (new Vector3(s * 0.32f * H, sy - 0.02f * H, 0.12f * H), new Vector3(s * 0.2f, -1, 0));
                    default: return (new Vector3(s * 0.145f * H * B, sy - 0.30f * H, 0.03f * H), new Vector3(0, 0, -1));
                }
            }

            /// <summary>Two-bone reach: the elbow for a shoulder and hand.</summary>
            public Vector3 Elbow(Vector3 shoulder, ref Vector3 hand, Vector3 hint)
            {
                float l1 = UpperArm, l2 = Forearm;
                Vector3 d = hand - shoulder;
                float dist = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) + 0.01f, (l1 + l2) * 0.995f);
                Vector3 dir = d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.down;
                hand = shoulder + dir * dist;
                float a = (l1 * l1 - l2 * l2 + dist * dist) / (2 * dist);
                float h = Mathf.Sqrt(Mathf.Max(0, l1 * l1 - a * a));
                Vector3 bend = Vector3.ProjectOnPlane(hint, dir);
                if (bend.sqrMagnitude < 1e-5f)
                {
                    bend = Vector3.ProjectOnPlane(Vector3.back, dir);
                }

                return shoulder + dir * a + bend.normalized * h;
            }
        }

        public static Look RandomLook(Rng rng, IList<int> tops)
        {
            var look = new Look
            {
                Height = rng.Range(1.56f, 1.92f),
                Build = rng.Range(0.9f, 1.15f),
                Skin = rng.Range(0, 8),
                Hair = rng.Value < 0.9f ? rng.Range(0, 6) : rng.Range(6, 8),
                Top = rng.Pick(tops),
                Trousers = rng.Value < 0.6f ? rng.Range(0, 4) : rng.Range(0, 8),
                Shoes = rng.Value < 0.7f ? rng.Range(0, 2) : rng.Range(0, 8),
                LongSleeves = rng.Chance(0.35f),
            };
            float hs = rng.Value;
            look.HairStyle = hs < 0.42f ? 0 : hs < 0.72f ? 1 : hs < 0.8f ? 2 : hs < 0.88f ? 3 : hs < 0.94f ? 5 : 4;
            return look;
        }

        /// <summary>Detail level: sides of tubes and ellipsoid segments.</summary>
        public struct Detail
        {
            public int Tube, Seg, Ring;
            public bool Hands;
            public static readonly Detail Far = new Detail { Tube = 5, Seg = 6, Ring = 4, Hands = false };
            public static readonly Detail Near = new Detail { Tube = 6, Seg = 8, Ring = 5, Hands = true };
            public static readonly Detail Band = new Detail { Tube = 12, Seg = 16, Ring = 10, Hands = true };
        }

        /// <summary>
        /// Draws one person. <paramref name="mb"/> and <paramref name="m"/> give, for each part, where it goes and the
        /// matrix from the person's space (crowds pass the same for all; the band passes one builder per part with the
        /// part's pivot taken off).
        /// </summary>
        public static void Draw(Look look, Skeleton k, ArmPose left, ArmPose right, Detail d,
            Func<Part, MeshBuilder> mb, Func<Part, Matrix4x4> m, float headPitch = 0f, float headYaw = 0f,
            Vector3? handL = null, Vector3? handR = null, Vector3? hintL = null, Vector3? hintR = null,
            bool cupL = false, bool cupR = false, bool phoneR = false)
        {
            float H = k.H;
            Vector2 skin = BCV_Art.SkinUv(look.Skin);
            Vector2 hair = BCV_Art.HairUv(look.Hair);
            Vector2 top = BCV_Art.TopUv(look.Top);
            Vector2 legs = BCV_Art.TrouserUv(look.Trousers);
            Vector2 shoe = BCV_Art.ShoeUv(look.Shoes);

            // Legs and hips
            var L = mb(Part.Legs);
            var mL = m(Part.Legs);
            L.Ellipsoid(mL * Matrix4x4.Translate(k.Hip + Vector3.up * 0.01f * H),
                new Vector3(0.1f * H * k.B, 0.065f * H, 0.068f * H), d.Seg, d.Ring, legs);
            foreach (var side in new[] { (k.HipL, k.KneeL, k.AnkleL), (k.HipR, k.KneeR, k.AnkleR) })
            {
                L.Tube(P(mL, side.Item1), P(mL, side.Item2), 0.05f * H * k.B, 0.037f * H, d.Tube, false, legs);
                L.Tube(P(mL, side.Item2), P(mL, side.Item3), 0.037f * H, 0.029f * H, d.Tube, true, legs);
                var shoeM = mL * Matrix4x4.Translate(side.Item3 + new Vector3(0, -0.022f * H, 0.035f * H));
                L.Box(shoeM, new Vector3(0.048f * H, 0.036f * H, 0.135f * H), shoe);
            }

            // Torso and neck
            var T = mb(Part.Torso);
            var mT = m(Part.Torso);
            T.Tube(P(mT, k.Hip + Vector3.down * 0.01f * H), P(mT, new Vector3(0, k.ShoulderY + 0.005f * H, 0)),
                0.088f * H * k.B, 0.105f * H * k.B, d.Tube + 2, true, top, mT.MultiplyVector(Vector3.forward));
            T.Ellipsoid(mT * Matrix4x4.Translate(new Vector3(0, k.ShoulderY - 0.012f * H, 0)),
                new Vector3(0.118f * H * k.B, 0.035f * H, 0.062f * H), d.Seg, Mathf.Max(3, d.Ring - 1), top);
            T.Tube(P(mT, k.NeckBase), P(mT, k.NeckBase + new Vector3(0, 0.06f * H, 0.006f * H)), 0.026f * H,
                0.024f * H, d.Tube, false, skin);

            // Head and hair
            var Hd = mb(Part.Head);
            var mH = m(Part.Head) * Matrix4x4.TRS(k.HeadCentre, Quaternion.Euler(headPitch, headYaw, 0), Vector3.one);
            Hd.Ellipsoid(mH, new Vector3(0.057f * H, 0.069f * H, 0.064f * H), d.Seg, d.Ring, skin);
            if (d.Seg >= 12)
            {
                // A nose and ears, only for the band (close cameras)
                Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(0, -0.006f * H, 0.062f * H)),
                    new Vector3(0.01f * H, 0.016f * H, 0.012f * H), 6, 4, skin);
                Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(-0.056f * H, 0, 0)),
                    new Vector3(0.008f * H, 0.018f * H, 0.012f * H), 6, 4, skin);
                Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(0.056f * H, 0, 0)),
                    new Vector3(0.008f * H, 0.018f * H, 0.012f * H), 6, 4, skin);
            }

            switch (look.HairStyle)
            {
                case 0:
                    Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(0, 0.012f * H, -0.007f * H)),
                        new Vector3(0.061f * H, 0.064f * H, 0.069f * H), d.Seg, d.Ring, hair, -5f, 90f);
                    break;
                case 1:
                    Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(0, 0.012f * H, -0.007f * H)),
                        new Vector3(0.062f * H, 0.064f * H, 0.069f * H), d.Seg, d.Ring, hair, -10f, 90f);
                    Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(0, -0.055f * H, -0.035f * H)),
                        new Vector3(0.064f * H, 0.1f * H, 0.04f * H), d.Seg, d.Ring, hair);
                    break;
                case 3:
                    Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(0, 0.012f * H, -0.007f * H)),
                        new Vector3(0.061f * H, 0.064f * H, 0.069f * H), d.Seg, d.Ring, hair, -5f, 90f);
                    Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(0, 0.06f * H, -0.05f * H)),
                        new Vector3(0.03f * H, 0.03f * H, 0.03f * H), d.Seg, d.Ring, hair);
                    break;
                case 4:
                    Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(0, 0.01f * H, -0.007f * H)),
                        new Vector3(0.059f * H, 0.062f * H, 0.067f * H), d.Seg, d.Ring, BCV_Art.HairUv(0), -5f, 90f);
                    Hd.Box(mH * Matrix4x4.Translate(new Vector3(0, 0.08f * H, -0.005f * H)),
                        new Vector3(0.018f * H, 0.05f * H, 0.13f * H), hair);
                    break;
                case 5:
                    Hd.Ellipsoid(mH * Matrix4x4.Translate(new Vector3(0, 0.018f * H, -0.006f * H)),
                        new Vector3(0.064f * H, 0.07f * H, 0.07f * H), d.Seg, d.Ring, BCV_Art.TopUv((look.Top + 5) % 16), 5f, 90f);
                    break;
            }

            // Arms
            DrawArm(look, k, -1, left, d, mb(Part.ArmL), m(Part.ArmL), handL, hintL, cupL, false, top, skin);
            DrawArm(look, k, 1, right, d, mb(Part.ArmR), m(Part.ArmR), handR, hintR, cupR, phoneR, top, skin);
        }

        private static void DrawArm(Look look, Skeleton k, int s, ArmPose pose, Detail d, MeshBuilder mb, Matrix4x4 m,
            Vector3? handOverride, Vector3? hintOverride, bool cup, bool phone, Vector2 top, Vector2 skin)
        {
            float H = k.H;
            Vector3 shoulder = s < 0 ? k.ShoulderL : k.ShoulderR;
            var (hand, hint) = k.Target(pose, s);
            if (handOverride.HasValue) hand = handOverride.Value;
            if (hintOverride.HasValue) hint = hintOverride.Value;
            Vector3 elbow = k.Elbow(shoulder, ref hand, hint);
            Vector2 fore = look.LongSleeves ? top : skin;
            mb.Tube(P(m, shoulder), P(m, elbow), 0.033f * H * k.B, 0.027f * H, d.Tube, true, top);
            mb.Tube(P(m, elbow), P(m, hand), 0.026f * H, 0.02f * H, d.Tube, false, fore);
            Vector3 dir = (hand - elbow).normalized;
            Vector3 palm = hand + dir * 0.03f * H;
            if (d.Hands)
            {
                var rot = Quaternion.LookRotation(dir, Vector3.Cross(dir, Vector3.right).sqrMagnitude > 0.01f
                    ? Vector3.Cross(dir, Vector3.right) : Vector3.up);
                mb.Ellipsoid(m * Matrix4x4.TRS(palm, rot, Vector3.one), new Vector3(0.02f * H, 0.014f * H, 0.03f * H),
                    Mathf.Min(d.Seg, 8), Mathf.Min(d.Ring, 5), skin);
            }
            else
            {
                mb.Box(m * Matrix4x4.TRS(palm, Quaternion.LookRotation(dir), Vector3.one),
                    new Vector3(0.035f * H, 0.025f * H, 0.05f * H), skin);
            }

            if (cup)
            {
                mb.Cylinder(m * Matrix4x4.Translate(palm + new Vector3(0, -0.04f * H, 0.01f * H)), 0.028f, 0.035f, 0.13f,
                    Mathf.Max(5, d.Tube), true, BCV_Art.ThingUv(BCV_Art.Thing.Cup));
                mb.Cylinder(m * Matrix4x4.Translate(palm + new Vector3(0, -0.035f * H, 0.01f * H)), 0.029f, 0.033f, 0.09f,
                    Mathf.Max(5, d.Tube), true, BCV_Art.ThingUv(BCV_Art.Thing.Amber));
            }

            if (phone)
            {
                mb.Box(m * Matrix4x4.TRS(palm + new Vector3(0, 0.05f * H, 0.01f * H), Quaternion.Euler(-15, 0, 0), Vector3.one),
                    new Vector3(0.075f, 0.15f, 0.01f), BCV_Art.ThingUv(BCV_Art.Thing.Phone));
            }
        }

        private static Vector3 P(Matrix4x4 m, Vector3 p) => m.MultiplyPoint3x4(p);

        /// <summary>Draws a whole person into one builder at a place (crowds).</summary>
        public static void DrawInto(MeshBuilder mb, Matrix4x4 place, Look look, bool seated, ArmPose left, ArmPose right,
            Detail d, float headPitch, float headYaw)
        {
            var k = new Skeleton(look.Height, look.Build, seated);
            bool cupL = left == ArmPose.Drink, cupR = right == ArmPose.Drink;
            bool phone = right == ArmPose.Phone;
            Draw(look, k, left, right, d, _ => mb, _ => place, headPitch, headYaw, cupL: cupL, cupR: cupR, phoneR: phone);
        }

        /// <summary>A random crowd pose for a mood: 0 calm (seated rooms, folk), 1 normal, 2 wild (punk, metal).</summary>
        public static (ArmPose left, ArmPose right) RandomPose(Rng rng, int mood, bool seated, bool phones)
        {
            if (seated)
            {
                float r = rng.Value;
                if (r < 0.55f) return (ArmPose.Lap, ArmPose.Lap);
                if (r < 0.75f) return (ArmPose.Lap, ArmPose.Drink);
                if (r < 0.9f) return (ArmPose.Clap, ArmPose.Clap);
                return (ArmPose.Lap, ArmPose.Raised);
            }

            float v = rng.Value;
            switch (mood)
            {
                case 0:
                    if (v < 0.45f) return (ArmPose.Down, ArmPose.Down);
                    if (v < 0.7f) return (ArmPose.Down, ArmPose.Drink);
                    if (v < 0.82f) return (ArmPose.Hip, ArmPose.Drink);
                    if (v < 0.92f) return (ArmPose.Clap, ArmPose.Clap);
                    return (ArmPose.Hip, ArmPose.Down);
                case 2:
                    if (v < 0.25f) return (ArmPose.Down, ArmPose.Fist);
                    if (v < 0.42f) return (ArmPose.Fist, ArmPose.Down);
                    if (v < 0.55f) return (ArmPose.Raised, ArmPose.Raised);
                    if (v < 0.7f) return (ArmPose.Down, ArmPose.Drink);
                    if (v < 0.8f) return (ArmPose.Point, ArmPose.Down);
                    return (ArmPose.Down, ArmPose.Down);
                default:
                    if (v < 0.36f) return (ArmPose.Down, ArmPose.Down);
                    if (v < 0.52f) return (ArmPose.Down, ArmPose.Drink);
                    if (v < 0.62f) return (ArmPose.Down, ArmPose.Fist);
                    if (v < 0.7f) return (ArmPose.Raised, ArmPose.Down);
                    if (v < 0.78f) return (ArmPose.Clap, ArmPose.Clap);
                    if (phones && v < 0.86f) return (ArmPose.Down, ArmPose.Phone);
                    if (v < 0.92f) return (ArmPose.Hip, ArmPose.Down);
                    return (ArmPose.Raised, ArmPose.Raised);
            }
        }

        /// <summary>Tops that suit a kind of music (indices into palette rows 2 and 3).</summary>
        public static int[] TopsFor(string genre)
        {
            switch (genre)
            {
                case "folk": return new[] { 10, 9, 8, 11, 7, 12, 6, 3, 2, 4, 28, 13, 1 };
                case "punk": return new[] { 0, 0, 0, 0, 1, 2, 5, 29, 28, 16, 18, 26, 20, 3 };
                case "metal": return new[] { 0, 0, 0, 0, 0, 0, 1, 1, 26, 6, 2, 29, 31 };
                case "indie": return new[] { 4, 9, 2, 0, 13, 7, 6, 10, 15, 3, 12, 1, 23, 24 };
                case "pop": return new[] { 16, 17, 2, 0, 22, 19, 24, 25, 13, 20, 14, 21, 3, 18 };
                case "prog": return new[] { 0, 1, 4, 14, 3, 2, 6, 23, 8, 12, 27, 0 };
                case "jazz": return new[] { 0, 1, 4, 6, 10, 11, 3, 2, 31, 7 };
                default: return new[] { 0, 0, 0, 1, 2, 12, 5, 29, 6, 3, 4, 31, 13 }; // rock
            }
        }
    }
}
