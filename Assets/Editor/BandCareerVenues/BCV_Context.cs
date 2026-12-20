using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BandCareerVenues
{
    /// <summary>
    /// Everything one venue build shares: the spec, the root, random numbers, where its assets are saved, and the
    /// builders that collect geometry per material until <see cref="Flush"/> turns them into objects.
    /// </summary>
    public sealed class VenueContext
    {
        public readonly VenueSpec S;
        public readonly Transform Root;
        public readonly Rng Rng;
        public readonly string Folder;

        public Transform Set, StageT, BandT, CrowdT, LightsT, CamerasT, ManagersT;

        // Layout, filled in by the room and stage steps
        public float ZFront;            // stage front edge
        public float ZBack;             // stage back edge (back wall)
        public float AudienceBack;      // where the audience floor ends at the back
        public float RiserH;
        public Vector3 BandCentre;      // a point in the middle of the band at chest height
        public readonly Dictionary<string, Vector3> Slots = new Dictionary<string, Vector3>();
        public readonly Dictionary<string, Transform> SlotT = new Dictionary<string, Transform>();
        public readonly List<Rect> NoCrowd = new List<Rect>();    // xz rectangles people mustn't stand in
        public float TrussY;
        public Rect BalconyArea;        // xz area of the back balcony (empty when there is none)
        public float BalconyY, BalconyDepth;
        public int BalconySteps;
        public float ProsceniumTop;
        public readonly List<(Vector3 at, Vector3 aim, Color c)> BeamSources = new List<(Vector3, Vector3, Color)>();

        private Mesh _container;
        private int _meshCount;
        private readonly Dictionary<Material, MeshBuilder> _byMaterial = new Dictionary<Material, MeshBuilder>();
        private readonly Dictionary<Color, MeshBuilder> _glow = new Dictionary<Color, MeshBuilder>();
        private MeshBuilder _gear, _matte;

        public bool Outdoor => S.Kind == "festival";
        public int VenueLayer { get; }

        public VenueContext(VenueSpec spec, Transform root)
        {
            S = spec;
            Root = root;
            Rng = new Rng(spec.Seed * 7919 + 17);
            Folder = BCV_Art.BuildFolder + "/" + spec.Id;
            if (AssetDatabase.IsValidFolder(Folder))
            {
                AssetDatabase.DeleteAsset(Folder);
            }

            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            VenueLayer = LayerMask.NameToLayer("Venue");
            Set = Child(root, "Set");
            StageT = Child(root, "Stage");
            BandT = Child(root, "Band");
            CrowdT = Child(root, "Crowd");
            LightsT = Child(root, "Lights");
            CamerasT = Child(root, "Cameras");
            ManagersT = Child(root, "Managers");
        }

        public static Transform Child(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        /// <summary>Saves a mesh into the venue's mesh file so the bundle can carry it.</summary>
        public Mesh SaveMesh(Mesh mesh)
        {
            mesh.name = $"{_meshCount++:000}_{mesh.name}";
            if (_container == null)
            {
                _container = mesh;
                AssetDatabase.CreateAsset(mesh, Folder + "/meshes.asset");
            }
            else
            {
                AssetDatabase.AddObjectToAsset(mesh, _container);
            }

            return mesh;
        }

        public T SaveAsset<T>(T asset, string file) where T : Object
        {
            AssetDatabase.CreateAsset(asset, Folder + "/" + file);
            return asset;
        }

        /// <summary>Makes an object from a builder right away (things that need their own transform).</summary>
        public GameObject Obj(Transform parent, string name, MeshBuilder mb, Material mat, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (mb == null || mb.IsEmpty)
            {
                return go;
            }

            go.AddComponent<MeshFilter>().sharedMesh = SaveMesh(mb.ToMesh(name));
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }

        /// <summary>World-UV geometry for a material, merged with everything else using it.</summary>
        public MeshBuilder Tex(Material mat, float tile = 2f)
        {
            if (!_byMaterial.TryGetValue(mat, out var mb))
            {
                mb = new MeshBuilder();
                _byMaterial[mat] = mb;
            }

            mb.Tile = tile;
            return mb;
        }

        /// <summary>Shiny palette geometry (instruments, gear, hardware).</summary>
        public MeshBuilder Gear => _gear ??= new MeshBuilder();

        /// <summary>Matte palette geometry (furniture, posters).</summary>
        public MeshBuilder Matte => _matte ??= new MeshBuilder();

        /// <summary>Glowing geometry of one colour (HDR).</summary>
        public MeshBuilder Glow(Color c)
        {
            if (!_glow.TryGetValue(c, out var mb))
            {
                mb = new MeshBuilder();
                _glow[c] = mb;
            }

            return mb;
        }

        /// <summary>Turns every pending builder into objects under Set.</summary>
        public void Flush()
        {
            int i = 0;
            foreach (var kv in _byMaterial)
            {
                Obj(Set, "surface_" + (i++) + "_" + kv.Key.name, kv.Value, kv.Key, true);
            }

            _byMaterial.Clear();
            if (_gear != null) Obj(Set, "gear", _gear, BCV_Art.Gear(), true);
            if (_matte != null) Obj(Set, "furniture", _matte, BCV_Art.People(), true);
            _gear = null;
            _matte = null;
            i = 0;
            foreach (var kv in _glow)
            {
                Obj(Set, "glow_" + (i++), kv.Value, BCV_Art.Glow(kv.Key));
            }

            _glow.Clear();
        }

        /// <summary>Everything on the Venue layer, so the venue's cameras and lights see it and the game's don't.</summary>
        public void SetLayers()
        {
            foreach (var t in Root.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.layer = VenueLayer;
            }
        }

        public bool Blocked(Vector2 xz, float margin = 0f)
        {
            foreach (var r in NoCrowd)
            {
                if (xz.x > r.xMin - margin && xz.x < r.xMax + margin && xz.y > r.yMin - margin && xz.y < r.yMax + margin)
                {
                    return true;
                }
            }

            return false;
        }

        public void Block(float x0, float z0, float x1, float z1)
        {
            NoCrowd.Add(Rect.MinMaxRect(Mathf.Min(x0, x1), Mathf.Min(z0, z1), Mathf.Max(x0, x1), Mathf.Max(z0, z1)));
        }
    }
}
