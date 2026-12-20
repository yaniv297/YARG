using System.Collections.Generic;
using UnityEngine;

namespace BandCareerVenues
{
    /// <summary>One venue the generator makes: its size, kind of music and everything that sets its look.</summary>
    public sealed class VenueSpec
    {
        public string Id, Name, Description, Sign;
        public int CapMin, CapMax;
        public string[] Scenes;      // Band Career scenes it suits: indie, rock, pop, punk, metal, folk, prog
        public string Kind;          // room type: pub, basement, cellar, club, ballroom, theatre, academy, hall, festival, arch
        public int Seed = 1;

        // Room (metres). Stage sits at the +Z end, the audience towards -Z.
        public float W = 10, D = 14, H = 3.2f;
        public float StageW = 5, StageD = 3, StageH = 0.4f;
        public bool Riser;
        public bool Vault;           // barrel-vaulted brick ceiling (railway arch)

        // Surfaces: Poly Haven texture ids and tints
        public string Floor = "wood_floor_worn", Wall = "red_brick_03", WallLower, Ceiling = "black_painted_planks";
        public Color FloorTint = Color.white, WallTint = Color.white, WallLowerTint = Color.white, CeilingTint = new Color(0.35f, 0.35f, 0.35f);
        public float WallLowerHeight = 1.1f;
        public string StageFloor = "black_painted_planks";
        public string StageFront = "black_painted_planks";
        public Color StageFrontTint = new Color(0.4f, 0.4f, 0.4f);
        public string Backdrop = "curtain";   // curtain, brick, screen, none
        public Color BackdropTint = new Color(0.08f, 0.08f, 0.09f);
        public float FloorSmooth = 0.25f;

        // Crowd
        public string CrowdGenre = "rock";
        public int Mood = 1;          // 0 calm, 1 normal, 2 wild
        public float Spacing = 0.7f;  // metres between people at a full house
        public int MaxCrowd = 400;
        public bool Seated;           // theatre rows
        public int Tables;            // cabaret tables with chairs
        public bool Phones;
        public float CrowdDepthFraction = 1f; // how much of the floor the crowd fills

        // Dressing
        public bool Bar = true, BarLeft;
        public bool Balcony, Screens, ScreenBackdrop, Truss, Barrier, Foh, Proscenium, Beams, Festoon, Chandeliers,
            Pipes, Fluoro, Neon, DiscoBall, Pictures, Dartboard, Pillars, LineArray, MovingHeads, Posters, Candles,
            CageLights, Haze, Curtains, Banner;
        public string NeonText = "LIVE";
        public Color NeonColour = new Color(4f, 0.6f, 2.2f);

        // Band
        public int Drums = BCV_Art.Thing.Black;
        public int GuitarColour = BCV_Art.Thing.Sunburst, BassColour = BCV_Art.Thing.Black, KeysColour = BCV_Art.Thing.Red;
        public bool Acoustic;
        public int AmpStyle = 1;     // 0 tweed combo, 1 half stack, 2 full stacks
        public float Headbang = 1f;  // band movement size
        public string BandGenre = "rock";

        // Light (VenueLight colours before the chart takes over) and the chart's palettes
        public Color Key = new Color(1f, 0.82f, 0.6f), BackA = new Color(1f, 0.25f, 0.1f), BackB = new Color(0.2f, 0.3f, 1f),
            Side = new Color(1f, 0.5f, 0.15f), House = new Color(1f, 0.7f, 0.45f);
        public float LightScale = 1f;
        public Color[] Warm, Cool, Dissonant, Harmonious;
        public Color Silhouette = new Color(0.9f, 0.2f, 0.1f);

        // Post-processing
        public float Bloom = 0.8f, Exposure = 0f, Contrast = 12f, Saturation = 5f, Vignette = 0.3f;
        public Color Filter = Color.white;
    }

    /// <summary>The venues. Sizes follow Band Career's tiers (tuning.json: 150, 400, 1000, 2500, 5000).</summary>
    public static class BCV_Specs
    {
        private static Color C(float r, float g, float b) => new Color(r, g, b);

        private static readonly Color[] WarmPub = { C(1f, 0.55f, 0.2f), C(1f, 0.35f, 0.1f), C(1f, 0.8f, 0.45f) };
        private static readonly Color[] CoolPub = { C(0.3f, 0.45f, 1f), C(0.5f, 0.3f, 0.9f), C(0.2f, 0.7f, 0.8f) };
        private static readonly Color[] HarshRed = { C(1f, 0.05f, 0.02f), C(1f, 0.3f, 0.05f), C(1f, 1f, 1f) };
        private static readonly Color[] ToxicCool = { C(0.1f, 1f, 0.2f), C(0.1f, 0.2f, 1f), C(0.6f, 0.1f, 1f) };
        private static readonly Color[] PopWarm = { C(1f, 0.2f, 0.6f), C(1f, 0.5f, 0.1f), C(1f, 0.85f, 0.2f) };
        private static readonly Color[] PopCool = { C(0.2f, 0.9f, 1f), C(0.5f, 0.2f, 1f), C(0.2f, 0.4f, 1f) };
        private static readonly Color[] Jazz = { C(1f, 0.6f, 0.25f), C(0.85f, 0.25f, 0.2f), C(1f, 0.75f, 0.5f) };
        private static readonly Color[] JazzCool = { C(0.25f, 0.35f, 0.9f), C(0.45f, 0.25f, 0.7f), C(0.2f, 0.55f, 0.7f) };
        private static readonly Color[] Disso = { C(0.1f, 1f, 0.3f), C(1f, 0.1f, 0.7f), C(1f, 0.9f, 0.1f), C(0.2f, 0.2f, 1f) };
        private static readonly Color[] Harmon = { C(1f, 0.8f, 0.3f), C(1f, 0.45f, 0.15f), C(1f, 0.95f, 0.85f) };
        private static readonly Color[] ProgCool = { C(0.45f, 0.15f, 1f), C(0.1f, 0.6f, 1f), C(0.1f, 1f, 0.7f) };

        public static List<VenueSpec> All()
        {
            var list = new List<VenueSpec>
            {
                // ---------- T1: 60 to 150 ----------
                new VenueSpec
                {
                    Id = "bc_folk_room", Name = "Folk club upstairs", Sign = "FOLK CLUB", Seed = 11,
                    Description = "A pub's upstairs function room: chairs in rows, wooden floor, fairy lights and a low riser.",
                    CapMin = 50, CapMax = 130, Scenes = new[] { "folk", "prog", "indie" }, Kind = "pub",
                    W = 9, D = 12, H = 3.0f, StageW = 4.2f, StageD = 2.6f, StageH = 0.25f,
                    Floor = "old_wood_floor", Wall = "beige_wall_001", WallTint = C(0.95f, 0.86f, 0.72f),
                    WallLower = "wood_plank_wall", WallLowerTint = C(0.75f, 0.55f, 0.38f), Ceiling = "plastered_wall_02",
                    CeilingTint = C(0.8f, 0.75f, 0.68f), StageFloor = "worn_planks", StageFront = "wood_plank_wall",
                    StageFrontTint = C(0.6f, 0.42f, 0.3f), Backdrop = "curtain", BackdropTint = C(0.35f, 0.05f, 0.06f),
                    CrowdGenre = "folk", Mood = 0, Spacing = 0.75f, MaxCrowd = 80, Tables = 0, Seated = true,
                    Bar = false, Festoon = true, Pictures = true, Candles = false,
                    Drums = BCV_Art.Thing.WoodLight, GuitarColour = BCV_Art.Thing.WoodLight, BassColour = BCV_Art.Thing.WoodDark,
                    KeysColour = BCV_Art.Thing.WoodDark, Acoustic = true, AmpStyle = 0, Headbang = 0.4f, BandGenre = "folk",
                    Key = C(1f, 0.8f, 0.55f), BackA = C(1f, 0.6f, 0.25f), BackB = C(0.9f, 0.45f, 0.2f), Side = C(1f, 0.7f, 0.4f),
                    House = C(1f, 0.72f, 0.45f), Warm = WarmPub, Cool = JazzCool, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 0.9f, Exposure = 0.2f, Saturation = 0f, Contrast = 8f, Vignette = 0.32f, Filter = C(1f, 0.95f, 0.88f),
                },
                new VenueSpec
                {
                    Id = "bc_rock_pub", Name = "Rock pub back room", Sign = "LIVE MUSIC", Seed = 12,
                    Description = "The back room of a rock pub: red brick, a bar down one side, a small stage with a few par cans.",
                    CapMin = 60, CapMax = 180, Scenes = new[] { "rock", "punk", "indie", "metal" }, Kind = "pub",
                    W = 10, D = 15, H = 3.3f, StageW = 5.2f, StageD = 3.2f, StageH = 0.45f,
                    Floor = "wood_floor_worn", FloorTint = C(0.7f, 0.6f, 0.52f), Wall = "red_brick_03", WallTint = C(0.85f, 0.78f, 0.75f),
                    WallLower = "wood_plank_wall", WallLowerTint = C(0.35f, 0.22f, 0.15f), Ceiling = "black_painted_planks",
                    Backdrop = "curtain", CrowdGenre = "rock", Mood = 1, Spacing = 0.68f, MaxCrowd = 110,
                    Bar = true, Dartboard = true, Pictures = true, Posters = true, Truss = true, Banner = true,
                    AmpStyle = 1, GuitarColour = BCV_Art.Thing.Red, Headbang = 1f, BandGenre = "rock",
                    Key = C(1f, 0.78f, 0.55f), BackA = C(1f, 0.2f, 0.05f), BackB = C(1f, 0.55f, 0.1f), Side = C(0.9f, 0.3f, 0.1f),
                    House = C(1f, 0.65f, 0.35f), Warm = WarmPub, Cool = CoolPub, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1f, Exposure = 0.1f, Contrast = 14f, Saturation = 8f, Vignette = 0.35f,
                },
                new VenueSpec
                {
                    Id = "bc_punk_basement", Name = "Punk basement", Sign = "NO FUTURE", Seed = 13,
                    Description = "A concrete basement with pipes overhead, strip lights and a stage barely off the floor.",
                    CapMin = 50, CapMax = 200, Scenes = new[] { "punk", "metal", "rock" }, Kind = "basement",
                    W = 9, D = 13, H = 2.8f, StageW = 5f, StageD = 3f, StageH = 0.15f,
                    Floor = "dirty_concrete", FloorTint = C(0.55f, 0.55f, 0.55f), Wall = "concrete_wall_008", WallTint = C(0.65f, 0.65f, 0.68f),
                    Ceiling = "concrete_wall_008", CeilingTint = C(0.3f, 0.3f, 0.3f), StageFloor = "metal_plate", StageFront = "painted_brick",
                    StageFrontTint = C(0.2f, 0.2f, 0.2f), Backdrop = "brick", BackdropTint = C(0.25f, 0.25f, 0.25f),
                    CrowdGenre = "punk", Mood = 2, Spacing = 0.56f, MaxCrowd = 150, Bar = false,
                    Pipes = true, Fluoro = true, Posters = true, Banner = true, Drums = BCV_Art.Thing.Red, GuitarColour = BCV_Art.Thing.White,
                    BassColour = BCV_Art.Thing.Black, AmpStyle = 1, Headbang = 1.6f, BandGenre = "punk",
                    Key = C(1f, 0.95f, 0.9f), BackA = C(1f, 0.05f, 0.05f), BackB = C(1f, 1f, 1f), Side = C(1f, 0.1f, 0.1f),
                    House = C(0.85f, 0.95f, 1f), Warm = HarshRed, Cool = ToxicCool, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 0.7f, Exposure = 0f, Contrast = 25f, Saturation = -10f, Vignette = 0.4f, Filter = C(0.95f, 1f, 0.95f),
                },
                new VenueSpec
                {
                    Id = "bc_cellar_club", Name = "Cellar club, seated", Sign = "THE CELLAR", Seed = 14,
                    Description = "A brick cellar with small tables and candles, a red curtain and a low stage: for listening rooms.",
                    CapMin = 50, CapMax = 160, Scenes = new[] { "prog", "folk", "indie", "pop" }, Kind = "cellar",
                    W = 10, D = 13, H = 3.0f, StageW = 4.8f, StageD = 2.8f, StageH = 0.3f, Vault = true,
                    Floor = "dark_wooden_planks", Wall = "red_brick_03", WallTint = C(0.6f, 0.5f, 0.45f), Ceiling = "red_brick_03",
                    CeilingTint = C(0.45f, 0.38f, 0.35f), Backdrop = "curtain", BackdropTint = C(0.45f, 0.03f, 0.05f), Curtains = true,
                    CrowdGenre = "jazz", Mood = 0, Spacing = 0.8f, MaxCrowd = 70, Tables = 14, Candles = true,
                    Bar = true, BarLeft = true, Pictures = true, Drums = BCV_Art.Thing.WoodDark, GuitarColour = BCV_Art.Thing.Sunburst,
                    BassColour = BCV_Art.Thing.WoodDark, KeysColour = BCV_Art.Thing.Black, AmpStyle = 0, Headbang = 0.35f, BandGenre = "folk",
                    Key = C(1f, 0.72f, 0.45f), BackA = C(0.3f, 0.35f, 1f), BackB = C(0.9f, 0.3f, 0.2f), Side = C(1f, 0.55f, 0.25f),
                    House = C(1f, 0.6f, 0.3f), Warm = Jazz, Cool = JazzCool, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1.1f, Exposure = 0f, Contrast = 15f, Saturation = 5f, Vignette = 0.42f, Filter = C(1f, 0.92f, 0.85f),
                },
                new VenueSpec
                {
                    Id = "bc_indie_bar", Name = "Indie bar back room", Sign = "LIVE", Seed = 15,
                    Description = "A dark painted back room with a neon sign, fairy lights and a mirror ball over a small stage.",
                    CapMin = 80, CapMax = 220, Scenes = new[] { "indie", "pop", "rock" }, Kind = "pub",
                    W = 10, D = 14, H = 3.4f, StageW = 5.5f, StageD = 3.2f, StageH = 0.5f,
                    Floor = "dark_wooden_planks", Wall = "painted_brick", WallTint = C(0.12f, 0.2f, 0.26f), Ceiling = "black_painted_planks",
                    Backdrop = "brick", BackdropTint = C(0.1f, 0.16f, 0.22f), CrowdGenre = "indie", Mood = 1, Spacing = 0.66f, MaxCrowd = 120,
                    Bar = true, Neon = true, NeonText = "LIVE", NeonColour = new Color(5f, 0.5f, 2.6f), Festoon = true, DiscoBall = true,
                    Phones = true, Posters = true, Drums = BCV_Art.Thing.White, GuitarColour = BCV_Art.Thing.Blue, BassColour = BCV_Art.Thing.Sunburst,
                    KeysColour = BCV_Art.Thing.Red, AmpStyle = 0, Headbang = 0.8f, BandGenre = "indie",
                    Key = C(1f, 0.85f, 0.75f), BackA = C(1f, 0.2f, 0.7f), BackB = C(0.2f, 0.85f, 0.9f), Side = C(0.6f, 0.2f, 1f),
                    House = C(1f, 0.5f, 0.6f), Warm = PopWarm, Cool = PopCool, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1.2f, Exposure = 0.1f, Contrast = 12f, Saturation = 12f, Vignette = 0.35f,
                },
                new VenueSpec
                {
                    Id = "bc_railway_arch", Name = "Railway arch", Sign = "UNDER THE ARCHES", Seed = 16,
                    Description = "A brick railway arch turned into a club: curved ceiling, cage lights, a bar at the back.",
                    CapMin = 120, CapMax = 300, Scenes = new[] { "indie", "punk", "rock", "pop" }, Kind = "arch",
                    W = 11, D = 22, H = 5.2f, StageW = 6.5f, StageD = 3.6f, StageH = 0.6f, Vault = true,
                    Floor = "concrete_floor_worn_001", FloorTint = C(0.5f, 0.48f, 0.45f), Wall = "brick_wall_02", WallTint = C(0.7f, 0.62f, 0.58f),
                    Ceiling = "brick_wall_02", CeilingTint = C(0.5f, 0.45f, 0.42f), Backdrop = "brick", BackdropTint = C(0.4f, 0.35f, 0.33f),
                    CrowdGenre = "indie", Mood = 1, Spacing = 0.62f, MaxCrowd = 210, Bar = true, CageLights = true, Truss = true,
                    Festoon = true, Phones = true, Banner = true, Drums = BCV_Art.Thing.Blue, GuitarColour = BCV_Art.Thing.Cream,
                    AmpStyle = 1, Headbang = 1f, BandGenre = "indie",
                    Key = C(1f, 0.8f, 0.6f), BackA = C(1f, 0.4f, 0.1f), BackB = C(0.3f, 0.5f, 1f), Side = C(1f, 0.6f, 0.2f),
                    House = C(1f, 0.7f, 0.4f), Warm = WarmPub, Cool = CoolPub, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1f, Exposure = 0.1f, Contrast = 14f, Saturation = 6f, Vignette = 0.38f,
                },

                // ---------- T2: 150 to 400 ----------
                new VenueSpec
                {
                    Id = "bc_rock_club_small", Name = "Small rock club", Sign = "ROCK CLUB", Seed = 21,
                    Description = "A sweaty small rock club: black walls, flyers, a proper stage with a lighting truss and PA stacks.",
                    CapMin = 150, CapMax = 350, Scenes = new[] { "rock", "punk", "metal", "indie" }, Kind = "club",
                    W = 13, D = 19, H = 4.6f, StageW = 7.5f, StageD = 4.5f, StageH = 0.8f, Riser = true,
                    Floor = "concrete_floor_worn_001", FloorTint = C(0.4f, 0.4f, 0.4f), Wall = "painted_brick", WallTint = C(0.1f, 0.1f, 0.11f),
                    Ceiling = "black_painted_planks", CeilingTint = C(0.2f, 0.2f, 0.2f), Backdrop = "curtain",
                    CrowdGenre = "rock", Mood = 2, Spacing = 0.6f, MaxCrowd = 260, Bar = true, Truss = true, Posters = true, Banner = true,
                    Haze = true, Beams = true, Drums = BCV_Art.Thing.Black, GuitarColour = BCV_Art.Thing.Sunburst, BassColour = BCV_Art.Thing.Red,
                    AmpStyle = 2, Headbang = 1.3f, BandGenre = "rock",
                    Key = C(1f, 0.85f, 0.7f), BackA = C(1f, 0.15f, 0.05f), BackB = C(1f, 0.6f, 0.1f), Side = C(0.3f, 0.3f, 1f),
                    House = C(0.9f, 0.5f, 0.3f), Warm = WarmPub, Cool = CoolPub, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1f, Contrast = 18f, Saturation = 10f, Vignette = 0.35f,
                },
                new VenueSpec
                {
                    Id = "bc_black_box", Name = "Black box club", Sign = "TONIGHT", Seed = 22,
                    Description = "A black box music club with a bar at the back, two trusses of lights and a low ceiling of ducts.",
                    CapMin = 200, CapMax = 450, Scenes = new[] { "indie", "pop", "rock", "prog" }, Kind = "club",
                    W = 15, D = 21, H = 5.2f, StageW = 8.5f, StageD = 5f, StageH = 0.9f, Riser = true,
                    Floor = "rubber_tiles", FloorTint = C(0.35f, 0.35f, 0.38f), Wall = "black_painted_planks", WallTint = C(0.35f, 0.35f, 0.38f),
                    Ceiling = "black_painted_planks", CeilingTint = C(0.15f, 0.15f, 0.15f), Backdrop = "curtain",
                    CrowdGenre = "indie", Mood = 1, Spacing = 0.6f, MaxCrowd = 330, Bar = true, Truss = true, Pipes = true, Beams = true, Haze = true,
                    Phones = true, Foh = true, Drums = BCV_Art.Thing.White, GuitarColour = BCV_Art.Thing.Black, BassColour = BCV_Art.Thing.Sunburst,
                    KeysColour = BCV_Art.Thing.Red, AmpStyle = 1, Headbang = 0.9f, BandGenre = "indie",
                    Key = C(0.95f, 0.9f, 1f), BackA = C(0.6f, 0.2f, 1f), BackB = C(0.1f, 0.6f, 1f), Side = C(1f, 0.3f, 0.6f),
                    House = C(0.6f, 0.5f, 1f), Warm = PopWarm, Cool = ProgCool, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1.1f, Contrast = 16f, Saturation = 12f, Vignette = 0.32f,
                },
                new VenueSpec
                {
                    Id = "bc_metal_club", Name = "Metal club", Sign = "HEAVY NIGHT", Seed = 23,
                    Description = "Dark brick, a wall of amp stacks, a crowd barrier, cage lights and red haze.",
                    CapMin = 200, CapMax = 500, Scenes = new[] { "metal", "punk", "rock" }, Kind = "club",
                    W = 15, D = 21, H = 5.6f, StageW = 9f, StageD = 5f, StageH = 1.0f, Riser = true,
                    Floor = "dirty_concrete", FloorTint = C(0.35f, 0.33f, 0.32f), Wall = "dark_brick_wall", WallTint = C(0.5f, 0.45f, 0.45f),
                    Ceiling = "concrete_wall_008", CeilingTint = C(0.15f, 0.15f, 0.15f), Backdrop = "brick", BackdropTint = C(0.2f, 0.18f, 0.18f),
                    CrowdGenre = "metal", Mood = 2, Spacing = 0.55f, MaxCrowd = 380, Bar = true, BarLeft = true, Truss = true, Barrier = true,
                    CageLights = true, Haze = true, Beams = true, Banner = true, Drums = BCV_Art.Thing.Black, GuitarColour = BCV_Art.Thing.Black,
                    BassColour = BCV_Art.Thing.White, KeysColour = BCV_Art.Thing.Black, AmpStyle = 2, Headbang = 2.2f, BandGenre = "metal",
                    Key = C(1f, 0.9f, 0.85f), BackA = C(1f, 0.02f, 0.02f), BackB = C(1f, 0.2f, 0.02f), Side = C(0.15f, 1f, 0.2f),
                    House = C(0.8f, 0.15f, 0.1f), Warm = HarshRed, Cool = ToxicCool, Dissonant = Disso, Harmonious = Harmon,
                    Silhouette = C(1f, 0f, 0f), Bloom = 1.1f, Contrast = 22f, Saturation = 0f, Vignette = 0.42f,
                },
                new VenueSpec
                {
                    Id = "bc_pop_club", Name = "Pop club with LED wall", Sign = "", Seed = 24,
                    Description = "A shiny club stage with an LED wall that shows the song's art, light strips and moving heads.",
                    CapMin = 250, CapMax = 700, Scenes = new[] { "pop", "indie" }, Kind = "club",
                    W = 16, D = 21, H = 6f, StageW = 10f, StageD = 5.5f, StageH = 1.0f, Riser = true,
                    Floor = "concrete_floor_worn_001", FloorTint = C(0.22f, 0.2f, 0.26f), FloorSmooth = 0.75f, Wall = "black_painted_planks",
                    WallTint = C(0.25f, 0.2f, 0.3f), Ceiling = "black_painted_planks", CeilingTint = C(0.12f, 0.12f, 0.15f),
                    Backdrop = "screen", ScreenBackdrop = true, CrowdGenre = "pop", Mood = 1, Spacing = 0.58f, MaxCrowd = 420,
                    Bar = true, Truss = true, MovingHeads = true, Neon = true, NeonText = "", Phones = true, Beams = true, Haze = true, Foh = true,
                    Drums = BCV_Art.Thing.White, GuitarColour = BCV_Art.Thing.White, BassColour = BCV_Art.Thing.Blue, KeysColour = BCV_Art.Thing.White,
                    AmpStyle = 0, Headbang = 0.7f, BandGenre = "pop",
                    Key = C(1f, 0.9f, 0.95f), BackA = C(1f, 0.1f, 0.6f), BackB = C(0.2f, 0.8f, 1f), Side = C(0.6f, 0.2f, 1f),
                    House = C(0.8f, 0.3f, 1f), Warm = PopWarm, Cool = PopCool, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1.3f, Contrast = 14f, Saturation = 18f, Vignette = 0.3f,
                },

                // ---------- T3: 400 to 1000 ----------
                new VenueSpec
                {
                    Id = "bc_ballroom", Name = "Old ballroom", Sign = "BALLROOM", Seed = 31,
                    Description = "A Victorian ballroom: chandeliers, cream plaster, a balcony round the back and a proscenium stage.",
                    CapMin = 400, CapMax = 1100, Scenes = new[] { "indie", "folk", "prog", "rock", "pop" }, Kind = "ballroom",
                    W = 20, D = 28, H = 9f, StageW = 11f, StageD = 6.5f, StageH = 1.2f, Riser = true,
                    Floor = "wood_floor", FloorTint = C(0.75f, 0.62f, 0.5f), FloorSmooth = 0.45f, Wall = "patterned_plaster_wall",
                    WallTint = C(0.85f, 0.75f, 0.6f), WallLower = "wood_plank_wall", WallLowerTint = C(0.45f, 0.28f, 0.18f), WallLowerHeight = 1.3f,
                    Ceiling = "plastered_wall_02", CeilingTint = C(0.75f, 0.68f, 0.55f), Backdrop = "curtain", BackdropTint = C(0.06f, 0.06f, 0.07f),
                    CrowdGenre = "indie", Mood = 1, Spacing = 0.6f, MaxCrowd = 650, Bar = true, BarLeft = true, Balcony = true, Proscenium = true,
                    Chandeliers = true, Curtains = true, Truss = true, Foh = true, Barrier = true, Haze = true, Beams = true, Phones = true,
                    Drums = BCV_Art.Thing.Sunburst, GuitarColour = BCV_Art.Thing.Cream, BassColour = BCV_Art.Thing.Black, KeysColour = BCV_Art.Thing.Red,
                    AmpStyle = 0, Headbang = 0.9f, BandGenre = "indie",
                    Key = C(1f, 0.85f, 0.65f), BackA = C(1f, 0.55f, 0.15f), BackB = C(0.35f, 0.4f, 1f), Side = C(1f, 0.4f, 0.2f),
                    House = C(1f, 0.75f, 0.45f), Warm = WarmPub, Cool = CoolPub, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1f, Exposure = 0.1f, Contrast = 12f, Saturation = 5f, Vignette = 0.3f,
                },
                new VenueSpec
                {
                    Id = "bc_rock_club", Name = "Rock club, mid size", Sign = "", Seed = 32,
                    Description = "A big rock club: brick walls, PA stacks, a full lighting rig and a crowd barrier.",
                    CapMin = 400, CapMax = 1000, Scenes = new[] { "rock", "metal", "punk", "indie" }, Kind = "club",
                    W = 18, D = 26, H = 7.5f, StageW = 11f, StageD = 6.5f, StageH = 1.3f, Riser = true,
                    Floor = "concrete_floor_worn_001", FloorTint = C(0.4f, 0.4f, 0.4f), Wall = "brick_wall_02", WallTint = C(0.45f, 0.4f, 0.38f),
                    Ceiling = "black_painted_planks", CeilingTint = C(0.12f, 0.12f, 0.12f), Backdrop = "curtain",
                    CrowdGenre = "rock", Mood = 2, Spacing = 0.56f, MaxCrowd = 720, Bar = true, Truss = true, Barrier = true, Foh = true,
                    Haze = true, Beams = true, Banner = true, MovingHeads = true, Drums = BCV_Art.Thing.Red, GuitarColour = BCV_Art.Thing.Black,
                    BassColour = BCV_Art.Thing.Sunburst, AmpStyle = 2, Headbang = 1.5f, BandGenre = "rock",
                    Key = C(1f, 0.88f, 0.75f), BackA = C(1f, 0.25f, 0.05f), BackB = C(1f, 0.75f, 0.3f), Side = C(0.2f, 0.4f, 1f),
                    House = C(0.9f, 0.4f, 0.2f), Warm = WarmPub, Cool = CoolPub, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1.05f, Contrast = 18f, Saturation = 10f, Vignette = 0.32f,
                },

                // ---------- T4: 1000 to 2500 ----------
                new VenueSpec
                {
                    Id = "bc_academy", Name = "Academy", Sign = "", Seed = 41,
                    Description = "A converted old cinema: an ornate proscenium, a balcony, side screens, line arrays and a big rig.",
                    CapMin = 1000, CapMax = 2600, Scenes = new[] { "rock", "indie", "pop", "metal", "punk" }, Kind = "academy",
                    W = 28, D = 34, H = 13f, StageW = 14f, StageD = 8.5f, StageH = 1.5f, Riser = true,
                    Floor = "concrete_floor_worn_001", FloorTint = C(0.35f, 0.33f, 0.32f), Wall = "patterned_plaster_wall",
                    WallTint = C(0.45f, 0.3f, 0.3f), WallLower = "velour_velvet", WallLowerTint = C(0.3f, 0.05f, 0.07f), WallLowerHeight = 2.2f,
                    Ceiling = "patterned_plaster_wall", CeilingTint = C(0.3f, 0.22f, 0.2f), Backdrop = "curtain",
                    CrowdGenre = "rock", Mood = 1, Spacing = 0.56f, MaxCrowd = 1500, Bar = true, Balcony = true, Proscenium = true, Screens = true,
                    LineArray = true, Truss = true, Barrier = true, Foh = true, Haze = true, Beams = true, MovingHeads = true, Phones = true,
                    Drums = BCV_Art.Thing.Black, GuitarColour = BCV_Art.Thing.Sunburst, BassColour = BCV_Art.Thing.Black, KeysColour = BCV_Art.Thing.Red,
                    AmpStyle = 2, Headbang = 1.2f, BandGenre = "rock",
                    Key = C(1f, 0.9f, 0.8f), BackA = C(1f, 0.3f, 0.1f), BackB = C(0.3f, 0.4f, 1f), Side = C(1f, 0.6f, 0.2f),
                    House = C(1f, 0.5f, 0.3f), Warm = WarmPub, Cool = CoolPub, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1f, Contrast = 15f, Saturation = 8f, Vignette = 0.28f,
                },
                new VenueSpec
                {
                    Id = "bc_theatre", Name = "Seated theatre", Sign = "", Seed = 42,
                    Description = "A seated theatre: red velvet rows rising to a circle, gold proscenium and drapes.",
                    CapMin = 800, CapMax = 2200, Scenes = new[] { "folk", "prog", "pop", "indie" }, Kind = "theatre",
                    W = 24, D = 30, H = 14f, StageW = 13f, StageD = 8f, StageH = 1.1f, Riser = true,
                    Floor = "dirty_carpet", FloorTint = C(0.6f, 0.15f, 0.15f), Wall = "patterned_plaster_wall", WallTint = C(0.6f, 0.4f, 0.35f),
                    WallLower = "velour_velvet", WallLowerTint = C(0.35f, 0.04f, 0.06f), WallLowerHeight = 2.4f,
                    Ceiling = "patterned_plaster_wall", CeilingTint = C(0.55f, 0.45f, 0.35f), Backdrop = "curtain", BackdropTint = C(0.04f, 0.04f, 0.05f),
                    CrowdGenre = "prog", Mood = 0, Spacing = 0.55f, MaxCrowd = 1100, Seated = true, Bar = false, Balcony = true,
                    Proscenium = true, Curtains = true, Chandeliers = true, Truss = true, Foh = false, Haze = true, Beams = true,
                    Drums = BCV_Art.Thing.WoodDark, GuitarColour = BCV_Art.Thing.Sunburst, BassColour = BCV_Art.Thing.WoodDark,
                    KeysColour = BCV_Art.Thing.Black, AmpStyle = 0, Headbang = 0.5f, BandGenre = "prog", Acoustic = false,
                    Key = C(1f, 0.85f, 0.65f), BackA = C(0.4f, 0.2f, 1f), BackB = C(0.1f, 0.7f, 0.9f), Side = C(1f, 0.6f, 0.3f),
                    House = C(1f, 0.7f, 0.4f), Warm = Jazz, Cool = ProgCool, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1f, Exposure = 0.1f, Contrast = 12f, Saturation = 6f, Vignette = 0.3f,
                },

                // ---------- T5: 2500 to 5000 ----------
                new VenueSpec
                {
                    Id = "bc_big_hall", Name = "Big hall", Sign = "", Seed = 51,
                    Description = "A huge hall: a big stage with screens and line arrays, a full rig and thousands on the floor.",
                    CapMin = 2500, CapMax = 6000, Scenes = new[] { "rock", "indie", "pop", "prog", "metal" }, Kind = "hall",
                    W = 44, D = 56, H = 18f, StageW = 20f, StageD = 11f, StageH = 1.8f, Riser = true,
                    Floor = "concrete_floor_worn_001", FloorTint = C(0.3f, 0.3f, 0.3f), Wall = "concrete_wall_008", WallTint = C(0.25f, 0.25f, 0.28f),
                    Ceiling = "metal_plate", CeilingTint = C(0.1f, 0.1f, 0.11f), Backdrop = "screen", ScreenBackdrop = true,
                    CrowdGenre = "rock", Mood = 1, Spacing = 0.6f, MaxCrowd = 2600, CrowdDepthFraction = 0.85f, Bar = false, Balcony = true,
                    Screens = true, LineArray = true, Truss = true, Barrier = true, Foh = true, Haze = true, Beams = true, MovingHeads = true,
                    Phones = true, Drums = BCV_Art.Thing.Black, GuitarColour = BCV_Art.Thing.White, BassColour = BCV_Art.Thing.Sunburst,
                    KeysColour = BCV_Art.Thing.Black, AmpStyle = 2, Headbang = 1.2f, BandGenre = "rock", LightScale = 1.6f,
                    Key = C(1f, 0.92f, 0.85f), BackA = C(1f, 0.35f, 0.1f), BackB = C(0.25f, 0.4f, 1f), Side = C(0.8f, 0.2f, 1f),
                    House = C(0.5f, 0.4f, 0.8f), Warm = WarmPub, Cool = PopCool, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1.1f, Contrast = 16f, Saturation = 10f, Vignette = 0.25f,
                },

                // ---------- festival ----------
                new VenueSpec
                {
                    Id = "bc_festival", Name = "Festival field", Sign = "", Seed = 61,
                    Description = "A festival main stage at night: a roofed stage with screens, a field full of people, flags and tents.",
                    CapMin = 2000, CapMax = 100000, Scenes = new[] { "rock", "indie", "pop", "punk", "metal", "folk", "prog" }, Kind = "festival",
                    W = 90, D = 90, H = 30f, StageW = 22f, StageD = 12f, StageH = 2.0f, Riser = true,
                    Floor = "sparse_grass", FloorTint = C(0.45f, 0.5f, 0.4f), Backdrop = "screen", ScreenBackdrop = true,
                    CrowdGenre = "indie", Mood = 1, Spacing = 0.62f, MaxCrowd = 3000, Bar = false, Screens = true, LineArray = true, Truss = true,
                    Barrier = true, Foh = true, Haze = true, Beams = true, MovingHeads = true, Phones = true, Festoon = true,
                    Drums = BCV_Art.Thing.Blue, GuitarColour = BCV_Art.Thing.Sunburst, BassColour = BCV_Art.Thing.Black, KeysColour = BCV_Art.Thing.Red,
                    AmpStyle = 2, Headbang = 1.2f, BandGenre = "rock", LightScale = 1.8f,
                    Key = C(1f, 0.92f, 0.85f), BackA = C(1f, 0.4f, 0.1f), BackB = C(0.2f, 0.5f, 1f), Side = C(1f, 0.2f, 0.6f),
                    House = C(0.4f, 0.45f, 0.8f), Warm = WarmPub, Cool = PopCool, Dissonant = Disso, Harmonious = Harmon,
                    Bloom = 1.15f, Contrast = 14f, Saturation = 10f, Vignette = 0.25f,
                },
            };
            return list;
        }
    }
}
