using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BandCareerVenues
{
    /// <summary>
    /// Front rows of detailed people (MakeHuman/MPFB, CC0; made by C:\dev\venues\tools\make_crowd.py into
    /// Assets/BandCareerVenueArt/Crowd), with hand-made humanoid crowd moves. They take the place of the front
    /// crowd markers (the rest stay YARG's crowd, put in at load), inside the front crowd group so crowd fill still applies.
    /// </summary>
    public static class BCC_People
    {
        private const string Src = "Assets/BandCareerVenueArt/Crowd";
        private const string Out = "Assets/BandCareerVenueBuild/People";

        public static int FrontRows(BCC c, int count)
        {
            var people = Import();
            if (people.Count == 0) { Debug.LogWarning("[BCC] no people in " + Src); return 0; }
            var controllers = Controllers();
            var front = c.Crowd.Cast<Transform>().Where(g => g.name.StartsWith("CareerCrowd_"))
                .OrderBy(g => g.name.Length).ThenBy(g => g.name).First();
            var spots = front.Cast<Transform>().Where(t => t.name == "CP").OrderByDescending(t => t.position.z).Take(count).ToList();
            var rng = new System.Random(c.Id.GetHashCode());
            int i = 0;
            foreach (var spot in spots)
            {
                var prefab = people[i % people.Count];
                var go = (GameObject) PrefabUtility.InstantiatePrefab(prefab);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = "Person_" + i;
                go.transform.SetParent(front, false);
                go.transform.position = spot.position;
                go.transform.rotation = Quaternion.Euler(0, spot.eulerAngles.y, 0);
                Fit(go);
                Materials(go);
                var anim = go.GetComponent<Animator>() ?? go.AddComponent<Animator>();
                anim.runtimeAnimatorController = controllers[rng.Next(controllers.Count)];
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.updateWhenOffscreen = false;
                Object.DestroyImmediate(spot.gameObject);
                i++;
            }
            Debug.Log($"[BCC] front rows: {i} detailed people from {people.Count} models");
            return i;
        }

        /// <summary>Preview: holds each person in a frame of their move (edit mode has no Animator playback).</summary>
        public static void Pose(Transform root)
        {
            int k = 0;
            foreach (var a in root.GetComponentsInChildren<Animator>(true).Where(a => a.name.StartsWith("Person_")))
            {
                var clip = a.runtimeAnimatorController?.animationClips.FirstOrDefault();
                if (clip != null) clip.SampleAnimation(a.gameObject, clip.length * ((k++ * 0.37f) % 1f));
            }
        }

        private static List<GameObject> Import()
        {
            var list = new List<GameObject>();
            if (!Directory.Exists(Src)) return list;
            foreach (var path in Directory.GetFiles(Src, "*.fbx").Select(p => p.Replace('\\', '/')).OrderBy(p => p))
            {
                var imp = (ModelImporter) AssetImporter.GetAtPath(path);
                if (imp == null) continue;
                bool dirty = false;
                if (imp.animationType != ModelImporterAnimationType.Human)
                {
                    imp.animationType = ModelImporterAnimationType.Human;
                    imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                    imp.importAnimation = false; imp.importCameras = false; imp.importLights = false;
                    imp.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                    dirty = true;
                }
                if (dirty) imp.SaveAndReimport();
                // embedded textures out to files, kept small: 30 people of 2k maps is far too much for a venue
                string tdir = $"{Src}/Textures";
                Directory.CreateDirectory(tdir);
                if (imp.userData != "bcc-extracted")
                {
                    imp.ExtractTextures(tdir); AssetDatabase.Refresh();
                    imp = (ModelImporter) AssetImporter.GetAtPath(path);
                    imp.userData = "bcc-extracted"; imp.SaveAndReimport();
                }
                var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().FirstOrDefault();
                if (avatar == null || !avatar.isHuman) { Debug.LogWarning($"[BCC] {path}: no humanoid avatar"); continue; }
                list.Add(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            }
            foreach (var tp in Directory.GetFiles($"{Src}/Textures").Where(p => !p.EndsWith(".meta")))
            {
                var ti = AssetImporter.GetAtPath(tp.Replace('\\', '/')) as TextureImporter;
                if (ti != null && ti.maxTextureSize != 512) { ti.maxTextureSize = 512; ti.SaveAndReimport(); }
            }
            return list;
        }

        private static void Fit(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
            float h = b.size.y;
            if (h > 3f || h < 0.8f) go.transform.localScale *= 1.75f / h;     // unit mix-ups only: real heights vary
        }

        private static readonly Dictionary<Material, Material> Mats = new Dictionary<Material, Material>();

        private static void Materials(GameObject go)
        {
            Directory.CreateDirectory(Out + "/Materials");
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var ms = r.sharedMaterials;
                for (int i = 0; i < ms.Length; i++)
                {
                    var src = ms[i];
                    if (src == null) continue;
                    if (!Mats.TryGetValue(src, out var m))
                    {
                        string n = src.name.ToLowerInvariant();
                        bool cut = n.Contains("hair") || n.Contains("eyebrow") || n.Contains("eyelash");
                        var tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.mainTexture;
                        m = new Material(lit) { name = src.name };
                        m.SetTexture("_BaseMap", tex);
                        m.SetColor("_BaseColor", tex != null ? Color.white : (src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color));
                        m.SetFloat("_Smoothness", n.Contains("eye") && !cut ? 0.8f : 0.25f);
                        if (n.Contains("eyelash") || n.Contains("eyebrow")) m.SetColor("_BaseColor", new Color(0.12f, 0.09f, 0.07f));
                        if (cut)
                        {
                            m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON");
                            m.SetFloat("_Cull", 0); m.doubleSidedGI = true;
                        }
                        AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath($"{Out}/Materials/{Safe(src.name)}.mat"));
                        Mats[src] = m;
                    }
                    ms[i] = m;
                }
                r.sharedMaterials = ms;
            }
        }

        private static string Safe(string s) => new string(s.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_').ToArray());

        // ---------- crowd moves: humanoid muscle curves, so every MakeHuman body shares them ----------

        private static List<AnimatorController> Controllers()
        {
            Directory.CreateDirectory(Out);
            var moves = new (string Name, float Len, (string Muscle, float A, float B, float Phase, float Cycles)[] Curves)[]
            {
                ("Sway", 2f, new[] { ("Spine Left-Right", -0.12f, 0.12f, 0f, 1f), ("Head Nod Down-Up", -0.05f, 0.15f, 0f, 2f),
                    ("Left Arm Down-Up", -0.95f, -0.85f, 0f, 1f), ("Right Arm Down-Up", -0.95f, -0.85f, 0.5f, 1f),
                    ("Left Forearm Stretch", 0.2f, 0.3f, 0f, 1f), ("Right Forearm Stretch", 0.2f, 0.3f, 0.5f, 1f) }),
                ("Nod", 1f, new[] { ("Head Nod Down-Up", -0.35f, 0.25f, 0f, 2f), ("Neck Nod Down-Up", -0.2f, 0.1f, 0f, 2f),
                    ("Spine Front-Back", 0.05f, 0.15f, 0f, 2f), ("Left Arm Down-Up", -0.9f, -0.9f, 0f, 1f), ("Right Arm Down-Up", -0.9f, -0.9f, 0f, 1f),
                    ("Left Forearm Stretch", -0.2f, -0.2f, 0f, 1f), ("Right Forearm Stretch", -0.2f, -0.2f, 0f, 1f) }),
                ("Clap", 1f, new[] { ("Left Arm Front-Back", 0.55f, 0.65f, 0f, 2f), ("Right Arm Front-Back", 0.55f, 0.65f, 0f, 2f),
                    ("Left Arm Down-Up", -0.25f, -0.15f, 0f, 2f), ("Right Arm Down-Up", -0.25f, -0.15f, 0f, 2f),
                    ("Left Forearm Stretch", -0.55f, -0.2f, 0f, 2f), ("Right Forearm Stretch", -0.55f, -0.2f, 0f, 2f),
                    ("Left Arm Twist In-Out", 0.3f, 0.3f, 0f, 1f), ("Right Arm Twist In-Out", 0.3f, 0.3f, 0f, 1f),
                    ("Head Nod Down-Up", 0f, 0.15f, 0f, 2f) }),
                ("FistPump", 1f, new[] { ("Right Arm Down-Up", 0.35f, 0.95f, 0f, 2f), ("Right Arm Front-Back", 0.4f, 0.5f, 0f, 2f),
                    ("Right Forearm Stretch", -0.4f, 0.4f, 0f, 2f), ("Right Hand In-Out", 0f, 0f, 0f, 1f),
                    ("Left Arm Down-Up", -0.9f, -0.85f, 0f, 1f), ("Left Forearm Stretch", 0.1f, 0.2f, 0f, 1f),
                    ("Head Nod Down-Up", -0.1f, 0.2f, 0f, 2f) }),
                ("ArmsUp", 2f, new[] { ("Left Arm Down-Up", 0.8f, 1f, 0f, 2f), ("Right Arm Down-Up", 0.8f, 1f, 0.5f, 2f),
                    ("Left Arm Front-Back", 0.2f, 0.3f, 0f, 1f), ("Right Arm Front-Back", 0.2f, 0.3f, 0f, 1f),
                    ("Left Forearm Stretch", 0.4f, 0.6f, 0f, 2f), ("Right Forearm Stretch", 0.4f, 0.6f, 0.5f, 2f),
                    ("Spine Left-Right", -0.1f, 0.1f, 0f, 1f), ("Head Nod Down-Up", 0.1f, 0.3f, 0f, 2f) }),
            };
            // every move holds the fingers in a loose fist and the legs neutral
            var fingers = HumanTrait.MuscleName.Where(m => m.Contains("Stretched")).ToList();
            var list = new List<AnimatorController>();
            foreach (var mv in moves)
            {
                var clip = new AnimationClip { name = "Crowd_" + mv.Name, frameRate = 30 };
                foreach (var (muscle, a, b, phase, cycles) in mv.Curves)
                {
                    var curve = new AnimationCurve();
                    for (int k = 0; k <= 16; k++)
                    {
                        float t = mv.Len * k / 16f;
                        float w = 0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * (cycles * k / 16f + phase));
                        curve.AddKey(t, Mathf.Lerp(a, b, w));
                    }
                    clip.SetCurve("", typeof(Animator), muscle, curve);
                }
                // the body's own place: without RootT/RootQ a humanoid clip puts the hips at floor level
                clip.SetCurve("", typeof(Animator), "RootT.x", AnimationCurve.Constant(0, mv.Len, 0));
                clip.SetCurve("", typeof(Animator), "RootT.y", AnimationCurve.Constant(0, mv.Len, 1f));
                clip.SetCurve("", typeof(Animator), "RootT.z", AnimationCurve.Constant(0, mv.Len, 0));
                foreach (var (q, v) in new[] { ("RootQ.x", 0f), ("RootQ.y", 0f), ("RootQ.z", 0f), ("RootQ.w", 1f) })
                    clip.SetCurve("", typeof(Animator), q, AnimationCurve.Constant(0, mv.Len, v));
                foreach (var f in fingers) clip.SetCurve("", typeof(Animator), f, AnimationCurve.Constant(0, mv.Len, -0.4f));
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = true; AnimationUtility.SetAnimationClipSettings(clip, settings);
                string cp = $"{Out}/Crowd_{mv.Name}.anim";
                AssetDatabase.DeleteAsset(cp); AssetDatabase.CreateAsset(clip, cp);
                string ap = $"{Out}/Crowd_{mv.Name}.controller";
                AssetDatabase.DeleteAsset(ap);
                var ctl = AnimatorController.CreateAnimatorControllerAtPathWithClip(ap, clip);
                list.Add(ctl);
            }
            AssetDatabase.SaveAssets();
            return list;
        }
    }
}
