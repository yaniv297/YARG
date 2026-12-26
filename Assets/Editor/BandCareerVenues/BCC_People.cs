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
            var controllers = Controllers(people[0]);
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
                Materials(go, rng.Next(Tints.Length));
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

        /// <summary>
        /// Batch probe (-executeMethod BandCareerVenues.BCC_People.Probe): measures every move on every body
        /// (elbow and knee bend, hand height, feet on the floor) and renders a strip of poses to C:\dev\venues\v2\previews\poses.png.
        /// </summary>
        public static void Probe()
        {
            var people = Import();
            var ctls = Controllers(people[0]);
            var clips = ctls.Select(x => x.animationClips[0]).ToList();
            var log = new System.Text.StringBuilder();
            var rest = RestMuscles(people[0]);
            for (int m = 0; m < HumanTrait.MuscleCount; m++)
                if (!HumanTrait.MuscleName[m].Contains("Stretched") && !HumanTrait.MuscleName[m].Contains("Spread") && Mathf.Abs(rest[m]) > 0.05f)
                    log.AppendLine($"rest {HumanTrait.MuscleName[m]} = {rest[m]:0.00}");
            float Angle(Animator a, HumanBodyBones b0, HumanBodyBones b1, HumanBodyBones b2)
            {
                var p0 = a.GetBoneTransform(b0).position; var p1 = a.GetBoneTransform(b1).position; var p2 = a.GetBoneTransform(b2).position;
                return Vector3.Angle(p0 - p1, p2 - p1);     // 180 = straight
            }
            for (int pi = 0; pi < people.Count; pi++)
            {
                var go = Object.Instantiate(people[pi]);
                var a = go.GetComponent<Animator>();
                foreach (var clip in clips)
                    foreach (float f in new[] { 0f, 0.25f, 0.5f, 0.75f })
                    {
                        clip.SampleAnimation(go, clip.length * f);
                        var hips = a.GetBoneTransform(HumanBodyBones.Hips).position;
                        var head = a.GetBoneTransform(HumanBodyBones.Head).position;
                        var lh = a.GetBoneTransform(HumanBodyBones.LeftHand).position; var rh = a.GetBoneTransform(HumanBodyBones.RightHand).position;
                        var lf = a.GetBoneTransform(HumanBodyBones.LeftFoot).position; var rf = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
                        var fwd = go.transform.forward;
                        if (pi > 2 && f > 0) continue;     // full detail for three bodies, one frame for the rest
                        log.AppendLine($"P{pi:00} {clip.name,-15} t={f:0.00} elbowL={Angle(a, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand):0} " +
                            $"elbowR={Angle(a, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand):0} " +
                            $"kneeL={Angle(a, HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot):0} " +
                            $"kneeR={Angle(a, HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot):0} " +
                            $"handY L/R={lh.y - hips.y:0.00}/{rh.y - hips.y:0.00} handFwd L/R={Vector3.Dot(lh - hips, fwd):0.00}/{Vector3.Dot(rh - hips, fwd):0.00} " +
                            $"handOut L/R={Mathf.Abs(Vector3.Dot(lh - hips, go.transform.right)):0.00}/{Mathf.Abs(Vector3.Dot(rh - hips, go.transform.right)):0.00} " +
                            $"feetY={Mathf.Min(lf.y, rf.y) - go.transform.position.y:0.00} headY={head.y - go.transform.position.y:0.00}");
                    }
                Object.DestroyImmediate(go);
            }
            // clap search: which arm muscles bring both hands together in front of the chest
            {
                var go = Object.Instantiate(people[0]);
                var a = go.GetComponent<Animator>();
                var h = new HumanPoseHandler(a.avatar, go.transform);
                var hp = new HumanPose(); h.GetHumanPose(ref hp);
                int Idx(string n) => System.Array.IndexOf(HumanTrait.MuscleName, n);
                var found = new List<(float score, string desc)>();
                foreach (float fb in new[] { -0.6f, -0.3f, 0f, 0.3f, 0.6f, 0.9f })
                foreach (float sh in new[] { -0.5f, 0f, 0.5f })
                foreach (float tw in new[] { -0.6f, -0.3f, 0f, 0.3f, 0.6f })
                foreach (float du in new[] { -0.6f, -0.4f, -0.2f, 0f })
                foreach (float fs in new[] { -0.4f, -0.1f, 0.2f, 0.5f })
                {
                    var m = (float[]) rest.Clone();
                    foreach (var side in new[] { "Left", "Right" })
                    {
                        m[Idx(side + " Arm Front-Back")] = fb; m[Idx(side + " Shoulder Front-Back")] = sh;
                        m[Idx(side + " Arm Twist In-Out")] = tw; m[Idx(side + " Arm Down-Up")] = du; m[Idx(side + " Forearm Stretch")] = fs;
                    }
                    hp.muscles = m; h.SetHumanPose(ref hp);
                    var hips = a.GetBoneTransform(HumanBodyBones.Hips).position;
                    var chest = a.GetBoneTransform(HumanBodyBones.Chest)?.position ?? hips + Vector3.up * 0.35f;
                    var lh = a.GetBoneTransform(HumanBodyBones.LeftHand).position; var rh = a.GetBoneTransform(HumanBodyBones.RightHand).position;
                    var mid = (lh + rh) / 2; var f = go.transform.forward;
                    float apart = Vector3.Distance(lh, rh), fwd = Vector3.Dot(mid - chest, f), up = mid.y - chest.y;
                    float score = Mathf.Abs(apart - 0.08f) * 2 + Mathf.Abs(fwd - 0.35f) + Mathf.Abs(up - 0.05f);
                    found.Add((score, $"FB={fb} SH={sh} TW={tw} DU={du} FS={fs}: apart={apart:0.00} fwd={fwd:0.00} up={up:0.00}"));
                }
                foreach (var x in found.OrderBy(x => x.score).Take(8)) log.AppendLine($"clap {x.score:0.00} {x.desc}");
                foreach (float io in new[] { -0.8f, -0.6f, -0.4f, -0.2f, 0f, 0.2f, 0.4f })
                {
                    var m = (float[]) rest.Clone();
                    m[Idx("Left Upper Leg In-Out")] = io; m[Idx("Right Upper Leg In-Out")] = io;
                    hp.muscles = m; h.SetHumanPose(ref hp);
                    var lf = a.GetBoneTransform(HumanBodyBones.LeftFoot).position; var rf = a.GetBoneTransform(HumanBodyBones.RightFoot).position;
                    log.AppendLine($"legs In-Out={io}: feet apart {Vector3.Distance(lf, rf):0.00} (rest In-Out {rest[Idx("Left Upper Leg In-Out")]:0.00})");
                }
                h.Dispose(); Object.DestroyImmediate(go);
            }
            File.WriteAllText("C:/dev/venues/v2/previews/poses.txt", log.ToString());

            // strip: three bodies x every move, front view
            var root = new GameObject("PoseStrip");
            for (int pi = 0; pi < Mathf.Min(3, people.Count); pi++)
                for (int ci = 0; ci < clips.Count; ci++)
                {
                    var holder = new GameObject("H").transform;     // sampling root curves resets the body's own transform
                    holder.SetParent(root.transform);
                    holder.position = new Vector3((ci + pi * (clips.Count + 0.5f)) * 0.9f, 0, 0);
                    holder.rotation = Quaternion.Euler(0, 180, 0);
                    var go = Object.Instantiate(people[pi], holder);
                    Materials(go);
                    clips[ci].SampleAnimation(go, clips[ci].length * 0.3f);
                }
            float w = (Mathf.Min(3, people.Count) * (clips.Count + 0.5f)) * 0.9f;
            var light = new GameObject("L").AddComponent<Light>(); light.type = LightType.Directional; light.transform.rotation = Quaternion.Euler(30, 160, 0);
            var cam = new GameObject("C").AddComponent<Camera>();
            cam.orthographic = true; cam.orthographicSize = 1.1f;
            cam.transform.position = new Vector3(w / 2 - 0.45f, 1f, -6f); cam.transform.rotation = Quaternion.identity;
            cam.backgroundColor = Color.gray; cam.clearFlags = CameraClearFlags.SolidColor;
            int W = 2400, H = (int) (W * 2.2f / w);
            cam.aspect = (float) W / H;
            var rt = new RenderTexture(W, H, 24); cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            File.WriteAllBytes("C:/dev/venues/v2/previews/poses.png", tex.EncodeToPNG());
            RenderTexture.active = null;
            Object.DestroyImmediate(root); Object.DestroyImmediate(cam.gameObject); Object.DestroyImmediate(light.gameObject);
            Debug.Log("[BCC] probe done");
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

        private static readonly Dictionary<(Material, int), Material> Mats = new Dictionary<(Material, int), Material>();

        // clothes colour per person, so a repeated outfit isn't a uniform (multiplies the texture)
        private static readonly Color[] Tints =
        {
            Color.white, Color.white, new Color(0.3f, 0.3f, 0.32f), new Color(0.55f, 0.55f, 0.55f), new Color(0.85f, 0.35f, 0.32f),
            new Color(0.45f, 0.6f, 0.42f), new Color(0.88f, 0.72f, 0.38f), new Color(0.38f, 0.42f, 0.62f), new Color(0.6f, 0.32f, 0.38f),
        };
        private static readonly string[] Clothes = { "suit", "shirt", "pants", "shorts", "top", "sweater" };

        private static void Materials(GameObject go, int tint = 0)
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
                    int ti = Clothes.Any(k => src.name.ToLowerInvariant().Contains(k)) ? tint % Tints.Length : 0;
                    if (!Mats.TryGetValue((src, ti), out var m))
                    {
                        string n = src.name.ToLowerInvariant();
                        bool cut = n.Contains("hair") || n.Contains("eyebrow") || n.Contains("eyelash");
                        var tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : src.mainTexture;
                        m = new Material(lit) { name = src.name };
                        m.SetTexture("_BaseMap", tex);
                        m.SetColor("_BaseColor", (tex != null ? Color.white : (src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : src.color)) * Tints[ti]);
                        m.SetFloat("_Smoothness", n.Contains("eye") && !cut ? 0.8f : 0.25f);
                        if (n.Contains("eyelash") || n.Contains("eyebrow")) m.SetColor("_BaseColor", new Color(0.12f, 0.09f, 0.07f));
                        if (cut)
                        {
                            m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.45f); m.EnableKeyword("_ALPHATEST_ON");
                            m.SetFloat("_Cull", 0); m.doubleSidedGI = true;
                        }
                        AssetDatabase.CreateAsset(m, AssetDatabase.GenerateUniqueAssetPath($"{Out}/Materials/{Safe(src.name)}.mat"));
                        Mats[(src, ti)] = m;
                    }
                    ms[i] = m;
                }
                r.sharedMaterials = ms;
            }
        }

        private static string Safe(string s) => new string(s.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_').ToArray());

        // ---------- crowd moves: humanoid muscle curves, so every MakeHuman body shares them ----------

        public static float[] RestMuscles(GameObject prefab)
        {
            var go = Object.Instantiate(prefab);
            var a = go.GetComponent<Animator>();
            var h = new HumanPoseHandler(a.avatar, go.transform);
            var hp = new HumanPose(); h.GetHumanPose(ref hp);
            h.Dispose(); Object.DestroyImmediate(go);
            return hp.muscles;
        }

        private static List<AnimatorController> Controllers(GameObject reference)
        {
            Directory.CreateDirectory(Out);
            var moves = new (string Name, float Len, (string Muscle, float A, float B, float Phase, float Cycles)[] Curves)[]
            {
                // elbow angle is about 97 + 80 x Forearm Stretch degrees (probe), so relaxed arms sit near 0.75
                ("Sway", 2f, new[] { ("Spine Left-Right", -0.12f, 0.12f, 0f, 1f), ("Chest Left-Right", -0.08f, 0.08f, 0f, 1f),
                    ("Head Nod Down-Up", -0.05f, 0.15f, 0f, 2f), ("Head Tilt Left-Right", -0.1f, 0.1f, 0.25f, 1f),
                    ("Left Arm Down-Up", -0.92f, -0.84f, 0f, 1f), ("Right Arm Down-Up", -0.92f, -0.84f, 0.5f, 1f),
                    ("Left Forearm Stretch", 0.7f, 0.8f, 0f, 1f), ("Right Forearm Stretch", 0.7f, 0.8f, 0.5f, 1f) }),
                ("Nod", 1f, new[] { ("Head Nod Down-Up", -0.45f, 0.25f, 0f, 2f), ("Neck Nod Down-Up", -0.25f, 0.1f, 0f, 2f),
                    ("Spine Front-Back", 0.0f, 0.2f, 0f, 2f), ("Left Arm Down-Up", -0.88f, -0.84f, 0f, 2f), ("Right Arm Down-Up", -0.88f, -0.84f, 0f, 2f),
                    ("Left Forearm Stretch", 0.55f, 0.65f, 0f, 2f), ("Right Forearm Stretch", 0.55f, 0.65f, 0f, 2f) }),
                // clap: searched by the probe - on these bodies Front-Back -0.3 brings the hands together in front of the chest
                ("Clap", 1f, new[] { ("Left Arm Front-Back", -0.32f, 0.02f, 0f, 2f), ("Right Arm Front-Back", -0.32f, 0.02f, 0f, 2f),
                    ("Left Arm Down-Up", -0.6f, -0.55f, 0f, 2f), ("Right Arm Down-Up", -0.6f, -0.55f, 0f, 2f),
                    ("Left Forearm Stretch", 0.5f, 0.35f, 0f, 2f), ("Right Forearm Stretch", 0.5f, 0.35f, 0f, 2f),
                    ("Left Arm Twist In-Out", 0f, 0f, 0f, 1f), ("Right Arm Twist In-Out", 0f, 0f, 0f, 1f),
                    ("Head Nod Down-Up", 0f, 0.15f, 0f, 2f) }),
                ("FistPump", 1f, new[] { ("Right Arm Down-Up", 0.35f, 0.95f, 0f, 2f), ("Right Arm Front-Back", -0.1f, -0.05f, 0f, 2f),
                    ("Right Forearm Stretch", -0.3f, 0.75f, 0f, 2f), ("Right Hand In-Out", 0f, 0f, 0f, 1f),
                    ("Left Arm Down-Up", -0.9f, -0.85f, 0f, 1f), ("Left Forearm Stretch", 0.65f, 0.75f, 0f, 1f),
                    ("Head Nod Down-Up", -0.1f, 0.2f, 0f, 2f) }),
                ("ArmsUp", 2f, new[] { ("Left Arm Down-Up", 0.8f, 1f, 0f, 2f), ("Right Arm Down-Up", 0.8f, 1f, 0.5f, 2f),
                    ("Left Arm Front-Back", -0.05f, 0.05f, 0f, 1f), ("Right Arm Front-Back", -0.05f, 0.05f, 0f, 1f),
                    ("Left Forearm Stretch", 0.65f, 0.85f, 0f, 2f), ("Right Forearm Stretch", 0.65f, 0.85f, 0.5f, 2f),
                    ("Spine Left-Right", -0.1f, 0.1f, 0f, 1f), ("Head Nod Down-Up", 0.1f, 0.3f, 0f, 2f) }),
                ("Watch", 3f, new[] { ("Spine Left-Right", -0.06f, 0.06f, 0f, 1f), ("Head Turn Left-Right", -0.12f, 0.12f, 0.3f, 1f),
                    ("Left Arm Down-Up", -0.9f, -0.88f, 0f, 1f), ("Right Arm Down-Up", -0.7f, -0.65f, 0f, 1f),
                    ("Right Arm Front-Back", -0.2f, -0.15f, 0f, 1f),
                    ("Left Forearm Stretch", 0.75f, 0.8f, 0f, 1f), ("Right Forearm Stretch", 0.0f, 0.1f, 0f, 1f) }),
            };
            // a muscle left out of a humanoid clip sits at 0, which is mid-range (knees at 90 degrees, elbows half bent):
            // every muscle a move doesn't drive holds the standing pose of the model as built
            var rest = RestMuscles(reference);
            // the model stands with its feet ~0.37 m apart; -0.07 gives ~0.25 m (probe: -0.2 already crosses them)
            foreach (var leg in new[] { "Left Upper Leg In-Out", "Right Upper Leg In-Out" })
                rest[System.Array.IndexOf(HumanTrait.MuscleName, leg)] = -0.07f;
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
                var driven = new HashSet<string>(mv.Curves.Select(x => x.Muscle).Concat(fingers));
                for (int m = 0; m < HumanTrait.MuscleCount; m++)
                    if (!driven.Contains(HumanTrait.MuscleName[m]))
                        clip.SetCurve("", typeof(Animator), HumanTrait.MuscleName[m], AnimationCurve.Constant(0, mv.Len, rest[m]));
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
