using System.Collections.Generic;
using UnityEngine;

namespace BandCareerVenues
{
    /// <summary>
    /// Stage gear and furniture made from simple solids, drawn with palette UVs into a builder (the shiny "gear"
    /// material) plus, for anything that glows, a second builder per colour. Every prop is built facing +Z.
    /// </summary>
    public static class BCV_Props
    {
        private static Vector2 T(int thing) => BCV_Art.ThingUv(thing);
        private static Matrix4x4 TRS(Vector3 p, Quaternion r) => Matrix4x4.TRS(p, r, Vector3.one);
        private static Matrix4x4 Tr(Vector3 p) => Matrix4x4.Translate(p);

        // ---------- instruments ----------

        public enum GuitarKind { Electric, Bass, Acoustic }

        private static List<Vector2> GuitarOutline(GuitarKind kind)
        {
            float k = kind == GuitarKind.Acoustic ? 1.22f : kind == GuitarKind.Bass ? 1.06f : 1f;
            var circles = new[]
            {
                (c: new Vector2(0, -0.07f) * k, r: 0.175f * k),
                (c: new Vector2(0, 0.1f) * k, r: (kind == GuitarKind.Acoustic ? 0.14f : 0.13f) * k),
            };
            var pts = new List<Vector2>();
            const int n = 28;
            for (int i = 0; i < n; i++)
            {
                float a = i / (float) n * Mathf.PI * 2f;
                var u = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                float best = 0f;
                foreach (var (c, r) in circles)
                {
                    float uc = Vector2.Dot(u, c);
                    float disc = uc * uc - c.sqrMagnitude + r * r;
                    if (disc >= 0)
                    {
                        best = Mathf.Max(best, uc + Mathf.Sqrt(disc));
                    }
                }

                // A cutaway on the treble side for electrics
                if (kind != GuitarKind.Acoustic && a > 0.25f && a < 1.15f)
                {
                    best *= 0.86f;
                }

                pts.Add(u * best);
            }

            return pts;
        }

        /// <summary>
        /// A guitar with its body centre at the matrix origin, front facing +Z, neck along +Y.
        /// Returns the neck length so callers can place the fretting hand.
        /// </summary>
        public static float Guitar(MeshBuilder mb, Matrix4x4 m, GuitarKind kind, int bodyColour)
        {
            float depth = kind == GuitarKind.Acoustic ? 0.1f : 0.045f;
            float neck = kind == GuitarKind.Bass ? 0.66f : kind == GuitarKind.Acoustic ? 0.44f : 0.46f;
            var outline = GuitarOutline(kind);
            mb.Extrude(m, outline, depth, T(bodyColour), T(BCV_Art.Thing.Black));
            float top = kind == GuitarKind.Acoustic ? 0.27f : 0.2f;
            // Neck, fretboard and headstock
            mb.Box(m * Tr(new Vector3(0, top + neck * 0.5f, 0)), new Vector3(0.052f, neck, 0.028f), T(BCV_Art.Thing.WoodLight));
            mb.Box(m * Tr(new Vector3(0, top + neck * 0.5f, 0.016f)), new Vector3(0.05f, neck, 0.006f), T(BCV_Art.Thing.WoodDark));
            mb.Box(m * TRS(new Vector3(0, top + neck + 0.08f, -0.01f), Quaternion.Euler(-10, 0, 0)),
                new Vector3(0.085f, 0.17f, 0.02f), T(kind == GuitarKind.Acoustic ? BCV_Art.Thing.WoodDark : bodyColour));
            if (kind == GuitarKind.Acoustic)
            {
                mb.Tube(m.MultiplyPoint3x4(new Vector3(0, 0.07f, depth * 0.5f)), m.MultiplyPoint3x4(new Vector3(0, 0.07f, depth * 0.5f + 0.002f)),
                    0.052f, 0.052f, 16, true, T(BCV_Art.Thing.Phone));
                mb.Box(m * Tr(new Vector3(0, -0.12f, depth * 0.5f)), new Vector3(0.16f, 0.03f, 0.01f), T(BCV_Art.Thing.WoodDark));
            }
            else
            {
                // Pickguard and pickups
                var guard = new List<Vector2>();
                foreach (var p in outline)
                {
                    guard.Add(new Vector2(p.x * 0.62f + 0.03f, p.y * 0.6f - 0.01f));
                }

                int guardColour = bodyColour == BCV_Art.Thing.Black ? BCV_Art.Thing.White : BCV_Art.Thing.Black;
                mb.Extrude(m * Tr(new Vector3(0, 0, depth * 0.5f + 0.002f)), guard, 0.003f, T(guardColour));
                for (int i = 0; i < (kind == GuitarKind.Bass ? 1 : 2); i++)
                {
                    mb.Box(m * Tr(new Vector3(0, 0.05f - i * 0.09f, depth * 0.5f + 0.006f)), new Vector3(0.085f, 0.022f, 0.008f),
                        T(BCV_Art.Thing.Black));
                }

                mb.Box(m * Tr(new Vector3(0, -0.15f, depth * 0.5f + 0.006f)), new Vector3(0.09f, 0.025f, 0.01f), T(BCV_Art.Thing.Chrome));
            }

            return neck + top;
        }

        public static void MicStand(MeshBuilder mb, Matrix4x4 m, float height, Vector3 micTip)
        {
            mb.Cylinder(m, 0.13f, 0.12f, 0.025f, 12, true, T(BCV_Art.Thing.Black));
            var poleTop = new Vector3(0, height - 0.12f, 0);
            mb.Tube(m.MultiplyPoint3x4(Vector3.zero), m.MultiplyPoint3x4(poleTop), 0.012f, 0.011f, 8, true, T(BCV_Art.Thing.Black));
            mb.Tube(m.MultiplyPoint3x4(poleTop), m.MultiplyPoint3x4(micTip + (poleTop - micTip).normalized * 0.12f), 0.009f, 0.009f, 6,
                true, T(BCV_Art.Thing.Black));
            // The microphone: a body and a grille
            Vector3 dir = (micTip - poleTop).normalized;
            Vector3 back = micTip - dir * 0.17f;
            mb.Tube(m.MultiplyPoint3x4(back), m.MultiplyPoint3x4(micTip - dir * 0.03f), 0.016f, 0.022f, 10, true,
                T(BCV_Art.Thing.Black));
            mb.Ellipsoid(m * Tr(micTip - dir * 0.02f), Vector3.one * 0.028f, 10, 6, T(BCV_Art.Thing.Chrome));
        }

        /// <summary>A stage piano on an X stand; the keys' front edge is at local -Z (towards the player at -Z).</summary>
        public static void Keyboard(MeshBuilder mb, Matrix4x4 m, float height, int bodyColour)
        {
            float w = 1.12f;
            foreach (int s in new[] { -1, 1 })
            {
                mb.Box(m * TRS(new Vector3(0, height * 0.46f, s * 0.0f), Quaternion.Euler(0, 0, s * 38f)),
                    new Vector3(0.04f, height * 1.1f, 0.04f), T(BCV_Art.Thing.Black));
            }

            mb.Box(m * Tr(new Vector3(0, height + 0.05f, 0)), new Vector3(w, 0.1f, 0.34f), T(bodyColour));
            mb.Box(m * Tr(new Vector3(0, height + 0.095f, -0.07f)), new Vector3(w - 0.12f, 0.025f, 0.16f), T(BCV_Art.Thing.White));
            int keys = 36;
            float kw = (w - 0.12f) / keys;
            int[] pattern = { 1, 1, 0, 1, 1, 1, 0 };
            for (int i = 0; i < keys - 1; i++)
            {
                if (pattern[i % 7] == 0)
                {
                    continue;
                }

                float x = -(w - 0.12f) * 0.5f + (i + 1) * kw;
                mb.Box(m * Tr(new Vector3(x, height + 0.115f, -0.04f)), new Vector3(kw * 0.55f, 0.02f, 0.095f),
                    T(BCV_Art.Thing.Black));
            }
        }

        /// <summary>A drum kit for a drummer sitting at the origin facing +Z.</summary>
        public static void DrumKit(MeshBuilder mb, Matrix4x4 m, int shell, bool small)
        {
            Vector2 sh = T(shell), chrome = T(BCV_Art.Thing.Chrome), bronze = T(BCV_Art.Thing.Bronze),
                head = T(BCV_Art.Thing.Cream), black = T(BCV_Art.Thing.Black);
            Vector3 P(Vector3 p) => m.MultiplyPoint3x4(p);
            // Throne
            mb.Tube(P(new Vector3(0, 0, -0.05f)), P(new Vector3(0, 0.42f, -0.05f)), 0.02f, 0.02f, 6, false, chrome);
            mb.Cylinder(m * Tr(new Vector3(0, 0.42f, -0.05f)), 0.19f, 0.18f, 0.09f, 14, true, black);
            // Kick
            float kr = small ? 0.24f : 0.28f;
            mb.Tube(P(new Vector3(0, kr + 0.02f, 0.42f)), P(new Vector3(0, kr + 0.02f, 0.82f)), kr, kr, 20, false, sh);
            mb.Tube(P(new Vector3(0, kr + 0.02f, 0.82f)), P(new Vector3(0, kr + 0.02f, 0.83f)), kr * 0.97f, kr * 0.97f, 20, true, head);
            mb.Tube(P(new Vector3(0, kr + 0.02f, 0.41f)), P(new Vector3(0, kr + 0.02f, 0.42f)), kr * 1.02f, kr * 1.02f, 20, true, chrome);
            // Snare
            var snare = m * TRS(new Vector3(-0.24f, 0.6f, 0.34f), Quaternion.Euler(-8, 0, 6));
            mb.Cylinder(snare, 0.18f, 0.18f, 0.13f, 18, true, chrome);
            mb.Cylinder(snare * Tr(new Vector3(0, 0.13f, 0)), 0.175f, 0.175f, 0.004f, 18, true, head);
            mb.Tube(P(new Vector3(-0.24f, 0, 0.34f)), P(new Vector3(-0.24f, 0.6f, 0.34f)), 0.012f, 0.012f, 6, false, chrome);
            // Rack toms on the kick
            foreach (var (x, r) in small ? new[] { (0.05f, 0.15f) } : new[] { (-0.14f, 0.15f), (0.17f, 0.165f) })
            {
                var tom = m * TRS(new Vector3(x, kr * 2 + 0.2f, 0.58f), Quaternion.Euler(-22, 0, x * -40f));
                mb.Cylinder(tom, r, r, 0.2f, 16, true, sh);
                mb.Cylinder(tom * Tr(new Vector3(0, 0.2f, 0)), r * 0.97f, r * 0.97f, 0.004f, 16, true, head);
            }

            // Floor tom
            mb.Cylinder(m * Tr(new Vector3(0.42f, 0.2f, 0.32f)), 0.2f, 0.2f, 0.4f, 18, true, sh);
            mb.Cylinder(m * Tr(new Vector3(0.42f, 0.6f, 0.32f)), 0.195f, 0.195f, 0.004f, 18, true, head);
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120f * Mathf.Deg2Rad;
                var foot = new Vector3(0.42f + Mathf.Cos(a) * 0.26f, 0, 0.32f + Mathf.Sin(a) * 0.26f);
                mb.Tube(P(foot), P(new Vector3(0.42f + Mathf.Cos(a) * 0.2f, 0.35f, 0.32f + Mathf.Sin(a) * 0.2f)), 0.01f, 0.01f, 5, false, chrome);
            }

            // Cymbals: hi-hat, crash, ride
            void Cymbal(Vector3 at, float r, float tilt, float yaw)
            {
                mb.Tube(P(new Vector3(at.x, 0, at.z)), P(at), 0.012f, 0.01f, 6, false, chrome);
                var cm = m * TRS(at, Quaternion.Euler(tilt, yaw, 0));
                mb.Cylinder(cm, r, r * 0.12f, 0.025f, 20, true, bronze);
                mb.Cylinder(cm * Tr(new Vector3(0, -0.012f, 0)), r * 0.98f, r * 0.9f, 0.006f, 20, true, bronze);
            }

            Cymbal(new Vector3(-0.5f, 0.92f, 0.28f), 0.18f, -6, 0);
            Cymbal(new Vector3(-0.5f, 0.88f, 0.28f), 0.18f, 0, 0);
            Cymbal(new Vector3(-0.45f, small ? 1.2f : 1.38f, 0.72f), 0.23f, -18, -20);
            if (!small)
            {
                Cymbal(new Vector3(0.62f, 1.18f, 0.62f), 0.27f, -14, 25);
                Cymbal(new Vector3(0.2f, 1.45f, 0.9f), 0.2f, -20, 0);
            }
        }

        // ---------- backline and sound ----------

        /// <summary>An amp stack. style 0: tweed combo; 1: half stack; 2: full stack; 3: bass rig. Faces +Z.</summary>
        public static void Amp(MeshBuilder mb, Matrix4x4 m, int style)
        {
            Vector2 tolex = T(BCV_Art.Thing.Black), grille = T(BCV_Art.Thing.DarkMetal), plate = T(BCV_Art.Thing.Gold),
                white = T(BCV_Art.Thing.Cream);
            switch (style)
            {
                case 0:
                {
                    var body = T(BCV_Art.Thing.WoodLight);
                    mb.Box(m * Tr(new Vector3(0, 0.27f, 0)), new Vector3(0.62f, 0.52f, 0.26f), body);
                    mb.Box(m * Tr(new Vector3(0, 0.22f, 0.125f)), new Vector3(0.54f, 0.36f, 0.02f), T(BCV_Art.Thing.WoodDark));
                    mb.Box(m * Tr(new Vector3(0, 0.47f, 0.125f)), new Vector3(0.56f, 0.07f, 0.02f), white);
                    break;
                }
                case 3:
                {
                    mb.Box(m * Tr(new Vector3(0, 0.62f, 0)), new Vector3(0.62f, 1.2f, 0.46f), tolex);
                    mb.Box(m * Tr(new Vector3(0, 0.62f, 0.225f)), new Vector3(0.56f, 1.12f, 0.02f), grille);
                    mb.Box(m * Tr(new Vector3(0, 1.36f, -0.02f)), new Vector3(0.6f, 0.26f, 0.4f), tolex);
                    mb.Box(m * Tr(new Vector3(0, 1.36f, 0.18f)), new Vector3(0.54f, 0.1f, 0.01f), T(BCV_Art.Thing.Chrome));
                    break;
                }
                default:
                {
                    int cabs = style == 2 ? 2 : 1;
                    for (int i = 0; i < cabs; i++)
                    {
                        float y = 0.38f + i * 0.77f;
                        mb.Box(m * Tr(new Vector3(0, y, 0)), new Vector3(0.76f, 0.76f, 0.36f), tolex);
                        mb.Box(m * Tr(new Vector3(0, y, 0.175f)), new Vector3(0.68f, 0.68f, 0.02f), grille);
                        mb.Box(m * Tr(new Vector3(-0.22f, y + 0.27f, 0.19f)), new Vector3(0.16f, 0.05f, 0.01f), white);
                    }

                    float hy = cabs * 0.77f + 0.14f;
                    mb.Box(m * Tr(new Vector3(0, hy, -0.03f)), new Vector3(0.76f, 0.27f, 0.26f), tolex);
                    mb.Box(m * Tr(new Vector3(0, hy - 0.02f, 0.1f)), new Vector3(0.7f, 0.09f, 0.01f), plate);
                    mb.Box(m * Tr(new Vector3(-0.2f, hy + 0.08f, 0.105f)), new Vector3(0.2f, 0.05f, 0.01f), white);
                    break;
                }
            }
        }

        public static void Wedge(MeshBuilder mb, Matrix4x4 m)
        {
            mb.Box(m * TRS(new Vector3(0, 0.16f, 0), Quaternion.Euler(-35, 0, 0)), new Vector3(0.6f, 0.32f, 0.38f), T(BCV_Art.Thing.Black));
            mb.Box(m * TRS(new Vector3(0, 0.19f, 0.1f), Quaternion.Euler(-35, 0, 0)), new Vector3(0.54f, 0.26f, 0.02f),
                T(BCV_Art.Thing.DarkMetal));
        }

        /// <summary>A PA box standing on its base, front at +Z.</summary>
        public static void Speaker(MeshBuilder mb, Matrix4x4 m, float w, float h, float d)
        {
            mb.Box(m * Tr(new Vector3(0, h * 0.5f, 0)), new Vector3(w, h, d), T(BCV_Art.Thing.Black));
            int cones = Mathf.Max(1, Mathf.RoundToInt(h / (w * 0.9f)));
            float r = Mathf.Min(w * 0.38f, h / (cones + 0.6f) * 0.45f);
            for (int i = 0; i < cones; i++)
            {
                float y = h * (0.35f + 0.55f * i / Mathf.Max(1, cones)) * (cones == 1 ? 1f : 0.9f);
                var c = m.MultiplyPoint3x4(new Vector3(0, Mathf.Min(y, h - r * 1.3f), d * 0.5f));
                mb.Tube(c, c + m.MultiplyVector(Vector3.forward) * 0.01f, r, r * 0.95f, 16, true, T(BCV_Art.Thing.DarkMetal));
                mb.Tube(c + m.MultiplyVector(Vector3.forward) * 0.005f, c + m.MultiplyVector(Vector3.forward) * 0.03f,
                    r * 0.25f, r * 0.2f, 10, true, T(BCV_Art.Thing.Black));
            }

            mb.Box(m * Tr(new Vector3(0, h - r * 0.6f, d * 0.5f + 0.005f)), new Vector3(w * 0.5f, r * 0.5f, 0.02f), T(BCV_Art.Thing.DarkMetal));
        }

        /// <summary>A flown line array hanging down from the matrix origin, curving towards +Z.</summary>
        public static void LineArray(MeshBuilder mb, Matrix4x4 m, int boxes, float scale)
        {
            float y = 0f;
            float angle = 0f;
            mb.Box(m * Tr(new Vector3(0, 0.05f, 0)), new Vector3(1.1f * scale, 0.1f, 0.6f * scale), T(BCV_Art.Thing.DarkMetal));
            var cursor = Vector3.zero;
            for (int i = 0; i < boxes; i++)
            {
                float bh = 0.36f * scale;
                var rot = Quaternion.Euler(angle, 0, 0);
                var centre = cursor + rot * new Vector3(0, -bh * 0.5f, 0);
                mb.Box(m * TRS(centre, rot), new Vector3(1.0f * scale, bh * 0.96f, 0.55f * scale), T(BCV_Art.Thing.Black));
                mb.Box(m * TRS(centre + rot * new Vector3(0, 0, 0.28f * scale), rot), new Vector3(0.94f * scale, bh * 0.8f, 0.01f),
                    T(BCV_Art.Thing.DarkMetal));
                cursor += rot * new Vector3(0, -bh, 0);
                angle += Mathf.Lerp(0.5f, 6f, i / (float) Mathf.Max(1, boxes - 1));
                y -= bh;
            }
        }

        /// <summary>Square box truss from a to b (world points), aluminium.</summary>
        public static void Truss(MeshBuilder mb, Vector3 a, Vector3 b, float size = 0.3f)
        {
            Vector3 dir = (b - a);
            float len = dir.magnitude;
            if (len < 0.01f)
            {
                return;
            }

            dir /= len;
            Vector3 up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
            Vector3 s1 = Vector3.Cross(dir, up).normalized * size * 0.5f;
            Vector3 s2 = Vector3.Cross(dir, s1).normalized * size * 0.5f;
            Vector3[] corners = { s1 + s2, s1 - s2, -s1 - s2, -s1 + s2 };
            var alu = T(BCV_Art.Thing.Chrome);
            foreach (var c in corners)
            {
                mb.Tube(a + c, b + c, 0.024f, 0.024f, 6, false, alu);
            }

            int steps = Mathf.Max(1, Mathf.RoundToInt(len / (size * 1.6f)));
            float step = len / steps;
            for (int i = 0; i < steps; i++)
            {
                Vector3 p0 = a + dir * (i * step), p1 = a + dir * ((i + 1) * step);
                for (int f = 0; f < 4; f++)
                {
                    Vector3 c0 = corners[f], c1 = corners[(f + 1) % 4];
                    if (i % 2 == 0)
                    {
                        mb.Tube(p0 + c0, p1 + c1, 0.011f, 0.011f, 4, false, alu);
                    }
                    else
                    {
                        mb.Tube(p0 + c1, p1 + c0, 0.011f, 0.011f, 4, false, alu);
                    }
                }
            }
        }

        /// <summary>A par can at a point aimed at a target; its lens goes into the glow builder.</summary>
        public static void ParCan(MeshBuilder mb, MeshBuilder lens, Vector3 at, Vector3 aim, float size = 1f)
        {
            Vector3 dir = (aim - at).normalized;
            Vector3 back = at - dir * 0.15f * size, front = at + dir * 0.15f * size;
            mb.Tube(back, front, 0.09f * size, 0.115f * size, 10, true, T(BCV_Art.Thing.Black));
            mb.Box(Matrix4x4.Translate(at + Vector3.up * 0.13f * size), new Vector3(0.03f, 0.2f, 0.03f) * size, T(BCV_Art.Thing.Black));
            lens?.Tube(front, front + dir * 0.006f, 0.1f * size, 0.1f * size, 10, true);
        }

        /// <summary>A moving head light standing or hanging at a point, lens aimed at a target.</summary>
        public static void MovingHead(MeshBuilder mb, MeshBuilder lens, Vector3 at, Vector3 aim, bool hanging)
        {
            float s = hanging ? -1f : 1f;
            mb.Box(Matrix4x4.Translate(at), new Vector3(0.42f, 0.16f, 0.32f), T(BCV_Art.Thing.Black));
            Vector3 head = at + Vector3.up * s * 0.32f;
            mb.Box(Matrix4x4.Translate(at + new Vector3(-0.2f, s * 0.18f, 0)), new Vector3(0.05f, 0.3f, 0.12f), T(BCV_Art.Thing.Black));
            mb.Box(Matrix4x4.Translate(at + new Vector3(0.2f, s * 0.18f, 0)), new Vector3(0.05f, 0.3f, 0.12f), T(BCV_Art.Thing.Black));
            Vector3 dir = (aim - head).normalized;
            mb.Tube(head - dir * 0.16f, head + dir * 0.16f, 0.15f, 0.12f, 12, true, T(BCV_Art.Thing.Black));
            lens?.Tube(head + dir * 0.16f, head + dir * 0.166f, 0.1f, 0.1f, 12, true);
        }

        // ---------- furniture ----------

        public static void RoundTable(MeshBuilder mb, Matrix4x4 m, float height = 0.74f, float radius = 0.36f, int top = BCV_Art.Thing.WoodDark)
        {
            mb.Cylinder(m * Tr(new Vector3(0, height - 0.03f, 0)), radius, radius, 0.03f, 16, true, T(top));
            mb.Tube(m.MultiplyPoint3x4(Vector3.zero), m.MultiplyPoint3x4(new Vector3(0, height - 0.03f, 0)), 0.03f, 0.03f, 8, false,
                T(BCV_Art.Thing.Black));
            mb.Cylinder(m, 0.24f, 0.22f, 0.03f, 12, true, T(BCV_Art.Thing.Black));
        }

        /// <summary>A plain chair, the seated person faces +Z.</summary>
        public static void Chair(MeshBuilder mb, Matrix4x4 m, int colour)
        {
            Vector2 c = T(colour);
            mb.Box(m * Tr(new Vector3(0, 0.44f, 0)), new Vector3(0.44f, 0.04f, 0.42f), c);
            mb.Box(m * Tr(new Vector3(0, 0.67f, -0.2f)), new Vector3(0.44f, 0.42f, 0.03f), c);
            foreach (var x in new[] { -0.19f, 0.19f })
            {
                foreach (var z in new[] { -0.18f, 0.18f })
                {
                    mb.Box(m * Tr(new Vector3(x, 0.21f, z)), new Vector3(0.035f, 0.42f, 0.035f), c);
                }
            }
        }

        /// <summary>A theatre seat (velvet), person faces +Z.</summary>
        public static void TheatreSeat(MeshBuilder mb, Matrix4x4 m)
        {
            Vector2 red = T(BCV_Art.Thing.Red), black = T(BCV_Art.Thing.Black);
            mb.Box(m * Tr(new Vector3(0, 0.42f, 0.02f)), new Vector3(0.5f, 0.1f, 0.46f), red);
            mb.Box(m * TRS(new Vector3(0, 0.72f, -0.22f), Quaternion.Euler(-8, 0, 0)), new Vector3(0.5f, 0.62f, 0.08f), red);
            mb.Box(m * Tr(new Vector3(0.27f, 0.55f, -0.02f)), new Vector3(0.05f, 0.08f, 0.5f), black);
            mb.Box(m * Tr(new Vector3(0.27f, 0.27f, -0.02f)), new Vector3(0.04f, 0.5f, 0.06f), black);
        }

        public static void Candle(MeshBuilder glow, Matrix4x4 m)
        {
            glow.Cylinder(m, 0.035f, 0.035f, 0.08f, 8, true);
        }

        public static void Barrier(MeshBuilder mb, Vector3 from, Vector3 to)
        {
            Vector3 dir = to - from;
            float len = dir.magnitude;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.0f));
            var grey = T(BCV_Art.Thing.Chrome);
            for (int i = 0; i < n; i++)
            {
                Vector3 a = from + dir * (i / (float) n), b = from + dir * ((i + 1) / (float) n);
                Vector3 mid = (a + b) * 0.5f;
                var rot = Quaternion.LookRotation(Vector3.Cross(dir.normalized, Vector3.up));
                mb.Box(Matrix4x4.TRS(mid + Vector3.up * 0.6f, rot, Vector3.one), new Vector3(len / n - 0.04f, 1.1f, 0.05f), T(BCV_Art.Thing.DarkMetal));
                mb.Box(Matrix4x4.TRS(mid + Vector3.up * 1.18f, rot, Vector3.one), new Vector3(len / n, 0.06f, 0.12f), grey);
                mb.Box(Matrix4x4.TRS(mid + rot * new Vector3(0, 0.03f, 0.4f), rot, Vector3.one), new Vector3(len / n - 0.04f, 0.04f, 0.8f), grey);
            }
        }
    }
}
