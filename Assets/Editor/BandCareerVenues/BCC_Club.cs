using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using YARG.Venue;
using YARG.Venue.Characters;
using CT = YARG.Venue.Characters.VenueCharacter.CharacterType;

namespace BandCareerVenues
{
    /// <summary>
    /// One small-club builder, many rooms: a <see cref="ClubStyle"/> sets the room's size, walls, backdrop, rig, bar and
    /// extras, and lists the London venues (london.json ids) that should get that room. Everything is laid out from the
    /// room's own measurements, so the cameras, crowd and band follow.
    /// </summary>
    public static class BCC_Club
    {
        public enum Walls { BrickBlack, BlackPosters, WoodPanel, RedPlaster, BlackBox, Theatre }
        public enum Backdrop { Velvet, Tinsel, Brick }
        public enum Rig { Trusses, PipeBars }

        public sealed class ClubStyle
        {
            public string Id, Name, Description;
            public int CapMin, CapMax; public int[] Tiers; public string[] Scenes, Places;
            public float W = 13f, H = 6f, ZRear = -11f, ZBack = 11f, ZStage = 6f, StageH = 0.9f, StageHalfW = 5.2f, CrowdCamDepth = 99f, Spacing = 0.62f;
            public Walls Walls = Walls.BrickBlack;
            public Backdrop Backdrop = Backdrop.Velvet;
            public Rig Rig = Rig.Trusses;
            public int BarSide = -1;                 // -1 left wall, +1 right wall, 0 none
            public bool Desk = true, Beams = true, MirrorBall = false, FloorPA = true, Haze = true;   // Haze: visible light cones (off in low rooms: they cross head height)
            public Vector2[] Pillars = { new Vector2(-3.9f, -1f), new Vector2(3.9f, -1f) };
            public Color Left = new Color(1f, 0.3f, 0.55f), Right = new Color(0.25f, 0.45f, 1f), Front = new Color(1f, 0.85f, 0.7f),
                Back = new Color(0.35f, 0.3f, 1f), Center = new Color(1f, 0.72f, 0.42f), Crowd = new Color(1f, 0.55f, 0.25f);
            public Color House = new Color(1f, 0.66f, 0.36f);
            public int Seed = 11;
            // bigger rooms
            public float RigHeight = 5.05f;          // trusses' height (under the ceiling)
            public float BalconyY = 0f, BalconyDepth = 5f, BalconySide = 0f;   // rear balcony floor height (0 = none); side galleries' depth (0 = none)
            public int BalconyTiers = 1;             // stacked balconies, 3.4 m apart
            public bool Proscenium = false, Barrier = false, FlownPA = false;
            public int MaxPeople = 1200;             // crowd markers at most (runtime cost); spacing opens up to fit
        }

        public static readonly ClubStyle[] Styles =
        {
            new ClubStyle
            {
                Id = "bc2_small_club", Name = "Small Club", Description = "A brick-walled indie and rock club for 150 to 400 people.",
                CapMin = 150, CapMax = 400, Tiers = new[] { 2 }, Scenes = new[] { "indie", "rock", "punk", "alt" },
                Places = new[] { "the-lexington", "the-water-rats", "camden-assembly", "the-lower-third", "omeara", "the-garage", "boston-music-room", "the-unicorn" },
            },
            new ClubStyle
            {
                Id = "bc2_pub_back_room", Name = "Pub Back Room", Description = "The back room of a London pub: black walls under years of gig posters, a low stage and a pipe of lights.",
                CapMin = 50, CapMax = 180, Tiers = new[] { 1 }, Scenes = new[] { "rock", "punk", "indie", "folk", "alt" },
                Places = new[] { "the-windmill", "dublin-castle", "hope-and-anchor", "the-fiddlers-elbow", "the-harrison", "the-sound-lounge", "the-camden-club",
                                 "the-waiting-room", "the-old-blue-last", "the-bedford", "the-black-heart", "the-grosvenor", "the-fighting-cocks", "new-cross-inn",
                                 "rusty-anchor", "blind-badger", "last-orders", "sebright-arms", "the-slaughtered-lamb" },
                W = 8.6f, H = 3.9f, ZRear = -6.5f, ZBack = 5.0f, ZStage = 0.7f, StageH = 0.45f, StageHalfW = 3.4f, CrowdCamDepth = 1.1f, Spacing = 0.55f,
                Walls = Walls.BlackPosters, Backdrop = Backdrop.Brick, Rig = Rig.PipeBars, BarSide = 1, Desk = false, Beams = false, FloorPA = false, Haze = false,
                Pillars = new Vector2[0], Seed = 23,
                Left = new Color(1f, 0.25f, 0.2f), Right = new Color(1f, 0.6f, 0.2f), Back = new Color(0.9f, 0.2f, 0.35f), Crowd = new Color(1f, 0.5f, 0.3f),
            },
            new ClubStyle
            {
                Id = "bc2_social_hall", Name = "Social Hall", Description = "An old members' club hall: wood panelling, a gold tinsel curtain and a mirror ball.",
                CapMin = 150, CapMax = 450, Tiers = new[] { 2 }, Scenes = new[] { "indie", "pop", "folk", "rock", "alt" },
                Places = new[] { "moth-club", "bush-hall", "half-moon-putney", "cecil-sharp-house", "notting-hill-arts-club", "the-social", "nambucca" },
                W = 12f, H = 5.2f, ZRear = -9f, ZBack = 9f, ZStage = 4.4f, StageH = 0.75f, StageHalfW = 4.8f,
                Walls = Walls.WoodPanel, Backdrop = Backdrop.Tinsel, Rig = Rig.PipeBars, BarSide = -1, Beams = true, MirrorBall = true,
                Pillars = new Vector2[0], Seed = 37,
                Left = new Color(1f, 0.35f, 0.7f), Right = new Color(0.3f, 0.75f, 1f), Back = new Color(1f, 0.55f, 0.2f), Center = new Color(1f, 0.8f, 0.5f),
                Crowd = new Color(1f, 0.45f, 0.6f), House = new Color(1f, 0.75f, 0.5f),
            },
            new ClubStyle
            {
                Id = "bc2_basement", Name = "Basement Club", Description = "A low red basement under the street, held up by rows of pillars.",
                CapMin = 150, CapMax = 500, Tiers = new[] { 2 }, Scenes = new[] { "rock", "punk", "metal", "indie", "alt" },
                Places = new[] { "100-club", "the-borderline", "the-underworld", "the-dome", "cellar-door", "the-vortex" },
                W = 11.5f, H = 3.5f, ZRear = -9.5f, ZBack = 6.8f, ZStage = 2.4f, StageH = 0.6f, StageHalfW = 4.6f, CrowdCamDepth = 1.6f, Spacing = 0.58f,
                Walls = Walls.RedPlaster, Backdrop = Backdrop.Velvet, Rig = Rig.PipeBars, BarSide = 1, Beams = false, FloorPA = true, Haze = false,
                Pillars = new[] { new Vector2(-3.2f, -0.6f), new Vector2(3.2f, -0.6f), new Vector2(-3.2f, -5.2f), new Vector2(3.2f, -5.2f) }, Seed = 51,
                Left = new Color(1f, 0.15f, 0.15f), Right = new Color(1f, 0.15f, 0.15f), Front = new Color(1f, 0.8f, 0.6f), Back = new Color(1f, 0.3f, 0.1f),
                Center = new Color(1f, 0.75f, 0.45f), Crowd = new Color(1f, 0.35f, 0.25f), House = new Color(1f, 0.45f, 0.35f),
            },
            new ClubStyle
            {
                Id = "bc2_rock_hall", Name = "Rock Hall", Description = "A black-box rock venue: big trusses, a crowd barrier and a small balcony at the back.",
                CapMin = 500, CapMax = 900, Tiers = new[] { 3 }, Scenes = new[] { "rock", "metal", "punk", "indie", "alt" },
                Places = new[] { "the-garage", "the-229", "the-marquee", "o2-academy-islington", "scala" },
                W = 17f, H = 8f, ZRear = -15f, ZBack = 12f, ZStage = 6f, StageH = 1.2f, StageHalfW = 6.5f, RigHeight = 6.6f,
                Walls = Walls.BlackBox, Backdrop = Backdrop.Velvet, Rig = Rig.Trusses, BarSide = -1, Beams = true, Barrier = true,
                BalconyY = 3.8f, BalconyDepth = 4.5f, Pillars = new Vector2[0], Seed = 61, Spacing = 0.6f,
                Left = new Color(0.3f, 0.5f, 1f), Right = new Color(1f, 0.25f, 0.25f), Back = new Color(1f, 0.6f, 0.15f), Crowd = new Color(1f, 0.5f, 0.2f),
            },
            new ClubStyle
            {
                Id = "bc2_ballroom", Name = "Ballroom", Description = "A Victorian ballroom: red and gold, a proscenium arch, horseshoe balconies.",
                CapMin = 900, CapMax = 1800, Tiers = new[] { 3, 4 }, Scenes = new[] { "indie", "pop", "rock", "folk", "prog" },
                Places = new[] { "koko", "electric-ballroom", "heaven", "islington-assembly", "union-chapel", "cadogan-hall" },
                W = 21f, H = 11.5f, ZRear = -17f, ZBack = 13f, ZStage = 6.5f, StageH = 1.3f, StageHalfW = 7.5f, RigHeight = 8f,
                Walls = Walls.Theatre, Backdrop = Backdrop.Velvet, Rig = Rig.Trusses, BarSide = 1, Beams = false, Proscenium = true, Barrier = true, MirrorBall = true,
                BalconyY = 4.2f, BalconyDepth = 6f, BalconySide = 2.4f, BalconyTiers = 2, Pillars = new Vector2[0], Seed = 73, Spacing = 0.6f,
                Left = new Color(1f, 0.3f, 0.6f), Right = new Color(0.35f, 0.5f, 1f), Back = new Color(1f, 0.7f, 0.3f), Center = new Color(1f, 0.82f, 0.55f),
                Crowd = new Color(1f, 0.5f, 0.35f), House = new Color(1f, 0.7f, 0.45f),
            },
            new ClubStyle
            {
                Id = "bc2_theatre", Name = "Theatre", Description = "An old variety theatre turned rock venue: a high proscenium, two balconies, flown PA.",
                CapMin = 1800, CapMax = 3000, Tiers = new[] { 4 }, Scenes = new[] { "indie", "rock", "prog", "metal", "folk" },
                Places = new[] { "shepherds-bush", "forum", "london-astoria", "barbican-hall", "royal-festival-hall" },
                W = 25f, H = 14f, ZRear = -22f, ZBack = 15f, ZStage = 7.5f, StageH = 1.4f, StageHalfW = 8.5f, RigHeight = 9.5f,
                Walls = Walls.Theatre, Backdrop = Backdrop.Velvet, Rig = Rig.Trusses, BarSide = -1, Beams = false, Proscenium = true, Barrier = true, FlownPA = true, FloorPA = false,
                BalconyY = 4.6f, BalconyDepth = 7.5f, BalconySide = 2.6f, BalconyTiers = 2, Pillars = new Vector2[0], Seed = 89, Spacing = 0.62f,
                Left = new Color(0.9f, 0.3f, 1f), Right = new Color(0.3f, 0.7f, 1f), Back = new Color(1f, 0.55f, 0.2f), Center = new Color(1f, 0.85f, 0.6f),
                Crowd = new Color(1f, 0.6f, 0.35f), House = new Color(1f, 0.72f, 0.48f),
            },
            new ClubStyle
            {
                Id = "bc2_academy", Name = "Academy", Description = "A huge art-deco hall: a wide proscenium, a deep floor, one big balcony and flown PA.",
                CapMin = 3000, CapMax = 6000, Tiers = new[] { 5 }, Scenes = new[] { "rock", "indie", "pop", "punk", "metal", "prog" },
                Places = new[] { "brixton-academy", "eventim-apollo", "roundhouse" },
                W = 32f, H = 16f, ZRear = -30f, ZBack = 17f, ZStage = 8.5f, StageH = 1.6f, StageHalfW = 10.5f, RigHeight = 11f,
                Walls = Walls.Theatre, Backdrop = Backdrop.Velvet, Rig = Rig.Trusses, BarSide = 1, Beams = false, Proscenium = true, Barrier = true, FlownPA = true, FloorPA = false,
                BalconyY = 5.2f, BalconyDepth = 10f, BalconySide = 0f, BalconyTiers = 1, Pillars = new Vector2[0], Seed = 97, Spacing = 0.62f, MaxPeople = 1500,
                Left = new Color(1f, 0.25f, 0.4f), Right = new Color(0.25f, 0.55f, 1f), Back = new Color(1f, 0.65f, 0.2f), Center = new Color(1f, 0.85f, 0.6f),
                Crowd = new Color(1f, 0.55f, 0.3f), House = new Color(1f, 0.7f, 0.45f),
            },
        };

        public static ClubStyle Find(string id) =>
            Styles.FirstOrDefault(s => s.Id == id || s.Id == "bc2_" + id) ?? Styles[0];

        public static (BCC, BCC_Pipeline.Meta) Build(ClubStyle st)
        {
            var c = new BCC(st.Id)
            {
                W = st.W, H = st.H, ZRear = st.ZRear, ZBack = st.ZBack, ZStage = st.ZStage, StageH = st.StageH, StageHalfW = st.StageHalfW, CrowdCamDepth = st.CrowdCamDepth,
            };
            c.Rest[Zone.Left] = st.Left; c.Rest[Zone.Right] = st.Right; c.Rest[Zone.Front] = st.Front;
            c.Rest[Zone.Back] = st.Back; c.Rest[Zone.Center] = st.Center; c.Rest[Zone.Crowd] = st.Crowd;
            var rng = new System.Random(st.Seed);
            float R(float a, float b) => a + (float) rng.NextDouble() * (b - a);

            float hw = c.W * 0.5f, H = c.H, zr = c.ZRear, zb = c.ZBack, zs = c.ZStage, sh = c.StageH, sx = st.StageHalfW;
            float k = sx / 5.2f;                                   // stage width against the first club's
            void Box(Material m, float tile, Vector3 a, Vector3 b) => c.BoxMM(m, tile, Vector3.Min(a, b), Vector3.Max(a, b));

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

            Material lower = brick, upper = blackWall;
            float dado = Mathf.Min(3.4f, H - 0.5f);
            switch (st.Walls)
            {
                case Walls.BlackPosters: lower = blackWall; upper = blackWall; rearWall = blackWall; break;
                case Walls.WoodPanel:
                    lower = woodPanel; upper = BCC.Tex("plastered_wall_02", new Color(0.62f, 0.55f, 0.45f), 0.1f);
                    rearWall = upper; ceiling = BCC.Tex("concrete_wall_008", new Color(0.35f, 0.32f, 0.28f), 0.05f); dado = 1.4f; break;
                case Walls.BlackBox: lower = blackWall; upper = blackWall; rearWall = blackWall; dado = 3f; break;
                case Walls.Theatre:
                    // red damask below a gilt rail, cream plaster above, a warm painted ceiling
                    lower = BCC.Tex("patterned_plaster_wall", new Color(0.45f, 0.08f, 0.09f), 0.15f);
                    upper = BCC.Tex("plastered_wall_02", new Color(0.7f, 0.6f, 0.48f), 0.12f);
                    rearWall = lower; ceiling = BCC.Tex("concrete_wall_008", new Color(0.4f, 0.3f, 0.22f), 0.08f); dado = 3.2f; break;
                case Walls.RedPlaster:
                    lower = BCC.Tex("plastered_wall_02", new Color(0.42f, 0.06f, 0.05f), 0.15f); upper = lower; rearWall = lower; break;
            }

            // ---------- shell ----------
            c.BoxMM(floor, 3f, new Vector3(-hw, -0.1f, zr), new Vector3(hw, 0f, zb));
            c.BoxMM(ceiling, 3f, new Vector3(-hw, H, zr), new Vector3(hw, H + 0.1f, zb));
            foreach (var s in new[] { -1f, 1f })
            {
                float x0 = s < 0 ? -hw - 0.3f : hw, x1 = s < 0 ? -hw : hw + 0.3f;
                c.BoxMM(lower, 2.2f, new Vector3(x0, 0, zr), new Vector3(x1, dado, zb));
                c.BoxMM(upper, 2f, new Vector3(x0, dado, zr), new Vector3(x1, H, zb));
                float xi = s < 0 ? -hw : hw - 0.03f;
                c.BoxMM(wood, 1f, new Vector3(xi, 0, zr), new Vector3(xi + 0.03f, 0.14f, zs));
                c.BoxMM(st.Walls == Walls.WoodPanel ? wood : st.Walls == Walls.Theatre ? BCC.Solid(new Color(0.72f, 0.55f, 0.26f), 0.55f, 0.85f) : steel, 1f, new Vector3(s < 0 ? -hw : hw - 0.04f, dado - 0.02f, zr), new Vector3(s < 0 ? -hw + 0.04f : hw, dado + 0.04f, zb));
            }
            c.BoxMM(rearWall, 2f, new Vector3(-hw, 0, zr - 0.3f), new Vector3(hw, H, zr));
            c.BoxMM(st.Backdrop == Backdrop.Brick ? brick : blackWall, 2f, new Vector3(-hw, 0, zb), new Vector3(hw, H, zb + 0.3f));

            if (st.Beams)
                for (float z = zr + 2f; z < zb; z += 3f)
                {
                    c.BoxMM(steel, 1f, new Vector3(-hw, H - 0.34f, z - 0.01f), new Vector3(hw, H, z + 0.01f));
                    c.BoxMM(steel, 1f, new Vector3(-hw, H - 0.36f, z - 0.09f), new Vector3(hw, H - 0.34f, z + 0.09f));
                }
            // ducts: a big run along one side, a small one along the other
            float dx = hw * 0.55f * (st.BarSide > 0 ? -1 : 1), dy = H - (st.Beams ? 0.75f : 0.4f);
            var ductA = new Vector3(dx, dy, zr + 0.3f); var ductB = new Vector3(dx, dy, zs - 0.5f);
            float dr = H < 4.2f ? 0.2f : 0.32f;
            c.MB(duct, 0f).Tube(ductA, ductB, dr, dr, 20, true);
            for (float z = zr + 1.5f; z < zs - 0.5f; z += 2.2f)
            {
                c.MB(steel, 0f).Tube(new Vector3(dx, dy, z), new Vector3(dx, H, z), 0.015f, 0.015f, 5, false);
                c.MB(duct, 0f).Tube(new Vector3(dx, dy, z - 0.03f), new Vector3(dx, dy, z + 0.03f), dr + 0.015f, dr + 0.015f, 20, false);
            }
            c.MB(duct, 0f).Tube(new Vector3(-dx * 0.7f, H - 0.3f, zr + 0.3f), new Vector3(-dx * 0.7f, H - 0.3f, zs - 4f), 0.14f, 0.14f, 16, true);

            foreach (var pp in st.Pillars)
            {
                var p = new Vector3(pp.x, 0, pp.y);
                c.BoxCentered(steel, p + Vector3.up * 0.2f, new Vector3(0.42f, 0.4f, 0.42f));
                c.MB(steel, 0f).Tube(p, p + Vector3.up * (H - (st.Beams ? 0.36f : 0f)), 0.15f, 0.13f, 16, false);
                c.BoxCentered(steel, p + Vector3.up * (H - 0.15f), new Vector3(0.36f, 0.25f, 0.36f));
            }

            // rear wall: double doors, push bar, exit signs
            c.BoxMM(steel, 1f, new Vector3(-1.1f, 0, zr), new Vector3(1.1f, 2.35f, zr + 0.06f));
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
            Exit(new Vector3(0, Mathf.Min(2.6f, H - 0.4f), zr + 0.11f), Vector3.forward);
            float doorSide = st.BarSide > 0 ? -1 : 1;                // side stage door on the wall without the bar
            Exit(new Vector3(doorSide * (hw - 0.11f), 2.4f, zs - 1.4f), Vector3.left * doorSide);
            Box(steel, 1f, new Vector3(doorSide * (hw - 0.06f), 0, zs - 2.4f), new Vector3(doorSide * hw, 2.2f, zs - 0.4f));
            Box(BCC.Solid(new Color(0.12f, 0.12f, 0.13f), 0.4f, 0.3f), 1f, new Vector3(doorSide * (hw - 0.1f), 0, zs - 2.3f), new Vector3(doorSide * (hw - 0.06f), 2.1f, zs - 0.5f));

            // ---------- stage ----------
            c.BoxMM(deck, 1.5f, new Vector3(-sx, sh - 0.05f, zs), new Vector3(sx, sh, zb));
            c.BoxMM(velvet, 1.2f, new Vector3(-sx, 0, zs), new Vector3(sx, sh - 0.05f, zs + 0.04f));
            c.BoxMM(tape, 0f, new Vector3(-sx, sh, zs + 0.03f), new Vector3(sx, sh + 0.003f, zs + 0.08f));
            if (sx < hw - 0.1f)   // stage narrower than the room: side walls of the stage box
                foreach (var s in new[] { -1f, 1f }) Box(velvet, 1.2f, new Vector3(s * sx, 0, zs), new Vector3(s * (sx - 0.04f), sh - 0.05f, zb));
            float riserZ = zb - 2.4f;
            c.BoxMM(BCC.Tex("dirty_carpet", new Color(0.25f, 0.24f, 0.24f), 0.05f), 1.5f, new Vector3(-1.5f, sh, riserZ), new Vector3(1.5f, sh + 0.4f, zb - 0.2f));
            c.BoxMM(velvet, 1f, new Vector3(-1.52f, sh, riserZ - 0.02f), new Vector3(1.52f, sh + 0.38f, riserZ));
            float drapeH = H - sh;
            switch (st.Backdrop)
            {
                case Backdrop.Velvet:
                    c.MB(velvet, 1.2f).Surface(Matrix4x4.TRS(new Vector3(0, sh + drapeH * 0.5f, zb - 0.12f), Quaternion.identity, Vector3.one),
                        new Vector2(c.W, drapeH), 140, 2, (x, y) => 0.06f * Mathf.Sin(x * 13f) + 0.025f * Mathf.Sin(x * 31f + 1.3f));
                    break;
                case Backdrop.Tinsel:
                {
                    // a gold tinsel curtain: fine, shiny vertical folds that throw the light back
                    var tinsel = BCC.Solid(new Color(0.95f, 0.72f, 0.3f), 0.92f, 1f);
                    c.MB(tinsel, 0f).Surface(Matrix4x4.TRS(new Vector3(0, sh + drapeH * 0.5f, zb - 0.12f), Quaternion.identity, Vector3.one),
                        new Vector2(sx * 2f, drapeH), 420, 3, (x, y) => 0.025f * Mathf.Sin(x * 160f) + 0.02f * Mathf.Sin(x * 47f + 0.7f) + 0.01f * Mathf.Sin(x * 311f));
                    break;
                }
                case Backdrop.Brick:
                    break;   // the bare back wall: brick, painted round the band
            }
            if (st.Backdrop != Backdrop.Brick || sx < hw - 0.1f)
                foreach (var s in new[] { -1f, 1f })
                {
                    float legD = Mathf.Min(4.6f, zb - zs - 0.6f);
                    var m = Matrix4x4.TRS(new Vector3(s * (sx + 0.05f), H * 0.5f, zb - legD * 0.5f - 0.1f), Quaternion.Euler(0, -s * 90f, 0), Vector3.one);
                    c.MB(velvet, 1.2f).Surface(m, new Vector2(legD, H), 50, 2, (x, y) => 0.05f * Mathf.Sin(x * 14f));
                }

            // the sign behind the drummer
            float big = Mathf.Max(1f, sx / 5.2f);           // big stages: a bigger banner, higher up
            float signY = Mathf.Min(4.25f * big, H - 0.75f * big), signW = Mathf.Min(5.8f * big, sx * 1.3f);
            c.BoxMM(velvet, 1f, new Vector3(-signW * 0.5f, signY - 0.6f * big, zb - 0.32f), new Vector3(signW * 0.5f, signY + 0.6f * big, zb - 0.26f));
            c.Text(c.Room, "CareerSign", "LIVE MUSIC", new Vector3(0, signY, zb - 0.335f), Quaternion.identity, Mathf.Min(0.75f * big, (H - sh) * 0.2f), signW - 0.8f * big,
                new Color(0.62f, 0.6f, 0.56f));

            // ---------- band ----------
            float front = zs + 1.1f;
            c.SingPos = c.Slot("singpos", CT.Vocals, new Vector3(0, sh, front), Vector3.zero);
            float spread = Mathf.Min(sx * 0.52f, 3.1f);     // a band stands together however wide the stage
            c.GuitarPos = c.Slot("guitarpos", CT.Guitar, new Vector3(spread, sh, front + 0.5f), Vector3.zero);
            c.BassPos = c.Slot("basspos", CT.Bass, new Vector3(-spread, sh, front + 0.5f), Vector3.zero);
            c.KeysPos = c.Slot("keyspos", CT.Keys, new Vector3(-Mathf.Min(sx * 0.82f, 4.4f), sh, zb - 1.8f), Vector3.zero);
            c.DrumPos = c.Slot("drumpos", CT.Drums, new Vector3(0, sh + 0.4f, zb - 1.25f), new Vector3(-0.07f, 0, -0.09f));
            var kit = BCC.Child(c.DrumPos, "CareerDrumKit");
            kit.localPosition = new Vector3(-0.05f, 0, -0.17f);
            kit.localScale = Vector3.one * 0.95f;
            var standIn = BCC.Child(kit, "StandIn");
            var shell = BCC.Solid(new Color(0.5f, 0.08f, 0.08f), 0.6f, 0.2f);
            c.MB(shell, 0f, standIn).Tube(c.DrumPos.TransformPoint(new Vector3(0, 0.3f, 0.55f)), c.DrumPos.TransformPoint(new Vector3(0, 0.3f, 0.95f)), 0.28f, 0.28f, 24, true);
            c.MB(shell, 0f, standIn).Tube(c.DrumPos.TransformPoint(new Vector3(-0.35f, 0.62f, 0.4f)), c.DrumPos.TransformPoint(new Vector3(-0.35f, 0.75f, 0.4f)), 0.18f, 0.18f, 20, true);

            var kp = c.KeysPos.position + new Vector3(0, 0, -0.55f);
            foreach (var s in new[] { -1f, 1f })
            {
                c.Tube(c.BlackMetal, kp + new Vector3(-0.45f, 0, s * 0.22f), kp + new Vector3(0.45f, 0.85f, -s * 0.05f), 0.018f, 6);
                c.Tube(c.BlackMetal, kp + new Vector3(0.45f, 0, s * 0.22f), kp + new Vector3(-0.45f, 0.85f, -s * 0.05f), 0.018f, 6);
            }
            c.BoxCentered(c.BlackMetal, kp + new Vector3(0, 0.9f, 0), new Vector3(1.32f, 0.09f, 0.36f));
            c.Quad(keys, kp + new Vector3(0, 0.946f, 0.04f), new Vector2(1.22f, 0.16f), Vector3.up, 0f, 180f);

            // backline and cables
            var gAmp = new Vector3(sx * 0.67f, sh, zb - 0.7f); var bAmp = new Vector3(-sx * 0.63f, sh, zb - 0.7f);
            float stackH = Mathf.Min(1f, (H - sh - 2.3f));     // low rooms: a combo instead of a half stack
            c.Cabinet(gAmp, new Vector3(0.76f, stackH > 0.7f ? 0.76f : 0.5f, 0.36f), 0, cloth);
            c.Cabinet(gAmp + Vector3.up * (stackH > 0.7f ? 0.76f : 0.5f) + Vector3.forward * 0.03f, new Vector3(0.74f, 0.27f, 0.3f), 0, c.Tolex);
            c.BoxCentered(gold, gAmp + new Vector3(0, (stackH > 0.7f ? 0.76f : 0.5f) + 0.14f, -0.13f), new Vector3(0.66f, 0.07f, 0.01f));
            float bassH = stackH > 0.7f ? 1.3f : 0.9f;
            c.Cabinet(bAmp, new Vector3(0.62f, bassH, 0.42f), 0, grille);
            c.Cabinet(bAmp + Vector3.up * bassH + Vector3.forward * 0.03f, new Vector3(0.6f, 0.16f, 0.34f), 0, c.BlackMetal);
            c.BoxCentered(BCC.Solid(new Color(0.5f, 0.52f, 0.55f), 0.6f, 0.9f), bAmp + new Vector3(0, bassH + 0.08f, -0.145f), new Vector3(0.56f, 0.1f, 0.01f));
            void Cable(params Vector3[] pts)
            {
                for (int i = 0; i + 1 < pts.Length; i++) c.MB(c.BlackMetal, 0f).Tube(pts[i], pts[i + 1], 0.011f, 0.011f, 5, false);
            }
            Vector3 F(float x, float z) => new Vector3(x, sh + 0.01f, z);
            Cable(F(gAmp.x - 0.1f, gAmp.z - 0.2f), F(gAmp.x - 0.5f, (gAmp.z + c.GuitarPos.position.z) * 0.5f), F(c.GuitarPos.position.x - 0.3f, c.GuitarPos.position.z + 0.6f), F(c.GuitarPos.position.x - 0.1f, c.GuitarPos.position.z - 0.3f));
            Cable(F(bAmp.x + 0.1f, bAmp.z - 0.2f), F(bAmp.x + 0.4f, (bAmp.z + c.BassPos.position.z) * 0.5f), F(c.BassPos.position.x + 0.2f, c.BassPos.position.z - 0.2f));
            Cable(F(0.15f, zs + 0.55f), F(0.9f, zs + 0.9f), F(1.8f * k, riserZ - 0.2f), F(1.6f, zb - 0.2f));
            Cable(F(-0.4f, zs + 0.3f), F(-1.9f * k, zs + 0.7f), F(-sx * 0.77f, zb - 2.4f));

            c.Wedge(new Vector3(0, sh, zs + 0.45f), c.SingPos.position, grille);
            c.Wedge(new Vector3(c.GuitarPos.position.x, sh, zs + 0.75f), c.GuitarPos.position, grille);
            c.Wedge(new Vector3(c.BassPos.position.x, sh, zs + 0.75f), c.BassPos.position, grille);
            c.Wedge(new Vector3(1.75f, sh + 0.4f, riserZ + 0.5f), c.DrumPos.position + Vector3.left * 0.3f, grille);
            foreach (var p in new[] { new Vector3(0.45f, sh + 0.002f, zs + 0.4f), new Vector3(c.GuitarPos.position.x - 0.4f, sh + 0.002f, zs + 0.6f), new Vector3(c.BassPos.position.x + 0.4f, sh + 0.002f, zs + 0.6f) })
                c.Quad(paper, p, new Vector2(0.21f, 0.3f), Vector3.up, 0f, R(-15, 15));

            // PA: stacks on the floor beside the stage, or one box a side on poles at the stage front
            foreach (var s in new[] { -1f, 1f })
            {
                if (st.FloorPA && hw - sx > 0.9f)
                {
                    float yaw = -s * 8f;
                    var b = new Vector3(s * (sx + 0.62f), 0, zs - 0.55f);
                    float tier = Mathf.Min(0.58f, (H - 0.9f) / 3.4f);
                    c.Cabinet(b, new Vector3(0.66f, tier, 0.75f), yaw, grille);
                    c.Cabinet(b + Vector3.up * tier, new Vector3(0.66f, tier, 0.75f), yaw, grille);
                    c.Cabinet(b + Vector3.up * tier * 2f, new Vector3(0.6f, Mathf.Min(0.78f, H - tier * 2f - 0.5f), 0.45f), yaw, grille, -5f);
                }
                else
                {
                    var b = new Vector3(s * (sx - 0.35f), 0, zs - 0.4f);
                    c.Cabinet(b, new Vector3(0.55f, 0.5f, 0.6f), -s * 8f, grille);
                    c.Cabinet(b + Vector3.up * 0.5f, new Vector3(0.42f, 0.62f, 0.38f), -s * 8f, grille, -4f);
                }
            }

            // ---------- lighting rig ----------
            float tf = zs + 0.3f, tb = zb - 0.65f;
            float ty = st.Rig == Rig.Trusses ? Mathf.Min(st.RigHeight, H - 0.95f) : H - 0.3f;
            c.RigY = ty - (st.Rig == Rig.Trusses ? 0.15f : 0.4f);
            if (st.Rig == Rig.Trusses)
            {
                c.Truss(new Vector3(-sx - 0.4f, ty, tf), new Vector3(sx + 0.4f, ty, tf));
                c.Truss(new Vector3(-sx - 0.4f, ty + 0.15f, tb), new Vector3(sx + 0.4f, ty + 0.15f, tb));
                foreach (var x in new[] { -sx - 0.25f, sx + 0.25f })
                {
                    c.MB(c.BlackMetal, 0f).Tube(new Vector3(x, ty, tf), new Vector3(x, H, tf), 0.02f, 0.02f, 6, false);
                    c.MB(c.BlackMetal, 0f).Tube(new Vector3(x, ty + 0.15f, tb), new Vector3(x, H, tb), 0.02f, 0.02f, 6, false);
                }
            }
            else
            {
                // scaffold pipes hung from the ceiling on drop rods
                foreach (var z in new[] { tf, tb })
                {
                    c.Tube(c.BlackMetal, new Vector3(-sx - 0.3f, ty, z), new Vector3(sx + 0.3f, ty, z), 0.024f, 8);
                    foreach (var x in new[] { -sx * 0.7f, 0f, sx * 0.7f }) c.Tube(c.BlackMetal, new Vector3(x, ty, z), new Vector3(x, H, z), 0.01f, 4, false);
                }
            }
            float hang = st.Rig == Rig.Trusses ? ty - 0.16f : ty - 0.12f;
            float hangB = st.Rig == Rig.Trusses ? hang + 0.15f : hang;
            foreach (var x in new[] { -4.6f, -3.4f, -2.2f }.Select(v => v * k))
            {
                c.Par(Zone.Left, new Vector3(x, hang, tf), new Vector3(x * 0.4f + 0.6f, sh, zs + 2.2f), 22f, 70f, beam: st.Haze);
                c.Par(Zone.Right, new Vector3(-x, hang, tf), new Vector3(-x * 0.4f - 0.6f, sh, zs + 2.2f), 22f, 70f, beam: st.Haze);
            }
            c.Par(Zone.Center, new Vector3(-0.6f, hang, tf), new Vector3(0, sh, front + 0.1f), 16f, 60f, beam: st.Haze);
            c.Par(Zone.Center, new Vector3(0.6f, hang, tf), new Vector3(0, sh + 0.4f, c.DrumPos.position.z), 16f, 55f, beam: st.Haze);
            float crowdAimZ = Mathf.Max(zr + 1.5f, zs - 9.5f);
            foreach (var x in new[] { -sx, sx })
                c.Par(Zone.Crowd, new Vector3(x, hang, tf), new Vector3(x * 0.45f, 0, crowdAimZ), 32f, 110f, beam: st.Haze, beamLen: Mathf.Min(6.5f, zs - zr));
            foreach (var x in new[] { -4.2f, -2.5f, -0.85f, 0.85f, 2.5f, 4.2f }.Select(v => v * k))
                c.Par(Zone.Back, new Vector3(x, hangB, tb), new Vector3(x * 1.25f, 0, zs - 4.5f), 14f, 90f, beam: st.Haze, beamLen: Mathf.Min(9.5f, zb - zr - 3f));
            foreach (var x in new[] { -3.6f, 3.6f }.Select(v => v * k))
                c.Par(Zone.Center, new Vector3(x, hangB, tb), new Vector3(x * 0.6f, sh + 1.5f, zb - 0.1f), 50f, 25f, beam: false);
            foreach (var x in new[] { -3.6f, -1.25f, 1.25f, 3.6f }.Select(v => v * k))
                c.LedBar(Zone.Front, new Vector3(x, sh + 0.06f, zs + 0.25f), new Vector3(x * 0.7f, sh + 1.7f, zs + 1.9f), 14f);
            foreach (var s in new[] { -1f, 1f })
            {
                float wy = Mathf.Min(4.7f, H - 0.6f), wz = zs - 3.5f;
                var brk = new Vector3(s * (hw - 0.35f), wy, wz);
                c.Tube(c.BlackMetal, brk + Vector3.up * 0.3f, new Vector3(s * hw, wy + 0.3f, wz), 0.02f, 6);
                c.Par(Zone.Crowd, brk + Vector3.up * 0.28f, new Vector3(-s * 1.5f, 0, wz - 5f), 40f, 120f, beam: false);
            }
            if (st.MirrorBall)
            {
                // faceted ball on a drop rod over the middle of the room, lit by a pin spot from the rig
                var ballC = new Vector3(0, H - 0.75f, (zs + zr) * 0.5f + 1f);
                var mirrorMat = BCC.Solid(new Color(0.85f, 0.85f, 0.9f), 0.95f, 1f);
                const int bands = 8; const float r = 0.28f;
                for (int i = 0; i < bands; i++)
                {
                    float a0 = Mathf.PI * i / bands, a1 = Mathf.PI * (i + 1) / bands;
                    c.MB(mirrorMat, 0f).Tube(ballC + Vector3.up * (r * Mathf.Cos(a0)), ballC + Vector3.up * (r * Mathf.Cos(a1)),
                        Mathf.Max(0.01f, r * Mathf.Sin(a0)), Mathf.Max(0.01f, r * Mathf.Sin(a1)), 14, false);
                }
                c.Tube(c.BlackMetal, ballC + Vector3.up * r, new Vector3(ballC.x, H, ballC.z), 0.008f, 4, false);
                c.BakeLight(Zone.Center, LightType.Spot, new Vector3(0.3f, hang - 0.1f, tf), (ballC - new Vector3(0.3f, hang - 0.1f, tf)).normalized, 6f, 14f, 6f, Color.white);
            }

            // realtime lights YARG drives
            var stageMid = new Vector3(0, sh + 1.2f, (zs + zb) * 0.5f);
            c.VenueLight("LightLeft", VenueLightLocation.Left, VenueSpotLightLocation.None, new Vector3(-sx * 0.77f, hang, tf), stageMid + Vector3.left, 90, 14, 55, c.RestOf(Zone.Left), true);
            c.VenueLight("LightRight", VenueLightLocation.Right, VenueSpotLightLocation.None, new Vector3(sx * 0.77f, hang, tf), stageMid + Vector3.right, 90, 14, 55, c.RestOf(Zone.Right), true);
            c.VenueLight("LightFront", VenueLightLocation.Front, VenueSpotLightLocation.None, new Vector3(0, sh + 0.2f, zs + 0.2f), stageMid + Vector3.up * 0.6f, 30, 8, 100, c.RestOf(Zone.Front), false);
            c.VenueLight("LightBack", VenueLightLocation.Back, VenueSpotLightLocation.None, new Vector3(0, hangB, tb), new Vector3(0, sh, zs + 0.5f), 80, 13, 85, c.RestOf(Zone.Back), false);
            c.VenueLight("LightCenter", VenueLightLocation.Center, VenueSpotLightLocation.None, new Vector3(0, H - 0.4f, stageMid.z), new Vector3(0, sh, stageMid.z + 0.2f), 60, 9, 70, c.RestOf(Zone.Center), false);
            c.VenueLight("LightCrowd", VenueLightLocation.Crowd, VenueSpotLightLocation.None, new Vector3(0, hang, tf - 0.3f), new Vector3(0, 0, Mathf.Max(zr + 2f, zs - 8.5f)), 90, 20, 100, c.RestOf(Zone.Crowd), false);
            void Spot(string n, VenueSpotLightLocation who, Transform at, float x)
                => c.VenueLight(n, VenueLightLocation.Generic, who, new Vector3(x, hang, tf), at.position + Vector3.up * 0.9f, 160, 12, 16, new Color(1f, 0.96f, 0.9f), true);
            Spot("Spotlight Vocals", VenueSpotLightLocation.Vocals, c.SingPos, 0.2f);
            Spot("Spotlight Guitar", VenueSpotLightLocation.Guitar, c.GuitarPos, 1.6f * k);
            Spot("Spotlight Bass", VenueSpotLightLocation.Bass, c.BassPos, -1.6f * k);
            Spot("Spotlight Drums", VenueSpotLightLocation.Drums, c.DrumPos, -0.2f);

            // ---------- bar along one side wall ----------
            float barLen = Mathf.Min(7f, zs - zr - 4f), b0 = zr + 0.8f, b1 = b0 + barLen;
            if (st.BarSide != 0)
            {
                float s = st.BarSide;
                float X(float inward) => s * (hw - inward);              // a distance in from the bar's wall
                Box(woodPanel, 1f, new Vector3(X(0.65f), 0, b0), new Vector3(X(1.35f), 1.05f, b1));
                Box(wood, 1.5f, new Vector3(X(0.6f), 1.05f, b0 - 0.05f), new Vector3(X(1.45f), 1.11f, b1 + 0.05f));
                Box(chrome, 1f, new Vector3(X(1.35f), 0.18f, b0), new Vector3(X(1.4f), 0.22f, b1));
                Box(wood, 1f, new Vector3(X(0f), 0, b0), new Vector3(X(0.5f), 0.92f, b1));
                int shelves = H < 4.2f ? 2 : 3;
                for (int i = 0; i < shelves; i++)
                {
                    float y = 1.45f + i * 0.42f;
                    Box(wood, 1f, new Vector3(X(0f), y, b0 + 0.6f), new Vector3(X(0.28f), y + 0.03f, b1 - 0.6f));
                    c.MB(c.Lens(Zone.Base), 0f).BoxMinMax(Vector3.Min(new Vector3(X(0.27f), y - 0.015f, b0 + 0.6f), new Vector3(X(0.28f), y, b1 - 0.6f)),
                        Vector3.Max(new Vector3(X(0.27f), y - 0.015f, b0 + 0.6f), new Vector3(X(0.28f), y, b1 - 0.6f)));
                    c.BakeLight(Zone.Base, LightType.Rectangle, new Vector3(X(0.3f), y - 0.02f, (b0 + b1) * 0.5f), Vector3.right * -s, 2.2f, 4f).areaSize = new Vector2(barLen - 1.2f, 0.03f);
                    for (float z = b0 + 0.9f; z < b1 - 0.8f; z += 1.25f)
                        c.Prop("wine_bottles_01", new Vector3(X(0.14f), y + 0.03f, z + R(-0.15f, 0.15f)), R(0, 360));
                }
                c.Lens(Zone.Base).SetColor("_EmissionColor", new Color(1f, 0.62f, 0.3f));
                var mirror = BCC.Solid(new Color(0.25f, 0.27f, 0.3f), 0.95f, 1f);
                Box(mirror, 1f, new Vector3(X(0f), 1.4f, b0 + 0.6f), new Vector3(X(0.01f), Mathf.Min(2.7f, H - 0.6f), b1 - 0.6f));
                for (float z = b0 + 1.6f; z <= b0 + 3.8f && z < b1 - 0.4f; z += 0.55f)
                {
                    c.MB(chrome, 0f).Tube(new Vector3(X(0.95f), 1.11f, z), new Vector3(X(0.95f), 1.42f, z), 0.025f, 0.025f, 10, true);
                    c.MB(chrome, 0f).Tube(new Vector3(X(0.95f), 1.36f, z), new Vector3(X(1.12f), 1.36f, z), 0.015f, 0.015f, 8, true);
                    c.MB(BCC.Solid(new Color(0.08f, 0.08f, 0.08f)), 0f).Tube(new Vector3(X(0.95f), 1.42f, z), new Vector3(X(0.95f), 1.6f, z), 0.014f, 0.018f, 8, true);
                }
                for (float z = b0 + 0.6f; z <= b1 - 0.4f; z += 1.05f) c.Prop("metal_stool_01", new Vector3(X(1.85f), 0, z + R(-0.1f, 0.1f)), R(0, 360));
                for (float z = b0 + 1.2f; z < b1 - 0.5f; z += 2.3f)
                {
                    float lampY = Mathf.Min(H - 1.9f, 2.6f);
                    c.Hang("hanging_industrial_lamp", new Vector3(X(1.0f), lampY, z), 0);
                    c.MB(c.BlackMetal, 0f).Tube(new Vector3(X(1.0f), lampY, z), new Vector3(X(1.0f), H, z), 0.006f, 0.006f, 4, false);
                    c.BakeLight(Zone.Base, LightType.Spot, new Vector3(X(1.0f), lampY - 0.45f, z), Vector3.down, 9f, 6f, 110f, new Color(1f, 0.72f, 0.42f));
                }
                float ny = Mathf.Min(3.15f, H - 0.55f);
                c.Text(c.Room, "Neon Bar", "BAR", new Vector3(X(0.06f), ny, (b0 + b1) * 0.5f), Quaternion.Euler(0, s < 0 ? -90 : 90, 0), 0.6f, 2f, new Color(1f, 0.25f, 0.55f), 4f);
                c.BakeLight(Zone.Base, LightType.Point, new Vector3(X(0.5f), ny, (b0 + b1) * 0.5f), Vector3.zero, 2.0f, 4f, colour: new Color(1f, 0.3f, 0.6f));
            }

            // ---------- mixing desk ----------
            if (st.Desk)
            {
                float side = st.BarSide > 0 ? -1 : 1, w = Mathf.Min(3.2f, hw - 2f), x0 = side * 1.4f, x1 = side * (1.4f + w);
                Box(BCC.Tex("black_painted_planks", new Color(0.3f, 0.3f, 0.3f), 0.2f), 1f, new Vector3(x0, 0, zr + 1.2f), new Vector3(x1, 0.3f, zr + 3.7f));
                Box(blackWall, 1f, new Vector3(x0, 0, zr + 3.65f), new Vector3(x1, 1.2f, zr + 3.75f));
                Box(wood, 1f, new Vector3(x0 - side * 0.05f, 1.2f, zr + 3.6f), new Vector3(x1 + side * 0.05f, 1.24f, zr + 3.8f));
                float mx = (x0 + x1) * 0.5f;
                c.BoxCentered(c.BlackMetal, new Vector3(mx, 0.72f, zr + 3f), new Vector3(w * 0.75f, 0.84f, 0.75f));
                c.MB(mixer, 0f).PlaneUV(Matrix4x4.TRS(new Vector3(mx, 1.15f, zr + 3f), Quaternion.Euler(70, 180, 0), Vector3.one), new Vector2(w * 0.72f, 0.7f));
                c.Prop("bar_chair_round_01", new Vector3(mx - 0.6f, 0.3f, zr + 2.2f), 10f);
                c.Prop("bar_chair_round_01", new Vector3(mx + 0.6f, 0.3f, zr + 2.1f), -20f);
                c.BakeLight(Zone.Base, LightType.Spot, new Vector3(mx, 2.0f, zr + 2.6f), new Vector3(0, -1, 0.4f), 1.6f, 3f, 80f, new Color(1f, 0.85f, 0.6f));
            }

            // ---------- walls: lamps, posters ----------
            float lampH = Mathf.Min(2.9f, H - 0.7f);
            foreach (var s in new[] { -1f, 1f })
                for (float z = zr + 3f; z < zs - 1.5f; z += 4.5f)
                {
                    if (s == st.BarSide && z < b1 + 0.5f) continue;   // the bar has its own lights
                    c.Prop("industrial_wall_lamp", new Vector3(s * (hw - 0.15f), lampH, z), s < 0 ? 90 : -90);
                    c.BakeLight(Zone.Base, LightType.Point, new Vector3(s * (hw - 0.45f), lampH - 0.05f, z), Vector3.zero, 1.4f, 5f, colour: st.House);
                }
            int poster = 0;
            Material Poster() => c.Gen($"poster_{poster++ % 24:00}", new Color(0.85f, 0.85f, 0.85f), 0.15f);
            bool dense = st.Walls == Walls.BlackPosters;
            void Posters(Vector3 start, Vector3 along, Vector3 n, float length, float y)
            {
                float step = dense ? 0.44f : 0.5f;
                int rows = dense ? (H < 4.5f ? 3 : 4) : 1;
                for (int row = 0; row < rows; row++)
                for (float d = 0; d < length; d += step)
                {
                    if (!dense && rng.NextDouble() < 0.15) continue;
                    var p = start + along * d + Vector3.up * (y + row * 0.64f + R(-0.08f, 0.08f)) + n * (0.004f + row * 0.0005f);
                    c.Quad(Poster(), p, new Vector2(0.42f, 0.6f), n, 0f, R(-4f, 4f));
                }
            }
            // rear wall either side of the doors; side walls between the bar / desk and the stage
            Posters(new Vector3(-hw + 0.3f, 0, zr + 0.01f), Vector3.right, Vector3.forward, hw - 1.6f, 1.25f);
            Posters(new Vector3(1.3f, 0, zr + 0.01f), Vector3.right, Vector3.forward, hw - 1.6f, 1.25f);
            foreach (var s in new[] { -1f, 1f })
            {
                float z0 = s == st.BarSide ? b1 + 0.4f : zr + 0.5f, z1 = s == doorSide ? zs - 2.8f : zs - 0.6f;
                if (z1 - z0 > 0.6f) Posters(new Vector3(s * (hw - 0.01f), 0, z0), Vector3.forward, Vector3.left * s, z1 - z0, 1.2f);
            }
            if (st.Backdrop == Backdrop.Brick)
                foreach (var s in new[] { -1f, 1f })   // a band backdrop wall gets stickered too, outside the stage
                    if (hw - sx > 0.8f) Posters(new Vector3(s * (sx + 0.2f), 0, zb - 0.01f), Vector3.right * s, Vector3.back, hw - sx - 0.5f, 1.3f);

            // ---------- big rooms: proscenium, barrier, flown PA, balconies ----------
            var gilt = BCC.Solid(new Color(0.72f, 0.55f, 0.26f), 0.55f, 0.85f);
            if (st.Proscenium)
            {
                float zp = zs + 0.6f, ax = sx + 0.3f, archH = Mathf.Min(H - 1.2f, sh + 7.5f);
                foreach (var s in new[] { -1f, 1f })
                {
                    Box(upper, 2f, new Vector3(s * ax, 0, zp), new Vector3(s * hw, H, zp + 0.6f));
                    Box(gilt, 1f, new Vector3(s * ax, 0, zp - 0.05f), new Vector3(s * (ax + 0.35f), archH, zp + 0.05f));   // pilasters
                    Box(gilt, 1f, new Vector3(s * (ax - 0.05f), 0, zp), new Vector3(s * ax, archH, zp + 0.6f));
                }
                c.BoxMM(upper, 2f, new Vector3(-ax, archH, zp), new Vector3(ax, H, zp + 0.6f));
                c.BoxMM(gilt, 1f, new Vector3(-ax - 0.35f, archH - 0.05f, zp - 0.06f), new Vector3(ax + 0.35f, archH + 0.45f, zp + 0.05f));
                c.BoxMM(gilt, 1f, new Vector3(-ax, archH - 0.05f, zp), new Vector3(ax, archH, zp + 0.6f));
                // a pelmet of the house curtain at the top of the opening
                c.MB(velvet, 1.2f).Surface(Matrix4x4.TRS(new Vector3(0, archH - 0.45f, zp + 0.65f), Quaternion.identity, Vector3.one),
                    new Vector2(ax * 2f, 0.9f), 120, 2, (x, y) => 0.05f * Mathf.Sin(x * 9f));
            }
            if (st.Barrier)
            {
                float zbar = zs - 1.3f;
                c.BoxMM(steel, 1f, new Vector3(-sx, 1.12f, zbar - 0.04f), new Vector3(sx, 1.2f, zbar + 0.04f));
                c.BoxMM(steel, 1f, new Vector3(-sx, 0, zbar + 0.3f), new Vector3(sx, 0.04f, zbar + 0.6f));      // the foot plate on the crowd side... and the pit side
                for (float x = -sx; x <= sx + 0.01f; x += 1f)
                {
                    c.Tube(steel, new Vector3(x, 0, zbar), new Vector3(x, 1.2f, zbar), 0.03f, 6);
                    c.Tube(steel, new Vector3(x, 1.2f, zbar), new Vector3(x, 0.02f, zbar + 0.6f), 0.025f, 6);
                }
                for (float y = 0.3f; y < 1.1f; y += 0.27f) c.BoxMM(steel, 1f, new Vector3(-sx, y, zbar - 0.015f), new Vector3(sx, y + 0.025f, zbar + 0.015f));
            }
            if (st.FlownPA)
            {
                float top = Mathf.Min(H - 0.8f, sh + 8.5f);
                foreach (var s in new[] { -1f, 1f })
                {
                    var at = new Vector3(s * (sx + 1.0f), top, zs - 0.4f);
                    c.Tube(c.BlackMetal, at, new Vector3(at.x, H, at.z), 0.02f, 4, false);
                    for (int i = 0; i < 9; i++)
                        c.Cabinet(at - Vector3.up * (0.42f * (i + 1)), new Vector3(1.1f, 0.4f, 0.62f), -s * 12f, grille, -2f - i * 1.6f);
                }
            }
            // balconies: rear tiers across the room, optional side galleries; they hold crowd too
            var balconyRows = new List<(float y, float z0, float z1, float x0, float x1)>();
            var balconyColumns = new List<Vector2>();
            if (st.BalconyY > 0f)
            {
                for (int tier = 0; tier < st.BalconyTiers; tier++)
                {
                    float by = st.BalconyY + tier * 3.4f, bz = zr + st.BalconyDepth - tier * 0.8f;
                    if (by > H - 2.6f) break;
                    c.BoxMM(ceiling, 2f, new Vector3(-hw, by - 0.35f, zr), new Vector3(hw, by, bz));                  // slab
                    c.BoxMM(st.Walls == Walls.Theatre ? lower : blackWall, 1.5f, new Vector3(-hw, by - 0.6f, bz), new Vector3(hw, by + 1.0f, bz + 0.12f));   // front
                    c.BoxMM(gilt, 1f, new Vector3(-hw, by + 1.0f, bz - 0.05f), new Vector3(hw, by + 1.06f, bz + 0.17f));
                    c.BoxMM(gilt, 1f, new Vector3(-hw, by - 0.62f, bz + 0.1f), new Vector3(hw, by - 0.55f, bz + 0.15f));
                    balconyRows.Add((by, zr + 0.6f, bz - 0.45f, -hw + 0.6f, hw - 0.6f));
                    if (st.BalconySide > 0f && tier == 0)
                        foreach (var s in new[] { -1f, 1f })
                        {
                            float g1 = zs - 1.8f;
                            Box(ceiling, 2f, new Vector3(s * hw, by - 0.35f, bz), new Vector3(s * (hw - st.BalconySide), by, g1));
                            Box(st.Walls == Walls.Theatre ? lower : blackWall, 1.5f, new Vector3(s * (hw - st.BalconySide), by - 0.6f, bz), new Vector3(s * (hw - st.BalconySide - 0.12f), by + 1.0f, g1));
                            Box(gilt, 1f, new Vector3(s * (hw - st.BalconySide + 0.05f), by + 1.0f, bz), new Vector3(s * (hw - st.BalconySide - 0.17f), by + 1.06f, g1));
                            balconyRows.Add((by, bz + 0.3f, g1 - 0.3f, s < 0 ? -hw + 0.5f : hw - st.BalconySide + 0.45f, s < 0 ? -hw + st.BalconySide - 0.45f : hw - 0.5f));
                            for (float z = bz + 2f; z < g1; z += 4f) balconyColumns.Add(new Vector2(s * (hw - st.BalconySide + 0.2f), z));
                        }
                    if (tier == 0) for (float x = -hw + 3f; x < hw - 2f; x += 4.5f) balconyColumns.Add(new Vector2(x, bz - 0.2f));
                }
                foreach (var q in balconyColumns)
                    c.MB(st.Walls == Walls.Theatre ? gilt : steel, 0f).Tube(new Vector3(q.x, 0, q.y), new Vector3(q.x, st.BalconyY - 0.35f, q.y), 0.14f, 0.12f, 14, false);
            }

            // theatres keep their architecture lit through a show: bulbs along the balcony fronts, uplit arch, wall sconces
            if (st.Walls == Walls.Theatre)
            {
                var bulb = c.Glow("bulb", new Color(3f, 2.1f, 1.2f));
                var warm = new Color(1f, 0.72f, 0.45f);
                foreach (var b in balconyRows.Where(r => r.x1 - r.x0 > hw))   // the rear tiers
                {
                    float fz = b.z1 + 0.45f + 0.13f;
                    for (float x = -hw + 0.8f; x < hw - 0.6f; x += 0.9f)
                        c.BoxCentered(bulb, new Vector3(x, b.y + 0.55f, fz), new Vector3(0.07f, 0.07f, 0.04f));
                    for (float x = -hw + 2f; x < hw - 1.5f; x += 3.5f)
                        c.BakeLight(Zone.Base, LightType.Point, new Vector3(x, b.y + 0.5f, fz + 0.4f), Vector3.zero, 1.6f, 4.5f, colour: warm);
                }
                if (st.Proscenium)
                {
                    float zp = zs + 0.6f, ax = sx + 0.3f, archH = Mathf.Min(H - 1.2f, sh + 7.5f);
                    foreach (var s in new[] { -1f, 1f })
                        c.BakeLight(Zone.Base, LightType.Spot, new Vector3(s * (ax + 0.6f), 0.4f, zp - 0.7f), new Vector3(-s * 0.15f, 1f, 0.12f).normalized, 9f, archH + 3f, 38f, warm);
                    c.BakeLight(Zone.Base, LightType.Spot, new Vector3(0, archH - 1.5f, zp - 2.5f), new Vector3(0, 0.45f, 1f).normalized, 7f, 6f, 60f, warm);
                }
                foreach (var s in new[] { -1f, 1f })
                    for (float z = zr + 3f; z < zs - 2f; z += 5f)
                    {
                        var p = new Vector3(s * (hw - 0.12f), dado + 1.4f, z);
                        c.BoxCentered(bulb, p, new Vector3(0.1f, 0.22f, 0.14f));
                        c.BakeLight(Zone.Base, LightType.Point, p + Vector3.left * s * 0.4f, Vector3.zero, 2.2f, 6f, colour: warm);
                    }
            }

            // ---------- house light ----------
            for (float z = zr + 4f; z < zs; z += 5f)
            foreach (var x in c.W > 16f ? new[] { -hw * 0.5f, 0f, hw * 0.5f } : new[] { 0f })
                c.BakeLight(Zone.Base, LightType.Point, new Vector3(x, H - 0.6f, z), Vector3.zero, 0.5f * Mathf.Max(1f, H / 6f), 9f * Mathf.Max(1f, H / 6f), colour: new Color(0.75f, 0.8f, 1f));

            // ---------- crowd markers, front first ----------
            var markers = new List<Vector3>();
            float xmin = st.BarSide < 0 ? -hw + 2.2f : -hw + 0.55f, xmax = st.BarSide > 0 ? hw - 2.2f : hw - 0.55f;
            float zmin = zr + (st.Desk ? 4.1f : 1.4f), zmax = zs - (st.Barrier ? 1.75f : 0.45f);
            // balcony seats count against the cap too; the floor opens up its spacing to fit what's left
            float balconyArea = balconyRows.Sum(b => (b.z1 - b.z0) * (b.x1 - b.x0));
            float floorArea = (xmax - xmin) * (zmax - zmin);
            float sp = Mathf.Max(st.Spacing, Mathf.Sqrt((floorArea + balconyArea) / (st.MaxPeople * 0.9f)));
            for (float z = zmax; z > zmin; z -= sp)
            for (float x = xmin; x < xmax; x += sp)
            {
                var p = new Vector3(x + R(-0.17f, 0.17f), 0, z + R(-0.17f, 0.17f));
                if (balconyColumns.Any(q => Mathf.Abs(p.x - q.x) < 0.5f && Mathf.Abs(p.z - q.y) < 0.5f)) continue;
                if (st.FlownPA && Mathf.Abs(p.x) > sx + 0.2f && p.z > zs - 1.6f) continue;
                if (st.Pillars.Any(q => Mathf.Abs(p.x - q.x) < 0.55f && Mathf.Abs(p.z - q.y) < 0.55f)) continue;
                if (st.FloorPA && Mathf.Abs(p.x) > sx + 0.2f && p.z > zs - 1.2f) continue;
                if (!st.FloorPA && Mathf.Abs(Mathf.Abs(p.x) - (sx - 0.35f)) < 0.55f && p.z > zs - 1.0f) continue;
                if (p.x * doorSide > hw - 0.6f && p.z > zs - 2.6f) continue;
                if (st.BarSide != 0 && p.x * st.BarSide > hw - 2.2f && p.z < b1 + 0.3f) continue;
                markers.Add(p);
            }
            foreach (var b in balconyRows)
                for (float z = b.z1; z > b.z0; z -= sp)
                for (float x = b.x0; x < b.x1; x += sp)
                    markers.Add(new Vector3(x + R(-0.12f, 0.12f), b.y, z + R(-0.1f, 0.1f)));
            // front first: the floor from the stage back, then the balconies (which fill last)
            markers = markers.OrderBy(p => p.y > 0.5f ? 1 : 0).ThenByDescending(p => p.z).ToList();
            var groupT = new[] { "CareerCrowd_25", "CareerCrowd_50", "CareerCrowd_75", "CareerCrowd_100" }.Select(n => BCC.Child(c.Crowd, n)).ToArray();
            for (int i = 0; i < markers.Count; i++)
            {
                var g = groupT[Mathf.Min(3, i * 4 / markers.Count)];
                var m = BCC.Child(g, "CP");
                m.position = markers[i];
                var look = new Vector3(0, 0, zs + 2.5f) - markers[i];
                m.rotation = Quaternion.Euler(0, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg + R(-18f, 18f), 0);
            }
            Debug.Log($"[BCC] {st.Id}: {markers.Count} crowd markers");

            // ---------- camera targets ----------
            c.Target("Ground", new Vector3(0, 1.0f, Mathf.Max(zs - 7.5f, (zs + zr) * 0.5f)));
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
                Name = st.Name, Description = st.Description, CapMin = st.CapMin, CapMax = st.CapMax, Scenes = st.Scenes,
                Tiers = st.Tiers, Places = st.Places,
            };
            return (c, meta);
        }

        private static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
    }
}
