using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace BandCareerVenues
{
    /// <summary>
    /// The audience. People are baked into meshes grouped by how full the room is (CareerCrowd_25/50/75/100: the front
    /// quarter of the crowd is in _25, and so on, so a career dresser can thin a half-empty room by switching groups
    /// off) and by bounce phase (Phase0-3, moved by the crowd animator in time with the song).
    /// </summary>
    public static class BCV_Crowd
    {
        public static readonly int[] Buckets = { 25, 50, 75, 100 };
        private const int Phases = 4;

        private struct Person
        {
            public Vector3 Pos;
            public float Yaw;
            public bool Seated;
            public bool Near;
            public float Order;   // lower = nearer the stage = shown first
            public int Bucket;    // -1: pick from order
        }

        public static void Build(VenueContext c)
        {
            var s = c.S;
            var r = new Rng(s.Seed * 101 + 3);
            var people = new List<Person>();
            var stageTarget = new Vector3(0, s.StageH + 1.4f, c.ZFront + s.StageD * 0.4f);

            if (c.Outdoor)
            {
                FestivalField(c, r, people);
            }
            else if (s.Seated && s.Kind == "theatre")
            {
                TheatreRows(c, r, people);
            }
            else
            {
                if (s.Seated)
                {
                    ChairRows(c, r, people);
                }

                if (s.Tables > 0)
                {
                    Tables(c, r, people);
                }

                Standing(c, r, people);
            }

            if (c.BalconyArea.width > 0 && !(s.Seated && s.Kind == "theatre"))
            {
                BalconyStanding(c, r, people);
            }

            // Fill order: nearest the stage first, with a little noise so the edge of a half-full crowd isn't a line
            people = people.OrderBy(p => p.Order + r.Range(-1.2f, 1.2f)).ToList();
            int max = Mathf.Min(people.Count, s.MaxCrowd);
            people = people.Take(max).ToList();
            var tops = BCV_People.TopsFor(s.CrowdGenre);
            var chunks = new MeshBuilder[Buckets.Length, Phases + 1];
            for (int i = 0; i < people.Count; i++)
            {
                var p = people[i];
                int bucket = p.Bucket >= 0 ? p.Bucket : Mathf.Min(Buckets.Length - 1, i * Buckets.Length / Mathf.Max(1, people.Count));
                int phase = p.Seated ? Phases : r.Range(0, Phases);
                var mb = chunks[bucket, phase] ??= new MeshBuilder();
                var look = BCV_People.RandomLook(r, tops);
                var (left, right) = BCV_People.RandomPose(r, s.Mood, p.Seated, s.Phones);
                var face = Quaternion.LookRotation(Vector3.ProjectOnPlane(stageTarget - p.Pos, Vector3.up).normalized + Vector3.forward * 0.001f);
                var rot = face * Quaternion.Euler(0, p.Yaw, 0);
                float pitch = p.Seated ? r.Range(-6f, 2f) : r.Range(-10f, 4f);
                BCV_People.DrawInto(mb, Matrix4x4.TRS(p.Pos, rot, Vector3.one), look, p.Seated, left, right,
                    p.Near ? BCV_People.Detail.Near : BCV_People.Detail.Far, pitch, r.Range(-12f, 12f));
            }

            var material = BCV_Art.People();
            for (int b = 0; b < Buckets.Length; b++)
            {
                var group = VenueContext.Child(c.CrowdT, "CareerCrowd_" + Buckets[b]);
                for (int ph = 0; ph <= Phases; ph++)
                {
                    var name = ph < Phases ? "Phase" + ph : "Seated";
                    var go = c.Obj(group, name, chunks[b, ph], material, false);
                }
            }

            Debug.Log($"[BCV] {s.Id}: {people.Count} people");
            var animator = c.CrowdT.gameObject.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = Controller(c);
        }

        private static void Standing(VenueContext c, Rng r, List<Person> people)
        {
            var s = c.S;
            float hw = s.W * 0.5f - 0.45f;
            float front = c.ZFront - (s.Barrier ? 1.7f : 0.55f);
            float back = c.AudienceBack;
            float depth = (front - back) * s.CrowdDepthFraction;
            back = front - depth;
            float sp = s.Spacing;
            for (float z = front; z > back; z -= sp * 0.92f)
            {
                for (float x = -hw; x < hw; x += sp)
                {
                    var p = new Vector3(x + r.Range(-0.22f, 0.22f) * sp, 0, z + r.Range(-0.2f, 0.2f) * sp);
                    if (p.x < -hw || p.x > hw || c.Blocked(new Vector2(p.x, p.z), 0.25f))
                    {
                        continue;
                    }

                    // Thin out towards the back and the sides
                    float dist = front - p.z;
                    float keep = 1f - Mathf.Clamp01((dist / Mathf.Max(1f, depth) - 0.7f) * 1.5f) * 0.5f
                        - Mathf.Clamp01((Mathf.Abs(p.x) / hw - 0.85f) * 3f) * 0.4f;
                    if (!r.Chance(keep))
                    {
                        continue;
                    }

                    people.Add(new Person { Pos = p, Yaw = r.Range(-14f, 14f), Near = dist < 14f, Order = dist + Mathf.Abs(p.x) * 0.35f, Bucket = -1 });
                }
            }
        }

        private static void ChairRows(VenueContext c, Rng r, List<Person> people)
        {
            var s = c.S;
            float hw = s.W * 0.5f - 0.6f;
            float front = c.ZFront - 1.3f;
            float back = Mathf.Lerp(front, c.AudienceBack, 0.62f);
            int row = 0;
            for (float z = front; z > back; z -= 0.95f, row++)
            {
                for (float x = -hw + 0.3f; x < hw; x += 0.55f)
                {
                    if (Mathf.Abs(x) < 0.5f)
                    {
                        continue; // centre aisle
                    }

                    var at = new Vector3(x, 0, z);
                    if (c.Blocked(new Vector2(at.x, at.z), 0.2f))
                    {
                        continue;
                    }

                    var face = Quaternion.LookRotation(Vector3.forward);
                    BCV_Props.Chair(c.Matte, Matrix4x4.TRS(at, face, Vector3.one), row % 2 == 0 ? BCV_Art.Thing.WoodDark : BCV_Art.Thing.WoodDark);
                    if (r.Chance(0.86f))
                    {
                        people.Add(new Person { Pos = at + new Vector3(0, 0, 0.02f), Yaw = r.Range(-5f, 5f), Seated = true, Near = true, Order = row * 0.8f, Bucket = -1 });
                    }
                }
            }

            c.Block(-hw - 0.2f, back - 0.4f, hw + 0.2f, front + 0.4f);
        }

        private static void Tables(VenueContext c, Rng r, List<Person> people)
        {
            var s = c.S;
            float hw = s.W * 0.5f - 1.2f;
            float front = c.ZFront - 1.4f;
            int placed = 0;
            var candle = c.Glow(new Color(4f, 2f, 0.6f));
            for (float z = front; placed < s.Tables && z > c.AudienceBack + 2.5f; z -= 2.1f)
            {
                for (float x = -hw; x <= hw + 0.01f && placed < s.Tables; x += 2.2f)
                {
                    var at = new Vector3(x + r.Range(-0.2f, 0.2f), 0, z + r.Range(-0.15f, 0.15f));
                    if (c.Blocked(new Vector2(at.x, at.z), 0.6f))
                    {
                        continue;
                    }

                    BCV_Props.RoundTable(c.Matte, Matrix4x4.Translate(at), 0.74f, 0.38f);
                    if (s.Candles)
                    {
                        BCV_Props.Candle(candle, Matrix4x4.Translate(at + Vector3.up * 0.74f));
                    }

                    // Chairs on the far side and the ends, everyone facing the stage-ish
                    foreach (var off in new[] { new Vector3(-0.42f, 0, -0.45f), new Vector3(0.42f, 0, -0.45f), new Vector3(0.62f, 0, 0.1f) })
                    {
                        var seat = at + off;
                        float yaw = off.x > 0.5f ? -60f : 0f;
                        BCV_Props.Chair(c.Matte, Matrix4x4.TRS(seat, Quaternion.Euler(0, yaw, 0), Vector3.one), BCV_Art.Thing.Black);
                        if (r.Chance(0.8f))
                        {
                            people.Add(new Person { Pos = seat, Yaw = yaw * 0.5f, Seated = true, Near = true, Order = (front - z) * 0.6f, Bucket = -1 });
                        }
                    }

                    c.Block(at.x - 1f, at.z - 1f, at.x + 1f, at.z + 0.6f);
                    placed++;
                }
            }
        }

        private static void TheatreRows(VenueContext c, Rng r, List<Person> people)
        {
            var s = c.S;
            float hw = s.W * 0.5f - 0.8f;
            float front = c.ZFront - 2.4f;
            float back = c.AudienceBack + 0.6f;
            var carpet = BCV_Art.Tex("dirty_carpet", new Color(0.5f, 0.1f, 0.1f), 0.15f);
            int row = 0;
            for (float z = front; z > back; z -= 0.95f, row++)
            {
                float y = Mathf.Min(row * 0.11f, 2.6f);
                if (y > 0)
                {
                    c.Tex(carpet, 2f).BoxMinMax(new Vector3(-hw - 0.8f, 0, z - 0.95f), new Vector3(hw + 0.8f, y, z));
                }

                for (float x = -hw + 0.3f; x < hw; x += 0.56f)
                {
                    if (Mathf.Abs(Mathf.Abs(x) - s.W * 0.2f) < 0.6f)
                    {
                        continue; // aisles
                    }

                    var at = new Vector3(x, y, z - 0.45f);
                    var face = Quaternion.LookRotation(Vector3.ProjectOnPlane(new Vector3(0, 0, c.ZFront + 2f) - at, Vector3.up));
                    BCV_Props.TheatreSeat(c.Matte, Matrix4x4.TRS(at, face, Vector3.one));
                    if (r.Chance(0.9f))
                    {
                        people.Add(new Person { Pos = at + face * new Vector3(0, 0, 0.04f), Yaw = 0, Seated = true, Near = row < 12, Order = row * 0.9f, Bucket = -1 });
                    }
                }
            }

            if (c.BalconyArea.width > 0)
            {
                // Seats on the circle steps
                var a = c.BalconyArea;
                int steps = c.BalconySteps;
                for (int i = 0; i < steps; i++)
                {
                    float z = -s.D * 0.5f + c.BalconyDepth - (i + 0.5f) * c.BalconyDepth / steps;
                    float y = c.BalconyY + i * 0.3f;
                    for (float x = a.xMin + 0.4f; x < a.xMax - 0.3f; x += 0.56f)
                    {
                        var at = new Vector3(x, y, z);
                        BCV_Props.TheatreSeat(c.Matte, Matrix4x4.TRS(at, Quaternion.identity, Vector3.one));
                        if (r.Chance(0.85f))
                        {
                            people.Add(new Person { Pos = at + new Vector3(0, 0, 0.04f), Seated = true, Near = false, Order = 40 + i, Bucket = 3 });
                        }
                    }
                }
            }
        }

        private static void BalconyStanding(VenueContext c, Rng r, List<Person> people)
        {
            var s = c.S;
            var a = c.BalconyArea;
            int steps = c.BalconySteps;
            for (int i = 0; i < steps; i++)
            {
                float z = -s.D * 0.5f + c.BalconyDepth - (i + 0.5f) * c.BalconyDepth / steps;
                float y = c.BalconyY + i * 0.3f;
                for (float x = a.xMin + 0.3f; x < a.xMax - 0.3f; x += s.Spacing * 1.1f)
                {
                    if (!r.Chance(0.8f))
                    {
                        continue;
                    }

                    people.Add(new Person
                    {
                        Pos = new Vector3(x + r.Range(-0.15f, 0.15f), y, z + r.Range(-0.1f, 0.1f)), Yaw = r.Range(-10f, 10f),
                        Near = false, Order = 0, Bucket = i < steps / 2 ? 2 : 3,
                    });
                }
            }
        }

        private static void FestivalField(VenueContext c, Rng r, List<Person> people)
        {
            var s = c.S;
            float front = c.ZFront - 2.2f;
            float sp = s.Spacing;
            for (float z = front; z > front - 46f; z -= sp * 0.92f)
            {
                float dist = front - z;
                float hw = s.StageW * 0.5f + 4f + dist * 0.75f;
                for (float x = -hw; x < hw; x += sp)
                {
                    var p = new Vector3(x + r.Range(-0.25f, 0.25f) * sp, 0, z + r.Range(-0.2f, 0.2f) * sp);
                    if (c.Blocked(new Vector2(p.x, p.z), 0.25f))
                    {
                        continue;
                    }

                    float keep = 1f - Mathf.Clamp01((Mathf.Abs(p.x) / hw - 0.75f) * 3f) * 0.7f - Mathf.Clamp01((dist - 30f) / 16f) * 0.6f;
                    if (!r.Chance(keep))
                    {
                        continue;
                    }

                    people.Add(new Person { Pos = p, Yaw = r.Range(-15f, 15f), Near = dist < 14f, Order = dist + Mathf.Abs(x) * 0.3f, Bucket = -1 });
                }
            }
        }

        // ---------- the bounce ----------

        private static RuntimeAnimatorController Controller(VenueContext c)
        {
            var s = c.S;
            float intense = s.Mood >= 2 ? 0.13f : s.Mood == 1 ? 0.085f : 0.045f;
            var mellow = Clip(c, "CrowdMellow", 0.015f, false);
            var normal = Clip(c, "CrowdNormal", s.Mood == 0 ? 0.025f : 0.045f, true);
            var wild = Clip(c, "CrowdIntense", intense, true);

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{c.Folder}/crowd.controller");
            foreach (var t in new[] { "CrowdRealtime", "CrowdMellow", "CrowdNormal", "CrowdIntense" })
            {
                ctrl.AddParameter(t, AnimatorControllerParameterType.Trigger);
            }

            ctrl.AddParameter("CrowdClap", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("BPMAdjust", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("RNG", AnimatorControllerParameterType.Float);
            var ps = ctrl.parameters;
            foreach (var p in ps)
            {
                if (p.name == "BPMAdjust") p.defaultFloat = 1f;
            }

            ctrl.parameters = ps;
            var sm = ctrl.layers[0].stateMachine;
            AnimatorState Add(string name, AnimationClip clip)
            {
                var st = sm.AddState(name);
                st.motion = clip;
                st.speedParameterActive = true;
                st.speedParameter = "BPMAdjust";
                return st;
            }

            var sMellow = Add("Mellow", mellow);
            var sNormal = Add("Normal", normal);
            var sWild = Add("Intense", wild);
            sm.defaultState = sNormal;
            foreach (var (trigger, state) in new[] { ("CrowdMellow", sMellow), ("CrowdNormal", sNormal), ("CrowdRealtime", sNormal), ("CrowdIntense", sWild) })
            {
                var tr = sm.AddAnyStateTransition(state);
                tr.AddCondition(AnimatorConditionMode.If, 0, trigger);
                tr.duration = 0.4f;
                tr.hasExitTime = false;
                tr.canTransitionToSelf = false;
            }

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        /// <summary>Two seconds = four beats at 120 BPM. Each phase group bounces on the beat, a quarter beat apart.</summary>
        private static AnimationClip Clip(VenueContext c, string name, float amp, bool bounce)
        {
            var clip = new AnimationClip { name = name, frameRate = 30 };
            const int samples = 48;
            for (int b = 0; b < Buckets.Length; b++)
            {
                for (int ph = 0; ph < Phases; ph++)
                {
                    string path = $"CareerCrowd_{Buckets[b]}/Phase{ph}";
                    var keys = new (float t, float v)[samples + 1];
                    for (int i = 0; i <= samples; i++)
                    {
                        float t = i * 2f / samples;
                        float shift = ph * 0.25f + b * 0.07f;
                        float v = bounce
                            ? amp * Mathf.Pow(Mathf.Abs(Mathf.Sin(Mathf.PI * 2f * (t + shift * 0.5f))), 1.5f)
                            : amp * (0.5f - 0.5f * Mathf.Cos(Mathf.PI * (t + shift * 2f)));
                        keys[i] = (t, v);
                    }

                    var zero = BCV_Band.Keys((0, 0), (2, 0));
                    BCV_Band.Curve(clip, path, "m_LocalPosition.x", zero);
                    BCV_Band.Curve(clip, path, "m_LocalPosition.y", keys);
                    BCV_Band.Curve(clip, path, "m_LocalPosition.z", zero);
                }
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            return c.SaveAsset(clip, name + ".anim");
        }
    }
}
