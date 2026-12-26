using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Cinemachine;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YARG.Helpers;
using YARG.Venue;
using YARG.Venue.Characters;
using YARG.Venue.Stage;
using CamMgr = YARG.Venue.VenueCamera.CameraManager;
using VCam = YARG.Venue.VenueCamera.VenueCamera;
using Subj = YARG.Core.Chart.CameraCutEvent.CameraCutSubject;
using Object = UnityEngine.Object;

namespace BandCareerVenues
{
    /// <summary>
    /// Builds, bakes, previews and exports a BCC venue.
    /// Unity.exe -batchmode -quit -projectPath C:\dev\YARG -buildTarget Win64 -executeMethod BandCareerVenues.BCC_Pipeline.Run
    ///     -bccVenue small_club [-bccNoBake] [-bccExport]
    /// Previews go to C:\dev\venues\v2\previews.
    /// </summary>
    public static class BCC_Pipeline
    {
        public const string PreviewDir = @"C:\dev\venues\v2\previews";
        private const string OutFolder = "Assets/StreamingAssets/BandCareer/venues";
        private static readonly Zone[] AllZones = (Zone[]) Enum.GetValues(typeof(Zone));

        public static void Run()
        {
            var args = Environment.GetCommandLineArgs();
            string venue = Arg(args, "-bccVenue") ?? "small_club";
            bool bake = !args.Contains("-bccNoBake");
            bool export = args.Contains("-bccExport");
            try
            {
                BCV_Shaders.Ensure();
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                var t0 = DateTime.Now;
                var (c, meta) = venue switch
                {
                    _ => BCC_Club.Build(BCC_Club.Find(venue)),
                };
                c.Flush();
                Directory.CreateDirectory(PreviewDir);
                EditorSceneManager.SaveScene(scene, $"{c.Folder}/{c.Id}_bake.unity");
                if (bake) BakeZones(c);
                ConvertMaterials(c, bake);
                Object.DestroyImmediate(c.BakeLights.gameObject);
                var profile = Volume(c);
                var mainCam = BuildCameras(c);
                BCC_People.FrontRows(c, 30);   // after the camera lanes are cut
                Managers(c, profile, mainCam);
                foreach (var t in c.Root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = c.VenueLayer;
                EditorSceneManager.SaveScene(scene);
                AssetDatabase.SaveAssets();
                Debug.Log($"[BCC] built {c.Id} in {(DateTime.Now - t0).TotalSeconds:0}s: {Stats(c.Root)}");

                byte[] previewJpg = null;
                if (export)
                {
                    previewJpg = RenderOne(c, "Stage Cam", 1280, 720)?.EncodeToJPG(88);
                    Export(c, meta, previewJpg);
                }

                Preview(c);
            }
            catch (Exception e)
            {
                Debug.LogError("[BCC] " + e);
            }

            Debug.Log("[BCC] done");
        }

        private static string Arg(string[] a, string n)
        {
            int i = Array.IndexOf(a, n);
            return i >= 0 && i + 1 < a.Length ? a[i + 1] : null;
        }

        private static string Stats(Transform root)
        {
            var rs = root.GetComponentsInChildren<MeshFilter>(true);
            long tris = rs.Where(f => f.sharedMesh != null).Sum(f => (long) f.sharedMesh.triangles.Length / 3);
            return $"{tris:N0} tris, {rs.Length} meshes, {root.GetComponentsInChildren<Light>(true).Length} lights";
        }

        // ---------- baking ----------

        private static readonly Dictionary<(Renderer, int), (int Index, Vector4 ST)> LmInfo = new Dictionary<(Renderer, int), (int, Vector4)>();
        private static readonly Dictionary<(Zone, int), Texture2D> LmTex = new Dictionary<(Zone, int), Texture2D>();

        private static void BakeZones(BCC c)
        {
            var ls = new LightingSettings
            {
                lightmapper = LightingSettings.Lightmapper.ProgressiveGPU,
                bakedGI = true, realtimeGI = false,
                lightmapResolution = 24, lightmapMaxSize = 2048, lightmapPadding = 4,
                directSampleCount = 64, indirectSampleCount = 512, environmentSampleCount = 256, maxBounces = 3,
                mixedBakeMode = MixedLightingMode.IndirectOnly, lightmapCompression = LightmapCompression.None,
                ao = true, aoMaxDistance = 0.6f, aoExponentDirect = 0.3f, aoExponentIndirect = 1f,
                directionalityMode = LightmapsMode.NonDirectional,
                filteringMode = LightingSettings.FilterMode.Auto,
            };
            Lightmapping.lightingSettings = ls;
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            var rends = c.Root.GetComponentsInChildren<Renderer>(true).Where(r => !c.NoBake.Contains(r) &&
                GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.ContributeGI)).ToList();
            var realtime = c.Root.GetComponentsInChildren<Light>(true).Where(l => l.lightmapBakeType == LightmapBakeType.Realtime).ToList();
            foreach (var l in realtime) l.enabled = false;

            bool first = true;
            foreach (var z in AllZones)
            {
                if (!c.Bake.Any(b => b.Zone == z)) continue;
                foreach (var (l, lz) in c.Bake) l.enabled = lz == z;
                RenderSettings.ambientLight = z == Zone.Base ? new Color(0.018f, 0.018f, 0.022f) : Color.black;
                var t = DateTime.Now;
                if (!Lightmapping.Bake()) throw new InvalidOperationException("bake failed for " + z);
                var maps = LightmapSettings.lightmaps;
                Debug.Log($"[BCC] baked {z} in {(DateTime.Now - t).TotalSeconds:0.0}s, {maps.Length} maps");
                for (int i = 0; i < maps.Length; i++)
                {
                    string src = AssetDatabase.GetAssetPath(maps[i].lightmapColor);
                    string dst = $"{c.Folder}/LM_{z}_{i}.exr";
                    File.Copy(src, dst, true);
                    AssetDatabase.ImportAsset(dst);
                    var imp = (TextureImporter) AssetImporter.GetAtPath(dst);
                    imp.textureType = TextureImporterType.Default;
                    imp.sRGBTexture = false;
                    imp.wrapMode = TextureWrapMode.Clamp;
                    imp.mipmapEnabled = true;
                    imp.textureCompression = TextureImporterCompression.CompressedHQ;
                    imp.SaveAndReimport();
                    LmTex[(z, i)] = AssetDatabase.LoadAssetAtPath<Texture2D>(dst);
                }

                foreach (var r in rends)
                {
                    var key = (r, 0);
                    var now = (r.lightmapIndex, r.lightmapScaleOffset);
                    if (first) LmInfo[key] = now;
                    else if (LmInfo.TryGetValue(key, out var was) && (was.Index != now.lightmapIndex || (was.ST - now.lightmapScaleOffset).sqrMagnitude > 1e-8f))
                        Debug.LogWarning($"[BCC] lightmap layout moved for {r.name} in {z}");
                }

                first = false;
            }

            foreach (var l in realtime) l.enabled = true;
        }

        /// <summary>Every baked surface gets BandCareer/ZoneLit with its zone lightmaps (or a plain fallback when not baked).</summary>
        private static void ConvertMaterials(BCC c, bool baked)
        {
            var shader = Shader.Find("BandCareer/ZoneLit");
            var cache = new Dictionary<(Material, int, Vector4), Material>();
            int made = 0;
            foreach (var r in c.Root.GetComponentsInChildren<Renderer>(true))
            {
                if (c.NoBake.Contains(r) || r is ParticleSystemRenderer) continue;
                if (!GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.ContributeGI)) continue;
                var info = LmInfo.TryGetValue((r, 0), out var i) ? i : (Index: -1, ST: new Vector4(1, 1, 0, 0));
                var mats = r.sharedMaterials;
                for (int m = 0; m < mats.Length; m++)
                {
                    var src = mats[m];
                    if (src == null) continue;
                    var key = (src, info.Index, info.ST);
                    if (!cache.TryGetValue(key, out var dst))
                    {
                        dst = new Material(shader) { name = src.name + "_z" };
                        if (src.HasProperty("_BaseMap"))
                        {
                            dst.SetTexture("_BaseMap", src.GetTexture("_BaseMap"));
                            dst.SetTextureScale("_BaseMap", src.GetTextureScale("_BaseMap"));
                            dst.SetTextureOffset("_BaseMap", src.GetTextureOffset("_BaseMap"));
                        }
                        if (src.HasProperty("_BaseColor")) dst.SetColor("_BaseColor", src.GetColor("_BaseColor"));
                        if (src.HasProperty("_Smoothness")) dst.SetFloat("_Smoothness", src.GetFloat("_Smoothness"));
                        dst.SetVector("_LM_ST", info.ST);
                        if (baked && info.Index >= 0)
                        {
                            foreach (var z in AllZones)
                                if (LmTex.TryGetValue((z, info.Index), out var tex)) dst.SetTexture("_LM" + z, tex);
                        }
                        else
                        {
                            dst.SetTexture("_LMBase", Texture2D.whiteTexture);
                            dst.SetColor("_LMBaseTint", new Color(0.25f, 0.25f, 0.27f));
                        }
                        cache[key] = c.Save(dst, $"z_{made++}.mat");
                    }

                    mats[m] = dst;
                }

                r.sharedMaterials = mats;
                r.lightmapIndex = -1;
            }

            Debug.Log($"[BCC] {made} ZoneLit materials");
        }

        // ---------- post ----------

        private static VolumeProfile Volume(BCC c)
        {
            var profile = c.Save(ScriptableObject.CreateInstance<VolumeProfile>(), "post.asset");
            T Add<T>() where T : VolumeComponent
            {
                var comp = profile.Add<T>(false);
                comp.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(comp, profile);
                return comp;
            }

            // YARG's own venue values (Festival / Church), plus the components their cues drive
            Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var bloom = Add<Bloom>();
            bloom.threshold.Override(1.6f); bloom.intensity.Override(1f); bloom.scatter.Override(0.6f); bloom.highQualityFiltering.Override(true);
            var vig = Add<Vignette>(); vig.intensity.Override(0.22f); vig.smoothness.Override(0.25f);
            var grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Medium1); grain.intensity.Override(0.4f); grain.response.Override(1f);
            Add<ColorAdjustments>(); Add<ChannelMixer>(); Add<ChromaticAberration>(); Add<SplitToning>(); Add<ColorCurves>(); Add<ColorLookup>();
            Add<YARG.Venue.VolumeComponents.MirrorComponent>(); Add<YARG.Venue.VolumeComponents.PosterizeComponent>();
            Add<YARG.Venue.VolumeComponents.ScanlineComponent>(); Add<YARG.Venue.VolumeComponents.SlowFPSComponent>();
            Add<YARG.Venue.VolumeComponents.TrailsComponent>();
            EditorUtility.SetDirty(profile);
            var go = new GameObject("Global Volume");
            go.transform.SetParent(c.Root, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = profile;
            return profile;
        }

        // ---------- cameras: YARG's 32-camera layout, retargeted to this stage ----------

        private sealed class CamDef
        {
            public string Name; public CamMgr.CameraLocation Loc; public CamMgr.CameraDistance Dist; public CamMgr.CameraOrientation Ori;
            public string[] Subjects; public Vector3 Pos; public string Target; public float Fov; public float SX = 0.5f, SY = 0.5f; public bool Closeup;
            public float Amp = 0.5f, Freq = 0.3f;
        }

        private static CamDef D(string name, CamMgr.CameraLocation loc, CamMgr.CameraOrientation ori, string subjects, float x, float y, float z,
            string target, float fov, float sx = 0.5f, float sy = 0.5f, CamMgr.CameraDistance dist = CamMgr.CameraDistance.Near) => new CamDef
        {
            Name = name, Loc = loc, Ori = ori, Dist = dist, Subjects = subjects.Split(','), Pos = new Vector3(x, y, z), Target = target, Fov = fov, SX = sx, SY = sy,
        };

        /// <summary>Positions are YARG Festival's (stage top y = 2, singer at z = 5.34, drums at z = 10, guitar/bass at x = +-3).</summary>
        private static readonly CamDef[] Template =
        {
            D("Stage Cam", CamMgr.CameraLocation.Stage, CamMgr.CameraOrientation.Front, "Stage", -3.7f, 5.9f, -16f, "drumpos", 45, 0.506f, 0.567f),
            D("Crowd", CamMgr.CameraLocation.Crowd, CamMgr.CameraOrientation.Front, "Crowd", 6.06f, 2.22f, 2.77f, "Ground", 45),
            D("All Behind", CamMgr.CameraLocation.Behind, CamMgr.CameraOrientation.Behind, "AllBehind", 2.46f, 7.5f, 14.19f, "singpos", 40, 0.544f, 0.258f),
            D("All Far", CamMgr.CameraLocation.Random, CamMgr.CameraOrientation.Front, "AllFar", 10.53f, 1.9f, -13.4f, "drumpos", 40, dist: CamMgr.CameraDistance.Far),
            D("All Near", CamMgr.CameraLocation.Random, CamMgr.CameraOrientation.Front, "AllNear", -4.01f, 2.46f, 1.55f, "drumpos", 40),
            D("Behind No Drum", CamMgr.CameraLocation.Behind, CamMgr.CameraOrientation.Behind, "BehindNoDrum", 6.32f, 2.63f, 8.33f, "singpos", 37, 0.5f, 0.7f),
            D("Near No Drum", CamMgr.CameraLocation.Random, CamMgr.CameraOrientation.Front, "NearNoDrum", -6.75f, 4.24f, 3.17f, "singpos", 20, 0.5f, 0.801f),
            D("Guitar", CamMgr.CameraLocation.Guitar, CamMgr.CameraOrientation.Front, "Guitar", 5.05f, 3.37f, 3.57f, "guitarpos", 40, 0.5f, 0.946f),
            D("Guitar Behind", CamMgr.CameraLocation.GuitarBehind, CamMgr.CameraOrientation.Behind, "GuitarBehind", 1.24f, 3.2f, 9.91f, "guitarpos", 25, 0.415f, 0.947f),
            D("Guitar Closeup Head", CamMgr.CameraLocation.Guitar, CamMgr.CameraOrientation.Front, "GuitarCloseupHead", 1.34f, 3.4f, 4.01f, "Guitar Head", 15),
            D("Drums", CamMgr.CameraLocation.Drums, CamMgr.CameraOrientation.Front, "Drums", 0f, 2.34f, 7.2f, "drumpos", 40),
            D("Drums Behind", CamMgr.CameraLocation.DrumsBehind, CamMgr.CameraOrientation.Behind, "DrumsBehind", -0.09f, 4.7f, 10.65f, "drumpos", 30),
            D("Drums Closeup Hand", CamMgr.CameraLocation.DrumsBehind, CamMgr.CameraOrientation.Behind, "DrumsCloseupHand", 0.98f, 3.55f, 11.1f, "drumpos", 32),
            D("Drums Closeup Head", CamMgr.CameraLocation.Drums, CamMgr.CameraOrientation.Front, "DrumsCloseupHead", 1.31f, 3.49f, 9.33f, "Drums Head", 20),
            D("Bass", CamMgr.CameraLocation.Bass, CamMgr.CameraOrientation.Front, "Bass", -1.67f, 3.13f, 3.15f, "basspos", 40, 0.5f, 0.891f),
            D("Bass Behind", CamMgr.CameraLocation.BassBehind, CamMgr.CameraOrientation.Behind, "BassBehind", -4.68f, 3.35f, 6.7f, "Bass Hips", 40, 0.263f, 0.64f),
            D("Bass Closeup Head", CamMgr.CameraLocation.Bass, CamMgr.CameraOrientation.Front, "BassCloseupHead", -3.96f, 3.35f, 4.06f, "Bass Head", 20),
            D("Vocals", CamMgr.CameraLocation.Vocals, CamMgr.CameraOrientation.Front, "Vocals", 1.15f, 3.07f, 3.4f, "Vocals Hips", 40),
            D("Vocals Closeup", CamMgr.CameraLocation.Vocals, CamMgr.CameraOrientation.Front, "VocalsCloseup", -1.9f, 3.2f, 4.56f, "Vocals Head", 10),
            D("Vocals Behind", CamMgr.CameraLocation.VocalsBehind, CamMgr.CameraOrientation.Behind, "VocalsBehind", 1.93f, 3.06f, 7.17f, "Vocals Hips", 40),
            D("Drums Vocals", CamMgr.CameraLocation.Random, CamMgr.CameraOrientation.Front, "DrumsVocals", 2.68f, 2.5f, 0.52f, "Mid Drums Vocals", 20),
            D("Drums Bass", CamMgr.CameraLocation.Random, CamMgr.CameraOrientation.Front, "BassDrums", -3.3f, 2.5f, 0.52f, "Mid Drums Bass", 20),
            D("Drums Guitar", CamMgr.CameraLocation.Random, CamMgr.CameraOrientation.Front, "DrumsGuitar", 4.4f, 2.5f, 0.52f, "Mid Drums Guitar", 20),
            D("Bass Vocals Behind", CamMgr.CameraLocation.BassVocalsBehind, CamMgr.CameraOrientation.Behind, "BassVocalsBehind,KeysVocalsBehind", -3.63f, 4f, 12.2f, "Mid Bass Vocals", 25),
            D("Bass Vocals", CamMgr.CameraLocation.BassVocals, CamMgr.CameraOrientation.Front, "BassVocals,KeysVocals", 3.5f, 2.1f, 1.83f, "singpos", 30, 0.5f, 0.821f),
            D("Guitar Vocals Behind", CamMgr.CameraLocation.GuitarVocalsBehind, CamMgr.CameraOrientation.Behind, "GuitarVocalsBehind", 5.66f, 3.9f, 10.9f, "Mid Guitar Vocals", 25, 0.5f, 0.759f),
            D("Guitar Vocals", CamMgr.CameraLocation.GuitarVocals, CamMgr.CameraOrientation.Front, "GuitarVocals", -3f, 2.5f, 2.9f, "singpos", 30, 0.5f, 0.886f),
            D("Bass Guitar", CamMgr.CameraLocation.Random, CamMgr.CameraOrientation.Front, "BassGuitar,GuitarKeys", 7.8f, 2.46f, 3.2f, "Mid Bass Guitar", 20),
            D("Bass Guitar Behind", CamMgr.CameraLocation.BassGuitarBehind, CamMgr.CameraOrientation.Behind, "BassGuitarBehind,GuitarKeysBehind", -3.05f, 5.9f, 11.1f, "Mid Bass Guitar", 30),
            D("Drums Kick", CamMgr.CameraLocation.DrumsKick, CamMgr.CameraOrientation.Behind, "DrumsKick", -1.33f, 2.58f, 10.79f, "drumpos", 20, 0.114f, 0.958f),
            D("Keys", CamMgr.CameraLocation.Keys, CamMgr.CameraOrientation.Front, "Keys,KeysCloseupHead,KeysCloseupHand", -5.2f, 3.2f, 3.4f, "keyspos", 35, 0.5f, 0.85f),
            D("Keys Behind", CamMgr.CameraLocation.KeysBehind, CamMgr.CameraOrientation.Behind, "KeysBehind", -2.0f, 3.4f, 10.4f, "keyspos", 30, 0.5f, 0.8f),
            new CamDef { Name = "Guitar Closeup", Loc = CamMgr.CameraLocation.GuitarCloseup, Ori = CamMgr.CameraOrientation.Front, Subjects = new[] { "GuitarCloseup" }, Pos = new Vector3(2.21f, 2.85f, 5.24f), Target = "Guitar", Fov = 40, Closeup = true },
            new CamDef { Name = "Bass Closeup", Loc = CamMgr.CameraLocation.BassCloseup, Ori = CamMgr.CameraOrientation.Front, Subjects = new[] { "BassCloseup" }, Pos = new Vector3(-2.46f, 3.06f, 4.91f), Target = "Bass", Fov = 40, Closeup = true },
        };

        // Festival's composer offsets (aim at the drummer's chest rather than the riser, etc.)
        private static readonly Dictionary<string, Vector3> Tracked = new Dictionary<string, Vector3>
        {
            ["Behind No Drum"] = new Vector3(-0.24f, 0.35f, 0.1f), ["Drums"] = new Vector3(-0.11f, 1f, 0),
            ["Drums Behind"] = new Vector3(0, 0, 0.75f), ["Drums Closeup Hand"] = new Vector3(-0.15f, 0.9f, 0),
            ["Drums Closeup Head"] = new Vector3(0.2f, 0.06f, 0), ["Bass Closeup Head"] = new Vector3(-0.1f, 0, 0),
            ["Vocals"] = new Vector3(0, 0.51f, 0), ["Vocals Closeup"] = new Vector3(0, 0.04f, 0),
            ["Vocals Behind"] = new Vector3(0, 0, 0.68f), ["Bass Vocals Behind"] = new Vector3(0, 0, 0.68f),
            ["Guitar Vocals"] = new Vector3(-0.45f, 0.25f, 0), ["Bass Guitar Behind"] = new Vector3(0, 0, -0.2f),
        };

        private static Camera BuildCameras(BCC c)
        {
            // stage frame mapping from Festival to this stage
            var sing = c.SingPos.position; float kx = c.GuitarPos.position.x / 3f;
            float kzBack = (c.DrumPos.position.z - sing.z) / (10f - 5.34f), kzFront = 0.75f;
            var noise = AssetDatabase.LoadAssetAtPath<NoiseSettings>("Packages/com.unity.cinemachine/Presets/Noise/Handheld_normal_mild.asset");
            var slots = new Dictionary<string, Transform> { ["drumpos"] = c.DrumPos, ["singpos"] = c.SingPos, ["guitarpos"] = c.GuitarPos, ["basspos"] = c.BassPos, ["keyspos"] = c.KeysPos };
            var targets = c.Targets.Cast<Transform>().ToDictionary(t => t.name);

            Camera stageCam = null;
            // Festival's slot positions: a camera keeps its offset from the slot it films (scaled to this stage)
            var fest = new Dictionary<string, Vector3>
            {
                ["drumpos"] = new Vector3(-0.1f, 2.4f, 10f), ["singpos"] = new Vector3(0, 2f, 5.34f), ["guitarpos"] = new Vector3(3f, 2f, 5.5f),
                ["basspos"] = new Vector3(-3f, 2f, 5.5f), ["keyspos"] = new Vector3(-4.6f, 2f, 8.6f),
            };
            string SlotOf(string target)
            {
                if (target.StartsWith("Guitar")) return "guitarpos";
                if (target.StartsWith("Bass")) return "basspos";
                if (target.StartsWith("Vocals")) return "singpos";
                if (target.StartsWith("Drums")) return "drumpos";
                return fest.ContainsKey(target) ? target : null;
            }
            float crowdTop = 2.45f, crowdCam = 2.8f;   // off-stage cameras: over the heads; in the crowd: well over them
            var shots = new List<(Vector3 Cam, Vector3 Aim, bool InCrowd)>();
            int blocked = 0, nudged = 0;
            using var sight = new BCC_Sightline(c.Room, c.Band, c.Crowd);
            foreach (var d in Template)
            {
                Vector3 p;
                string slotName = SlotOf(d.Target);
                if (d.Target.StartsWith("Mid "))
                {
                    var parts = d.Target.Substring(4).Split(' ');
                    var a = SlotOf(parts[0]); var b = SlotOf(parts[1]);
                    var fm = (fest[a] + fest[b]) * 0.5f; var om = (slots[a].position + slots[b].position) * 0.5f;
                    p = om + (d.Pos - fm) * 0.85f;
                }
                else if (slotName != null && d.Name != "Stage Cam" && d.Name != "All Far" && d.Name != "All Near")
                {
                    p = slots[slotName].position + (d.Pos - fest[slotName]);   // same size of band and kit: keep Festival's distance
                }
                else
                {
                    float dz = d.Pos.z - 5.34f;
                    p = sing + new Vector3(d.Pos.x * kx, d.Pos.y - 2f, dz * (dz > 0 ? kzBack : kzFront));
                }

                float fov = d.Fov;
                if (d.Name == "Drums" && p.z < sing.z + 0.6f)
                {
                    // shallower stage than Festival: sit just behind the singer and widen to keep the framing
                    float far = slots["drumpos"].position.z - p.z, near = slots["drumpos"].position.z - (sing.z + 0.6f);
                    fov = 2f * Mathf.Atan(Mathf.Tan(d.Fov * 0.5f * Mathf.Deg2Rad) * far / near) * Mathf.Rad2Deg;
                    p.z = sing.z + 0.6f;
                    var kitPos = slots["drumpos"].position;
                    if (kitPos.z - p.z < 1.7f)
                    {
                        // a shallow stage puts that spot inside the kit: stand off it, beside the singer, over their head
                        p = new Vector3(0.85f, Mathf.Max(p.y, c.StageH + 1.75f), kitPos.z - 1.7f);
                        fov = Mathf.Min(fov, 62f);
                    }
                    fov = Mathf.Min(fov, 75f);
                }
                bool wholeRoom = d.Name == "Stage Cam" || d.Name == "All Far" || d.Name == "All Near" || d.Name == "Crowd";
                if (!wholeRoom && p.z < c.ZStage - c.CrowdCamDepth)
                {
                    // small room: a band camera out in the crowd comes forward over the front rows, widening to keep the framing
                    Vector3 subj;
                    if (d.Target.StartsWith("Mid "))
                    {
                        var parts = d.Target.Substring(4).Split(' ');
                        subj = (slots[SlotOf(parts[0])].position + slots[SlotOf(parts[1])].position) * 0.5f + Vector3.up * 1.3f;
                    }
                    else subj = (slotName != null ? slots[slotName].position : sing) + Vector3.up * 1.3f;
                    float zNew = c.ZStage - c.CrowdCamDepth, t = (subj.z - zNew) / Mathf.Max(0.01f, subj.z - p.z);
                    var pn = subj + (p - subj) * t;
                    fov = Mathf.Min(75f, 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * (p - subj).magnitude / Mathf.Max(0.3f, (pn - subj).magnitude)) * Mathf.Rad2Deg);
                    p = pn;
                }
                bool onStage = p.z > c.ZStage + 0.2f;
                if (d.Name == "Crowd") p = new Vector3(c.StageHalfW * 0.6f, c.StageH + 1.9f, c.ZStage + 0.35f);
                bool inCrowd = !onStage && p.z < c.ZStage;
                float minY = inCrowd ? crowdCam : crowdTop;
                Vector3 Legal(Vector3 q)
                {
                    if (onStage) q.x = Mathf.Clamp(q.x, -c.StageHalfW + 0.4f, c.StageHalfW - 0.4f);
                    else q.y = Mathf.Max(q.y, minY);                  // over the audience's heads
                    q.x = Mathf.Clamp(q.x, -c.W * 0.5f + 0.35f, c.W * 0.5f - 0.35f);
                    q.y = Mathf.Clamp(q.y, 0.5f, onStage ? c.RigY - 0.45f : c.H - 0.35f);   // under the trusses on stage
                    q.z = Mathf.Clamp(q.z, c.ZRear + 0.4f, c.ZBack - 0.45f);
                    return q;
                }
                float y0 = p.y;
                p = Legal(p);
                // raised over the crowd: the composer pushes tight shots off their subject, so give them a little more room
                if (inCrowd && p.y - Mathf.Max(y0, crowdTop) > 0.05f && fov <= 30f) fov *= 1.15f;

                Transform target = slots.TryGetValue(d.Target, out var st) ? st : targets.TryGetValue(d.Target, out var tt) ? tt : null;
                Tracked.TryGetValue(d.Name, out var tracked);
                var trackedWorld = Quaternion.Euler(0, 180, 0) * tracked;
                Transform slotChar = d.Closeup ? (d.Target == "Guitar" ? c.GuitarPos : c.BassPos).GetComponentInChildren<VenueCharacter>(true).transform : null;
                var look = d.Closeup ? slotChar.position + Vector3.up * 1.1f : target != null ? target.position + trackedWorld : sing + Vector3.up;

                // sightline to the subject against the room itself (pillars, trusses, props), nudging the camera if needed
                var p0 = p;
                float spread = 0.18f * 2f * Mathf.Atan(Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * 16f / 9f) * Mathf.Rad2Deg;
                if (!sight.Clear(ref p, look, Legal, out var blocker, spread))
                {
                    blocked++;
                    Debug.LogWarning($"[BCC] camera {d.Name} blocked by {BCC_Sightline.Name(blocker)}");
                }
                else if (p != p0) { nudged++; Debug.Log($"[BCC] camera {d.Name} nudged {p0} -> {p}"); }
                if (!onStage && look.z > c.ZStage) shots.Add((p, look, inCrowd));   // lanes only for shots of the stage
                if (Environment.GetCommandLineArgs().Contains("-bccCamLog")) Debug.Log($"[BCC] cam {d.Name}: festival {d.Pos} -> {p0} -> {p}, look {look} ({d.Target}), fov {fov:0}");

                if (d.Closeup)
                {
                    // YARG retargets these to the guitar's anchors once the character is in (FixGuitarCloseupCameras)
                    var go = new GameObject(d.Name);
                    go.transform.SetParent(c.Cams, false);
                    go.transform.position = p;
                    go.transform.LookAt(slotChar.position + Vector3.up * 1.1f);
                    var vcam = go.AddComponent<CinemachineVirtualCamera>();
                    vcam.Follow = slotChar; vcam.LookAt = slotChar;
                    vcam.m_Lens.FieldOfView = d.Fov;
                    var tr = vcam.AddCinemachineComponent<CinemachineTransposer>();
                    tr.m_FollowOffset = new Vector3(0.4f, 1.1f, -0.7f);
                    vcam.AddCinemachineComponent<CinemachineComposer>();
                    AddCamera(go, d);
                    continue;
                }

                var aim = new GameObject(d.Name + " Aim");
                aim.transform.SetParent(c.Cams, false);
                aim.transform.position = p;
                // start rotated as Cinemachine's composer will hold it: the target at (ScreenX, ScreenY), 0,0 = top left
                // Festival's offsets are in its slots' frame (turned 180 to face the crowd)
                if (target != null) tracked = Quaternion.Inverse(target.rotation) * trackedWorld;
                float vf = fov, hf = 2f * Mathf.Atan(Mathf.Tan(vf * 0.5f * Mathf.Deg2Rad) * 16f / 9f) * Mathf.Rad2Deg;
                // raised well over Festival's height to clear the crowd: Festival's low framing would look over the subject - centre it
                float sy = inCrowd && p.y - y0 > 0.3f ? Mathf.Min(d.SY, 0.5f) : d.SY;
                aim.transform.rotation = Quaternion.LookRotation(look - p) * Quaternion.Euler(-(sy - 0.5f) * vf, (0.5f - d.SX) * hf, 0);
                var v = aim.AddComponent<CinemachineVirtualCamera>();
                v.LookAt = target;
                v.m_Lens.FieldOfView = fov;
                v.m_Lens.NearClipPlane = 0.1f;
                v.m_StandbyUpdate = CinemachineVirtualCameraBase.StandbyUpdateMode.Always;
                var comp = v.AddCinemachineComponent<CinemachineComposer>();
                comp.m_ScreenX = d.SX; comp.m_ScreenY = sy;
                comp.m_TrackedObjectOffset = tracked;
                var n = v.AddCinemachineComponent<CinemachineBasicMultiChannelPerlin>();
                n.m_NoiseProfile = noise; n.m_AmplitudeGain = d.Name == "Crowd" ? 0.5f : d.Amp; n.m_FrequencyGain = d.Name == "Crowd" ? 3f : d.Freq;
                var camGo = new GameObject(d.Name);
                camGo.transform.SetParent(aim.transform, false);
                var cam = AddCamera(camGo, d);
                cam.fieldOfView = fov;
                if (d.Name == "Stage Cam") stageCam = cam;
            }
            sight.Dispose();
            Debug.Log($"[BCC] sightlines: {nudged} cameras nudged clear, {blocked} still blocked by the room");

            // cut lanes through the crowd for the cameras' final positions
            int removed = BCC_Sightline.ClearCrowdLanes(c.Crowd, shots);
            Debug.Log($"[BCC] crowd lanes: removed {removed} markers for {shots.Count} off-stage shots");

            // The brain (as in YARG's venues: outside the Camera Manager, so the manager doesn't list its camera)
            var brainGo = new GameObject("Cinemachine");
            brainGo.transform.SetParent(c.Root, false);
            brainGo.transform.SetPositionAndRotation(stageCam.transform.position, stageCam.transform.rotation);
            var bc = brainGo.AddComponent<Camera>();
            bc.fieldOfView = 45; bc.nearClipPlane = 0.1f; bc.farClipPlane = 200f;
            bc.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            brainGo.AddComponent<CinemachineBrain>().m_DefaultBlend = new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.Cut, 0);
            return stageCam;
        }

        private static Camera AddCamera(GameObject go, CamDef d)
        {
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = d.Fov; cam.nearClipPlane = 0.1f; cam.farClipPlane = 200f;
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            cam.enabled = true;
            var vc = go.AddComponent<VCam>();
            vc.CameraLocation = d.Loc; vc.CameraDistance = d.Dist; vc.CameraOrientation = d.Ori;
            vc.CameraCutSubjects = new List<Subj>();
            foreach (var s in d.Subjects)
            {
                if (Enum.TryParse<Subj>(s.Trim(), true, out var subj)) vc.CameraCutSubjects.Add(subj);
                else Debug.LogWarning($"[BCC] unknown camera subject {s} on {d.Name}");
            }
            return cam;
        }

        // ---------- managers ----------

        private static void Managers(BCC c, VolumeProfile profile, Camera mainCam)
        {
            var root = c.Root.gameObject;
            Set(root.AddComponent<BundleBackgroundManager>(), "mainCamera", mainCam);

            var lmGo = c.Managers.gameObject;
            var lm = lmGo.AddComponent<LightManager>();
            var so = new SerializedObject(lm);
            Colours(so, "_warmColors", new Color(1f, 0f, 0.271f), new Color(1f, 0.853f, 0f));
            Colours(so, "_coolColors", new Color(0.09f, 0.29f, 1f), new Color(0f, 1f, 0.555f));
            Colours(so, "_dissonantColors", new Color(0.505f, 1f, 0f), new Color(0.505f, 0f, 1f), new Color(0f, 0.952f, 1f), new Color(1f, 0.678f, 0f));
            Colours(so, "_harmoniousColors", new Color(1f, 0.645f, 0.458f), new Color(1f, 0.522f, 0f), new Color(1f, 0.826f, 0.486f), new Color(0.42f, 0.759f, 1f));
            so.FindProperty("_silhouetteColor").colorValue = new Color(0.306f, 1f, 0.941f);
            so.ApplyModifiedPropertiesWithoutUndo();

            var neon = lmGo.AddComponent<NeonLightManager>();
            var nso = new SerializedObject(neon);
            var arr = nso.FindProperty("_neonMaterialsFullColor");
            arr.arraySize = c.Neon.Count;
            for (int i = 0; i < c.Neon.Count; i++)
            {
                var e = arr.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("Material").objectReferenceValue = c.Neon[i].Mat;
                e.FindPropertyRelative("Location").enumValueIndex = (int) c.Neon[i].Loc;
                e.FindPropertyRelative("SpotLocation").enumValueIndex = (int) VenueSpotLightLocation.None;
            }
            nso.ApplyModifiedPropertiesWithoutUndo();

            var cm = c.Cams.gameObject.AddComponent<CamMgr>();
            Set(cm, "_venue", c.Cams.gameObject);
            Set(cm, "_profile", profile);

            var chm = c.Band.gameObject.AddComponent<CharacterManager>();
            Set(chm, "_venue", c.Band.gameObject);
            foreach (var ch in c.Band.GetComponentsInChildren<VenueCharacter>(true)) Set(ch, "_characterManager", chm);

            var fx = BCC.Child(c.Room, "Particles");
            Set(fx.gameObject.AddComponent<StageManager>(), "_venue", fx.gameObject);
        }

        private static void Colours(SerializedObject so, string field, params Color[] cols)
        {
            var p = so.FindProperty(field);
            p.arraySize = cols.Length;
            for (int i = 0; i < cols.Length; i++) p.GetArrayElementAtIndex(i).colorValue = cols[i];
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) { Debug.LogError($"[BCC] {target.GetType().Name} has no field {field}"); return; }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------- preview: YARG's crowd, kit and official band in the room, as the game will show it ----------

        private static void Preview(BCC c)
        {
            foreach (var z in AllZones)
                if (z != Zone.Base) Shader.SetGlobalColor("_BC" + "Zone" + z, c.RestOf(z));
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.12f, 0.12f, 0.14f);

            var bundles = new List<AssetBundle>();
            try
            {
                string cache = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @"AppData\LocalLow\Unity\YARC_YARG");
                foreach (var data in Directory.GetFiles(cache, "__data", SearchOption.AllDirectories))
                {
                    var b = AssetBundle.LoadFromFile(data);
                    if (b != null) bundles.Add(b);
                }

                GameObject Load(string suffix)
                {
                    foreach (var b in bundles)
                    foreach (var n in b.GetAllAssetNames())
                        if (n.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return b.LoadAsset<GameObject>(n);
                    return null;
                }

                var festival = Load("FestivalVenue.prefab");
                var (groups, kit) = BandCareer.Game.CareerVenueDresser.Markers(c.Root.gameObject);
                int people = festival != null ? BandCareer.Game.CareerVenueDresser.Crowd(festival.transform, groups) : 0;
                bool hasKit = festival != null && BandCareer.Game.CareerVenueDresser.Kit(festival.transform, kit);
                Debug.Log($"[BCC] preview: {people} people, kit {hasKit}");

                var cast = new Dictionary<VenueCharacter.CharacterType, string>
                {
                    [VenueCharacter.CharacterType.Vocals] = "guitarist no mic.prefab",
                    [VenueCharacter.CharacterType.Guitar] = "singer no mic.prefab",
                    [VenueCharacter.CharacterType.Bass] = "ymms teto no mic.prefab",
                    [VenueCharacter.CharacterType.Drums] = "yui all roles.prefab",
                    [VenueCharacter.CharacterType.Keys] = "yui all roles.prefab",
                };
                foreach (var slot in c.Band.GetComponentsInChildren<VenueCharacter>(false).ToList())
                {
                    var prefab = Load(cast[slot.Type]);
                    if (prefab == null) continue;
                    VenueCharacter vc = null;
                    try { vc = CharacterAssembler.Assemble(prefab, slot); }
                    catch (Exception e) { Debug.LogWarning($"[BCC] assemble {slot.Type}: {e.Message}"); }
                    if (vc == null) continue;
                    slot.gameObject.SetActive(false);
                    var rb = vc.GetComponentsInChildren<Renderer>(true);
                    Debug.Log($"[BCC] cast {slot.Type}: {prefab.name} at {vc.transform.position}, {rb.Length} renderers, active {vc.gameObject.activeInHierarchy}, " +
                        $"bounds {(rb.Length > 0 ? rb[0].bounds.center.ToString() : "-")}");
                }


                // pose everybody mid-song (the borrowed drummer too), then let the IK rigs pull hands onto the instruments
                foreach (var vc in c.Band.GetComponentsInChildren<VenueCharacter>(false))
                {
                    var anim = vc.GetComponent<Animator>();
                    if (anim == null || anim.runtimeAnimatorController == null) continue;
                    // skinned bounds don't follow the pose outside Play mode; without this, posed bodies get culled
                    foreach (var sk in vc.GetComponentsInChildren<SkinnedMeshRenderer>(true)) sk.updateWhenOffscreen = true;
                    anim.Rebind();
                    var clips = anim.runtimeAnimatorController.animationClips;
                    var st = clips.FirstOrDefault(a => a.name.ToLowerInvariant().Contains("normal") || a.name.ToLowerInvariant().Contains("playing"));
                    // The borrowed drummer keeps his authored pose (seated, sticks on the snare): edit-mode posing drops
                    // him off his throne. In the game his Animator and IK run normally.
                    if (vc.name == "drummer") continue;
                    // sampling a humanoid clip moves the body to the clip's root: keep it on its mark
                    var (pos0, rot0) = (vc.transform.localPosition, vc.transform.localRotation);
                    if (st != null) st.SampleAnimation(vc.gameObject, st.length * 0.37f);
                    else anim.Update(0.8f);
                    vc.transform.localPosition = pos0; vc.transform.localRotation = rot0;
                    var rig = vc.GetComponent<UnityEngine.Animations.Rigging.RigBuilder>();
                    if (rig != null)
                    {
                        try { rig.Build(); rig.Evaluate(0f); }
                        catch (Exception e) { Debug.LogWarning($"[BCC] IK {vc.Type}: {e.Message}"); }
                    }
                    Debug.Log($"[BCC]   posed {vc.Type} ({vc.name}), IK {(rig != null)}");
                }

                BCC_People.Pose(c.Root);
                foreach (var r in c.Crowd.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = true;
                foreach (var t in c.Root.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = c.VenueLayer;

                int i = 0;
                foreach (var cam in c.Cams.GetComponentsInChildren<Camera>(true))
                {
                    var tex = Render(cam, 960, 540);
                    File.WriteAllBytes(Path.Combine(PreviewDir, $"{c.Id}_{i++:00}_{cam.name.Replace(' ', '_')}.png"), tex.EncodeToPNG());
                    Object.DestroyImmediate(tex);
                }

                // preview only: the front rows seen from the stage lip
                var fr = new GameObject("FrontRowsPreview").AddComponent<Camera>();
                fr.fieldOfView = 50; fr.nearClipPlane = 0.1f;
                fr.transform.position = new Vector3(-1.2f, c.StageH + 1.3f, c.ZStage + 0.3f);
                fr.transform.LookAt(new Vector3(0.6f, 1.4f, c.ZStage - 2.2f));
                fr.gameObject.layer = c.VenueLayer;
                var frt = Render(fr, 1280, 720);
                File.WriteAllBytes(Path.Combine(PreviewDir, $"{c.Id}_front_rows.png"), frt.EncodeToPNG());
                Object.DestroyImmediate(frt); Object.DestroyImmediate(fr.gameObject);
            }
            finally
            {
                foreach (var b in bundles) b.Unload(false);
            }
        }

        private static Texture2D RenderOne(BCC c, string name, int w, int h)
        {
            var cam = c.Cams.GetComponentsInChildren<Camera>(true).FirstOrDefault(x => x.name == name);
            foreach (var z in AllZones) if (z != Zone.Base) Shader.SetGlobalColor("_BCZone" + z, c.RestOf(z));
            return cam != null ? Render(cam, w, h) : null;
        }

        public static Texture2D Render(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            bool act = cam.gameObject.activeSelf;
            cam.gameObject.SetActive(true);
            cam.enabled = true;
            var prev = cam.targetTexture;
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            cam.gameObject.SetActive(act);
            var old = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = old;
            rt.Release();
            Object.DestroyImmediate(rt);
            return tex;
        }

        // ---------- export (as BCV_Batch.Export: Windows bundle in a .yarground package) ----------

        public sealed class Meta { public string Name, Description; public int CapMin, CapMax; public string[] Scenes; public int[] Tiers; public string[] Places; }

        /// <summary>Adds or replaces this venue's entry in catalog.json (next to the venues), keeping every other entry.</summary>
        private static void Catalog(BCC c, Meta meta)
        {
            string path = Path.Combine(OutFolder, "catalog.json");
            var root = File.Exists(path) ? Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path)) : new Newtonsoft.Json.Linq.JObject { ["format"] = 1 };
            // (assigning an array that already belongs to root would store a copy and drop the new entry)
            if (!(root["venues"] is Newtonsoft.Json.Linq.JArray list)) { list = new Newtonsoft.Json.Linq.JArray(); root["venues"] = list; }
            foreach (var old in list.Where(v => (string) v["id"] == c.Id).ToList()) old.Remove();
            list.Add(Newtonsoft.Json.Linq.JObject.FromObject(new
            {
                id = c.Id, file = c.Id + ".yarground", name = meta.Name, description = meta.Description, kind = "club",
                capacityMin = meta.CapMin, capacityMax = meta.CapMax, tiers = meta.Tiers ?? new[] { 2 }, scenes = meta.Scenes,
                festival = false, seated = false, preview = c.Id + ".jpg", sign = "", places = meta.Places ?? new string[0],
            }));
            File.WriteAllText(path, root.ToString(Formatting.Indented));
        }

        private static void Export(BCC c, Meta meta, byte[] preview)
        {
            string fileName = c.Id + ".yarground";
            string outPath = Path.GetFullPath(Path.Combine(OutFolder, fileName));
            var clone = Object.Instantiate(c.Root.gameObject);
            clone.name = c.Root.name;
            try
            {
                foreach (var character in clone.GetComponentsInChildren<VenueCharacter>(true))
                {
                    var controller = character.GetComponent<Animator>()?.runtimeAnimatorController as AnimatorController;
                    if (controller == null) continue;
                    var layerStates = new AnimationDictionary();
                    foreach (var layer in controller.layers)
                    foreach (var state in layer.stateMachine.states)
                        layerStates.Add(layer.name, state.state.name);
                    character.LayerStates = layerStates;
                }
                PrefabUtility.SaveAsPrefabAsset(clone, BackgroundHelper.BACKGROUND_PREFAB_PATH);
            }
            finally
            {
                Object.DestroyImmediate(clone);
            }

            string tmp = Path.Combine(Application.temporaryCachePath, "bcc_bundles");
            Directory.CreateDirectory(tmp);
            var build = new AssetBundleBuild { assetBundleName = fileName, assetNames = new[] { BackgroundHelper.BACKGROUND_PREFAB_PATH } };
            try
            {
                if (BuildPipeline.BuildAssetBundles(tmp, new[] { build }, BuildAssetBundleOptions.ForceRebuildAssetBundle, BuildTarget.StandaloneWindows) == null)
                    throw new InvalidOperationException("bundle build failed");
            }
            finally
            {
                AssetDatabase.DeleteAsset(BackgroundHelper.BACKGROUND_PREFAB_PATH);
            }

            string built = Path.Combine(tmp, fileName.ToLowerInvariant());
            byte[] bundle = File.ReadAllBytes(built);
            File.Delete(built);
            string json = JsonConvert.SerializeObject(new { format = 1, name = meta.Name, author = "Band Career", description = meta.Description });
            var entries = new List<KeyValuePair<string, byte[]>> { new KeyValuePair<string, byte[]>(ContentPackageReader.TagJson, new UTF8Encoding(false).GetBytes(json)) };
            if (preview != null) entries.Add(new KeyValuePair<string, byte[]>("PREV", preview));
            entries.Add(new KeyValuePair<string, byte[]>(ContentPackageReader.TagBundle, bundle));
            if (!ContentPackageWriter.TryWrite(outPath, entries, out var error)) throw new InvalidOperationException(error);
            if (preview != null) File.WriteAllBytes(Path.Combine(OutFolder, c.Id + ".jpg"), preview);
            Catalog(c, meta);
            Debug.Log($"[BCC] exported {outPath} ({new FileInfo(outPath).Length / 1024} KB)");
        }
    }
}
