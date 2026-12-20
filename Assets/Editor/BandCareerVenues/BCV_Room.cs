using System.Collections.Generic;
using UnityEngine;

namespace BandCareerVenues
{
    /// <summary>The room, the stage and the furniture of a venue.</summary>
    public static class BCV_Room
    {
        private static Vector2 T(int thing) => BCV_Art.ThingUv(thing);

        public static void Build(VenueContext c)
        {
            var s = c.S;
            c.ZBack = s.D * 0.5f;
            c.ZFront = c.ZBack - s.StageD;
            c.AudienceBack = -s.D * 0.5f + 0.6f;
            c.RiserH = s.Riser ? (s.StageW > 9 ? 0.5f : 0.35f) : 0f;
            c.TrussY = s.Kind == "festival" ? s.StageH + 9f : Mathf.Min(s.H - 0.45f, s.StageH + (s.H > 7 ? 5.5f : 2.7f));
            if (s.H < 4f)
            {
                c.TrussY = s.H - 0.3f;
            }

            if (c.Outdoor)
            {
                BCV_Festival.Build(c);
            }
            else
            {
                Shell(c);
            }

            Stage(c);
            if (!c.Outdoor)
            {
                Dressing(c);
            }
        }

        // ---------- shell ----------

        private static void Shell(VenueContext c)
        {
            var s = c.S;
            float hw = s.W * 0.5f, hd = s.D * 0.5f;
            var floor = BCV_Art.Tex(s.Floor, s.FloorTint, s.FloorSmooth);
            c.Tex(floor, 2f).BoxMinMax(new Vector3(-hw, -0.2f, -hd), new Vector3(hw, 0f, hd));

            var wall = BCV_Art.Tex(s.Wall, s.WallTint, 0.15f);
            var lower = s.WallLower != null ? BCV_Art.Tex(s.WallLower, s.WallLowerTint, 0.3f) : null;
            float springY = s.Vault ? Mathf.Max(1.6f, s.H * 0.48f) : s.H;
            float wallTop = s.Vault ? springY : s.H;
            const float t = 0.3f;
            // Side walls, back wall (audience end) and stage wall
            WallBox(c, wall, lower, new Vector3(-hw - t, 0, -hd - t), new Vector3(-hw, wallTop, hd + t), s.WallLowerHeight);
            WallBox(c, wall, lower, new Vector3(hw, 0, -hd - t), new Vector3(hw + t, wallTop, hd + t), s.WallLowerHeight);
            WallBox(c, wall, lower, new Vector3(-hw, 0, -hd - t), new Vector3(hw, s.H, -hd), s.WallLowerHeight);
            c.Tex(wall, 2f).BoxMinMax(new Vector3(-hw, 0, hd), new Vector3(hw, s.H, hd + t));

            var ceiling = BCV_Art.Tex(s.Ceiling, s.CeilingTint, 0.1f);
            if (s.Vault)
            {
                var profile = new List<Vector2>();
                const int n = 24;
                for (int i = 0; i <= n; i++)
                {
                    float a = i / (float) n * Mathf.PI;
                    profile.Add(new Vector2(-Mathf.Cos(a) * hw, springY + Mathf.Sin(a) * (s.H - springY)));
                }

                c.Tex(ceiling, 2f).Sweep(Matrix4x4.identity, profile, -hd, hd, new Vector2(0, springY));
            }
            else
            {
                c.Tex(ceiling, 2.5f).BoxMinMax(new Vector3(-hw - t, s.H, -hd - t), new Vector3(hw + t, s.H + 0.2f, hd + t));
                // Beams across the ceiling
                if (s.H < 8f)
                {
                    var beam = BCV_Art.Tex("dark_wooden_planks", new Color(0.3f, 0.25f, 0.22f), 0.1f);
                    for (float z = -hd + 2.5f; z < hd - 1f; z += 3.2f)
                    {
                        c.Tex(beam, 2f).BoxMinMax(new Vector3(-hw, s.H - 0.28f, z - 0.14f), new Vector3(hw, s.H, z + 0.14f));
                    }
                }
            }

            // Skirting board
            var skirt = T(BCV_Art.Thing.Black);
            c.Matte.BoxMinMax(new Vector3(-hw, 0, -hd), new Vector3(-hw + 0.03f, 0.12f, hd), skirt);
            c.Matte.BoxMinMax(new Vector3(hw - 0.03f, 0, -hd), new Vector3(hw, 0.12f, hd), skirt);

            // Exit signs by the back corners
            foreach (float x in new[] { -hw + 1.2f, hw - 1.2f })
            {
                c.Glow(new Color(0.2f, 2.2f, 0.6f)).Box(Matrix4x4.Translate(new Vector3(x, Mathf.Min(2.4f, wallTop - 0.25f), -hd + 0.03f)),
                    new Vector3(0.36f, 0.14f, 0.04f));
                // Door
                c.Matte.BoxMinMax(new Vector3(x - 0.5f, 0, -hd + 0.01f), new Vector3(x + 0.5f, 2.1f, -hd + 0.06f), T(BCV_Art.Thing.DarkMetal));
            }
        }

        private static void WallBox(VenueContext c, Material wall, Material lower, Vector3 min, Vector3 max, float lowerH)
        {
            if (lower == null)
            {
                c.Tex(wall, 2f).BoxMinMax(min, max);
                return;
            }

            c.Tex(lower, 1.5f).BoxMinMax(min, new Vector3(max.x, lowerH, max.z));
            c.Tex(wall, 2f).BoxMinMax(new Vector3(min.x, lowerH, min.z), max);
            // A rail on top of the panelling
            Vector3 a = new Vector3(min.x - 0.03f, lowerH - 0.03f, min.z), b = new Vector3(max.x + 0.03f, lowerH + 0.05f, max.z);
            c.Matte.BoxMinMax(a, b, T(BCV_Art.Thing.WoodDark));
        }

        // ---------- stage ----------

        private static void Stage(VenueContext c)
        {
            var s = c.S;
            float hw = s.StageW * 0.5f;
            var top = BCV_Art.Tex(s.StageFloor, new Color(0.45f, 0.45f, 0.45f), 0.3f);
            var front = BCV_Art.Tex(s.StageFront, s.StageFrontTint, 0.2f);
            c.Tex(top, 1.5f).BoxMinMax(new Vector3(-hw, s.StageH - 0.05f, c.ZFront), new Vector3(hw, s.StageH, c.ZBack));
            c.Tex(front, 1.5f).BoxMinMax(new Vector3(-hw, 0, c.ZFront), new Vector3(hw, s.StageH - 0.05f, c.ZBack));
            c.Block(-hw - 0.4f, c.ZFront - 0.4f, hw + 0.4f, c.ZBack + 1f);
            // Steps at one side for small stages
            if (s.StageH > 0.3f && s.StageH < 1.2f && s.StageW < s.W - 1.5f)
            {
                for (int i = 0; i < 3; i++)
                {
                    float h = s.StageH * (i + 1) / 4f;
                    c.Tex(front, 1.5f).BoxMinMax(new Vector3(hw, 0, c.ZFront + 0.3f + i * 0.3f), new Vector3(hw + 0.6f, h, c.ZBack - 0.5f));
                }
            }

            // Drum riser
            float zDrums = c.ZFront + s.StageD * 0.7f;
            if (c.RiserH > 0f)
            {
                float rw = s.StageW > 9 ? 3.4f : 2.6f, rd = s.StageW > 9 ? 2.8f : 2.2f;
                c.Tex(BCV_Art.Tex("black_painted_planks", new Color(0.25f, 0.25f, 0.25f), 0.2f), 1.5f)
                    .BoxMinMax(new Vector3(-rw * 0.5f, s.StageH, zDrums - rd * 0.45f), new Vector3(rw * 0.5f, s.StageH + c.RiserH, zDrums + rd * 0.55f));
            }

            // Where the band stands
            float y = s.StageH;
            float sd = s.StageD;
            float spread = Mathf.Min(hw * 0.62f, 3.6f);
            c.Slots["Vocals"] = new Vector3(0, y, c.ZFront + Mathf.Clamp(sd * 0.25f, 0.75f, 2f));
            c.Slots["Guitar"] = new Vector3(-spread, y, c.ZFront + Mathf.Clamp(sd * 0.36f, 1.0f, 2.6f));
            c.Slots["Bass"] = new Vector3(spread, y, c.ZFront + Mathf.Clamp(sd * 0.36f, 1.0f, 2.6f));
            c.Slots["Drums"] = new Vector3(0, y + c.RiserH, zDrums);
            c.Slots["Keys"] = new Vector3(-Mathf.Min(hw * 0.72f, spread + 1.6f), y, c.ZFront + sd * 0.68f);
            if (s.StageW < 5f)
            {
                // A tiny stage: keys squeeze in beside the drums
                c.Slots["Keys"] = new Vector3(-hw + 0.55f, y, c.ZFront + sd * 0.78f);
                c.Slots["Guitar"] = new Vector3(-spread, y, c.ZFront + sd * 0.38f);
            }

            c.BandCentre = new Vector3(0, y + 1.3f, c.ZFront + sd * 0.45f);

            Backdrop(c);
            Backline(c);
        }

        private static void Backdrop(VenueContext c)
        {
            var s = c.S;
            float w = Mathf.Min(s.StageW + 1.5f, s.W);
            float h = Mathf.Min(s.H - s.StageH, c.TrussY + 1.5f - s.StageH);
            if (c.Outdoor)
            {
                h = 9f;
            }

            if (s.Backdrop == "curtain")
            {
                var velvet = BCV_Art.Tex("velour_velvet", s.BackdropTint, 0.25f, 0.6f);
                var m = Matrix4x4.TRS(new Vector3(0, s.StageH + h * 0.5f, c.ZBack - 0.25f), Quaternion.Euler(0, 180, 0), Vector3.one);
                c.Tex(velvet, 1.2f).Surface(m, new Vector2(w, h), Mathf.RoundToInt(w * 6), 2,
                    (x, yy) => Mathf.Sin(x * 7.5f) * 0.06f + Mathf.Sin(x * 2.1f) * 0.04f);
            }

            if (s.ScreenBackdrop)
            {
                float sw = Mathf.Min(s.StageW * 0.85f, 16f);
                float sh = Mathf.Min(sw * 9f / 16f, (c.Outdoor ? 9f : s.H - s.StageH - 1.2f));
                sw = Mathf.Min(sw, sh * 16f / 9f);
                float cy = s.StageH + 0.9f + sh * 0.5f + (c.RiserH > 0 ? 0.6f : 0f);
                var screen = BCV_Art.Screen(sw / sh);
                var mb = new MeshBuilder();
                mb.Plane(Matrix4x4.TRS(new Vector3(0, cy, c.ZBack - 0.35f), Quaternion.identity, Vector3.one), new Vector2(sw, sh));
                c.Obj(c.Set, "LedWall", mb, screen);
                c.Matte.BoxMinMax(new Vector3(-sw * 0.5f - 0.12f, cy - sh * 0.5f - 0.12f, c.ZBack - 0.33f),
                    new Vector3(sw * 0.5f + 0.12f, cy + sh * 0.5f + 0.12f, c.ZBack - 0.2f), T(BCV_Art.Thing.Black));
            }
        }

        private static void Backline(VenueContext c)
        {
            var s = c.S;
            var gear = c.Gear;
            float zAmp = c.ZBack - (s.StageD > 4f ? 0.9f : 0.45f);
            Vector3 g = c.Slots["Guitar"], b = c.Slots["Bass"];
            var faceAudience = Quaternion.Euler(0, 180, 0);
            if (s.AmpStyle == 2 && s.StageW > 7f)
            {
                // A wall of stacks behind guitar and bass
                int per = s.StageW > 10 ? 3 : 2;
                for (int i = 0; i < per; i++)
                {
                    BCV_Props.Amp(gear, Matrix4x4.TRS(new Vector3(g.x - 0.4f + i * 0.8f - (per - 1) * 0.4f, s.StageH, zAmp), faceAudience, Vector3.one), 2);
                    BCV_Props.Amp(gear, Matrix4x4.TRS(new Vector3(b.x - 0.4f + i * 0.8f - (per - 1) * 0.4f + 0.4f, s.StageH, zAmp), faceAudience, Vector3.one),
                        i == 0 ? 3 : 2);
                }
            }
            else
            {
                BCV_Props.Amp(gear, Matrix4x4.TRS(new Vector3(g.x, s.StageH, zAmp), faceAudience, Vector3.one), s.AmpStyle == 0 ? 0 : 1);
                BCV_Props.Amp(gear, Matrix4x4.TRS(new Vector3(b.x, s.StageH, zAmp), faceAudience, Vector3.one), 3);
            }

            // Wedges at the front edge, facing the band
            if (s.StageD > 2.4f)
            {
                foreach (var key in new[] { "Vocals", "Guitar", "Bass" })
                {
                    var p = c.Slots[key];
                    BCV_Props.Wedge(gear, Matrix4x4.TRS(new Vector3(p.x, s.StageH, c.ZFront + 0.35f), Quaternion.identity, Vector3.one));
                }
            }

            // PA: speakers on the stage corners or flown arrays
            float hw = s.StageW * 0.5f;
            if (s.LineArray)
            {
                float y = c.Outdoor ? s.StageH + 10.5f : Mathf.Min(s.H - 0.8f, s.StageH + 8f);
                int boxes = c.Outdoor ? 12 : s.W > 30 ? 10 : 8;
                foreach (int side in new[] { -1, 1 })
                {
                    var m = Matrix4x4.TRS(new Vector3(side * (hw + 1.6f), y, c.ZFront - 0.6f), Quaternion.Euler(0, 180 - side * 12f, 0), Vector3.one);
                    BCV_Props.LineArray(gear, m, boxes, c.Outdoor ? 1.2f : 1f);
                    // Subs on the floor
                    for (int i = 0; i < 2; i++)
                    {
                        BCV_Props.Speaker(gear, Matrix4x4.TRS(new Vector3(side * (hw - 0.8f - i * 1.1f), 0, c.ZFront - 0.6f),
                            Quaternion.Euler(0, 180, 0), Vector3.one), 1.0f, 0.75f, 0.9f);
                    }
                }
            }
            else
            {
                float scale = Mathf.Clamp(s.W / 14f, 0.6f, 1.2f);
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * Mathf.Min(hw + 0.55f * scale, s.W * 0.5f - 0.5f);
                    float floorY = Mathf.Abs(x) > hw ? 0f : s.StageH;
                    var m = Matrix4x4.TRS(new Vector3(x, floorY, c.ZFront + 0.3f), Quaternion.Euler(0, 180 + side * 8f, 0), Vector3.one * scale);
                    BCV_Props.Speaker(gear, m, 0.7f, 0.65f, 0.75f);
                    BCV_Props.Speaker(gear, m * Matrix4x4.Translate(new Vector3(0, 0.66f, 0)), 0.6f, 0.95f, 0.55f);
                    c.Block(x - 0.6f, c.ZFront - 0.3f, x + 0.6f, c.ZFront + 1f);
                }
            }
        }

        // ---------- furniture and decoration ----------

        private static void Dressing(VenueContext c)
        {
            var s = c.S;
            var r = c.Rng;
            float hw = s.W * 0.5f, hd = s.D * 0.5f;

            if (s.Bar)
            {
                Bar(c);
            }

            if (s.Pillars)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float x = side * hw * 0.45f;
                    float z = -hd * 0.2f;
                    c.Tex(BCV_Art.Tex(s.Wall, s.WallTint), 2f).BoxMinMax(new Vector3(x - 0.25f, 0, z - 0.25f), new Vector3(x + 0.25f, s.H, z + 0.25f));
                    c.Block(x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f);
                }
            }

            if (s.Pipes)
            {
                // Pipes along the ceiling, and a few runs down the walls
                var pipe = T(BCV_Art.Thing.DarkMetal);
                for (int i = 0; i < 4; i++)
                {
                    float x = -hw + 0.4f + i * 0.28f;
                    c.Gear.Tube(new Vector3(x, s.H - 0.25f - (i % 2) * 0.12f, -hd), new Vector3(x, s.H - 0.25f - (i % 2) * 0.12f, hd), 0.06f + i * 0.015f,
                        0.06f + i * 0.015f, 10, false, pipe);
                }

                c.Gear.Tube(new Vector3(hw - 0.5f, s.H - 0.35f, -hd), new Vector3(hw - 0.5f, s.H - 0.35f, hd), 0.12f, 0.12f, 12, false,
                    T(BCV_Art.Thing.Chrome));
                if (s.Kind == "basement")
                {
                    BCV_Art.Prop("modular_industrial_pipes_01", c.Set, new Vector3(-hw + 0.2f, 0, -hd * 0.3f), 90);
                    BCV_Art.Prop("modular_industrial_pipes_01", c.Set, new Vector3(hw - 0.2f, 0, hd * 0.1f), -90);
                }
            }

            if (s.Fluoro)
            {
                for (float z = -hd + 2f; z < c.ZFront; z += 3.5f)
                {
                    foreach (float x in new[] { -hw * 0.4f, hw * 0.4f })
                    {
                        var p = BCV_Art.HangProp("mounted_fluorescent_lights", c.Set, new Vector3(x, s.H, z), 90);
                        c.Glow(new Color(2.2f, 2.4f, 2.6f)).Box(Matrix4x4.Translate(new Vector3(x, s.H - 0.06f, z)), new Vector3(0.08f, 0.03f, 0.85f));
                    }
                }
            }

            if (s.CageLights)
            {
                for (float z = -hd + 2.5f; z < c.ZFront - 1f; z += 3.5f)
                {
                    foreach (float x in new[] { -hw * 0.5f, 0f, hw * 0.5f })
                    {
                        float top = s.Vault ? s.H - 0.3f - Mathf.Abs(x) / hw * (s.H * 0.4f) : s.H;
                        var p = BCV_Art.HangProp("caged_hanging_light", c.Set, new Vector3(x, top, z), r.Range(0, 180));
                        if (p != null)
                        {
                            var bb = BCV_Art.Bounds(p);
                            c.Glow(new Color(3f, 1.8f, 0.8f)).Ellipsoid(Matrix4x4.Translate(bb.center + Vector3.down * bb.extents.y * 0.3f),
                                Vector3.one * 0.05f, 8, 5);
                        }
                    }
                }
            }

            if (s.Chandeliers)
            {
                int rows = s.D > 25 ? 3 : 2;
                for (int i = 0; i < rows; i++)
                {
                    float z = Mathf.Lerp(-hd + 4f, c.ZFront - 4f, rows == 1 ? 0.5f : i / (float) (rows - 1));
                    foreach (float x in s.W > 18 ? new[] { -hw * 0.45f, hw * 0.45f } : new[] { 0f })
                    {
                        float top = s.H - 0.1f;
                        c.Gear.Tube(new Vector3(x, s.H, z), new Vector3(x, top - 0.8f, z), 0.01f, 0.01f, 4, false, T(BCV_Art.Thing.Gold));
                        var p = BCV_Art.HangProp("Chandelier_02", c.Set, new Vector3(x, top - 0.8f, z), 0, 2.2f);
                        if (p != null)
                        {
                            var bb = BCV_Art.Bounds(p);
                            c.Glow(new Color(4f, 2.8f, 1.5f)).Ellipsoid(Matrix4x4.Translate(bb.center), new Vector3(0.35f, 0.18f, 0.35f), 10, 6);
                        }
                    }
                }
            }

            if (s.Festoon)
            {
                Festoon(c);
            }

            if (s.Pictures || s.Posters)
            {
                WallArt(c);
            }

            if (s.Dartboard)
            {
                var p = BCV_Art.Prop("dartboard", c.Set, Vector3.zero, 0);
                if (p != null)
                {
                    p.transform.position = new Vector3(s.BarLeft ? hw - 0.05f : -hw + 0.05f, 1.75f, -hd + 2.2f);
                    p.transform.rotation = Quaternion.Euler(90, s.BarLeft ? -90 : 90, 0);
                }
            }

            if (s.DiscoBall)
            {
                var at = new Vector3(0, s.H - 0.6f, (c.ZFront - hd) * 0.5f);
                c.Gear.Tube(new Vector3(at.x, s.H, at.z), at + Vector3.up * 0.25f, 0.008f, 0.008f, 4, false, T(BCV_Art.Thing.Chrome));
                var ball = new MeshBuilder();
                ball.Ellipsoid(Matrix4x4.Translate(at), Vector3.one * 0.25f, 16, 10, T(BCV_Art.Thing.Chrome));
                c.Obj(c.Set, "MirrorBall", ball, BCV_Art.Solid(new Color(0.9f, 0.9f, 0.95f), 0.95f, 1f));
            }

            if (s.Neon && !string.IsNullOrEmpty(s.NeonText))
            {
                float x = s.BarLeft ? -hw + 0.06f : hw - 0.06f;
                var neon = BCV_Rig.Text(c, c.Set, "NeonSign", s.NeonText, new Vector3(x, Mathf.Min(2.4f, s.H - 0.6f), (c.ZFront - hd) * 0.3f),
                    Quaternion.Euler(0, s.BarLeft ? -90 : 90, 0), 1.1f, new Color(1f, 0.4f, 0.85f), 3f);
                c.Glow(s.NeonColour * 0.25f).BoxMinMax(new Vector3(x - (s.BarLeft ? 0 : 0.03f), Mathf.Min(2.4f, s.H - 0.6f) - 0.55f,
                    (c.ZFront - hd) * 0.3f - 1.6f), new Vector3(x + (s.BarLeft ? 0.03f : 0), Mathf.Min(2.4f, s.H - 0.6f) + 0.55f, (c.ZFront - hd) * 0.3f + 1.6f));
            }

            if (s.Balcony)
            {
                Balcony(c);
            }

            if (s.Proscenium)
            {
                Proscenium(c);
            }

            if (s.Curtains && !s.Proscenium)
            {
                // Side drapes at the stage edges
                var velvet = BCV_Art.Tex("velour_velvet", new Color(0.45f, 0.03f, 0.05f), 0.25f, 0.6f);
                foreach (int side in new[] { -1, 1 })
                {
                    var m = Matrix4x4.TRS(new Vector3(side * (s.StageW * 0.5f + 0.1f), s.StageH + (s.H - s.StageH) * 0.5f, c.ZFront + 0.2f),
                        Quaternion.Euler(0, 180, 0), Vector3.one);
                    c.Tex(velvet, 1.2f).Surface(m, new Vector2(0.9f, s.H - s.StageH), 10, 2, (x, y) => Mathf.Sin(x * 14f) * 0.07f);
                }
            }

            if (s.Foh)
            {
                Foh(c, new Vector3(0, 0, Mathf.Max(-hd + 3f, c.ZFront - Mathf.Min(s.D * 0.55f, 20f))));
            }

            if (s.Screens)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float sw = s.W > 30 ? 6.4f : 4.2f, sh = sw * 9f / 16f;
                    float x = side * Mathf.Min(s.StageW * 0.5f + 1.2f + sw * 0.5f, hw - sw * 0.5f - 0.4f);
                    float y = Mathf.Min(s.H - sh * 0.5f - 0.6f, s.StageH + 3.5f + sh * 0.5f);
                    var mb = new MeshBuilder();
                    mb.Plane(Matrix4x4.TRS(new Vector3(x, y, c.ZFront - 0.5f), Quaternion.Euler(0, -side * 10f, 0), Vector3.one), new Vector2(sw, sh));
                    c.Obj(c.Set, "SideScreen", mb, BCV_Art.Screen(16f / 9f));
                    c.Matte.Box(Matrix4x4.TRS(new Vector3(x, y, c.ZFront - 0.42f), Quaternion.Euler(0, -side * 10f, 0), Vector3.one),
                        new Vector3(sw + 0.2f, sh + 0.2f, 0.12f), T(BCV_Art.Thing.Black));
                }
            }

            if (s.Barrier)
            {
                BCV_Props.Barrier(c.Gear, new Vector3(-s.StageW * 0.5f, 0, c.ZFront - 1.3f), new Vector3(s.StageW * 0.5f, 0, c.ZFront - 1.3f));
                c.Block(-s.StageW * 0.5f - 0.5f, c.ZFront - 1.6f, s.StageW * 0.5f + 0.5f, c.ZFront);
            }

            if (s.Kind == "basement")
            {
                // Clutter by the stage
                BCV_Art.Prop("trashbag", c.Set, new Vector3(-hw + 0.5f, 0, c.ZFront - 0.3f), 30);
                BCV_Art.Prop("trashbag", c.Set, new Vector3(-hw + 0.9f, 0, c.ZFront - 0.6f), 110);
                BCV_Art.Prop("plastic_crate_01", c.Set, new Vector3(hw - 0.6f, 0, c.ZFront - 0.5f), 10);
                BCV_Art.Prop("plastic_crate_01", c.Set, new Vector3(hw - 0.6f, 0.26f, c.ZFront - 0.5f), 40);
                BCV_Art.Prop("wooden_crate_01", c.Set, new Vector3(hw - 0.7f, 0, -hd + 1.2f), 90);
                c.Block(-hw, c.ZFront - 1f, -hw + 1.3f, c.ZFront);
                c.Block(hw - 1.1f, c.ZFront - 1f, hw, c.ZFront);
            }

            if (s.Kind == "pub" && !s.Seated)
            {
                // Benches along the wall opposite the bar
                float x = s.BarLeft ? hw - 0.35f : -hw + 0.35f;
                BCV_Art.Prop("painted_wooden_bench", c.Set, new Vector3(x, 0, -hd + 2f), s.BarLeft ? -90 : 90);
                c.Block(x - 0.5f, -hd + 1.2f, x + 0.5f, -hd + 2.8f);
            }
        }

        private static void Bar(VenueContext c)
        {
            var s = c.S;
            float hw = s.W * 0.5f, hd = s.D * 0.5f;
            int side = s.BarLeft ? -1 : 1;
            bool atBack = s.W > 14f;
            var wood = BCV_Art.Tex("dark_wooden_planks", new Color(0.55f, 0.4f, 0.3f), 0.35f);
            var topMat = BCV_Art.Solid(new Color(0.08f, 0.06f, 0.05f), 0.75f);
            var gear = c.Gear;
            var warm = c.Glow(new Color(3f, 1.6f, 0.7f));
            if (atBack)
            {
                // Bar across the back wall
                float len = Mathf.Min(s.W * 0.55f, 14f);
                float z0 = -hd + 0.6f, z1 = -hd + 1.25f;
                c.Tex(wood, 1.5f).BoxMinMax(new Vector3(-len * 0.5f, 0, z1 - 0.6f), new Vector3(len * 0.5f, 1.05f, z1));
                var top = new MeshBuilder();
                top.BoxMinMax(new Vector3(-len * 0.5f - 0.05f, 1.05f, z1 - 0.65f), new Vector3(len * 0.5f + 0.05f, 1.1f, z1 + 0.06f));
                c.Obj(c.Set, "BarTop", top, topMat);
                BackBar(c, new Vector3(-len * 0.5f, 0, -hd + 0.02f), Vector3.right, len, warm);
                Taps(c, new Vector3(0, 1.1f, z1 - 0.3f), Vector3.right, len * 0.6f);
                c.Block(-len * 0.5f - 0.3f, -hd, len * 0.5f + 0.3f, z1 + 0.8f);
                BarStaff(c, new Vector3(len * 0.2f, 0, -hd + 0.4f), 0);
            }
            else
            {
                float len = Mathf.Min(s.D * 0.45f, 7f);
                float x1 = side * (hw - 1.15f);
                float zc = -hd + 0.8f + len * 0.5f;
                float xa = Mathf.Min(x1, x1 + side * 0.6f), xb = Mathf.Max(x1, x1 + side * 0.6f);
                c.Tex(wood, 1.5f).BoxMinMax(new Vector3(xa, 0, zc - len * 0.5f), new Vector3(xb, 1.05f, zc + len * 0.5f));
                var top = new MeshBuilder();
                top.BoxMinMax(new Vector3(xa - 0.06f, 1.05f, zc - len * 0.5f - 0.05f), new Vector3(xb + 0.06f, 1.1f, zc + len * 0.5f + 0.05f));
                c.Obj(c.Set, "BarTop", top, topMat);
                BackBar(c, new Vector3(side * (hw - 0.02f), 0, zc - len * 0.5f), Vector3.forward, len, warm, side);
                Taps(c, new Vector3(x1 + side * 0.3f, 1.1f, zc), Vector3.forward, len * 0.6f);
                c.Block(Mathf.Min(x1 - side * 0.9f, side * hw), zc - len * 0.5f - 0.4f, Mathf.Max(x1 - side * 0.9f, side * hw), zc + len * 0.5f + 0.4f);
                BarStaff(c, new Vector3(side * (hw - 0.6f), 0, zc + 0.5f), side > 0 ? -90 : 90);
                // Stools along the bar
                for (float z = zc - len * 0.5f + 0.5f; z < zc + len * 0.5f; z += 0.9f)
                {
                    if (c.Rng.Chance(0.7f))
                    {
                        BCV_Art.Prop("bar_chair_round_01", c.Set, new Vector3(x1 - side * 0.45f, 0, z), c.Rng.Range(0, 360));
                    }
                }
            }

            // A real light over the bar (not on the lighting cues: bars stay lit)
            var lamp = new GameObject("BarLight");
            lamp.transform.SetParent(c.LightsT, false);
            lamp.transform.position = atBack ? new Vector3(0, Mathf.Min(s.H - 0.4f, 3f), -hd + 1.2f)
                : new Vector3(side * (hw - 1.2f), Mathf.Min(s.H - 0.4f, 3f), -hd + 0.8f + Mathf.Min(s.D * 0.45f, 7f) * 0.5f);
            var l = lamp.AddComponent<Light>();
            l.type = LightType.Point;
            l.color = new Color(1f, 0.7f, 0.4f);
            l.range = 6f;
            l.intensity = 6f;
            l.shadows = LightShadows.None;
        }

        private static void BackBar(VenueContext c, Vector3 start, Vector3 along, float len, MeshBuilder warm, int side = 0)
        {
            var gear = c.Gear;
            Vector3 inward = side == 0 ? Vector3.forward : Vector3.right * -side;
            Vector3 Pt(float a, float y, float d) => start + along * a + Vector3.up * y + inward * d;
            // Shelves with bottles, a mirror and a glow strip
            var mirror = new MeshBuilder();
            mirror.Box(Matrix4x4.TRS(Pt(len * 0.5f, 1.75f, 0.03f), Quaternion.LookRotation(inward), Vector3.one), new Vector3(len, 1.0f, 0.02f));
            c.Obj(c.Set, "BarMirror", mirror, BCV_Art.Solid(new Color(0.25f, 0.27f, 0.3f), 0.95f, 0.9f));
            c.Matte.Box(Matrix4x4.TRS(Pt(len * 0.5f, 0.5f, 0.3f), Quaternion.LookRotation(inward), Vector3.one), new Vector3(len, 1.0f, 0.55f), T(BCV_Art.Thing.WoodDark));
            int[] colours = { BCV_Art.Thing.Amber, BCV_Art.Thing.Green, BCV_Art.Thing.Cup, BCV_Art.Thing.Red, BCV_Art.Thing.Amber };
            for (int shelf = 0; shelf < 2; shelf++)
            {
                float y = 1.3f + shelf * 0.45f;
                c.Matte.Box(Matrix4x4.TRS(Pt(len * 0.5f, y, 0.15f), Quaternion.LookRotation(inward), Vector3.one), new Vector3(len, 0.03f, 0.25f), T(BCV_Art.Thing.WoodDark));
                warm.Box(Matrix4x4.TRS(Pt(len * 0.5f, y - 0.025f, 0.25f), Quaternion.LookRotation(inward), Vector3.one), new Vector3(len, 0.015f, 0.02f));
                for (float a = 0.15f; a < len - 0.1f; a += c.Rng.Range(0.09f, 0.16f))
                {
                    float h = c.Rng.Range(0.22f, 0.32f);
                    var p = Pt(a, y + 0.015f, 0.15f);
                    gear.Cylinder(Matrix4x4.Translate(p), 0.035f, 0.035f, h * 0.7f, 8, true, T(c.Rng.Pick(colours)));
                    gear.Cylinder(Matrix4x4.Translate(p + Vector3.up * h * 0.7f), 0.035f, 0.012f, h * 0.3f, 8, true, T(BCV_Art.Thing.Black));
                }
            }

            // A fridge glow under the counter
            c.Glow(new Color(1.2f, 1.5f, 1.8f)).Box(Matrix4x4.TRS(Pt(len * 0.25f, 0.45f, 0.58f), Quaternion.LookRotation(inward), Vector3.one),
                new Vector3(Mathf.Min(1.6f, len * 0.3f), 0.6f, 0.02f));
        }

        private static void Taps(VenueContext c, Vector3 centre, Vector3 along, float len)
        {
            int n = Mathf.Clamp(Mathf.RoundToInt(len / 0.35f), 3, 8);
            for (int i = 0; i < n; i++)
            {
                var p = centre + along * ((i - (n - 1) * 0.5f) * 0.3f);
                c.Gear.Tube(p, p + Vector3.up * 0.35f, 0.025f, 0.02f, 8, true, T(BCV_Art.Thing.Chrome));
                c.Gear.Box(Matrix4x4.Translate(p + Vector3.up * 0.45f), new Vector3(0.03f, 0.16f, 0.03f), T(i % 2 == 0 ? BCV_Art.Thing.Black : BCV_Art.Thing.Red));
            }
        }

        private static void BarStaff(VenueContext c, Vector3 at, float yaw)
        {
            var look = BCV_People.RandomLook(c.Rng, new[] { 0, 1 });
            var mb = c.Matte;
            BCV_People.DrawInto(mb, Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one), look, false, ArmPose.Down, ArmPose.Drink,
                BCV_People.Detail.Near, 0, 0);
        }

        private static void Festoon(VenueContext c)
        {
            var s = c.S;
            float hw = s.W * 0.5f, hd = s.D * 0.5f;
            var bulb = c.Glow(new Color(4f, 2.4f, 1.0f));
            var wire = T(BCV_Art.Thing.Black);
            float top = c.Outdoor ? 6.5f : s.Vault ? s.H * 0.62f : s.H - 0.25f;
            int strings = c.Outdoor ? 0 : Mathf.Clamp(Mathf.RoundToInt(s.D / 3f), 3, 6);
            for (int i = 0; i < strings; i++)
            {
                float z0 = Mathf.Lerp(-hd + 1f, c.ZFront - 0.5f, i / (float) Mathf.Max(1, strings - 1));
                float z1 = Mathf.Lerp(-hd + 1f, c.ZFront - 0.5f, (i + 0.5f) / Mathf.Max(1, strings - 1));
                Catenary(c, new Vector3(-hw + 0.1f, top, z0), new Vector3(hw - 0.1f, top, z1), 0.45f, bulb, wire);
            }
        }

        public static void Catenary(VenueContext c, Vector3 a, Vector3 b, float sag, MeshBuilder bulb, Vector2 wire)
        {
            int n = Mathf.Max(6, Mathf.RoundToInt(Vector3.Distance(a, b) / 0.5f));
            Vector3 prev = a;
            for (int i = 1; i <= n; i++)
            {
                float t = i / (float) n;
                var p = Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1 - t);
                c.Gear.Tube(prev, p, 0.006f, 0.006f, 3, false, wire);
                if (i < n)
                {
                    bulb.Ellipsoid(Matrix4x4.Translate(p + Vector3.down * 0.05f), new Vector3(0.03f, 0.04f, 0.03f), 6, 4);
                }

                prev = p;
            }
        }

        private static void WallArt(VenueContext c)
        {
            var s = c.S;
            float hw = s.W * 0.5f, hd = s.D * 0.5f;
            var r = c.Rng;
            float y = Mathf.Min(1.75f, s.H - 0.8f);
            foreach (int side in new[] { -1, 1 })
            {
                if (s.Bar && !(s.W > 14f) && side == (s.BarLeft ? -1 : 1))
                {
                    continue;
                }

                float x = side * (hw - 0.02f);
                for (float z = -hd + 1.5f; z < c.ZFront - 0.6f; z += r.Range(0.7f, 1.6f))
                {
                    var rot = Quaternion.Euler(0, side > 0 ? 90 : -90, 0);
                    if (s.Pictures && r.Chance(0.35f))
                    {
                        var p = BCV_Art.Prop(r.Chance(0.5f) ? "hanging_picture_frame_01" : "hanging_picture_frame_02", c.Set, Vector3.zero, 0, 0.85f);
                        if (p != null)
                        {
                            p.transform.rotation = rot * p.transform.rotation;
                            p.transform.position = new Vector3(x - side * 0.03f, y + r.Range(-0.2f, 0.25f), z);
                        }

                        continue;
                    }

                    if (s.Posters)
                    {
                        // Gig posters: a coloured sheet with a band of "print"
                        var at = new Vector3(x - side * 0.01f, y + r.Range(-0.35f, 0.3f), z);
                        var m = Matrix4x4.TRS(at, rot * Quaternion.Euler(0, 0, r.Range(-4f, 4f)), Vector3.one);
                        c.Matte.Box(m, new Vector3(0.42f, 0.6f, 0.005f), BCV_Art.TopUv(r.Range(0, 32)));
                        c.Matte.Box(m * Matrix4x4.Translate(new Vector3(0, 0.12f, side * -0.004f)), new Vector3(0.36f, 0.12f, 0.004f),
                            BCV_Art.TopUv(r.Range(0, 32)));
                        c.Matte.Box(m * Matrix4x4.Translate(new Vector3(0, -0.15f, side * -0.004f)), new Vector3(0.3f, 0.05f, 0.004f),
                            T(r.Chance(0.5f) ? BCV_Art.Thing.Black : BCV_Art.Thing.White));
                    }
                }
            }
        }

        private static void Balcony(VenueContext c)
        {
            var s = c.S;
            float hw = s.W * 0.5f, hd = s.D * 0.5f;
            float by = Mathf.Clamp(s.H * 0.4f, 3.4f, 6f);
            float bd = Mathf.Clamp(s.D * 0.2f, 4f, 9f);
            var fascia = BCV_Art.Tex(s.Proscenium ? "patterned_plaster_wall" : s.Wall, s.Proscenium ? new Color(0.75f, 0.6f, 0.4f) : s.WallTint, 0.3f);
            var floorMat = BCV_Art.Tex(s.Seated ? "dirty_carpet" : s.Floor, s.Seated ? new Color(0.55f, 0.12f, 0.12f) : s.FloorTint, 0.2f);
            // Back balcony, stepped
            int steps = Mathf.Max(3, Mathf.RoundToInt(bd / 1.0f));
            for (int i = 0; i < steps; i++)
            {
                float z0 = -hd + bd - (i + 1) * bd / steps, z1 = -hd + bd - i * bd / steps;
                float y = by + i * 0.3f;
                c.Tex(floorMat, 2f).BoxMinMax(new Vector3(-hw, y - 0.25f, z0), new Vector3(hw, y, z1));
            }

            c.Tex(fascia, 1.5f).BoxMinMax(new Vector3(-hw, by - 0.6f, -hd + bd), new Vector3(hw, by + 0.95f, -hd + bd + 0.15f));
            c.Matte.BoxMinMax(new Vector3(-hw, by + 0.95f, -hd + bd - 0.05f), new Vector3(hw, by + 1.02f, -hd + bd + 0.2f), T(BCV_Art.Thing.Gold));
            // Underside
            c.Tex(BCV_Art.Tex("plastered_wall_02", new Color(0.25f, 0.22f, 0.2f)), 2f).BoxMinMax(new Vector3(-hw, by - 0.6f, -hd), new Vector3(hw, by - 0.4f, -hd + bd));
            // Columns holding it up
            for (float x = -hw + 3f; x < hw - 2f; x += Mathf.Max(5f, s.W / 4f))
            {
                c.Gear.Tube(new Vector3(x, 0, -hd + bd - 0.4f), new Vector3(x, by - 0.6f, -hd + bd - 0.4f), 0.14f, 0.14f, 12, true, T(BCV_Art.Thing.Gold));
                c.Block(x - 0.4f, -hd + bd - 0.8f, x + 0.4f, -hd + bd);
            }

            c.BalconyArea = new Rect(-hw + 0.5f, -hd + 0.4f, s.W - 1f, bd - 0.8f);
            c.BalconyY = by;
            c.BalconySteps = steps;
            c.BalconyDepth = bd;
        }

        private static void Proscenium(VenueContext c)
        {
            var s = c.S;
            float hw = s.W * 0.5f;
            float open = s.StageW * 0.5f + 0.2f;
            float archTop = Mathf.Min(s.H - 1f, s.StageH + Mathf.Max(6.5f, s.StageW * 0.55f));
            var plaster = BCV_Art.Tex("patterned_plaster_wall", new Color(0.7f, 0.55f, 0.38f), 0.35f);
            float z0 = c.ZFront - 0.2f, z1 = c.ZFront + 0.6f;
            c.Tex(plaster, 1.5f).BoxMinMax(new Vector3(-hw, 0, z0), new Vector3(-open, s.H, z1));
            c.Tex(plaster, 1.5f).BoxMinMax(new Vector3(open, 0, z0), new Vector3(hw, s.H, z1));
            c.Tex(plaster, 1.5f).BoxMinMax(new Vector3(-open, archTop, z0), new Vector3(open, s.H, z1));
            // Gold trim round the opening
            var gold = T(BCV_Art.Thing.Gold);
            c.Gear.BoxMinMax(new Vector3(-open - 0.25f, 0, z0 - 0.08f), new Vector3(-open, archTop + 0.25f, z0 + 0.02f), gold);
            c.Gear.BoxMinMax(new Vector3(open, 0, z0 - 0.08f), new Vector3(open + 0.25f, archTop + 0.25f, z0 + 0.02f), gold);
            c.Gear.BoxMinMax(new Vector3(-open - 0.25f, archTop, z0 - 0.08f), new Vector3(open + 0.25f, archTop + 0.25f, z0 + 0.02f), gold);
            // Drapes and a valance
            var velvet = BCV_Art.Tex("velour_velvet", new Color(0.5f, 0.03f, 0.05f), 0.25f, 0.6f);
            foreach (int side in new[] { -1, 1 })
            {
                var m = Matrix4x4.TRS(new Vector3(side * (open - 0.55f), s.StageH + (archTop - s.StageH) * 0.5f, z1 + 0.1f),
                    Quaternion.Euler(0, 180, 0), Vector3.one);
                c.Tex(velvet, 1.2f).Surface(m, new Vector2(1.1f, archTop - s.StageH), 12, 2, (x, y) => Mathf.Sin(x * 13f) * 0.08f);
            }

            var vm = Matrix4x4.TRS(new Vector3(0, archTop - 0.6f, z1 + 0.05f), Quaternion.Euler(0, 180, 0), Vector3.one);
            c.Tex(velvet, 1.2f).Surface(vm, new Vector2(open * 2f, 1.2f), Mathf.RoundToInt(open * 8), 2, (x, y) => Mathf.Sin(x * 6f) * 0.06f);
            c.ProsceniumTop = archTop;
        }

        private static void Foh(VenueContext c, Vector3 at)
        {
            var gear = c.Gear;
            c.Tex(BCV_Art.Tex("black_painted_planks", new Color(0.3f, 0.3f, 0.3f)), 1.5f).BoxMinMax(at + new Vector3(-1.8f, 0, -1.2f), at + new Vector3(1.8f, 0.25f, 1.2f));
            gear.Box(Matrix4x4.TRS(at + new Vector3(0, 0.95f, 0.35f), Quaternion.Euler(-12, 0, 0), Vector3.one), new Vector3(2.2f, 0.12f, 0.8f), T(BCV_Art.Thing.DarkMetal));
            gear.Box(Matrix4x4.Translate(at + new Vector3(0, 0.6f, 0.35f)), new Vector3(2.2f, 0.7f, 0.7f), T(BCV_Art.Thing.Black));
            c.Glow(new Color(0.6f, 1.2f, 2.4f)).Box(Matrix4x4.TRS(at + new Vector3(-0.5f, 1.25f, 0.6f), Quaternion.Euler(-10, 180, 0), Vector3.one),
                new Vector3(0.5f, 0.32f, 0.02f));
            c.Glow(new Color(0.6f, 1.2f, 2.4f)).Box(Matrix4x4.TRS(at + new Vector3(0.5f, 1.25f, 0.6f), Quaternion.Euler(-10, 180, 0), Vector3.one),
                new Vector3(0.5f, 0.32f, 0.02f));
            // Desk lamps dotted over the board
            for (int i = 0; i < 24; i++)
            {
                c.Glow(i % 5 == 0 ? new Color(2.5f, 0.3f, 0.2f) : new Color(0.3f, 2f, 0.6f)).Box(
                    Matrix4x4.Translate(at + new Vector3(-1f + i * 0.085f, 1.02f, 0.2f + (i % 3) * 0.12f)), Vector3.one * 0.02f);
            }

            // Two engineers
            foreach (float x in new[] { -0.5f, 0.6f })
            {
                var look = BCV_People.RandomLook(c.Rng, new[] { 0, 1, 3 });
                BCV_People.DrawInto(c.Matte, Matrix4x4.TRS(at + new Vector3(x, 0.25f, -0.3f), Quaternion.identity, Vector3.one), look, false,
                    ArmPose.Clap, ArmPose.Down, BCV_People.Detail.Near, 10, 0);
            }

            // A rail round it
            c.Block(at.x - 2.3f, at.z - 1.7f, at.x + 2.3f, at.z + 1.7f);
        }
    }
}
