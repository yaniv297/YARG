using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using YARG.Core.Chart;
using YARG.Venue;
using YARG.Venue.Characters;
using YARG.Venue.Stage;
using CamMgr = YARG.Venue.VenueCamera.CameraManager;
using VCam = YARG.Venue.VenueCamera.VenueCamera;
using Subj = YARG.Core.Chart.CameraCutEvent.CameraCutSubject;
using VenueAnim = YARG.Venue.VenueAnimator;

namespace BandCareerVenues
{
    /// <summary>Lights, trusses, cameras, post-processing, the sign and YARG's venue managers.</summary>
    public static class BCV_Rig
    {
        private static Vector2 T(int thing) => BCV_Art.ThingUv(thing);

        // ---------- lights ----------

        public static void Lights(VenueContext c)
        {
            var s = c.S;
            float L = s.LightScale;
            Vector3 band = c.BandCentre;
            float hw = s.StageW * 0.5f;
            float fohY = c.Outdoor ? 11f : Mathf.Min(s.H - 0.4f, s.StageH + 5.5f);
            float fohZ = c.ZFront - (c.Outdoor ? 24f : Mathf.Clamp(s.D * 0.33f, 3f, 14f));
            bool bigShadows = s.StageW >= 7f;

            foreach (int side in new[] { -1, 1 })
            {
                MakeLight(c, "Front" + (side < 0 ? "L" : "R"), new Vector3(side * hw * 0.35f, fohY, fohZ), band, s.Key, 1.25f * L, 46f,
                    VenueLightLocation.Front, shadows: side < 0);
                MakeLight(c, "Back" + (side < 0 ? "L" : "R"), new Vector3(side * hw * 0.45f, c.TrussY - 0.2f, c.ZBack - 1.0f),
                    new Vector3(side * hw * 0.2f, s.StageH, c.ZFront + 0.3f), side < 0 ? s.BackA : s.BackB, 2.2f * L, 60f, VenueLightLocation.Back);
            }

            MakeLight(c, "Left", new Vector3(-hw - 0.3f, s.StageH + Mathf.Min(2.8f, s.H - s.StageH - 0.3f), c.ZFront + s.StageD * 0.45f),
                band + Vector3.right * 1f, s.Side, 1.6f * L, 55f, VenueLightLocation.Left);
            MakeLight(c, "Right", new Vector3(hw + 0.3f, s.StageH + Mathf.Min(2.8f, s.H - s.StageH - 0.3f), c.ZFront + s.StageD * 0.45f),
                band - Vector3.right * 1f, s.Side, 1.6f * L, 55f, VenueLightLocation.Right);
            MakeLight(c, "Center", new Vector3(0, c.TrussY - 0.2f, c.ZFront + s.StageD * 0.2f), c.Slots["Vocals"] + Vector3.up * 0.8f,
                s.Key, 1.5f * L, 38f, VenueLightLocation.Center);

            // The audience
            float zMid = (c.ZFront + (c.Outdoor ? c.ZFront - 40f : c.AudienceBack)) * 0.5f;
            float crowdY = c.Outdoor ? 14f : s.H - 0.3f;
            int crowdLights = s.D > 25 ? 2 : 1;
            for (int i = 0; i < crowdLights; i++)
            {
                float z = crowdLights == 1 ? zMid : Mathf.Lerp(c.ZFront - 4f, zMid - (c.ZFront - zMid) * 0.3f, i);
                MakeLight(c, "Crowd" + i, new Vector3(0, crowdY, z), new Vector3(0, 0, z - 0.5f), s.House, 0.45f * L, 130f,
                    VenueLightLocation.Crowd, range: crowdY * 2.5f);
            }

            var fill = MakeLight(c, "Generic", new Vector3(0, c.Outdoor ? 9f : s.H * 0.7f, c.ZFront - 2.5f), band, s.House, 0.35f * L, 120f,
                VenueLightLocation.Generic, range: c.Outdoor ? 40f : s.D * 1.2f);

            // Follow spots for the performer spotlight cues (dark until a cue turns them on)
            var spots = new[] { ("Guitar", VenueSpotLightLocation.Guitar), ("Bass", VenueSpotLightLocation.Bass),
                ("Drums", VenueSpotLightLocation.Drums), ("Vocals", VenueSpotLightLocation.Vocals) };
            foreach (var (slot, loc) in spots)
            {
                var target = c.Slots[slot] + Vector3.up * (slot == "Drums" ? 1.0f : 1.2f);
                var from = new Vector3(target.x * 0.6f, fohY + 0.3f, fohZ - 1f);
                MakeLight(c, "Spot" + slot, from, target, new Color(1f, 0.97f, 0.9f), 3.2f * L, 14f, VenueLightLocation.Generic,
                    spotlight: loc);
            }
        }

        public static Light MakeLight(VenueContext c, string name, Vector3 pos, Vector3 aim, Color colour, float brightness, float angle,
            VenueLightLocation location, VenueSpotLightLocation spotlight = VenueSpotLightLocation.None, bool shadows = false,
            float range = 0f)
        {
            var go = new GameObject("Light " + name);
            go.transform.SetParent(c.LightsT, false);
            go.transform.position = pos;
            var dir = aim - pos;
            go.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 1e-4f ? dir : Vector3.down);
            var light = go.AddComponent<Light>();
            light.type = angle >= 120f && name.StartsWith("Generic") ? LightType.Point : LightType.Spot;
            light.spotAngle = Mathf.Min(angle, 160f);
            light.innerSpotAngle = light.spotAngle * 0.55f;
            light.color = colour;
            float dist = Mathf.Max(1.5f, dir.magnitude);
            // URP falls off with the square of distance: scale so the target gets about "brightness"
            light.intensity = brightness * dist * dist;
            light.range = range > 0f ? range : dist * 2.2f + 4f;
            light.shadows = shadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.85f;
            light.renderMode = LightRenderMode.ForcePixel;

            var vl = go.AddComponent<VenueLight>();
            var so = new SerializedObject(vl);
            so.FindProperty("<Location>k__BackingField").enumValueIndex = (int) location;
            so.FindProperty("<IsSpotlight>k__BackingField").boolValue = spotlight != VenueSpotLightLocation.None;
            so.FindProperty("<SpotlightLocation>k__BackingField").enumValueIndex = (int) spotlight;
            so.ApplyModifiedPropertiesWithoutUndo();
            return light;
        }

        // ---------- trusses, fixtures and beams ----------

        public static void Rigging(VenueContext c)
        {
            var s = c.S;
            float hw = s.StageW * 0.5f;
            var gear = c.Gear;
            var frontLens = c.Glow(s.Key * 2.2f);
            var lensA = c.Glow(s.BackA * 3.5f);
            var lensB = c.Glow(s.BackB * 3.5f);
            float y = c.TrussY;
            Vector3 band = c.BandCentre;

            if (s.Truss)
            {
                float zf = c.ZFront + 0.45f, zb = c.ZBack - 1.0f;
                float x0 = -hw - 0.4f, x1 = hw + 0.4f;
                BCV_Props.Truss(gear, new Vector3(x0, y, zf), new Vector3(x1, y, zf));
                BCV_Props.Truss(gear, new Vector3(x0, y, zb), new Vector3(x1, y, zb));
                if (s.StageD > 4.5f)
                {
                    BCV_Props.Truss(gear, new Vector3(x0, y, zf), new Vector3(x0, y, zb));
                    BCV_Props.Truss(gear, new Vector3(x1, y, zf), new Vector3(x1, y, zb));
                }

                // Hung from the ceiling, or on towers outdoors
                float top = c.Outdoor ? 0f : s.H;
                foreach (var p in new[] { new Vector3(x0, y, zf), new Vector3(x1, y, zf), new Vector3(x0, y, zb), new Vector3(x1, y, zb) })
                {
                    if (!c.Outdoor && top - y > 0.2f)
                    {
                        gear.Tube(p + Vector3.up * 0.15f, new Vector3(p.x, top, p.z), 0.008f, 0.008f, 4, false, T(BCV_Art.Thing.DarkMetal));
                    }
                }

                int nf = Mathf.Clamp(Mathf.RoundToInt(s.StageW / 1.3f), 3, 10);
                for (int i = 0; i < nf; i++)
                {
                    float x = Mathf.Lerp(x0 + 0.5f, x1 - 0.5f, i / (float) (nf - 1));
                    var at = new Vector3(x, y - 0.32f, zf);
                    var aim = new Vector3(x * 0.4f, s.StageH + 1.2f, c.ZFront + s.StageD * 0.5f);
                    BCV_Props.ParCan(gear, frontLens, at, aim);
                }

                int nb = Mathf.Clamp(Mathf.RoundToInt(s.StageW / 1.1f), 4, 14);
                for (int i = 0; i < nb; i++)
                {
                    float x = Mathf.Lerp(x0 + 0.4f, x1 - 0.4f, i / (float) (nb - 1));
                    var at = new Vector3(x, y - 0.32f, zb);
                    var aim = new Vector3(x * 1.3f, 0.8f, c.ZFront - Mathf.Min(10f, s.D * 0.5f));
                    var lens = i % 2 == 0 ? lensA : lensB;
                    BCV_Props.ParCan(gear, lens, at, aim);
                    if (i % 2 == 1 || nb <= 6)
                    {
                        c.BeamSources.Add((at, aim, i % 2 == 0 ? s.BackA : s.BackB));
                    }
                }
            }
            else
            {
                // A bar of four cans over the front of a small stage
                float yb = s.H - 0.35f;
                gear.Tube(new Vector3(-hw, yb, c.ZFront + 0.3f), new Vector3(hw, yb, c.ZFront + 0.3f), 0.025f, 0.025f, 8, true, T(BCV_Art.Thing.Black));
                for (int i = 0; i < 4; i++)
                {
                    float x = Mathf.Lerp(-hw + 0.5f, hw - 0.5f, i / 3f);
                    BCV_Props.ParCan(gear, i % 2 == 0 ? lensA : frontLens, new Vector3(x, yb - 0.2f, c.ZFront + 0.3f),
                        new Vector3(x * 0.3f, s.StageH + 1f, c.ZFront + s.StageD * 0.55f), 0.9f);
                }
            }

            if (s.MovingHeads)
            {
                int n = s.StageW > 15 ? 8 : 6;
                for (int i = 0; i < n; i++)
                {
                    float x = Mathf.Lerp(-hw + 0.8f, hw - 0.8f, i / (float) (n - 1));
                    var at = new Vector3(x, s.StageH + c.RiserH * 0f + 0.1f, c.ZBack - 0.6f);
                    var aim = new Vector3(x * 1.8f + (i % 2 == 0 ? -3 : 3), (c.Outdoor ? 30f : s.H), c.ZFront - (c.Outdoor ? 20f : s.D * 0.4f));
                    BCV_Props.MovingHead(gear, i % 2 == 0 ? lensB : lensA, at, aim, false);
                    c.BeamSources.Add((at + Vector3.up * 0.32f, aim, i % 2 == 0 ? s.BackB : s.BackA));
                }
            }

            if (s.Beams && s.Haze)
            {
                Beams(c);
            }

            if (s.Haze)
            {
                Fog(c);
            }
        }

        private static void Beams(VenueContext c)
        {
            var s = c.S;
            var groups = new Dictionary<Color, MeshBuilder>();
            foreach (var (at, aim, colour) in c.BeamSources)
            {
                if (!groups.TryGetValue(colour, out var mb))
                {
                    mb = new MeshBuilder();
                    groups[colour] = mb;
                }

                var dir = (aim - at).normalized;
                float len = c.Outdoor ? 38f : Mathf.Min(Vector3.Distance(at, aim) * 1.1f, s.D * 0.7f);
                mb.Tile = len;
                float spread = c.Outdoor ? 2.2f : Mathf.Clamp(len * 0.12f, 0.6f, 2.2f);
                mb.Tube(at + dir * 0.17f, at + dir * len, 0.09f, spread, 14, false);
            }

            int i = 0;
            foreach (var kv in groups)
            {
                var go = c.Obj(c.Set, "beams_" + (i++), kv.Value, BCV_Art.Beam(kv.Key, c.Outdoor ? 0.22f : 0.16f));
            }
        }

        private static void Fog(VenueContext c)
        {
            var s = c.S;
            var go = new GameObject("StageFog");
            go.transform.SetParent(c.StageT, false);
            go.transform.position = new Vector3(0, s.StageH + 0.3f, c.ZFront + s.StageD * 0.5f);
            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.playOnAwake = false;
            main.loop = true;
            main.startLifetime = 7f;
            main.startSpeed = 0.25f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startColor = new Color(0.8f, 0.8f, 0.85f, 0.12f);
            main.maxParticles = 120;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            var em = ps.emission;
            em.rateOverTime = 14f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(s.StageW, 0.2f, s.StageD);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(0, 1) });
            col.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = ParticleMaterial(c, BCV_Shaders.Smoke, new Color(1, 1, 1, 1));
            var element = go.AddComponent<StageElement>();
            element.ElementType = StageElementType.Fog;
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            // Spark fountains at the front corners for the chart's bonus effects
            foreach (int side in new[] { -1, 1 })
            {
                var sp = new GameObject("Sparks" + (side < 0 ? "L" : "R"));
                sp.transform.SetParent(c.StageT, false);
                sp.transform.position = new Vector3(side * (s.StageW * 0.5f - 0.4f), s.StageH, c.ZFront + 0.3f);
                sp.transform.rotation = Quaternion.Euler(-90, 0, 0);
                var p = sp.AddComponent<ParticleSystem>();
                var m = p.main;
                m.playOnAwake = false;
                m.loop = false;
                m.duration = 1.5f;
                m.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
                m.startSpeed = new ParticleSystem.MinMaxCurve(4f, 7f);
                m.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
                m.startColor = new Color(3f, 1.8f, 0.6f, 1f);
                m.gravityModifier = 1f;
                m.maxParticles = 400;
                var e = p.emission;
                e.rateOverTime = 220f;
                var sh = p.shape;
                sh.shapeType = ParticleSystemShapeType.Cone;
                sh.angle = 8f;
                sh.radius = 0.05f;
                var rr = sp.GetComponent<ParticleSystemRenderer>();
                rr.sharedMaterial = ParticleMaterial(c, BCV_Shaders.Spark, new Color(1, 1, 1, 1));
                var se = sp.AddComponent<StageElement>();
                se.ElementType = StageElementType.Pyro;
                p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private static Material ParticleMaterial(VenueContext c, string shader, Color colour)
        {
            string path = $"{BCV_Art.SharedFolder}/m_particle_{shader.Replace('/', '_')}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(BCV_Shaders.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }

            mat.SetColor("_Color", colour);
            return mat;
        }

        // ---------- cameras ----------

        public static Camera StageCamera;

        public static void Cameras(VenueContext c)
        {
            var s = c.S;
            var sl = c.Slots;
            Vector3 Chest(string k) => sl[k] + Vector3.up * (k == "Drums" ? 1.05f : 1.35f);
            Vector3 Mid(string a, string b) => (Chest(a) + Chest(b)) * 0.5f;
            float back = c.Outdoor ? c.ZFront - 30f : -s.D * 0.5f + 0.5f;
            Vector3 band = c.BandCentre;

            // Pairs first, so the single-player cameras win the location table
            var pairs = new (string a, string b, Subj subject, CamMgr.CameraLocation loc)[]
            {
                ("Guitar", "Vocals", Subj.GuitarVocals, CamMgr.CameraLocation.GuitarVocals),
                ("Bass", "Vocals", Subj.BassVocals, CamMgr.CameraLocation.BassVocals),
                ("Drums", "Vocals", Subj.DrumsVocals, CamMgr.CameraLocation.Vocals),
                ("Bass", "Drums", Subj.BassDrums, CamMgr.CameraLocation.Drums),
                ("Drums", "Guitar", Subj.DrumsGuitar, CamMgr.CameraLocation.Drums),
                ("Bass", "Guitar", Subj.BassGuitar, CamMgr.CameraLocation.Stage),
                ("Keys", "Vocals", Subj.KeysVocals, CamMgr.CameraLocation.Keys),
                ("Guitar", "Keys", Subj.GuitarKeys, CamMgr.CameraLocation.Keys),
                ("Bass", "Keys", Subj.BassKeys, CamMgr.CameraLocation.Keys),
            };
            // Stage Far must be the first Stage camera: YARG starts on it
            var far = Cam(c, "Stage Far", new Vector3(0, s.StageH + 1.6f + s.D * 0.035f, Mathf.Max(back, c.ZFront - Mathf.Clamp(s.D * (s.Balcony ? 0.4f : 0.62f), 5.5f, 24f))),
                band + Vector3.down * 0.15f, 0, CamMgr.CameraLocation.Stage, CamMgr.CameraDistance.Far, CamMgr.CameraOrientation.Front,
                Subj.Stage, Subj.AllFar);
            StageCamera = far;

            foreach (var (a, b, subject, loc) in pairs)
            {
                var mid = Mid(a, b);
                float sep = Vector3.Distance(sl[a], sl[b]);
                var pos = mid + new Vector3(0, 0.15f, -(sep * 0.75f + 2.3f));
                Cam(c, a + b, pos, mid, FitFov(sep + 1.6f, Vector3.Distance(pos, mid)), loc, CamMgr.CameraDistance.Near,
                    CamMgr.CameraOrientation.Front, subject);
            }

            Cam(c, "Stage High", new Vector3(-Mathf.Min(s.W * 0.33f, 14f), Mathf.Min(c.Outdoor ? 12f : s.H - 0.5f, s.StageH + 4.5f),
                    Mathf.Max(back + 1f, c.ZFront - Mathf.Clamp(s.D * 0.38f, 4f, 16f))), band, 0, CamMgr.CameraLocation.Stage,
                CamMgr.CameraDistance.Far, CamMgr.CameraOrientation.Front, Subj.AllFar, Subj.Stage);
            Cam(c, "Stage Near", new Vector3(0.6f, s.StageH + 0.35f, c.ZFront - 2.4f), band + Vector3.up * 0.3f, 64f,
                CamMgr.CameraLocation.Stage, CamMgr.CameraDistance.Near, CamMgr.CameraOrientation.Front, Subj.AllNear, Subj.NearNoDrum);

            foreach (var (k, loc, subj, close) in new[]
            {
                ("Guitar", CamMgr.CameraLocation.Guitar, Subj.Guitar, Subj.GuitarCloseupHead),
                ("Bass", CamMgr.CameraLocation.Bass, Subj.Bass, Subj.BassCloseupHead),
                ("Keys", CamMgr.CameraLocation.Keys, Subj.Keys, Subj.KeysCloseupHead),
                ("Vocals", CamMgr.CameraLocation.Vocals, Subj.Vocals, Subj.VocalsCloseup),
                ("Drums", CamMgr.CameraLocation.Drums, Subj.Drums, Subj.DrumsCloseupHead),
            })
            {
                var chest = Chest(k);
                float d = k == "Drums" ? 3.4f : 2.9f;
                Cam(c, k, chest + new Vector3(chest.x > 0 ? -0.6f : 0.6f, 0.1f, -d), chest + Vector3.down * 0.15f, 36f, loc,
                    CamMgr.CameraDistance.Near, CamMgr.CameraOrientation.Front, subj);
                var head = chest + Vector3.up * 0.32f;
                Cam(c, k + " Head", head + new Vector3(chest.x > 0 ? -0.35f : 0.35f, -0.05f, -1.35f), head, 30f, loc,
                    CamMgr.CameraDistance.Near, CamMgr.CameraOrientation.Front, close);
            }

            foreach (var (k, loc, subj) in new[]
            {
                ("Guitar", CamMgr.CameraLocation.GuitarCloseup, Subj.GuitarCloseup),
                ("Bass", CamMgr.CameraLocation.BassCloseup, Subj.BassCloseup),
            })
            {
                var body = sl[k] + new Vector3(0, 0.98f, -0.15f);
                Cam(c, k + " Closeup", body + new Vector3(body.x > 0 ? -0.45f : 0.45f, 0.25f, -1.0f), body, 34f, loc,
                    CamMgr.CameraDistance.Near, CamMgr.CameraOrientation.Front, subj);
            }

            var kit = sl["Drums"];
            Cam(c, "Drums Kick", new Vector3(kit.x + 0.3f, kit.y + 0.45f, kit.z - 2.0f), new Vector3(kit.x, kit.y + 0.45f, kit.z + 0.5f), 44f,
                CamMgr.CameraLocation.DrumsKick, CamMgr.CameraDistance.Near, CamMgr.CameraOrientation.Front, Subj.DrumsKick);
            Cam(c, "Drums Hands", new Vector3(kit.x - 0.9f, kit.y + 1.7f, kit.z + 0.2f), new Vector3(kit.x - 0.1f, kit.y + 0.7f, kit.z + 0.4f), 46f,
                CamMgr.CameraLocation.Drums, CamMgr.CameraDistance.Near, CamMgr.CameraOrientation.Front, Subj.DrumsCloseupHand);
            var keys = sl["Keys"];
            Cam(c, "Keys Hands", keys + new Vector3(0.7f, 1.7f, -0.5f), keys + new Vector3(0, 0.95f, -0.45f), 40f,
                CamMgr.CameraLocation.Keys, CamMgr.CameraDistance.Near, CamMgr.CameraOrientation.Front, Subj.KeysCloseupHand);

            // From behind the band, looking out at the crowd
            float crowdZ = c.ZFront - Mathf.Min(8f, s.D * 0.4f);
            Cam(c, "Behind", new Vector3(0, s.StageH + Mathf.Min(3.2f, (c.Outdoor ? 8f : s.H) - s.StageH - 0.3f), c.ZBack - 0.45f),
                new Vector3(0, 1.0f, crowdZ), 62f, CamMgr.CameraLocation.Behind, CamMgr.CameraDistance.Far, CamMgr.CameraOrientation.Behind,
                Subj.AllBehind);
            Cam(c, "Behind Low", new Vector3(0.4f, s.StageH + 1.8f, kit.z - 1.1f), new Vector3(0, 1.2f, crowdZ), 58f,
                CamMgr.CameraLocation.Behind, CamMgr.CameraDistance.Near, CamMgr.CameraOrientation.Behind, Subj.BehindNoDrum);
            foreach (var (k, loc, subj) in new[]
            {
                ("Guitar", CamMgr.CameraLocation.GuitarBehind, Subj.GuitarBehind),
                ("Bass", CamMgr.CameraLocation.BassBehind, Subj.BassBehind),
                ("Drums", CamMgr.CameraLocation.DrumsBehind, Subj.DrumsBehind),
                ("Keys", CamMgr.CameraLocation.KeysBehind, Subj.KeysBehind),
                ("Vocals", CamMgr.CameraLocation.VocalsBehind, Subj.VocalsBehind),
            })
            {
                var p = sl[k];
                Cam(c, k + " Behind", p + new Vector3(p.x > 0 ? 0.5f : -0.5f, k == "Drums" ? 2.0f : 1.75f, 1.1f),
                    new Vector3(p.x * 0.6f, 1.2f + p.y * 0.3f, crowdZ), 56f, loc, CamMgr.CameraDistance.Near, CamMgr.CameraOrientation.Behind, subj);
            }

            foreach (var (a, b, loc, subj) in new[]
            {
                ("Bass", "Guitar", CamMgr.CameraLocation.BassGuitarBehind, Subj.BassGuitarBehind),
                ("Guitar", "Vocals", CamMgr.CameraLocation.GuitarVocalsBehind, Subj.GuitarVocalsBehind),
                ("Bass", "Vocals", CamMgr.CameraLocation.BassVocalsBehind, Subj.BassVocalsBehind),
                ("Keys", "Vocals", CamMgr.CameraLocation.KeysVocalsBehind, Subj.KeysVocalsBehind),
                ("Bass", "Keys", CamMgr.CameraLocation.BassKeysBehind, Subj.BassKeysBehind),
                ("Guitar", "Keys", CamMgr.CameraLocation.GuitarKeysBehind, Subj.GuitarKeysBehind),
            })
            {
                var mid = (sl[a] + sl[b]) * 0.5f;
                Cam(c, a + b + " Behind", mid + new Vector3(0, 2.0f, 1.6f), new Vector3(mid.x * 0.5f, 1.2f, crowdZ), 60f, loc,
                    CamMgr.CameraDistance.Far, CamMgr.CameraOrientation.Behind, subj);
            }

            // The crowd
            Cam(c, "Crowd", new Vector3(s.StageW * 0.3f, s.StageH + 1.9f, c.ZFront + 0.25f), new Vector3(-1.5f, 1.1f, c.ZFront - Mathf.Min(7f, s.D * 0.35f)),
                58f, CamMgr.CameraLocation.Crowd, CamMgr.CameraDistance.Far, CamMgr.CameraOrientation.Behind, Subj.Crowd);
            if (!c.Outdoor)
            {
                Cam(c, "Crowd Side", new Vector3(s.W * 0.5f - 0.6f, Mathf.Min(s.H - 0.4f, 3.4f), c.ZFront - 1.5f),
                    new Vector3(-s.W * 0.2f, 0.9f, (c.ZFront + c.AudienceBack) * 0.5f), 60f, CamMgr.CameraLocation.Crowd,
                    CamMgr.CameraDistance.Far, CamMgr.CameraOrientation.Front, Subj.Crowd);
            }
        }

        private static float FitFov(float width, float dist)
        {
            float v = 2f * Mathf.Atan(width * 0.5f / Mathf.Max(0.5f, dist) / 1.7778f) * Mathf.Rad2Deg;
            return Mathf.Clamp(v, 22f, 64f);
        }

        private static Camera Cam(VenueContext c, string name, Vector3 pos, Vector3 look, float fov, CamMgr.CameraLocation location,
            CamMgr.CameraDistance distance, CamMgr.CameraOrientation orientation, params Subj[] subjects)
        {
            var s = c.S;
            var go = new GameObject("Cam " + name);
            go.transform.SetParent(c.CamerasT, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.LookRotation(look - pos);
            var cam = go.AddComponent<Camera>();
            if (fov <= 0f)
            {
                fov = FitFov(s.StageW * 1.05f, Vector3.Distance(pos, look));
            }

            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = c.Outdoor ? 900f : Mathf.Max(60f, s.D * 3f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 1 << c.VenueLayer;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = true;
            data.volumeLayerMask = 1 << c.VenueLayer;
            data.antialiasing = AntialiasingMode.None;

            var vc = go.AddComponent<VCam>();
            vc.CameraLocation = location;
            vc.CameraDistance = distance;
            vc.CameraOrientation = orientation;
            vc.CameraCutSubjects = new List<Subj>(subjects);
            return cam;
        }

        // ---------- post-processing ----------

        public static VolumeProfile Volume(VenueContext c)
        {
            var s = c.S;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            c.SaveAsset(profile, "post.asset");

            T Add<T>() where T : VolumeComponent
            {
                var comp = profile.Add<T>(false);
                comp.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(comp, profile);
                return comp;
            }

            var bloom = Add<Bloom>();
            bloom.threshold.Override(1.0f);
            bloom.intensity.Override(s.Bloom);
            bloom.scatter.Override(0.7f);
            bloom.highQualityFiltering.Override(true);
            var tone = Add<Tonemapping>();
            tone.mode.Override(TonemappingMode.ACES);
            var adj = Add<ColorAdjustments>();
            adj.postExposure.Override(s.Exposure + 0.35f);
            adj.contrast.Override(s.Contrast);
            adj.saturation.Override(s.Saturation);
            adj.colorFilter.Override(s.Filter);
            var vig = Add<Vignette>();
            vig.intensity.Override(s.Vignette);
            vig.smoothness.Override(0.45f);
            var grain = Add<FilmGrain>();
            grain.intensity.Override(s.Mood >= 2 ? 0.18f : 0.08f);
            grain.type.Override(FilmGrainLookup.Medium1);
            Add<ChromaticAberration>();
            Add<ColorCurves>();
            Add<ChannelMixer>();
            EditorUtility.SetDirty(profile);

            var go = new GameObject("PostProcess");
            go.transform.SetParent(c.ManagersT, false);
            var vol = go.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10;
            vol.sharedProfile = profile;
            return profile;
        }

        // ---------- the sign ----------

        public static TextMeshPro Text(VenueContext c, Transform parent, string name, string text, Vector3 pos, Quaternion rot, float height,
            Color colour, float width)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;
            var tmp = go.AddComponent<TextMeshPro>();
            if (tmp.font == null)
            {
                tmp.font = TMP_Settings.defaultFontAsset;
            }

            tmp.text = text;
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 1f;
            tmp.fontSizeMax = height * 10f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = colour;
            tmp.fontStyle = FontStyles.Bold;
            tmp.rectTransform.sizeDelta = new Vector2(width, height);
            return tmp;
        }

        /// <summary>
        /// The banner the main session writes the venue's name on: an object called "CareerSign" with a TextMeshPro.
        /// </summary>
        public static void Sign(VenueContext c)
        {
            var s = c.S;
            if (!s.ScreenBackdrop && s.Backdrop != "screen")
            {
                float w = Mathf.Min(s.StageW * 0.7f, 8f);
                float h = Mathf.Clamp(w * 0.2f, 0.45f, 1.4f);
                float top = c.Outdoor ? 10f : Mathf.Min(s.H - 0.25f, c.TrussY - 0.5f);
                float y = Mathf.Max(s.StageH + 2.4f + c.RiserH, top - h * 0.5f - 0.15f);
                y = Mathf.Min(y, (c.Outdoor ? 12f : s.H) - h * 0.5f - 0.1f);
                float z = c.ZBack - 0.45f;
                var cloth = BCV_Art.Tex("velour_velvet", new Color(0.05f, 0.05f, 0.06f), 0.2f, 0.4f);
                c.Tex(cloth, 1.5f).BoxMinMax(new Vector3(-w * 0.5f - 0.15f, y - h * 0.5f - 0.12f, z + 0.02f), new Vector3(w * 0.5f + 0.15f, y + h * 0.5f + 0.12f, z + 0.06f));
                Text(c, c.Set, "CareerSign", s.Sign ?? "", new Vector3(0, y, z), Quaternion.identity, h, new Color(0.95f, 0.92f, 0.85f), w);
            }
            else
            {
                // On the stage front, under the band
                Text(c, c.Set, "CareerSign", s.Sign ?? "", new Vector3(0, s.StageH * 0.5f, c.ZFront - 0.02f), Quaternion.identity,
                    Mathf.Min(s.StageH * 0.6f, 0.9f), new Color(0.95f, 0.95f, 0.95f), Mathf.Min(s.StageW * 0.6f, 10f));
            }
        }

        // ---------- YARG's managers ----------

        public static void Managers(VenueContext c, VolumeProfile profile)
        {
            var s = c.S;
            var root = c.Root.gameObject;
            var bbm = root.AddComponent<BundleBackgroundManager>();
            Set(bbm, "mainCamera", StageCamera);

            var go = c.ManagersT.gameObject;
            var lm = go.AddComponent<LightManager>();
            var so = new SerializedObject(lm);
            SetColours(so, "_warmColors", s.Warm);
            SetColours(so, "_coolColors", s.Cool);
            SetColours(so, "_dissonantColors", s.Dissonant);
            SetColours(so, "_harmoniousColors", s.Harmonious);
            so.FindProperty("_silhouetteColor").colorValue = s.Silhouette;
            so.ApplyModifiedPropertiesWithoutUndo();

            var cm = go.AddComponent<CamMgr>();
            Set(cm, "_venue", root);
            Set(cm, "_profile", profile);
            var chm = go.AddComponent<CharacterManager>();
            Set(chm, "_venue", root);
            BCV_Band.Wire(c, chm);
            var sm = go.AddComponent<StageManager>();
            Set(sm, "_venue", root);

            var va = go.AddComponent<VenueAnim>();
            va._crowdAnimator = c.CrowdT.GetComponent<Animator>();
            va._crowdEnable = va._crowdAnimator != null;
            va._animationBPM = 120;
            EditorUtility.SetDirty(va);
        }

        private static void SetColours(SerializedObject so, string field, Color[] colours)
        {
            var p = so.FindProperty(field);
            colours ??= new Color[0];
            p.arraySize = colours.Length;
            for (int i = 0; i < colours.Length; i++)
            {
                p.GetArrayElementAtIndex(i).colorValue = colours[i];
            }
        }

        private static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null)
            {
                Debug.LogError($"[BCV] {target.GetType().Name} has no field {field}");
                return;
            }

            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
