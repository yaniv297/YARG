using UnityEngine;
using YARG.Venue;

namespace BandCareer.Game
{
    /// <summary>
    /// Feeds the chart's lighting cues to Band Career venue surfaces. Their shader (BandCareer/ZoneLit) adds one baked
    /// lightmap per light zone, tinted by the global colour of that zone: <c>_BCZoneLeft</c>, <c>_BCZoneRight</c>,
    /// <c>_BCZoneFront</c>, <c>_BCZoneBack</c>, <c>_BCZoneCenter</c>, <c>_BCZoneCrowd</c>. A zone's resting colour is the
    /// colour of the venue's own lights in that zone. Added at load by <see cref="CareerVenueDresser"/>.
    /// </summary>
    public sealed class CareerZoneLights : MonoBehaviour
    {
        private static readonly VenueLightLocation[] Zones =
        {
            VenueLightLocation.Left, VenueLightLocation.Right, VenueLightLocation.Front,
            VenueLightLocation.Back, VenueLightLocation.Center, VenueLightLocation.Crowd,
        };

        private static readonly int[] Ids =
        {
            Shader.PropertyToID("_BCZoneLeft"), Shader.PropertyToID("_BCZoneRight"), Shader.PropertyToID("_BCZoneFront"),
            Shader.PropertyToID("_BCZoneBack"), Shader.PropertyToID("_BCZoneCenter"), Shader.PropertyToID("_BCZoneCrowd"),
        };

        private readonly Color[] _rest = new Color[Zones.Length];
        private LightManager _lights;

        private void Start()
        {
            _lights = GetComponentInChildren<LightManager>(true);
            for (int i = 0; i < Zones.Length; i++)
            {
                _rest[i] = Color.white;
                foreach (var vl in GetComponentsInChildren<VenueLight>(true))
                {
                    if (!vl.IsSpotlight && vl.Location == Zones[i] && vl.TryGetComponent<Light>(out var l))
                    {
                        _rest[i] = l.color;
                        break;
                    }
                }
            }

            Update();
        }

        private void Update()
        {
            for (int i = 0; i < Zones.Length; i++)
            {
                var c = _rest[i];
                if (_lights != null)
                {
                    var state = _lights.GetLightStateFor(Zones[i]);
                    c = (state.Color ?? _rest[i]) * state.Intensity;
                }

                Shader.SetGlobalColor(Ids[i], c);
            }
        }

        private void OnDestroy()
        {
            foreach (int id in Ids) Shader.SetGlobalColor(id, Color.black);
        }
    }
}
