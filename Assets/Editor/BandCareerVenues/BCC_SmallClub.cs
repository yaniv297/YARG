using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YARG.Venue;
using YARG.Venue.Characters;
using CT = YARG.Venue.Characters.VenueCharacter.CharacterType;

namespace BandCareerVenues
{
    /// <summary>
    /// A small indie/rock club, 150-400 people: a long brick room with a 0.9 m stage at one end, black drapes, two
    /// trusses of PAR cans, a bar down the left wall, a mixing desk at the back and cast-iron pillars.
    /// </summary>
    public static class BCC_SmallClub
    {
        public static (BCC, BCC_Pipeline.Meta) Build()
        {
            var c = new BCC("bc2_small_club")
            {
                W = 13f, H = 6f, ZRear = -11f, ZBack = 11f, ZStage = 6.0f, StageH = 0.9f,
            };
            c.Rest[Zone.Left] = new Color(1f, 0.3f, 0.55f);
            c.Rest[Zone.Right] = new Color(0.25f, 0.45f, 1f);
            c.Rest[Zone.Front] = new Color(1f, 0.85f, 0.7f);
            c.Rest[Zone.Back] = new Color(0.35f, 0.3f, 1f);
            c.Rest[Zone.Center] = new Color(1f, 0.72f, 0.42f);
            c.Rest[Zone.Crowd] = new Color(1f, 0.55f, 0.25f);
            var rng = new System.Random(11);
            float R(float a, float b) => a + (float) rng.NextDouble() * (b - a);

            float hw = c.W * 0.5f, H = c.H, zr = c.ZRear, zb = c.ZBack, zs = c.ZStage, sh = c.StageH;

            // ---------- materials ----------
            var floor = BCC.Tex("concrete_floor_worn_001", new Color(0.42f, 0.4f, 0.38f), 0.35f);
            var deck = BCC.Tex("black_painted_planks", new Color(0.55f, 0.55f, 0.55f), 0.3f);
            var brick = BCC.Tex("red_brick_03", new Color(0.78f, 0.7f, 0.66f), 0.15f);
            var blackWall = BCC.Tex("plastered_wall_02", new Color(0.07f, 0.07f, 0.075f), 0.1f);
            var rearWall = BCC.Tex("patterned_plaster_wall", new Color(0.32f, 0.07f, 0.07f), 0.1f);
            var ceiling = BCC.Tex("concrete_wall_008", new Color(0.06f, 0.06f, 0.065f), 0.05f);
            var velvet = BCC.Tex("velour_velvet", new Color(0.05f, 0.05f, 0.06f), 0.15f);
            var wood = BCC.Tex("dark_wooden_planks", new Color(0.7f, 0.6f, 0.55f), 0.45f);
            var woodPanel = BCC.Tex("wood_plank_wall", new Color(0.5f, 0.38f, 0.3f), 0.25f);
            var duct = BCC.Tex("metal_plate", new Color(0.55f, 0.56f, 0.58f), 0.5f);
            var steel = BCC.Solid(new Color(0.045f, 0.045f, 0.05f), 0.25f, 0.5f);
            var chrome = BCC.Solid(new Color(0.8f, 0.8f, 0.82f), 0.85f, 1f);
            var tape = BCC.Solid(new Color(0.85f, 0.85f, 0.8f), 0.2f);
            var paper = BCC.Solid(new Color(0.92f, 0.92f, 0.9f), 0.1f);
            var grille = c.Gen("grille_metal", Color.white, 0.3f);
            var cloth = c.Gen("grille_cloth", Color.white, 0.1f);
            var mixer = c.Gen("mixer", Color.white, 0.4f);
            var keys = c.Gen("keys", Color.white, 0.5f);
            var gold = BCC.Solid(new Color(0.75f, 0.6f, 0.3f), 0.6f, 0.8f);

            // ---------- shell ----------
            c.BoxMM(floor, 3f, new Vector3(-hw, -0.1f, zr), new Vector3(hw, 0f, zb));
            c.BoxMM(ceiling, 3f, new Vector3(-hw, H, zr), new Vector3(hw, H + 0.1f, zb));
            foreach (var s in new[] { -1f, 1f })
            {
                float x0 = s < 0 ? -hw - 0.3f : hw, x1 = s < 0 ? -hw : hw + 0.3f;
                c.BoxMM(brick, 2.2f, new Vector3(x0, 0, zr), new Vector3(x1, 3.4f, zb));
                c.BoxMM(blackWall, 2f, new Vector3(x0, 3.4f, zr), new Vector3(x1, H, zb));
                // skirting and a dado line
                float xi = s < 0 ? -hw : hw - 0.03f;
                c.BoxMM(wood, 1f, new Vector3(xi, 0, zr), new Vector3(xi + 0.03f, 0.14f, zs));
                c.BoxMM(steel, 1f, new Vector3(s < 0 ? -hw : hw - 0.04f, 3.38f, zr), new Vector3(s < 0 ? -hw + 0.04f : hw, 3.44f, zb));
            }
            c.BoxMM(rearWall, 2f, new Vector3(-hw, 0, zr - 0.3f), new Vector3(hw, H, zr));
            c.BoxMM(blackWall, 2f, new Vector3(-hw, 0, zb), new Vector3(hw, H, zb + 0.3f));

            // ceiling: I-beams across, a duct run along, hangers
            for (float z = zr + 2f; z < zb; z += 3f)
            {
                c.BoxMM(steel, 1f, new Vector3(-hw, H - 0.34f, z - 0.01f), new Vector3(hw, H, z + 0.01f));
                c.BoxMM(steel, 1f, new Vector3(-hw, H - 0.36f, z - 0.09f), new Vector3(hw, H - 0.34f, z + 0.09f));
            }
            var ductA = new Vector3(3.6f, H - 0.75f, zr + 0.3f); var ductB = new Vector3(3.6f, H - 0.75f, zs - 0.5f);
            c.MB(duct, 0f).Tube(ductA, ductB, 0.32f, 0.32f, 20, true);
            for (float z = zr + 1.5f; z < zs - 0.5f; z += 2.2f)
            {
                c.MB(steel, 0f).Tube(new Vector3(3.6f, ductA.y, z), new Vector3(3.6f, H, z), 0.015f, 0.015f, 5, false);
                c.MB(duct, 0f).Tube(new Vector3(3.6f, ductA.y, z - 0.03f), new Vector3(3.6f, ductA.y, z + 0.03f), 0.335f, 0.335f, 20, false);
            }
            c.MB(duct, 0f).Tube(new Vector3(-2.5f, H - 0.55f, zr + 0.3f), new Vector3(-2.5f, H - 0.55f, 2f), 0.2f, 0.2f, 16, true);

            // cast-iron pillars
            foreach (var px in new[] { -3.9f, 3.9f })
            {
                var p = new Vector3(px, 0, -1.0f);
                c.BoxCentered(steel, p + Vector3.up * 0.2f, new Vector3(0.42f, 0.4f, 0.42f));
                c.MB(steel, 0f).Tube(p, p + Vector3.up * (H - 0.36f), 0.15f, 0.13f, 16, false);
                c.BoxCentered(steel, p + Vector3.up * (H - 0.5f), new Vector3(0.36f, 0.25f, 0.36f));
            }

            // rear wall: double doors, push bars, exit sign
            c.BoxMM(steel, 1f, new Vector3(-1.1f, 0, zr + 0.0f), new Vector3(1.1f, 2.35f, zr + 0.06f));
            c.BoxMM(woodPanel, 1f, new Vector3(-1.0f, 0, zr + 0.06f), new Vector3(-0.02f, 2.25f, zr + 0.1f));
            c.BoxMM(woodPanel, 1f, new Vector3(0.02f, 0, zr + 0.06f), new Vector3(1.0f, 2.25f, zr + 0.1f));
            c.BoxMM(chrome, 1f, new Vector3(-0.9f, 1.0f, zr + 0.1f), new Vector3(0.9f, 1.05f, zr + 0.16f));
            var exitMask = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(BCC.GenFolder + "/exit_mask.png");
            var exitMat = c.Glow("exit", new Color(0.2f, 2.2f, 0.6f), exitMask);
            void Exit(Vector3 p, Vector3 n)
            {
                c.BoxCentered(BCC.Solid(new Color(0.85f, 0.88f, 0.85f)), p - n * 0.05f, Abs(n) * 0.08f + (Vector3.one - Abs(n)) * 0.36f - Vector3.up * 0.18f);
                c.Quad(exitMat, p + n * 0.001f, new Vector2(0.34f, 0.16f), n);
                c.BakeLight(Zone.Base, LightType.Point, p + n * 0.3f, Vector3.zero, 0.6f, 3f, colour: new Color(0.3f, 1f, 0.5f));
            }
            Exit(new Vector3(0, 2.6f, zr + 0.11f), Vector3.forward);
            Exit(new Vector3(hw - 0.11f, 2.4f, 4.6f), Vector3.left);
            // side stage door (right wall, by the stage)
            c.BoxMM(steel, 1f, new Vector3(hw - 0.06f, 0, 3.6f), new Vector3(hw, 2.2f, 5.6f));
            c.BoxMM(BCC.Solid(new Color(0.12f, 0.12f, 0.13f), 0.4f, 0.3f), 1f, new Vector3(hw - 0.1f, 0, 3.7f), new Vector3(hw - 0.06f, 2.1f, 5.5f));

            // ---------- stage ----------
            float sx = 5.2f;
            c.BoxMM(deck, 1.5f, new Vector3(-sx, sh - 0.05f, zs), new Vector3(sx, sh, zb));
            c.BoxMM(velvet, 1.2f, new Vector3(-sx, 0, zs), new Vector3(sx, sh - 0.05f, zs + 0.04f));  // fascia skirt
            c.BoxMM(tape, 0f, new Vector3(-sx, sh, zs + 0.03f), new Vector3(sx, sh + 0.003f, zs + 0.08f));
            // drum riser
            c.BoxMM(BCC.Tex("dirty_carpet", new Color(0.25f, 0.24f, 0.24f), 0.05f), 1.5f, new Vector3(-1.5f, sh, 8.6f), new Vector3(1.5f, sh + 0.4f, 10.8f));
            c.BoxMM(velvet, 1f, new Vector3(-1.52f, sh, 8.58f), new Vector3(1.52f, sh + 0.38f, 8.6f));
            // back curtain with folds, side legs
            c.MB(velvet, 1.2f).Surface(Matrix4x4.TRS(new Vector3(0, sh + (H - sh) * 0.5f, zb - 0.12f), Quaternion.identity, Vector3.one),
                new Vector2(c.W, H - sh), 140, 2, (x, y) => 0.06f * Mathf.Sin(x * 13f) + 0.025f * Mathf.Sin(x * 31f + 1.3f));
            foreach (var s in new[] { -1f, 1f })
            {
                var m = Matrix4x4.TRS(new Vector3(s * (sx + 0.05f), H * 0.5f, 8.6f), Quaternion.Euler(0, -s * 90f, 0), Vector3.one);
                c.MB(velvet, 1.2f).Surface(m, new Vector2(4.6f, H), 50, 2, (x, y) => 0.05f * Mathf.Sin(x * 14f));
            }

            // the sign: a cloth banner behind the drummer
            c.BoxMM(velvet, 1f, new Vector3(-2.9f, 3.65f, zb - 0.32f), new Vector3(2.9f, 4.85f, zb - 0.26f));
            c.Text(c.Room, "CareerSign", "LIVE MUSIC", new Vector3(0, 4.25f, zb - 0.335f), Quaternion.identity, 0.75f, 5.0f, new Color(0.62f, 0.6f, 0.56f));

            // ---------- band ----------
            c.SingPos = c.Slot("singpos", CT.Vocals, new Vector3(0, sh, 7.1f), Vector3.zero);
            c.GuitarPos = c.Slot("guitarpos", CT.Guitar, new Vector3(2.7f, sh, 7.6f), Vector3.zero);
            c.BassPos = c.Slot("basspos", CT.Bass, new Vector3(-2.7f, sh, 7.6f), Vector3.zero);
            c.KeysPos = c.Slot("keyspos", CT.Keys, new Vector3(-4.25f, sh, 9.2f), Vector3.zero);
            c.DrumPos = c.Slot("drumpos", CT.Drums, new Vector3(0, sh + 0.4f, 9.75f), new Vector3(-0.07f, 0, -0.09f));
            // drum kit marker at YARG's own offset from the drummer, with a plain stand-in kit
            var kit = BCC.Child(c.DrumPos, "CareerDrumKit");
            kit.localPosition = new Vector3(-0.05f, 0, -0.17f);
            kit.localScale = Vector3.one * 0.95f;
            var standIn = BCC.Child(kit, "StandIn");
            var shell = BCC.Solid(new Color(0.5f, 0.08f, 0.08f), 0.6f, 0.2f);
            c.MB(shell, 0f, standIn).Tube(c.DrumPos.TransformPoint(new Vector3(0, 0.3f, 0.55f)), c.DrumPos.TransformPoint(new Vector3(0, 0.3f, 0.95f)), 0.28f, 0.28f, 24, true);
            c.MB(shell, 0f, standIn).Tube(c.DrumPos.TransformPoint(new Vector3(-0.35f, 0.62f, 0.4f)), c.DrumPos.TransformPoint(new Vector3(-0.35f, 0.75f, 0.4f)), 0.18f, 0.18f, 20, true);

            // keyboard on an X stand
            var kp = c.KeysPos.position + new Vector3(0, 0, -0.55f);
            foreach (var s in new[] { -1f, 1f })
            {
                c.Tube(c.BlackMetal, kp + new Vector3(-0.45f, 0, s * 0.22f), kp + new Vector3(0.45f, 0.85f, -s * 0.05f), 0.018f, 6);
                c.Tube(c.BlackMetal, kp + new Vector3(0.45f, 0, s * 0.22f), kp + new Vector3(-0.45f, 0.85f, -s * 0.05f), 0.018f, 6);
            }
            c.BoxCentered(c.BlackMetal, kp + new Vector3(0, 0.9f, 0), new Vector3(1.32f, 0.09f, 0.36f));
            c.Quad(keys, kp + new Vector3(0, 0.946f, 0.04f), new Vector2(1.22f, 0.16f), Vector3.up, 0f, 180f);

            // backline: guitar half stack, bass rig, cables
            c.Cabinet(new Vector3(3.5f, sh, 10.3f), new Vector3(0.76f, 0.76f, 0.36f), 0, cloth);
            c.Cabinet(new Vector3(3.5f, sh + 0.76f, 10.33f), new Vector3(0.74f, 0.27f, 0.3f), 0, c.Tolex);
            c.BoxCentered(gold, new Vector3(3.5f, sh + 0.9f, 10.17f), new Vector3(0.66f, 0.07f, 0.01f));
            c.Cabinet(new Vector3(-3.3f, sh, 10.3f), new Vector3(0.62f, 1.3f, 0.42f), 0, grille);
            c.Cabinet(new Vector3(-3.3f, sh + 1.3f, 10.33f), new Vector3(0.6f, 0.16f, 0.34f), 0, c.BlackMetal);
            c.BoxCentered(BCC.Solid(new Color(0.5f, 0.52f, 0.55f), 0.6f, 0.9f), new Vector3(-3.3f, sh + 1.38f, 10.155f), new Vector3(0.56f, 0.1f, 0.01f));
            void Cable(params Vector3[] pts)
            {
                for (int i = 0; i + 1 < pts.Length; i++) c.MB(c.BlackMetal, 0f).Tube(pts[i], pts[i + 1], 0.011f, 0.011f, 5, false);
            }
            Cable(new Vector3(3.4f, sh + 0.01f, 10.1f), new Vector3(3.0f, sh + 0.01f, 8.9f), new Vector3(2.4f, sh + 0.01f, 8.2f), new Vector3(2.6f, sh + 0.01f, 7.3f));
            Cable(new Vector3(-3.2f, sh + 0.01f, 10.1f), new Vector3(-2.9f, sh + 0.01f, 8.8f), new Vector3(-2.5f, sh + 0.01f, 7.4f));
            Cable(new Vector3(0.15f, sh + 0.01f, 6.55f), new Vector3(0.9f, sh + 0.01f, 6.9f), new Vector3(1.8f, sh + 0.01f, 8.4f), new Vector3(1.6f, sh + 0.01f, 10.8f));
            Cable(new Vector3(-0.4f, sh + 0.01f, 6.3f), new Vector3(-1.9f, sh + 0.01f, 6.7f), new Vector3(-4.0f, sh + 0.01f, 8.6f));

            // monitors and set lists
            c.Wedge(new Vector3(0, sh, 6.45f), c.SingPos.position, grille);
            c.Wedge(new Vector3(2.75f, sh, 6.75f), c.GuitarPos.position, grille);
            c.Wedge(new Vector3(-2.75f, sh, 6.75f), c.BassPos.position, grille);
            c.Wedge(new Vector3(1.75f, sh + 0.4f, 9.1f), c.DrumPos.position + Vector3.left * 0.3f, grille);
            foreach (var p in new[] { new Vector3(0.45f, sh + 0.002f, 6.4f), new Vector3(2.3f, sh + 0.002f, 6.6f), new Vector3(-2.3f, sh + 0.002f, 6.6f) })
                c.Quad(paper, p, new Vector2(0.21f, 0.3f), Vector3.up, 0f, R(-15, 15));

            // PA stacks on the floor at the stage corners
            foreach (var s in new[] { -1f, 1f })
            {
                float yaw = -s * 8f;
                var b = new Vector3(s * 5.85f, 0, 5.45f);
                c.Cabinet(b, new Vector3(0.66f, 0.58f, 0.75f), yaw, grille);
                c.Cabinet(b + Vector3.up * 0.58f, new Vector3(0.66f, 0.58f, 0.75f), yaw, grille);
                c.Cabinet(b + Vector3.up * 1.16f, new Vector3(0.6f, 0.78f, 0.45f), yaw, grille, -5f);
            }

            // ---------- lighting rig ----------
            float tf = 6.3f, tb = 10.35f, ty = 5.05f;
            c.Truss(new Vector3(-5.6f, ty, tf), new Vector3(5.6f, ty, tf));
            c.Truss(new Vector3(-5.6f, ty + 0.15f, tb), new Vector3(5.6f, ty + 0.15f, tb));
            foreach (var x in new[] { -5.45f, 5.45f })
            {
                c.MB(c.BlackMetal, 0f).Tube(new Vector3(x, ty, tf), new Vector3(x, H, tf), 0.02f, 0.02f, 6, false);
                c.MB(c.BlackMetal, 0f).Tube(new Vector3(x, ty + 0.15f, tb), new Vector3(x, H, tb), 0.02f, 0.02f, 6, false);
            }
            float hang = ty - 0.16f;
            // front truss: left / right washes onto the band, centre specials on singer and drums
            foreach (var x in new[] { -4.6f, -3.4f, -2.2f })
            {
                c.Par(Zone.Left, new Vector3(x, hang, tf), new Vector3(x * 0.4f + 0.6f, sh, 8.2f), 22f, 70f);
                c.Par(Zone.Right, new Vector3(-x, hang, tf), new Vector3(-x * 0.4f - 0.6f, sh, 8.2f), 22f, 70f);
            }
            c.Par(Zone.Center, new Vector3(-0.6f, hang, tf), new Vector3(0, sh, 7.2f), 16f, 60f);
            c.Par(Zone.Center, new Vector3(0.6f, hang, tf), new Vector3(0, sh + 0.4f, 9.8f), 16f, 55f);
            foreach (var x in new[] { -5.2f, 5.2f })
                c.Par(Zone.Crowd, new Vector3(x, hang, tf), new Vector3(x * 0.45f, 0, -3.5f), 32f, 110f, beamLen: 6.5f);
            // back truss: backlight through the haze, over the band into the room; curtain wash
            foreach (var x in new[] { -4.2f, -2.5f, -0.85f, 0.85f, 2.5f, 4.2f })
                c.Par(Zone.Back, new Vector3(x, hang + 0.15f, tb), new Vector3(x * 1.25f, 0, 1.5f), 14f, 90f, beamLen: 9.5f);
            foreach (var x in new[] { -3.6f, 3.6f })
                c.Par(Zone.Center, new Vector3(x, hang + 0.15f, tb), new Vector3(x * 0.6f, sh + 1.5f, zb - 0.1f), 50f, 25f, beam: false);
            // floor LED bars on the stage lip
            foreach (var x in new[] { -3.6f, -1.25f, 1.25f, 3.6f })
                c.LedBar(Zone.Front, new Vector3(x, sh + 0.06f, zs + 0.25f), new Vector3(x * 0.7f, sh + 1.7f, 7.9f), 14f);
            // side-wall crowd lights
            foreach (var s in new[] { -1f, 1f })
            {
                var brk = new Vector3(s * (hw - 0.35f), 4.7f, 2.5f);
                c.Tube(c.BlackMetal, brk + Vector3.up * 0.3f, new Vector3(s * hw, 5.0f, 2.5f), 0.02f, 6);
                c.Par(Zone.Crowd, brk + Vector3.up * 0.28f, new Vector3(-s * 1.5f, 0, -2.5f), 40f, 120f, beam: false);
            }

            // realtime lights YARG drives (band, crowd, shine on the room)
            var stageMid = new Vector3(0, sh + 1.2f, 8f);
            c.VenueLight("LightLeft", VenueLightLocation.Left, VenueSpotLightLocation.None, new Vector3(-4f, 4.8f, tf), stageMid + Vector3.left, 90, 14, 55, c.RestOf(Zone.Left), true);
            c.VenueLight("LightRight", VenueLightLocation.Right, VenueSpotLightLocation.None, new Vector3(4f, 4.8f, tf), stageMid + Vector3.right, 90, 14, 55, c.RestOf(Zone.Right), true);
            c.VenueLight("LightFront", VenueLightLocation.Front, VenueSpotLightLocation.None, new Vector3(0, sh + 0.2f, zs + 0.2f), stageMid + Vector3.up * 0.6f, 30, 8, 100, c.RestOf(Zone.Front), false);
            c.VenueLight("LightBack", VenueLightLocation.Back, VenueSpotLightLocation.None, new Vector3(0, ty, tb), new Vector3(0, sh, 6.5f), 80, 13, 85, c.RestOf(Zone.Back), false);
            c.VenueLight("LightCenter", VenueLightLocation.Center, VenueSpotLightLocation.None, new Vector3(0, H - 0.4f, 8f), new Vector3(0, sh, 8.2f), 60, 9, 70, c.RestOf(Zone.Center), false);
            c.VenueLight("LightCrowd", VenueLightLocation.Crowd, VenueSpotLightLocation.None, new Vector3(0, ty, tf - 0.3f), new Vector3(0, 0, -2.5f), 90, 20, 100, c.RestOf(Zone.Crowd), false);
            void Spot(string n, VenueSpotLightLocation who, Transform at, float x)
                => c.VenueLight(n, VenueLightLocation.Generic, who, new Vector3(x, hang, tf), at.position + Vector3.up * 0.9f, 160, 12, 16, new Color(1f, 0.96f, 0.9f), true);
            Spot("Spotlight Vocals", VenueSpotLightLocation.Vocals, c.SingPos, 0.2f);
            Spot("Spotlight Guitar", VenueSpotLightLocation.Guitar, c.GuitarPos, 1.6f);
            Spot("Spotlight Bass", VenueSpotLightLocation.Bass, c.BassPos, -1.6f);
            Spot("Spotlight Drums", VenueSpotLightLocation.Drums, c.DrumPos, -0.2f);

            // ---------- bar down the left wall ----------
            float bx = -hw;
            c.BoxMM(woodPanel, 1f, new Vector3(bx + 0.65f, 0, -10.2f), new Vector3(bx + 1.35f, 1.05f, -3.2f));
            c.BoxMM(wood, 1.5f, new Vector3(bx + 0.6f, 1.05f, -10.25f), new Vector3(bx + 1.45f, 1.11f, -3.15f));
            c.BoxMM(chrome, 1f, new Vector3(bx + 1.35f, 0.18f, -10.2f), new Vector3(bx + 1.4f, 0.22f, -3.2f));   // foot rail
            c.BoxMM(wood, 1f, new Vector3(bx, 0, -10.2f), new Vector3(bx + 0.5f, 0.92f, -3.2f));              // back bar base
            for (int i = 0; i < 3; i++)
            {
                float y = 1.45f + i * 0.42f;
                c.BoxMM(wood, 1f, new Vector3(bx, y, -9.6f), new Vector3(bx + 0.28f, y + 0.03f, -3.8f));
                c.MB(c.Lens(Zone.Base), 0f).BoxMinMax(new Vector3(bx + 0.27f, y - 0.015f, -9.6f), new Vector3(bx + 0.28f, y, -3.8f));
                c.BakeLight(Zone.Base, LightType.Rectangle, new Vector3(bx + 0.3f, y - 0.02f, -6.7f), Vector3.right, 2.2f, 4f).areaSize = new Vector2(5.8f, 0.03f);
                for (float z = -9.3f; z < -4.0f; z += 1.25f)
                    c.Prop("wine_bottles_01", new Vector3(bx + 0.14f, y + 0.03f, z + R(-0.15f, 0.15f)), R(0, 360));
            }
            c.Lens(Zone.Base).SetColor("_EmissionColor", new Color(1f, 0.62f, 0.3f));
            var mirror = BCC.Solid(new Color(0.25f, 0.27f, 0.3f), 0.95f, 1f);
            c.BoxMM(mirror, 1f, new Vector3(bx, 1.4f, -9.6f), new Vector3(bx + 0.01f, 2.7f, -3.8f));
            for (float z = -8.6f; z <= -6.4f; z += 0.55f)
            {
                c.MB(chrome, 0f).Tube(new Vector3(bx + 0.95f, 1.11f, z), new Vector3(bx + 0.95f, 1.42f, z), 0.025f, 0.025f, 10, true);
                c.MB(chrome, 0f).Tube(new Vector3(bx + 0.95f, 1.36f, z), new Vector3(bx + 1.12f, 1.36f, z), 0.015f, 0.015f, 8, true);
                c.MB(BCC.Solid(new Color(0.08f, 0.08f, 0.08f)), 0f).Tube(new Vector3(bx + 0.95f, 1.42f, z), new Vector3(bx + 0.95f, 1.6f, z), 0.014f, 0.018f, 8, true);
            }
            for (float z = -9.6f; z <= -3.6f; z += 1.05f) c.Prop("metal_stool_01", new Vector3(bx + 1.85f, 0, z + R(-0.1f, 0.1f)), R(0, 360));
            foreach (var z in new[] { -9.0f, -6.7f, -4.4f })
            {
                c.Hang("hanging_industrial_lamp", new Vector3(bx + 1.0f, H - 1.9f, z), 0);
                c.MB(c.BlackMetal, 0f).Tube(new Vector3(bx + 1.0f, H - 1.9f, z), new Vector3(bx + 1.0f, H, z), 0.006f, 0.006f, 4, false);
                c.BakeLight(Zone.Base, LightType.Spot, new Vector3(bx + 1.0f, H - 2.35f, z), Vector3.down, 9f, 6f, 110f, new Color(1f, 0.72f, 0.42f));
            }
            var neon = c.Text(c.Room, "Neon Bar", "BAR", new Vector3(bx + 0.06f, 3.15f, -6.7f), Quaternion.Euler(0, -90, 0), 0.7f, 2f, new Color(1f, 0.25f, 0.55f), 4f);
            c.BakeLight(Zone.Base, LightType.Point, new Vector3(bx + 0.5f, 3.15f, -6.7f), Vector3.zero, 2.0f, 4f, colour: new Color(1f, 0.3f, 0.6f));

            // ---------- mixing desk ----------
            c.BoxMM(BCC.Tex("black_painted_planks", new Color(0.3f, 0.3f, 0.3f), 0.2f), 1f, new Vector3(1.4f, 0, -9.8f), new Vector3(4.6f, 0.3f, -7.3f));
            c.BoxMM(blackWall, 1f, new Vector3(1.4f, 0, -7.35f), new Vector3(4.6f, 1.2f, -7.25f));
            c.BoxMM(wood, 1f, new Vector3(1.35f, 1.2f, -7.4f), new Vector3(4.65f, 1.24f, -7.2f));
            c.BoxCentered(c.BlackMetal, new Vector3(3.0f, 0.3f + 0.42f, -8.0f), new Vector3(2.4f, 0.84f, 0.75f));
            c.MB(mixer, 0f).PlaneUV(Matrix4x4.TRS(new Vector3(3.0f, 1.15f, -8.0f), Quaternion.Euler(70, 180, 0), Vector3.one), new Vector2(2.3f, 0.7f));
            c.Prop("bar_chair_round_01", new Vector3(2.4f, 0.3f, -8.8f), 10f);
            c.Prop("bar_chair_round_01", new Vector3(3.6f, 0.3f, -8.9f), -20f);
            c.BakeLight(Zone.Base, LightType.Spot, new Vector3(3.0f, 2.0f, -8.4f), new Vector3(0, -1, 0.4f), 1.6f, 3f, 80f, new Color(1f, 0.85f, 0.6f));

            // ---------- walls: lamps, posters ----------
            foreach (var s in new[] { -1f, 1f })
            foreach (var z in new[] { -8f, -3.5f, 1f })
            {
                if (s < 0 && z < -3f) continue;   // the bar wall has its own lights
                c.Prop("industrial_wall_lamp", new Vector3(s * (hw - 0.15f), 2.9f, z), s < 0 ? 90 : -90);
                c.BakeLight(Zone.Base, LightType.Point, new Vector3(s * (hw - 0.45f), 2.85f, z), Vector3.zero, 1.4f, 5f, colour: new Color(1f, 0.66f, 0.36f));
            }
            int poster = 0;
            Material Poster() => c.Gen($"poster_{poster++ % 24:00}", new Color(0.85f, 0.85f, 0.85f), 0.15f);
            void Posters(Vector3 start, Vector3 along, Vector3 n, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    var p = start + along * (i * 0.5f) + Vector3.up * R(-0.12f, 0.12f) + n * 0.004f;
                    c.Quad(Poster(), p, new Vector2(0.42f, 0.6f), n, 0f, R(-3f, 3f));
                }
            }
            Posters(new Vector3(-4.4f, 1.7f, zr + 0.01f), Vector3.right, Vector3.forward, 6);
            Posters(new Vector3(1.6f, 1.75f, zr + 0.01f), Vector3.right, Vector3.forward, 6);
            Posters(new Vector3(hw - 0.01f, 1.65f, -9.5f), Vector3.forward, Vector3.left, 9);
            Posters(new Vector3(-hw + 0.01f, 1.7f, -2.2f), Vector3.forward, Vector3.right, 6);
            Posters(new Vector3(hw - 0.01f, 1.7f, -2.6f), Vector3.forward, Vector3.right * -1f, 5);

            // ---------- house light: a little fill so the room never goes pitch black ----------
            foreach (var z in new[] { -7f, -2f, 3f })
                c.BakeLight(Zone.Base, LightType.Point, new Vector3(0, H - 0.6f, z), Vector3.zero, 0.5f, 9f, colour: new Color(0.75f, 0.8f, 1f));

            // ---------- crowd markers: about 330 people, front first ----------
            var markers = new List<Vector3>();
            for (float z = 5.55f; z > -6.9f; z -= 0.62f)
            for (float x = -4.3f; x < 6.1f; x += 0.62f)
            {
                var p = new Vector3(x + R(-0.17f, 0.17f), 0, z + R(-0.17f, 0.17f));
                if (Mathf.Abs(Mathf.Abs(p.x) - 3.9f) < 0.55f && Mathf.Abs(p.z + 1.0f) < 0.55f) continue;   // pillars
                if (Mathf.Abs(p.x) > 5.4f && p.z > 4.8f) continue;                                         // PA stacks
                if (p.x > 5.9f && p.z > 3.4f) continue;                                                    // stage door
                markers.Add(p);
            }
            markers = markers.OrderByDescending(p => p.z).ToList();
            var groupT = new[] { "CareerCrowd_25", "CareerCrowd_50", "CareerCrowd_75", "CareerCrowd_100" }.Select(n => BCC.Child(c.Crowd, n)).ToArray();
            for (int i = 0; i < markers.Count; i++)
            {
                var g = groupT[Mathf.Min(3, i * 4 / markers.Count)];
                var m = BCC.Child(g, "CP");
                m.position = markers[i];
                var look = new Vector3(0, 0, 8.5f) - markers[i];
                m.rotation = Quaternion.Euler(0, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg + R(-18f, 18f), 0);
            }
            Debug.Log($"[BCC] {markers.Count} crowd markers");

            // ---------- camera targets ----------
            c.Target("Ground", new Vector3(0, 1.0f, -1.5f));
            c.Target("Guitar Head", c.GuitarPos.position + Vector3.up * 1.6f);
            c.Target("Bass Head", c.BassPos.position + Vector3.up * 1.6f);
            c.Target("Bass Hips", c.BassPos.position + Vector3.up * 1.0f);
            c.Target("Vocals Head", c.SingPos.position + Vector3.up * 1.62f);
            c.Target("Vocals Hips", c.SingPos.position + Vector3.up * 1.0f);
            c.Target("Drums Head", c.DrumPos.position + Vector3.up * 1.25f);
            Vector3 Mid(Transform a, Transform b) => (a.position + b.position) * 0.5f + Vector3.up * 1.2f;
            c.Target("Mid Drums Vocals", Mid(c.DrumPos, c.SingPos));
            c.Target("Mid Drums Bass", Mid(c.DrumPos, c.BassPos));
            c.Target("Mid Drums Guitar", Mid(c.DrumPos, c.GuitarPos));
            c.Target("Mid Bass Vocals", Mid(c.BassPos, c.SingPos));
            c.Target("Mid Guitar Vocals", Mid(c.GuitarPos, c.SingPos));
            c.Target("Mid Bass Guitar", Mid(c.BassPos, c.GuitarPos));

            var meta = new BCC_Pipeline.Meta
            {
                Name = "Small Club", Description = "A brick-walled indie and rock club for 150 to 400 people.",
                CapMin = 150, CapMax = 400, Scenes = new[] { "indie", "rock", "punk", "alt" },
            };
            return (c, meta);
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
