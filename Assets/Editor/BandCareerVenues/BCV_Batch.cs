using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Newtonsoft.Json;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using YARG.Helpers;
using YARG.Venue.Characters;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace BandCareerVenues
{
    /// <summary>
    /// Batch-mode entry point. Builds the venues in <see cref="BCV_Specs"/>, renders preview pictures from their cameras
    /// and exports each as a .yarground package, then writes the catalogue.
    /// <code>
    /// Unity.exe -batchmode -quit -projectPath C:\dev\YARG -buildTarget Win64 -executeMethod BandCareerVenues.BCV_Batch.Run
    ///     [-bcvOnly id1,id2] [-bcvExport] [-bcvNoPreview]
    /// </code>
    /// </summary>
    public static class BCV_Batch
    {
        public const string OutFolder = "Assets/StreamingAssets/BandCareer/venues";
        public const string ReportFolder = @"C:\dev\venues";
        public const string Author = "Band Career venue generator";
        private static readonly int[] TierMax = { 150, 400, 1000, 2500, 5000 };

        public static void Run()
        {
            int code = 0;
            var clock = Stopwatch.StartNew();
            try
            {
                var args = Environment.GetCommandLineArgs();
                string only = Arg(args, "-bcvOnly");
                bool export = args.Contains("-bcvExport");
                bool preview = !args.Contains("-bcvNoPreview");
                var wanted = only?.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToHashSet();

                BCV_Shaders.Ensure();
                BCV_Art.PrepareArt();
                Directory.CreateDirectory(Path.Combine(ReportFolder, "previews"));
                Directory.CreateDirectory(OutFolder);
                Directory.CreateDirectory(BCV_Art.BuildFolder + "/Scenes");

                foreach (var spec in BCV_Specs.All())
                {
                    if (wanted != null && !wanted.Contains(spec.Id))
                    {
                        continue;
                    }

                    var t = Stopwatch.StartNew();
                    var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    SceneLighting();
                    var root = Build(spec);
                    EditorSceneManager.SaveScene(scene, $"{BCV_Art.BuildFolder}/Scenes/{spec.Id}.unity");
                    byte[] previewJpg = null;
                    if (preview)
                    {
                        previewJpg = Previews(root, spec);
                    }

                    if (export)
                    {
                        Export(root, spec, previewJpg);
                    }

                    Debug.Log($"[BCV] {spec.Id} done in {t.Elapsed.TotalSeconds:0}s (total {clock.Elapsed.TotalSeconds:0}s)");
                }

                AssetDatabase.SaveAssets();
                WriteCatalogue();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                code = 1;
            }

            Debug.Log($"[BCV] Finished with code {code} after {clock.Elapsed.TotalSeconds:0}s");
            EditorApplication.Exit(code);
        }

        private static string Arg(string[] args, string name)
        {
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }

        /// <summary>The same environment light as YARG's gameplay scene (the default sky), so previews match the game.</summary>
        private static void SceneLighting()
        {
            RenderSettings.ambientMode = AmbientMode.Skybox;
            RenderSettings.skybox = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Skybox.mat");
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = false;
            DynamicGI.UpdateEnvironment();
        }

        public static GameObject Build(VenueSpec spec)
        {
            var root = new GameObject(spec.Id);
            var c = new VenueContext(spec, root.transform);
            BCV_Room.Build(c);
            BCV_Band.Build(c);
            BCV_Crowd.Build(c);
            BCV_Rig.Rigging(c);
            BCV_Rig.Lights(c);
            BCV_Rig.Cameras(c);
            var profile = BCV_Rig.Volume(c);
            BCV_Rig.Sign(c);
            c.Flush();
            BCV_Rig.Managers(c, profile);
            c.SetLayers();
            AssetDatabase.SaveAssets();
            int tris = root.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh != null ? (int) (f.sharedMesh.triangles.Length / 3) : 0);
            Debug.Log($"[BCV] {spec.Id}: {tris:N0} triangles, {root.GetComponentsInChildren<Light>(true).Length} lights, " +
                $"{root.GetComponentsInChildren<Camera>(true).Length} cameras");
            return root;
        }

        // ---------- previews ----------

        private static readonly string[] Shots = { "Stage Far", "Behind", "Guitar", "Crowd Side", "Stage High", "Vocals Head" };

        private static byte[] Previews(GameObject root, VenueSpec spec)
        {
            byte[] main = null;
            foreach (var shot in Shots)
            {
                var t = root.transform.Find("Cameras/Cam " + shot);
                if (t == null)
                {
                    continue;
                }

                var cam = t.GetComponent<Camera>();
                var tex = Render(cam, 1280, 720);
                string file = Path.Combine(ReportFolder, "previews", $"{spec.Id}_{shot.Replace(' ', '_').ToLowerInvariant()}.png");
                File.WriteAllBytes(file, tex.EncodeToPNG());
                if (main == null)
                {
                    main = tex.EncodeToJPG(88);
                    File.WriteAllBytes(Path.Combine(OutFolder, spec.Id + ".jpg"), main);
                }

                Object.DestroyImmediate(tex);
            }

            return main;
        }

        private static Texture2D Render(Camera cam, int w, int h)
        {
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var prev = cam.targetTexture;
            bool wasActive = cam.gameObject.activeSelf;
            cam.gameObject.SetActive(true);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = prev;
            cam.gameObject.SetActive(wasActive);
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

        // ---------- export ----------

        /// <summary>
        /// Packs the venue like YARG's own exporter (BackgroundHelper.ExportBackground) but without the macOS shader
        /// bundle, which needs an editor module this laptop doesn't have. The result plays on Windows.
        /// </summary>
        private static void Export(GameObject root, VenueSpec spec, byte[] preview)
        {
            string fileName = spec.Id + ".yarground";
            string outPath = Path.GetFullPath(Path.Combine(OutFolder, fileName));
            var clone = Object.Instantiate(root);
            clone.name = root.name;
            try
            {
                foreach (var character in clone.GetComponentsInChildren<VenueCharacter>(true))
                {
                    var controller = character.GetComponent<Animator>()?.runtimeAnimatorController as AnimatorController;
                    if (controller == null)
                    {
                        continue;
                    }

                    var layerStates = new AnimationDictionary();
                    foreach (var layer in controller.layers)
                    {
                        foreach (var state in layer.stateMachine.states)
                        {
                            layerStates.Add(layer.name, state.state.name);
                        }
                    }

                    character.LayerStates = layerStates;
                }

                PrefabUtility.SaveAsPrefabAsset(clone, BackgroundHelper.BACKGROUND_PREFAB_PATH);
            }
            finally
            {
                Object.DestroyImmediate(clone);
            }

            string tmp = Path.Combine(Application.temporaryCachePath, "bcv_bundles");
            Directory.CreateDirectory(tmp);
            var build = new AssetBundleBuild
            {
                assetBundleName = fileName,
                assetNames = new[] { BackgroundHelper.BACKGROUND_PREFAB_PATH },
            };
            try
            {
                var manifest = BuildPipeline.BuildAssetBundles(tmp, new[] { build }, BuildAssetBundleOptions.ForceRebuildAssetBundle,
                    BuildTarget.StandaloneWindows);
                if (manifest == null)
                {
                    throw new InvalidOperationException("Bundle build failed for " + spec.Id);
                }
            }
            finally
            {
                AssetDatabase.DeleteAsset(BackgroundHelper.BACKGROUND_PREFAB_PATH);
            }

            string built = Path.Combine(tmp, fileName.ToLowerInvariant());
            byte[] bundle = File.ReadAllBytes(built);
            File.Delete(built);
            string json = JsonConvert.SerializeObject(new
            {
                format = 1,
                name = spec.Name,
                author = Author,
                description = spec.Description,
            });
            var entries = new List<KeyValuePair<string, byte[]>>
            {
                new KeyValuePair<string, byte[]>(ContentPackageReader.TagJson, new UTF8Encoding(false).GetBytes(json)),
            };
            if (preview != null)
            {
                entries.Add(new KeyValuePair<string, byte[]>("PREV", preview));
            }

            entries.Add(new KeyValuePair<string, byte[]>(ContentPackageReader.TagBundle, bundle));
            if (!ContentPackageWriter.TryWrite(outPath, entries, out var error))
            {
                throw new InvalidOperationException(error);
            }

            Debug.Log($"[BCV] Exported {outPath} ({new FileInfo(outPath).Length / 1024} KB)");
        }

        // ---------- catalogue ----------

        private static void WriteCatalogue()
        {
            var venues = new List<object>();
            foreach (var s in BCV_Specs.All())
            {
                string file = Path.Combine(OutFolder, s.Id + ".yarground");
                if (!File.Exists(file))
                {
                    continue;
                }

                var tiers = new List<int>();
                for (int i = 0; i < TierMax.Length; i++)
                {
                    int lo = i == 0 ? 0 : TierMax[i - 1];
                    if (s.CapMin <= TierMax[i] && s.CapMax > lo)
                    {
                        tiers.Add(i + 1);
                    }
                }

                venues.Add(new
                {
                    id = s.Id,
                    file = s.Id + ".yarground",
                    name = s.Name,
                    description = s.Description,
                    kind = s.Kind,
                    capacityMin = s.CapMin,
                    capacityMax = s.CapMax,
                    tiers,
                    scenes = s.Scenes,
                    festival = s.Kind == "festival",
                    seated = s.Seated || s.Tables > 0,
                    preview = s.Id + ".jpg",
                    sign = s.Sign ?? "",
                });
            }

            var catalogue = new
            {
                format = 1,
                note = "Venues made by the Band Career venue generator (Assets/Editor/BandCareerVenues). Each .yarground is a YARG venue " +
                    "package for Windows. Pick by tier (tuning.json maxCapacity 150/400/1000/2500/5000) and the venue's main scene. " +
                    "Inside each venue: an object named CareerSign (TextMeshPro) for the venue's name, and crowd groups " +
                    "Crowd/CareerCrowd_25, _50, _75, _100 (front of the room first) to thin a half-empty room.",
                generated = DateTime.UtcNow.ToString("yyyy-MM-dd"),
                venues,
            };
            string jsonText = JsonConvert.SerializeObject(catalogue, Formatting.Indented);
            File.WriteAllText(Path.Combine(OutFolder, "catalog.json"), jsonText);
            File.WriteAllText(Path.Combine(ReportFolder, "catalog.json"), jsonText);
            Debug.Log($"[BCV] Catalogue: {venues.Count} venues");
        }
    }
}
