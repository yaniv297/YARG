using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BandCareerVenues
{
    /// <summary>
    /// Materials, the people palette and the Poly Haven props. Everything here is saved as assets under
    /// <see cref="SharedFolder"/>, because a venue bundle can only carry what exists as an asset.
    /// </summary>
    public static class BCV_Art
    {
        public const string ArtFolder = "Assets/BandCareerVenueArt";
        public const string BuildFolder = "Assets/BandCareerVenueBuild";
        public const string SharedFolder = BuildFolder + "/Shared";
        private const string TexFolder = ArtFolder + "/PolyHaven/textures";
        private const string ModelFolder = ArtFolder + "/PolyHaven/models";

        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static Shader _lit;
        private static Texture2D _palette;

        // ---------- palette ----------

        public const int PaletteCols = 16;
        public const int PaletteRows = 8;
        private const int Cell = 4;

        public static readonly Color[] Skin =
        {
            C(0.96f, 0.80f, 0.69f), C(0.92f, 0.72f, 0.58f), C(0.85f, 0.64f, 0.49f), C(0.76f, 0.55f, 0.40f),
            C(0.65f, 0.45f, 0.31f), C(0.52f, 0.34f, 0.22f), C(0.40f, 0.26f, 0.17f), C(0.29f, 0.19f, 0.13f),
        };

        public static readonly Color[] Hair =
        {
            C(0.05f, 0.04f, 0.04f), C(0.18f, 0.11f, 0.07f), C(0.33f, 0.21f, 0.12f), C(0.48f, 0.22f, 0.10f),
            C(0.80f, 0.66f, 0.40f), C(0.60f, 0.60f, 0.62f), C(0.75f, 0.10f, 0.12f), C(0.25f, 0.45f, 0.85f),
        };

        // Row 2: everyday tops. Row 3: louder ones.
        public static readonly Color[] TopsA =
        {
            C(0.04f, 0.04f, 0.05f), C(0.18f, 0.18f, 0.20f), C(0.90f, 0.90f, 0.88f), C(0.55f, 0.55f, 0.57f),
            C(0.10f, 0.13f, 0.30f), C(0.70f, 0.08f, 0.08f), C(0.38f, 0.06f, 0.10f), C(0.10f, 0.30f, 0.16f),
            C(0.36f, 0.38f, 0.18f), C(0.80f, 0.60f, 0.12f), C(0.88f, 0.84f, 0.72f), C(0.40f, 0.26f, 0.15f),
            C(0.30f, 0.42f, 0.62f), C(0.52f, 0.70f, 0.88f), C(0.36f, 0.18f, 0.50f), C(0.90f, 0.42f, 0.10f),
        };

        public static readonly Color[] TopsB =
        {
            C(1.00f, 0.20f, 0.60f), C(0.10f, 0.85f, 0.95f), C(0.55f, 0.95f, 0.20f), C(1.00f, 0.90f, 0.15f),
            C(0.95f, 0.15f, 0.15f), C(0.15f, 0.35f, 1.00f), C(0.75f, 0.60f, 0.95f), C(0.05f, 0.55f, 0.55f),
            C(1.00f, 0.50f, 0.45f), C(0.60f, 0.95f, 0.80f), C(0.12f, 0.12f, 0.12f), C(0.55f, 0.25f, 0.70f),
            C(0.72f, 0.52f, 0.28f), C(0.50f, 0.08f, 0.06f), C(0.20f, 0.36f, 0.20f), C(0.16f, 0.10f, 0.07f),
        };

        public static readonly Color[] Trousers =
        {
            C(0.10f, 0.14f, 0.26f), C(0.22f, 0.32f, 0.50f), C(0.48f, 0.58f, 0.72f), C(0.05f, 0.05f, 0.06f),
            C(0.32f, 0.32f, 0.34f), C(0.55f, 0.48f, 0.34f), C(0.34f, 0.22f, 0.14f), C(0.25f, 0.28f, 0.16f),
        };

        public static readonly Color[] Shoes =
        {
            C(0.05f, 0.05f, 0.05f), C(0.92f, 0.92f, 0.90f), C(0.30f, 0.18f, 0.10f), C(0.40f, 0.40f, 0.42f),
            C(0.70f, 0.10f, 0.10f), C(0.62f, 0.45f, 0.28f), C(0.12f, 0.14f, 0.28f), C(0.15f, 0.12f, 0.10f),
        };

        /// <summary>Row 6: things, not people.</summary>
        public static readonly Color[] Things =
        {
            C(0.75f, 0.76f, 0.78f), C(0.12f, 0.12f, 0.13f), C(0.85f, 0.65f, 0.25f), C(0.92f, 0.90f, 0.84f),
            C(0.02f, 0.02f, 0.02f), C(0.65f, 0.05f, 0.05f), C(0.75f, 0.52f, 0.30f), C(0.32f, 0.18f, 0.09f),
            C(0.70f, 0.52f, 0.20f), C(0.80f, 0.35f, 0.08f), C(0.97f, 0.97f, 0.97f), C(0.10f, 0.25f, 0.70f),
            C(0.08f, 0.40f, 0.20f), C(0.85f, 0.88f, 0.90f), C(0.03f, 0.03f, 0.04f), C(0.80f, 0.50f, 0.10f),
        };

        public static class Thing
        {
            public const int Chrome = 0, DarkMetal = 1, Gold = 2, Cream = 3, Black = 4, Red = 5, WoodLight = 6,
                WoodDark = 7, Bronze = 8, Sunburst = 9, White = 10, Blue = 11, Green = 12, Cup = 13, Phone = 14,
                Amber = 15;
        }

        private static Color C(float r, float g, float b) => new Color(r, g, b, 1f);

        public static Vector2 Uv(int col, int row)
        {
            float w = PaletteCols * Cell, h = PaletteRows * Cell;
            return new Vector2((col * Cell + Cell * 0.5f) / w, (row * Cell + Cell * 0.5f) / h);
        }

        public static Vector2 SkinUv(int i) => Uv(i, 0);
        public static Vector2 HairUv(int i) => Uv(i, 1);
        public static Vector2 TopUv(int i) => i < 16 ? Uv(i, 2) : Uv(i - 16, 3);
        public static Vector2 TrouserUv(int i) => Uv(i, 4);
        public static Vector2 ShoeUv(int i) => Uv(i, 5);
        public static Vector2 ThingUv(int i) => Uv(i, 6);

        public static Texture2D Palette()
        {
            if (_palette != null)
            {
                return _palette;
            }

            string path = SharedFolder + "/palette.png";
            var tex = new Texture2D(PaletteCols * Cell, PaletteRows * Cell, TextureFormat.RGBA32, false);
            var rows = new[] { Skin, Hair, TopsA, TopsB, Trousers, Shoes, Things, Things };
            for (int r = 0; r < PaletteRows; r++)
            {
                for (int c = 0; c < PaletteCols; c++)
                {
                    Color col = c < rows[r].Length ? rows[r][c] : Color.magenta;
                    for (int y = 0; y < Cell; y++)
                    {
                        for (int x = 0; x < Cell; x++)
                        {
                            tex.SetPixel(c * Cell + x, r * Cell + y, col);
                        }
                    }
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = (TextureImporter) AssetImporter.GetAtPath(path);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
            _palette = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return _palette;
        }

        // ---------- preparing the downloaded art ----------

        /// <summary>Sets import settings on the Poly Haven files once (normal maps, sizes).</summary>
        public static void PrepareArt()
        {
            Directory.CreateDirectory(SharedFolder);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var changed = new List<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { ArtFolder + "/PolyHaven" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    continue;
                }

                string file = Path.GetFileNameWithoutExtension(path).ToLowerInvariant();
                bool normal = file.Contains("_nor");
                bool data = file.Contains("rough") || file.Contains("metal") || file.Contains("_arm");
                bool dirty = false;
                if (normal && importer.textureType != TextureImporterType.NormalMap)
                {
                    importer.textureType = TextureImporterType.NormalMap;
                    dirty = true;
                }

                if (data && importer.sRGBTexture)
                {
                    importer.sRGBTexture = false;
                    dirty = true;
                }

                if (importer.maxTextureSize != 1024)
                {
                    importer.maxTextureSize = 1024;
                    dirty = true;
                }

                if (dirty)
                {
                    changed.Add(path);
                    importer.SaveAndReimport();
                }
            }

            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = AssetImporter.GetAtPath(path) as ModelImporter;
                if (importer == null)
                {
                    continue;
                }

                if (importer.importAnimation || importer.importCameras || importer.importLights ||
                    importer.materialLocation != ModelImporterMaterialLocation.InPrefab)
                {
                    importer.importAnimation = false;
                    importer.importCameras = false;
                    importer.importLights = false;
                    importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
                    importer.SaveAndReimport();
                }
            }

            Debug.Log($"[BCV] Art prepared, {changed.Count} textures reimported");
        }

        // ---------- materials ----------

        private static Shader LitShader => _lit != null ? _lit : (_lit = Shader.Find("Universal Render Pipeline/Lit"));

        private static Material Save(string key, Material mat)
        {
            string safe = string.Concat(key.Select(ch => char.IsLetterOrDigit(ch) || ch == '_' ? ch : '_'));
            string path = $"{SharedFolder}/m_{safe}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                existing.shader = mat.shader;
                existing.CopyPropertiesFromMaterial(mat);
                existing.shaderKeywords = mat.shaderKeywords;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mat);
                mat = existing;
            }
            else
            {
                mat.name = "m_" + safe;
                AssetDatabase.CreateAsset(mat, path);
            }

            Cache[key] = mat;
            return mat;
        }

        private static string Key(string kind, Color c, params float[] f) =>
            kind + "_" + ColorUtility.ToHtmlStringRGBA(c) + "_" + string.Join("_", f.Select(x => Mathf.RoundToInt(x * 100)));

        /// <summary>A Poly Haven texture set as a URP Lit material, tinted.</summary>
        public static Material Tex(string id, Color tint, float smoothness = 0.2f, float normal = 1f, float metallic = 0f)
        {
            string key = Key("tex_" + id, tint, smoothness, normal, metallic);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            string folder = $"{TexFolder}/{id}";
            var diff = FindTexture(folder, "_diff");
            var nor = FindTexture(folder, "_nor");
            var mat = new Material(LitShader);
            if (diff != null)
            {
                mat.SetTexture("_BaseMap", diff);
            }
            else
            {
                Debug.LogWarning("[BCV] Missing texture set " + id);
            }

            mat.SetColor("_BaseColor", tint);
            if (nor != null && normal > 0f)
            {
                mat.SetTexture("_BumpMap", nor);
                mat.SetFloat("_BumpScale", normal);
                mat.EnableKeyword("_NORMALMAP");
            }

            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            return Save(key, mat);
        }

        public static Material Tex(string id) => Tex(id, Color.white);

        private static Texture2D FindTexture(string folder, string tag)
        {
            if (!Directory.Exists(folder))
            {
                return null;
            }

            foreach (var file in Directory.GetFiles(folder))
            {
                string name = Path.GetFileName(file).ToLowerInvariant();
                if (name.EndsWith(".meta") || !name.Contains(tag))
                {
                    continue;
                }

                var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(file.Replace('\\', '/'));
                if (tex != null)
                {
                    return tex;
                }
            }

            return null;
        }

        /// <summary>A plain URP Lit colour.</summary>
        public static Material Solid(Color c, float smoothness = 0.3f, float metallic = 0f)
        {
            string key = Key("solid", c, smoothness, metallic);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mat = new Material(LitShader);
            mat.SetColor("_BaseColor", c);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            mat.enableInstancing = true;
            return Save(key, mat);
        }

        /// <summary>The people/instrument palette as a lit material.</summary>
        public static Material People()
        {
            const string key = "people";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mat = new Material(LitShader);
            mat.SetTexture("_BaseMap", Palette());
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.25f);
            mat.SetFloat("_Metallic", 0f);
            mat.enableInstancing = true;
            return Save(key, mat);
        }

        /// <summary>The palette again but shiny (instruments, hardware).</summary>
        public static Material Gear()
        {
            const string key = "gear";
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mat = new Material(LitShader);
            mat.SetTexture("_BaseMap", Palette());
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", 0.7f);
            mat.SetFloat("_Metallic", 0.35f);
            return Save(key, mat);
        }

        public static Material Glow(Color hdr, float pulse = 0f)
        {
            string key = Key("glow", hdr, hdr.maxColorComponent, pulse);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mat = new Material(BCV_Shaders.Find(BCV_Shaders.Glow));
            mat.SetColor("_Color", hdr);
            mat.SetFloat("_Pulse", pulse);
            return Save(key, mat);
        }

        public static Material Beam(Color c, float intensity)
        {
            string key = Key("beam", c, intensity);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mat = new Material(BCV_Shaders.Find(BCV_Shaders.Beam));
            mat.SetColor("_Color", c);
            mat.SetFloat("_Intensity", intensity);
            mat.renderQueue = 3010;
            return Save(key, mat);
        }

        public static Material Screen(float aspect)
        {
            string key = Key("screen", Color.white, aspect);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mat = new Material(BCV_Shaders.Find(BCV_Shaders.Screen));
            mat.SetTexture("_Yarg_AlbumCover", ScreenFallback());
            mat.SetFloat("_Aspect", aspect);
            mat.SetFloat("_Pixels", aspect > 1.2f ? 110 : 64);
            return Save(key, mat);
        }

        public static Material Sky(Color zenith, Color horizon, Color glow)
        {
            string key = Key("sky", zenith) + ColorUtility.ToHtmlStringRGB(horizon) + ColorUtility.ToHtmlStringRGB(glow);
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            var mat = new Material(BCV_Shaders.Find(BCV_Shaders.Sky));
            mat.SetColor("_Zenith", zenith);
            mat.SetColor("_Horizon", horizon);
            mat.SetColor("_Glow", glow);
            return Save(key, mat);
        }

        /// <summary>What an LED wall shows before YARG hands it the album art (and in the previews).</summary>
        private static Texture2D ScreenFallback()
        {
            string path = SharedFolder + "/screen_fallback.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null)
            {
                return existing;
            }

            const int size = 128;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float) size, v = y / (float) size;
                    float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f));
                    float ring = Mathf.Abs(Mathf.Sin(d * 28f)) > 0.75f ? 1f : 0.15f;
                    var a = new Color(0.95f, 0.25f, 0.55f);
                    var b = new Color(0.15f, 0.45f, 1.0f);
                    tex.SetPixel(x, y, Color.Lerp(a, b, v) * ring * Mathf.Clamp01(1.3f - d * 1.6f));
                }
            }

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- Poly Haven props ----------

        /// <summary>The biggest dimension of each prop in metres (Poly Haven's listed size), used to fix FBX units.</summary>
        private static readonly Dictionary<string, float> PropSize = new Dictionary<string, float>
        {
            { "bar_chair_round_01", 0.75f }, { "metal_stool_01", 0.88f }, { "round_wooden_table_01", 1.40f },
            { "Chandelier_02", 0.85f }, { "lantern_chandelier_01", 0.88f }, { "caged_hanging_light", 1.16f },
            { "hanging_industrial_lamp", 1.36f }, { "mounted_fluorescent_lights", 0.91f },
            { "modular_industrial_pipes_01", 1.95f }, { "dartboard", 0.45f }, { "hanging_picture_frame_01", 0.84f },
            { "hanging_picture_frame_02", 0.75f }, { "Barrel_01", 0.88f }, { "trashbag", 0.57f },
            { "wooden_crate_01", 0.83f }, { "plastic_crate_01", 0.41f }, { "industrial_wall_lamp", 0.43f },
            { "Sofa_01", 1.57f }, { "painted_wooden_bench", 1.16f }, { "wine_bottles_01", 0.68f },
            { "flood_lights", 4.61f },
        };

        private static readonly Dictionary<string, GameObject> ModelCache = new Dictionary<string, GameObject>();

        /// <summary>
        /// Places a Poly Haven prop, its materials rebuilt as URP Lit from the downloaded textures, scaled to its real size.
        /// Returns null (and logs) when the prop isn't downloaded, so a missing prop never stops a build.
        /// </summary>
        public static GameObject Prop(string id, Transform parent, Vector3 position, float yaw, float scale = 1f)
        {
            if (!ModelCache.TryGetValue(id, out var model) || model == null)
            {
                string folder = $"{ModelFolder}/{id}";
                string fbx = Directory.Exists(folder)
                    ? Directory.GetFiles(folder, "*.fbx").Select(p => p.Replace('\\', '/')).FirstOrDefault()
                    : null;
                model = fbx != null ? AssetDatabase.LoadAssetAtPath<GameObject>(fbx) : null;
                ModelCache[id] = model;
            }

            if (model == null)
            {
                Debug.LogWarning("[BCV] Prop not available: " + id);
                return null;
            }

            var go = (GameObject) Object.Instantiate(model);
            go.name = id;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    mats[i] = PropMaterial(id, mats[i] != null ? mats[i].name : id);
                }

                r.sharedMaterials = mats;
                r.shadowCastingMode = ShadowCastingMode.Off;
            }

            // Fix the size from the listed real size
            if (PropSize.TryGetValue(id, out float real))
            {
                var b = Bounds(go);
                float biggest = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (biggest > 1e-4f)
                {
                    float k = real / biggest;
                    if (k < 0.8f || k > 1.25f)
                    {
                        go.transform.localScale = Vector3.one * k;
                    }
                }
            }

            go.transform.localScale *= scale;
            // Sit it on the floor at the position
            var bounds = Bounds(go);
            var pivotOffset = go.transform.position - bounds.center;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            go.transform.position = parent.TransformPoint(position) +
                go.transform.localRotation * new Vector3(pivotOffset.x, 0, pivotOffset.z) +
                Vector3.up * (pivotOffset.y + bounds.extents.y);
            return go;
        }

        /// <summary>Places a prop hanging with its top at the given point.</summary>
        public static GameObject HangProp(string id, Transform parent, Vector3 top, float yaw, float scale = 1f)
        {
            var go = Prop(id, parent, top, yaw, scale);
            if (go == null)
            {
                return null;
            }

            var b = Bounds(go);
            go.transform.position += Vector3.down * b.size.y;
            return go;
        }

        public static Bounds Bounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0)
            {
                return new Bounds(go.transform.position, Vector3.zero);
            }

            var b = renderers[0].bounds;
            foreach (var r in renderers)
            {
                b.Encapsulate(r.bounds);
            }

            return b;
        }

        private static Material PropMaterial(string id, string slot)
        {
            string key = "prop_" + id + "_" + slot;
            if (Cache.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            string folder = $"{ModelFolder}/{id}/textures";
            string slotLower = slot.ToLowerInvariant();
            Texture2D diff = null, nor = null;
            if (Directory.Exists(folder))
            {
                var files = Directory.GetFiles(folder).Where(f => !f.EndsWith(".meta")).Select(f => f.Replace('\\', '/'))
                    .ToList();
                // The most specific texture set whose prefix the slot name matches
                string best = null;
                foreach (var f in files.Where(f => Path.GetFileName(f).ToLowerInvariant().Contains("_diff")))
                {
                    string prefix = Path.GetFileName(f).ToLowerInvariant();
                    prefix = prefix.Substring(0, prefix.IndexOf("_diff"));
                    if (slotLower.StartsWith(prefix) || prefix == id.ToLowerInvariant())
                    {
                        if (best == null || (slotLower.StartsWith(prefix) && prefix.Length > best.Length))
                        {
                            best = prefix;
                        }
                    }
                }

                if (best != null)
                {
                    string d = files.FirstOrDefault(f => Path.GetFileName(f).ToLowerInvariant().StartsWith(best + "_diff"));
                    string n = files.FirstOrDefault(f => Path.GetFileName(f).ToLowerInvariant().StartsWith(best + "_nor"));
                    if (d != null) diff = AssetDatabase.LoadAssetAtPath<Texture2D>(d);
                    if (n != null) nor = AssetDatabase.LoadAssetAtPath<Texture2D>(n);
                }
            }

            var mat = new Material(LitShader);
            bool glass = slotLower.Contains("glass");
            if (diff != null)
            {
                mat.SetTexture("_BaseMap", diff);
            }

            mat.SetColor("_BaseColor", glass ? new Color(0.9f, 0.85f, 0.7f) : Color.white);
            if (nor != null)
            {
                mat.SetTexture("_BumpMap", nor);
                mat.EnableKeyword("_NORMALMAP");
            }

            mat.SetFloat("_Smoothness", glass ? 0.9f : 0.35f);
            if (glass)
            {
                // Lamp glass glows a little instead of being see-through
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", new Color(1.6f, 1.2f, 0.7f));
                mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }

            return Save(key, mat);
        }
    }
}
