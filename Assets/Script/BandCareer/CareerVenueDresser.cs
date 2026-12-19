using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Animations;
using UnityEngine.ResourceManagement.AsyncOperations;
using YARG.Core.Logging;

namespace BandCareer.Game
{
    /// <summary>
    /// Dresses a Band Career venue right after the game instantiates it. Our venue bundles hold the room, the lights, the
    /// cameras and empty markers; the people and the drum kit come from YARG's own downloaded Festival venue, so they
    /// look and move exactly like YARG's (nothing of theirs is copied into our files).
    /// <list type="bullet">
    /// <item>every transform named <c>CP</c> under <c>Crowd/CareerCrowd_25.._100</c> gets one of YARG's crowd people;
    /// groups switch on front first by <see cref="CrowdFill"/></item>
    /// <item><c>CareerDrumKit</c> (a sibling of the drummer slot) gets YARG's drum kit and the drummer rigged to it, at
    /// YARG's own offsets; the marker's stand-in kit and our empty Drums slot are removed</item>
    /// <item><see cref="CareerZoneLights"/> is added, so baked light zones follow the chart's lighting cues</item>
    /// </list>
    /// </summary>
    public static class CareerVenueDresser
    {
        private const string SourceVenueKey = "Venue/Festival";
        private const string CrowdPath = "Stage/Crowd";
        private const string KitPath = "Stage/Band/drumpos/drums";
        private const string DrummerPath = "Stage/Band/drumpos/drummer";

        /// <summary>How full the room is, 0 to 1. Set by career code before the gig; 1 = every crowd group.</summary>
        public static float CrowdFill = 1f;

        public static bool IsCareerVenue(GameObject venue) =>
            venue.GetComponentsInChildren<Transform>(true).Any(t => t.name == "CareerSign");

        /// <returns>The handle of the borrowed venue prefab (the caller releases it with the venue), or null.</returns>
        public static async UniTask<AsyncOperationHandle<GameObject>?> Dress(GameObject venue)
        {
            venue.AddComponent<CareerZoneLights>();
            NameSign(venue, CareerVenues.VenueName);

            var (groups, kitMarker) = Markers(venue);
            ApplyFill(groups);
            if (groups.Count == 0 && kitMarker == null)
            {
                return null;
            }

            AsyncOperationHandle<GameObject> handle;
            try
            {
                handle = Addressables.LoadAssetAsync<GameObject>(SourceVenueKey);
                await handle.ToUniTask();
            }
            catch (System.Exception e)
            {
                YargLogger.LogWarning($"Band Career venue: could not load {SourceVenueKey} for crowd and kit: {e.Message}");
                return null;
            }

            if (handle.Status != AsyncOperationStatus.Succeeded || handle.Result == null || venue == null)
            {
                YargLogger.LogWarning($"Band Career venue: {SourceVenueKey} not available, crowd and kit stay empty");
                if (handle.IsValid()) Addressables.Release(handle);
                return null;
            }

            var source = handle.Result.transform;
            int people = Crowd(source, groups);
            bool kit = Kit(source, kitMarker);
            YargLogger.LogInfo($"Band Career venue dressed: {people} crowd people, kit {kit}");
            return handle;
        }

        /// <summary>Writes the booked place's name on the venue's sign (venues built before this keep their own text).</summary>
        private static void NameSign(GameObject venue, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            var sign = venue.GetComponentsInChildren<TMPro.TMP_Text>(true).FirstOrDefault(t => t.name == "CareerSign");
            if (sign != null) sign.text = name.ToUpperInvariant();
        }

        /// <summary>The crowd groups (front first) and the drum kit marker of a career venue.</summary>
        public static (List<Transform> Groups, Transform Kit) Markers(GameObject venue)
        {
            var all = venue.GetComponentsInChildren<Transform>(true);
            var groups = all.Where(t => t.name.StartsWith("CareerCrowd_") && t.parent != null && t.parent.name == "Crowd")
                .OrderBy(t => GroupPercent(t.name)).ToList();
            return (groups, all.FirstOrDefault(t => t.name == "CareerDrumKit"));
        }

        private static int GroupPercent(string name) =>
            int.TryParse(name.Substring("CareerCrowd_".Length), out int p) ? p : 100;

        private static void ApplyFill(List<Transform> groups)
        {
            float pct = Mathf.Clamp01(CrowdFill) * 100f;
            int previous = 0;
            foreach (var g in groups)
            {
                // A group shows once the room is fuller than the group before it
                g.gameObject.SetActive(pct > previous || previous == 0);
                previous = GroupPercent(g.name);
            }
        }

        /// <summary>Puts one of the source venue's crowd people on every marker. Also used by the venue builder's previews.</summary>
        public static int Crowd(Transform source, List<Transform> groups)
        {
            var crowd = source.Find(CrowdPath);
            if (crowd == null) return 0;
            var male = crowd.Cast<Transform>().FirstOrDefault(t => t.name == "CrowdM");
            var female = crowd.Cast<Transform>().FirstOrDefault(t => t.name == "CrowdF");
            if (male == null || female == null) return 0;

            int n = 0;
            foreach (var group in groups)
            {
                foreach (var marker in group.GetComponentsInChildren<Transform>(true).Where(t => t.name == "CP").ToList())
                {
                    var p = marker.position;
                    uint h = (uint) (Mathf.RoundToInt(p.x * 100) * 73856093 ^ Mathf.RoundToInt(p.z * 100) * 19349663);
                    var template = (h & 1) == 0 ? male : female;
                    var person = Object.Instantiate(template.gameObject, marker, false);
                    person.name = template.name;
                    var look = person.GetComponent<LookAtConstraint>();
                    if (look != null) Object.DestroyImmediate(look);
                    person.transform.localPosition = Vector3.zero;
                    person.transform.localRotation = Quaternion.Euler(270f, 0f, 0f);
                    person.transform.localScale = template.localScale;
                    person.layer = marker.gameObject.layer;
                    n++;
                }
            }

            return n;
        }

        /// <summary>
        /// Puts the source venue's drum kit where the marker is, with the source's own drummer in the drum slot: YARG has
        /// no drum animations for its stand-alone characters, so its venues each carry a drummer rigged (hands and feet
        /// on IK) to that kit. The drummer replaces our empty Drums slot, which is removed, since the character manager
        /// allows one character per role.
        /// </summary>
        public static bool Kit(Transform source, Transform marker)
        {
            if (marker == null) return false;
            var template = source.Find(KitPath);
            if (template == null) return false;
            var kit = Object.Instantiate(template.gameObject, marker.parent, false);
            kit.name = "drums";
            kit.transform.SetLocalPositionAndRotation(marker.localPosition, marker.localRotation);
            kit.transform.localScale = marker.localScale;
            SetLayer(kit, marker.gameObject.layer);
            marker.gameObject.SetActive(false);

            var drummer = source.Find(DrummerPath);
            var slot = marker.parent.GetComponentsInChildren<YARG.Venue.Characters.VenueCharacter>(true)
                .FirstOrDefault(v => v.Type == YARG.Venue.Characters.VenueCharacter.CharacterType.Drums);
            if (drummer != null && slot != null)
            {
                var copy = Object.Instantiate(drummer.gameObject, slot.transform.parent, false);
                copy.name = "drummer";
                copy.transform.SetLocalPositionAndRotation(slot.transform.localPosition, slot.transform.localRotation);
                copy.transform.localScale = drummer.localScale;
                SetLayer(copy, marker.gameObject.layer);
                slot.gameObject.SetActive(false);
                Object.DestroyImmediate(slot.gameObject);
            }

            return true;
        }

        private static void SetLayer(GameObject go, int layer)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }
    }
}
