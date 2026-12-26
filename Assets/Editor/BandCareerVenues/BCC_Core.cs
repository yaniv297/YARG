using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinemachine;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YARG.Venue;
using YARG.Venue.Characters;
using YARG.Venue.Stage;
using CamMgr = YARG.Venue.VenueCamera.CameraManager;
using VCam = YARG.Venue.VenueCamera.VenueCamera;
using Subj = YARG.Core.Chart.CameraCutEvent.CameraCutSubject;
using Object = UnityEngine.Object;

namespace BandCareerVenues
{
    /// <summary>A light zone: Base is the house light (always on); the others follow the chart's lighting cues.</summary>
    public enum Zone { Base, Left, Right, Front, Back, Center, Crowd }

    /// <summary>
    /// Second-generation venue builder ("BCC"). A venue here is a room (built from textured meshes and CC0 props, lit by
    /// baked light zones), YARG-style lighting fixtures and beams, a 32-camera Cinemachine rig copied from YARG's own
    /// venues, band slots and empty crowd/kit markers. People and the drum kit are YARG's own, placed at load by
    /// BandCareer.Game.CareerVenueDresser.
    /// </summary>
    public sealed class BCC
    {
        public const string BuildRoot = "Assets/BandCareerVenueBuild";
        public const string GenFolder = "Assets/BandCareerVenueArt/Generated";

        public readonly string Id;
        public readonly string Folder;
        public readonly Transform Root, Room, Gear, Fx, Band, Crowd, Lights, Cams, Managers, Targets, BakeLights;
        public readonly int VenueLayer;

        private readonly Dictionary<(Material, float, Transform), MeshBuilder> _mb = new Dictionary<(Material, float, Transform), MeshBuilder>();
        public readonly HashSet<Renderer> NoBake = new HashSet<Renderer>();
        public readonly List<(Light Light, Zone Zone)> Bake = new List<(Light, Zone)>();
        public readonly List<(Material Mat, VenueLightLocation Loc)> Neon = new List<(Material, VenueLightLocation)>();
        public readonly Dictionary<Zone, Color> Rest = new Dictionary<Zone, Color>();
        private readonly Dictionary<Zone, Material> _lens = new Dictionary<Zone, Material>();
        private readonly Dictionary<Zone, Material> _beam = new Dictionary<Zone, Material>();
        private int _meshes;

        // Room frame: floor at y = 0, stage at +Z, audience looks towards +Z.
        public float W, H, ZRear, ZBack, ZStage, StageH;
        public float StageHalfW = 5.2f, RigY = 5.05f, CrowdCamDepth = 99f;   // CrowdCamDepth: how far into the crowd a band camera may stand (small rooms pull them forward)   // stage half width; height of the lowest lighting bar (cameras stay under it)
        public Transform SingPos, GuitarPos, BassPos, DrumPos, KeysPos;

        public BCC(string id)
        {
            Id = id;
            Folder = BuildRoot + "/" + id;
            if (AssetDatabase.IsValidFolder(Folder)) AssetDatabase.DeleteAsset(Folder);
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            VenueLayer = LayerMask.NameToLayer("Venue");
            Root = new GameObject(id).transform;
            Room = Child(Root, "Stage");          // "Stage" like YARG's venues: everything physical
            Gear = Child(Room, "Gear");
            Fx = Child(Room, "Fixtures");
            Band = Child(Room, "Band");
            Crowd = Child(Room, "Crowd");
            Lights = Child(Root, "Lights");
            Cams = Child(Root, "Camera Manager");
            Managers = Child(Root, "Light Manager");
            Targets = Child(Root, "Camera Targets");
            BakeLights = Child(Root, "BakeLights");
        }

        public static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        public T Save<T>(T asset, string name) where T : Object
        {
            string path = AssetDatabase.GenerateUniqueAssetPath($"{Folder}/{name}");
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        // ---------- materials ----------

        public static Material Tex(string polyHaven, Color tint, float smooth = 0.25f) => BCV_Art.Tex(polyHaven, tint, smooth, 1f);
        public static Material Solid(Color c, float smooth = 0.3f, float metal = 0f) => BCV_Art.Solid(c, smooth, metal);

        private readonly Dictionary<string, Material> _gen = new Dictionary<string, Material>();

        /// <summary>A material on one of our generated textures (Assets/BandCareerVenueArt/Generated).</summary>
        public Material Gen(string file, Color tint, float smooth = 0.2f)
        {
            string key = file + tint;
            if (_gen.TryGetValue(key, out var m)) return m;
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{GenFolder}/{file}.png");
            if (tex == null) Debug.LogWarning("[BCC] missing generated texture " + file);
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            m.SetTexture("_BaseMap", tex);
            m.SetColor("_BaseColor", tint);
            m.SetFloat("_Smoothness", smooth);
            _gen[key] = Save(m, $"gen_{file}.mat");
            return m;
        }

        /// <summary>Lens/LED material of a zone: driven by NeonLightManager. Base = always on, not driven.</summary>
        public Material Lens(Zone z)
        {
            if (_lens.TryGetValue(z, out var m)) return m;
            m = new Material(Shader.Find("BandCareer/Fixture"));
            m.SetColor("_BaseColor", new Color(0.04f, 0.04f, 0.04f));
            m.SetColor("_EmissionColor", RestOf(z));
            m.SetFloat("_Glow", z == Zone.Base ? 2.5f : 6f);
            _lens[z] = Save(m, $"lens_{z}.mat");
            if (z != Zone.Base) Neon.Add((m, Loc(z)));
            return m;
        }

        public Material BeamMat(Zone z)
        {
            if (_beam.TryGetValue(z, out var m)) return m;
            m = new Material(Shader.Find("BandCareer/HazeBeam"));
            m.SetColor("_EmissionColor", RestOf(z));
            m.SetFloat("_Strength", 0.13f);
            _beam[z] = Save(m, $"beam_{z}.mat");
            if (z != Zone.Base) Neon.Add((m, Loc(z)));
            return m;
        }

        public Material Glow(string name, Color hdr, Texture mask = null)
        {
            var m = new Material(Shader.Find("BandCareer/Fixture"));
            m.SetColor("_BaseColor", new Color(0.03f, 0.03f, 0.03f));
            m.SetColor("_EmissionColor", hdr);
            m.SetFloat("_Glow", 1f);
            if (mask != null) m.SetTexture("_EmissionMap", mask);
            return Save(m, $"glow_{name}.mat");
        }

        public Color RestOf(Zone z) => Rest.TryGetValue(z, out var c) ? c : Color.white;

        public static VenueLightLocation Loc(Zone z) => z switch
        {
            Zone.Left => VenueLightLocation.Left,
            Zone.Right => VenueLightLocation.Right,
            Zone.Front => VenueLightLocation.Front,
            Zone.Back => VenueLightLocation.Back,
            Zone.Center => VenueLightLocation.Center,
            Zone.Crowd => VenueLightLocation.Crowd,
            _ => VenueLightLocation.Generic,
        };

        // ---------- geometry ----------

        /// <summary>The shared mesh builder for one material (tile = metres per texture repeat, 0 = stretched).</summary>
        public MeshBuilder MB(Material m, float tile = 1f, Transform parent = null)
        {
            var key = (m, tile, parent ?? Room);
            if (!_mb.TryGetValue(key, out var b))
            {
                b = new MeshBuilder { Tile = tile };
                _mb[key] = b;
            }

            return b;
        }

        public void Box(Material m, float tile, Vector3 center, Vector3 size, float yaw = 0f, float pitch = 0f)
        {
            MB(m, tile).Box(Matrix4x4.TRS(center, Quaternion.Euler(pitch, yaw, 0), Vector3.one), size);
        }

        public void BoxMM(Material m, float tile, Vector3 min, Vector3 max) => MB(m, tile).BoxMinMax(min, max);

        /// <summary>A flat quad facing <paramref name="normal"/>.</summary>
        public void Quad(Material m, Vector3 center, Vector2 size, Vector3 normal, float tile = 0f, float roll = 0f)
        {
            var rot = Quaternion.LookRotation(-normal, Mathf.Abs(normal.y) > 0.9f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, roll);
            if (tile > 0f) MB(m, tile).Plane(Matrix4x4.TRS(center, rot, Vector3.one), size);
            else MB(m, 0f).PlaneUV(Matrix4x4.TRS(center, rot, Vector3.one), size);
        }

        public void Tube(Material m, Vector3 a, Vector3 b, float r, int sides = 8, bool caps = true) => MB(m, 0f).Tube(a, b, r, r, sides, caps);

        /// <summary>Turns every mesh builder into a renderer with a saved mesh; baked ones get lightmap UVs.</summary>
        public void Flush()
        {
            foreach (var kv in _mb)
            {
                if (kv.Value.IsEmpty) continue;
                var (mat, _, parent) = kv.Key;
                var mesh = kv.Value.ToMesh($"{Id}_{mat.name}_{_meshes++}");
                bool baked = mat.shader.name == "Universal Render Pipeline/Lit";
                if (baked)
                {
                    Unwrapping.GenerateSecondaryUVSet(mesh, new UnwrapParam { angleError = 0.08f, areaError = 0.15f, hardAngle = 70f, packMargin = 0.02f });
                }
                Save(mesh, $"mesh_{_meshes}.asset");
                var go = new GameObject("M_" + mat.name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.sharedMaterial = mat;
                r.shadowCastingMode = baked ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (baked) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI);
                else NoBake.Add(r);
            }

            _mb.Clear();
        }

        // ---------- props (Poly Haven CC0 models) ----------

        public GameObject Prop(string id, Vector3 pos, float yaw, float scale = 1f, Transform parent = null)
        {
            EnsureLightmapUv(id);
            var go = BCV_Art.Prop(id, parent ?? Room, pos, yaw, scale);
            if (go == null) return null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.On;
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI);
            }

            return go;
        }

        public GameObject Hang(string id, Vector3 top, float yaw, float scale = 1f)
        {
            var go = Prop(id, top, yaw, scale);
            if (go == null) return null;
            var b = BCV_Art.Bounds(go);
            go.transform.position += Vector3.down * b.size.y;
            return go;
        }

        private static readonly HashSet<string> UvChecked = new HashSet<string>();

        private static void EnsureLightmapUv(string id)
        {
            if (!UvChecked.Add(id)) return;
            string folder = $"Assets/BandCareerVenueArt/PolyHaven/models/{id}";
            if (!Directory.Exists(folder)) return;
            foreach (var fbx in Directory.GetFiles(folder, "*.fbx"))
            {
                if (AssetImporter.GetAtPath(fbx.Replace('\\', '/')) is ModelImporter mi && !mi.generateSecondaryUV)
                {
                    mi.generateSecondaryUV = true;
                    mi.SaveAndReimport();
                }
            }
        }

        // ---------- lights ----------

        /// <summary>A light used only for baking one zone; removed after the bake.</summary>
        public Light BakeLight(Zone z, LightType type, Vector3 pos, Vector3 aim, float intensity, float range, float angle = 60f,
            Color? colour = null, float radius = 0.15f)
        {
            var go = new GameObject($"Bake_{z}_{Bake.Count}");
            go.transform.SetParent(BakeLights, false);
            go.transform.position = pos;
            if (aim != Vector3.zero) go.transform.rotation = Quaternion.LookRotation(aim);
            var l = go.AddComponent<Light>();
            l.type = type;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.55f;
            l.color = colour ?? Color.white;
            l.lightmapBakeType = LightmapBakeType.Baked;
            l.shadows = LightShadows.Soft;
            l.shadowRadius = radius;
            Bake.Add((l, z));
            return l;
        }

        /// <summary>A realtime light YARG drives from the chart: lights the band, the crowd and gives the room its shine.</summary>
        public Light VenueLight(string name, VenueLightLocation loc, VenueSpotLightLocation spot, Vector3 pos, Vector3 target,
            float intensity, float range, float angle, Color colour, bool shadows)
        {
            var go = new GameObject(name);
            go.transform.SetParent(Lights, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(target - pos);
            var l = go.AddComponent<Light>();
            l.type = LightType.Spot;
            l.intensity = intensity;
            l.range = range;
            l.spotAngle = angle;
            l.innerSpotAngle = angle * 0.6f;
            l.color = colour;
            l.lightmapBakeType = LightmapBakeType.Realtime;
            l.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            var vl = go.AddComponent<VenueLight>();
            var so = new SerializedObject(vl);
            so.FindProperty("<Location>k__BackingField").enumValueIndex = (int) loc;
            so.FindProperty("<IsSpotlight>k__BackingField").boolValue = spot != VenueSpotLightLocation.None;
            so.FindProperty("<SpotlightLocation>k__BackingField").enumValueIndex = (int) spot;
            so.ApplyModifiedPropertiesWithoutUndo();
            return l;
        }

        // ---------- gear ----------

        private Material _black, _alu, _tolex;
        public Material BlackMetal => _black ??= Solid(new Color(0.03f, 0.03f, 0.035f), 0.35f, 0.6f);
        public Material Alu => _alu ??= Solid(new Color(0.62f, 0.63f, 0.65f), 0.55f, 0.9f);
        public Material Tolex => _tolex ??= Tex("leather_red_02", new Color(0.07f, 0.07f, 0.075f), 0.35f);

        /// <summary>A PAR can hanging at <paramref name="hang"/> aimed at <paramref name="target"/>; with lens, beam and bake light.</summary>
        public void Par(Zone z, Vector3 hang, Vector3 target, float beamAngle, float bake, bool beam = true, float beamLen = -1f)
        {
            var lamp = hang + Vector3.down * 0.28f;
            var dir = (target - lamp).normalized;
            Tube(BlackMetal, hang, lamp + Vector3.up * 0.05f, 0.018f, 6);          // hanging bolt
            BoxCentered(BlackMetal, hang, new Vector3(0.08f, 0.1f, 0.12f));        // clamp
            var side = Vector3.Cross(dir, Vector3.up).sqrMagnitude < 1e-3f ? Vector3.right : Vector3.Cross(dir, Vector3.up).normalized;
            Tube(BlackMetal, lamp + side * 0.16f + Vector3.up * 0.06f, lamp + side * 0.16f, 0.012f, 5);   // yoke
            Tube(BlackMetal, lamp - side * 0.16f + Vector3.up * 0.06f, lamp - side * 0.16f, 0.012f, 5);
            Tube(BlackMetal, lamp + side * 0.16f + Vector3.up * 0.06f, lamp - side * 0.16f + Vector3.up * 0.06f, 0.012f, 5);
            MB(BlackMetal, 0f).Tube(lamp - dir * 0.32f, lamp + dir * 0.02f, 0.09f, 0.125f, 16, true);    // can
            MB(Lens(z), 0f).Tube(lamp + dir * 0.02f, lamp + dir * 0.03f, 0.11f, 0.11f, 16, true);      // lens
            float dist = Vector3.Distance(lamp, target);
            if (beam) Beam(z, lamp + dir * 0.03f, dir, beamLen > 0 ? beamLen : dist * 1.1f, beamAngle, 0.1f);
            BakeLight(z, LightType.Spot, lamp + dir * 0.05f, dir, bake, dist * 3f, beamAngle * 1.5f);
        }

        /// <summary>A floor LED bar (front light) at stage level aimed up at the band.</summary>
        public void LedBar(Zone z, Vector3 pos, Vector3 target, float bake)
        {
            var dir = (target - pos).normalized;
            var rot = Quaternion.LookRotation(dir);
            MB(BlackMetal, 0f).Box(Matrix4x4.TRS(pos, rot, Vector3.one), new Vector3(0.9f, 0.09f, 0.1f));
            MB(Lens(z), 0f).Box(Matrix4x4.TRS(pos + dir * 0.051f, rot, Vector3.one), new Vector3(0.84f, 0.05f, 0.005f));
            BakeLight(z, LightType.Spot, pos + dir * 0.08f, dir, bake, 12f, 70f);
        }

        public void BoxCentered(Material m, Vector3 c, Vector3 s) => MB(m, 0f).Box(Matrix4x4.Translate(c), s);

        /// <summary>An open cone of haze light. One object per beam; uv.y runs from the lamp (0) to the end (1).</summary>
        public void Beam(Zone z, Vector3 from, Vector3 dir, float length, float angleDeg, float r0)
        {
            const int sides = 24, rings = 6;
            float r1 = r0 + length * Mathf.Tan(angleDeg * 0.5f * Mathf.Deg2Rad);
            var rot = Quaternion.LookRotation(dir);
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int ring = 0; ring <= rings; ring++)
            {
                float f = ring / (float) rings;
                float r = Mathf.Lerp(r0, r1, f);
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float) sides * Mathf.PI * 2f;
                    var local = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, f * length);
                    v.Add(local);
                    n.Add(new Vector3(Mathf.Cos(a), Mathf.Sin(a), -(r1 - r0) / length).normalized);
                    uv.Add(new Vector2(s / (float) sides, f));
                }
            }
            for (int ring = 0; ring < rings; ring++)
            for (int s = 0; s < sides; s++)
            {
                int i = ring * (sides + 1) + s, j = i + sides + 1;
                t.AddRange(new[] { i, j, i + 1, i + 1, j, j + 1 });
            }
            var mesh = new Mesh { name = $"beam_{_meshes++}" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            Save(mesh, $"beam_{_meshes}.asset");
            var go = new GameObject($"Beam_{z}");
            go.transform.SetParent(Fx, false);
            go.transform.SetPositionAndRotation(from, rot);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r2 = go.AddComponent<MeshRenderer>();
            r2.sharedMaterial = BeamMat(z);
            r2.shadowCastingMode = ShadowCastingMode.Off;
            NoBake.Add(r2);
        }

        /// <summary>A box truss between two points (four chords, zig-zag lacing on every face).</summary>
        public void Truss(Vector3 a, Vector3 b, float size = 0.29f)
        {
            var dir = (b - a).normalized;
            var up = Mathf.Abs(Vector3.Dot(dir, Vector3.up)) > 0.9f ? Vector3.forward : Vector3.up;
            var s1 = Vector3.Cross(dir, up).normalized * size * 0.5f;
            var s2 = Vector3.Cross(dir, s1).normalized * size * 0.5f;
            var corners = new[] { s1 + s2, s1 - s2, -s1 - s2, -s1 + s2 };
            foreach (var c in corners) Tube(Alu, a + c, b + c, 0.024f, 8, false);
            float len = Vector3.Distance(a, b);
            int bays = Mathf.Max(1, Mathf.RoundToInt(len / size));
            for (int i = 0; i < bays; i++)
            {
                var p0 = a + dir * (len * i / bays);
                var p1 = a + dir * (len * (i + 1) / bays);
                for (int k = 0; k < 4; k++)
                {
                    var c0 = corners[k]; var c1 = corners[(k + 1) % 4];
                    if (i % 2 == 0) Tube(Alu, p0 + c0, p1 + c1, 0.01f, 5, false);
                    else Tube(Alu, p0 + c1, p1 + c0, 0.01f, 5, false);
                }
            }
        }

        /// <summary>A speaker or amp cabinet. Front faces -Z rotated by yaw (towards the audience at yaw 0).</summary>
        public void Cabinet(Vector3 baseCentre, Vector3 size, float yaw, Material front, float tiltDeg = 0f, Material body = null)
        {
            var rot = Quaternion.Euler(tiltDeg, yaw, 0);
            var c = baseCentre + rot * new Vector3(0, size.y * 0.5f, 0);
            MB(body ?? Tolex, 0.6f).Box(Matrix4x4.TRS(c, rot, Vector3.one), size);
            var f = c + rot * new Vector3(0, 0, -size.z * 0.5f - 0.004f);
            MB(front, 0f).PlaneUV(Matrix4x4.TRS(f, rot, Vector3.one), new Vector2(size.x - 0.05f, size.y - 0.05f));
            // corner protectors
            foreach (var sx in new[] { -1, 1 })
            foreach (var sy in new[] { -1, 1 })
                MB(BlackMetal, 0f).Box(Matrix4x4.TRS(c + rot * new Vector3(sx * (size.x * 0.5f - 0.02f), sy * (size.y * 0.5f - 0.02f), -size.z * 0.5f + 0.02f), rot, Vector3.one), new Vector3(0.06f, 0.06f, 0.06f));
        }

        /// <summary>A wedge monitor on the stage floor, its sloped grille facing the performer at <paramref name="facing"/>.</summary>
        public void Wedge(Vector3 pos, Vector3 facing, Material grille)
        {
            var dirXZ = facing - pos; dirXZ.y = 0; dirXZ.Normalize();
            var rot = Quaternion.LookRotation(-dirXZ);   // local -Z faces the performer
            var outline = new List<Vector2> { new Vector2(-0.28f, 0), new Vector2(0.28f, 0), new Vector2(0.28f, 0.16f), new Vector2(-0.28f, 0.36f) };
            // Extrude: outline in local XY -> here X = depth (towards the performer is -), Y = height; extruded along width
            var m = Matrix4x4.TRS(pos, rot * Quaternion.Euler(0, 90, 0), Vector3.one);
            MB(Tolex, 0.6f).Extrude(m, outline, 0.62f);
            var slopeMid = pos + rot * new Vector3(0, 0.26f, 0.0f) + Vector3.up * 0.0f;
            var slopeRot = rot * Quaternion.Euler(-30f, 0, 0);
            MB(grille, 0f).PlaneUV(Matrix4x4.TRS(slopeMid + rot * new Vector3(0, 0.0f, -0.01f), slopeRot, Vector3.one), new Vector2(0.56f, 0.5f));
        }

        // ---------- band slots, markers ----------

        public Transform Slot(string posName, VenueCharacter.CharacterType type, Vector3 pos, Vector3 charLocal)
        {
            var p = Child(Band, posName);
            p.position = pos;
            p.rotation = Quaternion.Euler(0, 180, 0);
            var go = new GameObject(type.ToString());
            go.transform.SetParent(p, false);
            go.transform.localPosition = charLocal;
            var anim = go.AddComponent<Animator>();
            anim.applyRootMotion = false;
            anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            anim.runtimeAnimatorController = YARG.Venue.Instruments.CharacterAnimationDefaults.LoadController(type, YARG.Venue.Instruments.CharacterAnimationDefaults.GENRE, out _);
            var vc = go.AddComponent<VenueCharacter>();
            vc.Type = type;
            return p;
        }

        public Transform Target(string name, Vector3 pos)
        {
            var t = Child(Targets, name);
            t.position = pos;
            return t;
        }

        public TextMeshPro Text(Transform parent, string name, string text, Vector3 pos, Quaternion rot, float height, float width, Color face, float glow = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, rot);
            var tmp = go.AddComponent<TextMeshPro>();
            if (tmp.font == null) tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 1f;
            tmp.fontSizeMax = height * 10f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = FontStyles.Bold;
            tmp.color = Color.white;
            tmp.rectTransform.sizeDelta = new Vector2(width, height);
            var mat = new Material(tmp.fontSharedMaterial);
            mat.SetColor("_FaceColor", face * (glow > 0 ? glow : 1f));
            if (glow > 0)
            {
                mat.EnableKeyword("GLOW_ON");
                mat.SetColor("_GlowColor", face);
                mat.SetFloat("_GlowPower", 0.6f);
                mat.SetFloat("_GlowOuter", 0.5f);
            }
            tmp.fontSharedMaterial = Save(mat, $"text_{name}.mat");
            NoBake.Add(go.GetComponent<Renderer>());
            return tmp;
        }
    }

    /// <summary>
    /// Build-time sightline checks for a venue's cameras. While alive, the room's static/opaque mesh renderers carry
    /// temporary MeshColliders; Dispose removes them. Use: using (var s = new BCC_Sightline(c.Room, c.Band, c.Crowd)) ...
    /// </summary>
    public sealed class BCC_Sightline : IDisposable
    {
        private readonly List<MeshCollider> _added = new List<MeshCollider>();
        private readonly HashSet<Collider> _ours = new HashSet<Collider>();

        public BCC_Sightline(Transform room, params Transform[] exclude)
        {
            foreach (var r in room.GetComponentsInChildren<MeshRenderer>(false))
            {
                if (!r.enabled) continue;
                // baked (static) geometry, plus anything else opaque (unbaked metal like the pillars); not beams or glass
                bool baked = GameObjectUtility.GetStaticEditorFlags(r.gameObject).HasFlag(StaticEditorFlags.ContributeGI);
                if (!baked && r.sharedMaterials.All(m => m == null || m.renderQueue >= 2500)) continue;
                if (exclude.Any(e => e != null && r.transform.IsChildOf(e))) continue;
                var mf = r.GetComponent<MeshFilter>();
                if (mf == null || mf.sharedMesh == null || r.GetComponent<Collider>() != null) continue;
                var mc = r.gameObject.AddComponent<MeshCollider>();
                mc.sharedMesh = mf.sharedMesh;
                _added.Add(mc); _ours.Add(mc);
            }
            Physics.SyncTransforms();
        }

        public void Dispose()
        {
            foreach (var mc in _added) if (mc != null) Object.DestroyImmediate(mc);
            _added.Clear(); _ours.Clear();
        }

        /// <summary>The nearest piece of room geometry on the line from -> to, ignoring hits within ignoreNearTarget of `to`.</summary>
        public Collider Blocker(Vector3 from, Vector3 to, float ignoreNearTarget = 0.3f)
        {
            var d = to - from; float len = d.magnitude;
            if (len < 1e-3f) return null;
            bool back = Physics.queriesHitBackfaces;
            Physics.queriesHitBackfaces = true;      // a camera inside a mesh is blocked too
            try
            {
                Collider best = null; float bestD = float.MaxValue;
                foreach (var h in Physics.RaycastAll(from, d / len, len, ~0, QueryTriggerInteraction.Ignore))
                    if (_ours.Contains(h.collider) && (h.point - to).magnitude > ignoreNearTarget && h.distance < bestD) { best = h.collider; bestD = h.distance; }
                return best;
            }
            finally { Physics.queriesHitBackfaces = back; }
        }

        /// <summary>
        /// Makes the line cam -> aim clear, nudging cam up, sideways or towards the aim by up to maxMove if it's blocked.
        /// clamp keeps nudged positions legal (room bounds, min heights). Returns false (and the blocker) if no nudge helps.
        /// </summary>
        public bool Clear(ref Vector3 cam, Vector3 aim, Func<Vector3, Vector3> clamp, out Collider blocker, float spreadDeg = 0f, float maxMove = 1.5f, float step = 0.15f)
        {
            blocker = Fan(cam, aim, spreadDeg);
            if (blocker == null) return true;
            var toward = (aim - cam).normalized;
            var flat = new Vector3(toward.x, 0, toward.z);
            var side = flat.sqrMagnitude > 1e-4f ? Vector3.Cross(Vector3.up, flat).normalized : Vector3.right;
            var dirs = new[]
            {
                Vector3.up, side, -side, toward, (Vector3.up + side).normalized, (Vector3.up - side).normalized,
                (Vector3.up + toward).normalized, (side + toward).normalized, (-side + toward).normalized,
            };
            for (float s = step; s <= maxMove + 1e-3f; s += step)
                foreach (var dir in dirs)
                {
                    var q = clamp(cam + dir * s);
                    if ((q - cam).sqrMagnitude < 0.0025f || (q - cam).magnitude > maxMove + 0.01f) continue;
                    if (Fan(q, aim, spreadDeg) == null) { cam = q; return true; }
                }
            return false;
        }

        /// <summary>
        /// The line cam -> aim plus, if spreadDeg > 0, rays turned by +-spreadDeg left/right and up (the subject's
        /// surroundings in frame). Side rays are as long as the centre line; their last 15% is ignored (the set behind the band).
        /// </summary>
        // dense enough that a 0.3 m pillar can't slip between rays in a wide shot
        private static readonly (float, float)[] Grid =
            (from y in new[] { -1f, -0.5f, 0f, 0.5f, 1f } from p in new[] { -1f, -0.5f, 0f } where y != 0 || p != 0 select (y, p)).ToArray();

        public Collider Fan(Vector3 cam, Vector3 aim, float spreadDeg)
        {
            var hit = Blocker(cam, aim);
            if (hit != null || spreadDeg <= 0f) return hit;
            var d = aim - cam; float len = d.magnitude;
            var rot = Quaternion.LookRotation(d);
            foreach (var (yaw, pitch) in Grid)
            {
                var end = cam + rot * Quaternion.Euler(pitch * spreadDeg, yaw * spreadDeg, 0) * Vector3.forward * len;
                hit = Blocker(cam, end, Mathf.Max(0.3f, len * 0.15f));
                if (hit != null) return hit;
            }
            return null;
        }

        public static string Name(Collider col) => col == null ? "-" : (col.transform.parent != null ? col.transform.parent.name + "/" : "") + col.name;

        /// <summary>
        /// Removes crowd markers ("CP", a ~personHeight person standing on each) that would stand in a camera's line of sight:
        /// within laneRadius (horizontally) of the line cam -> aim where the person rises above the line, and within
        /// underRadius under or just in front of in-crowd cameras. Then re-deals the survivors front-first into the groups.
        /// </summary>
        public static int ClearCrowdLanes(Transform crowd, IEnumerable<(Vector3 Cam, Vector3 Aim, bool InCrowd)> shots,
            float laneRadius = 0.5f, float underRadius = 0.6f, float personHeight = 1.85f)
        {
            var groups = crowd.Cast<Transform>().Where(g => g.name.StartsWith("CareerCrowd_")).OrderBy(g => g.name.Length).ThenBy(g => g.name).ToList();
            var markers = groups.SelectMany(g => g.Cast<Transform>()).Where(t => t.name == "CP").ToList();
            var dead = new HashSet<Transform>();
            float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
            foreach (var (cam, aim, inCrowd) in shots)
            {
                var fwd = aim - cam; fwd.y = 0; fwd = fwd.sqrMagnitude > 1e-4f ? fwd.normalized : Vector3.zero;
                foreach (var m in markers)
                {
                    if (dead.Contains(m)) continue;
                    var mp = m.position; float top = mp.y + personHeight;
                    if (inCrowd && (Flat(mp, cam) < underRadius || Flat(mp, cam + fwd * underRadius) < underRadius)) { dead.Add(m); continue; }
                    for (int i = 0; i <= 64; i++)
                    {
                        var l = Vector3.Lerp(cam, aim, i / 64f);
                        if (l.y < top && Flat(mp, l) < laneRadius) { dead.Add(m); break; }
                    }
                }
            }
            foreach (var m in dead) Object.DestroyImmediate(m.gameObject);
            var alive = markers.Where(m => !dead.Contains(m)).OrderByDescending(m => m.position.z).ToList();
            for (int i = 0; i < alive.Count && groups.Count > 0; i++)
            {
                alive[i].SetParent(groups[Mathf.Min(groups.Count - 1, i * groups.Count / alive.Count)], true);
                alive[i].SetAsLastSibling();
            }
            return dead.Count;
        }
    }
}
