using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using YARG.Venue.Characters;

namespace BandCareerVenues
{
    /// <summary>
    /// The five band slots YARG needs (Bass, Guitar, Drums, Vocals, Keys), each a stand-in musician with a small
    /// tempo-synced groove. A player's own .yargchar replaces a slot at load; the drum kit, keyboard and mic stand stay.
    /// </summary>
    public static class BCV_Band
    {
        private static Vector2 T(int thing) => BCV_Art.ThingUv(thing);

        public static void Build(VenueContext c)
        {
            var s = c.S;
            var r = new Rng(s.Seed * 31 + 5);
            var tops = BCV_People.TopsFor(s.BandGenre);
            Look NewLook(bool longHairLikely)
            {
                var l = BCV_People.RandomLook(r, tops);
                l.Height = r.Range(1.72f, 1.86f);
                if (longHairLikely && r.Chance(0.7f)) l.HairStyle = 1;
                if (s.BandGenre == "punk" && r.Chance(0.3f)) l.HairStyle = 4;
                return l;
            }

            bool metal = s.BandGenre == "metal";
            Member(c, VenueCharacter.CharacterType.Drums, c.Slots["Drums"], 180f, NewLook(metal));
            Member(c, VenueCharacter.CharacterType.Guitar, c.Slots["Guitar"], 180f + 12f, NewLook(metal));
            Member(c, VenueCharacter.CharacterType.Bass, c.Slots["Bass"], 180f - 12f, NewLook(metal));
            Member(c, VenueCharacter.CharacterType.Keys, c.Slots["Keys"], 180f + 18f, NewLook(false));
            Member(c, VenueCharacter.CharacterType.Vocals, c.Slots["Vocals"], 180f, NewLook(metal));
        }

        private static void Member(VenueContext c, VenueCharacter.CharacterType type, Vector3 pos, float yaw, Look look)
        {
            var s = c.S;
            bool seated = type == VenueCharacter.CharacterType.Drums;
            var k = new BCV_People.Skeleton(look.Height, look.Build, seated);
            var root = new GameObject(type.ToString());
            root.transform.SetParent(c.BandT, false);
            root.transform.position = pos;
            root.transform.rotation = Quaternion.Euler(0, yaw, 0);
            var place = root.transform.localToWorldMatrix;
            c.SlotT[type.ToString()] = root.transform;

            var parts = new Dictionary<BCV_People.Part, MeshBuilder>();
            foreach (BCV_People.Part p in System.Enum.GetValues(typeof(BCV_People.Part)))
            {
                parts[p] = new MeshBuilder();
            }

            var pivots = new Dictionary<BCV_People.Part, Vector3>
            {
                { BCV_People.Part.Legs, Vector3.zero },
                { BCV_People.Part.Torso, k.Hip },
                { BCV_People.Part.Head, k.NeckBase },
                { BCV_People.Part.ArmL, k.ShoulderL },
                { BCV_People.Part.ArmR, k.ShoulderR },
            };

            Vector3? handL = null, handR = null, hintL = null, hintR = null;
            ArmPose left = ArmPose.Down, right = ArmPose.Down;
            var instrument = new MeshBuilder();
            bool sticks = false;
            float headPitch = 0f;

            switch (type)
            {
                case VenueCharacter.CharacterType.Guitar:
                case VenueCharacter.CharacterType.Bass:
                {
                    bool bass = type == VenueCharacter.CharacterType.Bass;
                    var kind = bass ? BCV_Props.GuitarKind.Bass : s.Acoustic ? BCV_Props.GuitarKind.Acoustic : BCV_Props.GuitarKind.Electric;
                    var g = kind == BCV_Props.GuitarKind.Acoustic ? new Vector3(0.03f, k.Hip.y + 0.06f, 0.18f) : new Vector3(0.06f, k.Hip.y - 0.03f, 0.15f);
                    var rot = Quaternion.AngleAxis(kind == BCV_Props.GuitarKind.Acoustic ? 66f : 62f, Vector3.forward) * Quaternion.Euler(-8, 0, 0);
                    float reach = BCV_Props.Guitar(instrument, Matrix4x4.Translate(-k.Hip) * Matrix4x4.TRS(g, rot, Vector3.one), kind,
                        bass ? s.BassColour : s.GuitarColour);
                    float top = kind == BCV_Props.GuitarKind.Acoustic ? 0.27f : 0.2f;
                    handL = g + rot * new Vector3(0, top + (reach - top) * 0.45f, 0.03f);
                    handR = g + rot * new Vector3(0.03f, -0.03f, 0) + new Vector3(0, 0, 0.07f);
                    hintL = new Vector3(-1, -0.7f, 0.1f);
                    hintR = new Vector3(1, -0.2f, -0.6f);
                    // Strap
                    instrument.Tube(Matrix4x4.Translate(-k.Hip).MultiplyPoint3x4(g + rot * new Vector3(0, top, -0.03f)),
                        Matrix4x4.Translate(-k.Hip).MultiplyPoint3x4(k.ShoulderL + new Vector3(0.02f, 0.04f, -0.02f)), 0.012f, 0.012f, 4, false, T(BCV_Art.Thing.Black));
                    instrument.Tube(Matrix4x4.Translate(-k.Hip).MultiplyPoint3x4(g + rot * new Vector3(0, -0.24f, -0.03f)),
                        Matrix4x4.Translate(-k.Hip).MultiplyPoint3x4(new Vector3(0.12f, k.Hip.y + 0.05f, -0.06f)), 0.012f, 0.012f, 4, false, T(BCV_Art.Thing.Black));
                    headPitch = 12f;
                    break;
                }
                case VenueCharacter.CharacterType.Vocals:
                {
                    var mouth = k.HeadCentre + new Vector3(0, -0.035f * k.H, 0.072f * k.H);
                    var tip = mouth + new Vector3(0, -0.015f, 0.05f);
                    var standBase = new Vector3(0, 0, 0.44f);
                    var standM = place * Matrix4x4.Translate(standBase);
                    BCV_Props.MicStand(c.Gear, standM, tip.y - 0.02f, tip - standBase);
                    handR = tip + new Vector3(0.0f, -0.06f, 0.1f);
                    hintR = new Vector3(1, -1, 0);
                    left = s.Mood >= 2 ? ArmPose.Fist : ArmPose.Free;
                    break;
                }
                case VenueCharacter.CharacterType.Keys:
                {
                    BCV_Props.Keyboard(c.Gear, place * Matrix4x4.Translate(new Vector3(0, 0, 0.46f)), 0.8f, s.KeysColour);
                    handL = new Vector3(-0.2f, 0.95f, 0.36f);
                    handR = new Vector3(0.18f, 0.95f, 0.36f);
                    hintL = new Vector3(-1, -1, -0.3f);
                    hintR = new Vector3(1, -1, -0.3f);
                    headPitch = 18f;
                    break;
                }
                case VenueCharacter.CharacterType.Drums:
                {
                    BCV_Props.DrumKit(c.Gear, place, s.Drums, s.StageW < 6f);
                    handL = new Vector3(-0.2f, 0.82f, 0.3f);
                    handR = new Vector3(0.3f, 0.86f, 0.3f);
                    hintL = new Vector3(-1, -1, -0.6f);
                    hintR = new Vector3(1, -1, -0.6f);
                    sticks = true;
                    headPitch = 10f;
                    break;
                }
            }

            BCV_People.Draw(look, k, left, right, BCV_People.Detail.Band, p => parts[p],
                p => Matrix4x4.Translate(-pivots[p]), headPitch, 0f, handL, handR, hintL, hintR);

            if (sticks)
            {
                foreach (var (side, hand, hint) in new[] { (-1, handL.Value, hintL.Value), (1, handR.Value, hintR.Value) })
                {
                    var shoulder = side < 0 ? k.ShoulderL : k.ShoulderR;
                    var h = hand;
                    var elbow = k.Elbow(shoulder, ref h, hint);
                    var dir = (h - elbow).normalized;
                    var a = h + dir * 0.02f;
                    var b = a + (dir + Vector3.down * 0.25f + Vector3.forward * 0.3f).normalized * 0.4f;
                    var part = side < 0 ? BCV_People.Part.ArmL : BCV_People.Part.ArmR;
                    parts[part].Tube(a - pivots[part], b - pivots[part], 0.008f, 0.006f, 6, true, T(BCV_Art.Thing.WoodLight));
                }
            }

            // Objects for the parts: Legs, Torso (hips) > Head, ArmL, ArmR, Instrument
            var people = BCV_Art.People();
            var legs = c.Obj(root.transform, "Legs", parts[BCV_People.Part.Legs], people, true);
            var torso = c.Obj(root.transform, "Torso", parts[BCV_People.Part.Torso], people, true);
            torso.transform.localPosition = k.Hip;
            var head = c.Obj(torso.transform, "Head", parts[BCV_People.Part.Head], people, true);
            head.transform.localPosition = k.NeckBase - k.Hip;
            var armL = c.Obj(torso.transform, "ArmL", parts[BCV_People.Part.ArmL], people, true);
            armL.transform.localPosition = k.ShoulderL - k.Hip;
            var armR = c.Obj(torso.transform, "ArmR", parts[BCV_People.Part.ArmR], people, true);
            armR.transform.localPosition = k.ShoulderR - k.Hip;
            if (!instrument.IsEmpty)
            {
                c.Obj(torso.transform, "Instrument", instrument, BCV_Art.Gear(), true);
            }

            // The slot itself
            var animator = root.AddComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = Controller(c, type);
            var character = root.AddComponent<VenueCharacter>();
            character.Type = type;
            var so = new SerializedObject(character);
            so.FindProperty("_actionsPerAnimationCycle").intValue = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void Wire(VenueContext c, CharacterManager manager)
        {
            foreach (var ch in c.BandT.GetComponentsInChildren<VenueCharacter>(true))
            {
                var so = new SerializedObject(ch);
                so.FindProperty("_characterManager").objectReferenceValue = manager;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        // ---------- the groove ----------

        private static RuntimeAnimatorController Controller(VenueContext c, VenueCharacter.CharacterType type)
        {
            float a = c.S.Headbang;
            var clip = new AnimationClip { name = "Groove_" + type, frameRate = 30 };
            // One cycle = two beats at 120 BPM; the character's SpeedAdjustment fits it to the song's tempo
            Rot(clip, "Torso", x: Keys((0, 0), (0.15f, 2.5f * a), (0.5f, 0), (0.65f, 2.5f * a), (1, 0)),
                z: Keys((0, -1.4f * a), (0.5f, 1.4f * a), (1, -1.4f * a)));
            Rot(clip, "Torso/Head", x: Keys((0, 0), (0.14f, 7f * a), (0.5f, 0), (0.64f, 7f * a), (1, 0)));
            switch (type)
            {
                case VenueCharacter.CharacterType.Guitar:
                case VenueCharacter.CharacterType.Bass:
                    Rot(clip, "Torso/ArmR", x: Keys((0, 0), (0.1f, -7), (0.25f, 0), (0.35f, -7), (0.5f, 0), (0.6f, -7), (0.75f, 0), (0.85f, -7), (1, 0)));
                    Rot(clip, "Torso/ArmL", z: Keys((0, 0), (0.5f, 2.5f), (1, 0)));
                    break;
                case VenueCharacter.CharacterType.Drums:
                    Rot(clip, "Torso/ArmL", x: Keys((0, -10), (0.22f, -16), (0.27f, 5), (0.45f, -10), (0.72f, -16), (0.77f, 5), (1, -10)));
                    Rot(clip, "Torso/ArmR", x: Keys((0, 5), (0.12f, -12), (0.25f, 5), (0.37f, -12), (0.5f, 5), (0.62f, -12), (0.75f, 5),
                        (0.87f, -12), (1, 5)));
                    break;
                case VenueCharacter.CharacterType.Keys:
                    Rot(clip, "Torso/ArmL", x: Keys((0, 0), (0.25f, -4), (0.5f, 0), (0.75f, -4), (1, 0)));
                    Rot(clip, "Torso/ArmR", x: Keys((0, -4), (0.25f, 0), (0.5f, -4), (0.75f, 0), (1, -4)));
                    break;
                case VenueCharacter.CharacterType.Vocals:
                    Rot(clip, "Torso/ArmL", z: Keys((0, 0), (0.5f, -9), (1, 0)), x: Keys((0, 0), (0.5f, -6), (1, 0)));
                    break;
            }

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            c.SaveAsset(clip, $"groove_{type}.anim");

            var ctrl = AnimatorController.CreateAnimatorControllerAtPath($"{c.Folder}/band_{type}.controller");
            ctrl.AddParameter("SpeedAdjustment", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("UnclampedSpeedAdjustment", AnimatorControllerParameterType.Float);
            var ps = ctrl.parameters;
            foreach (var p in ps)
            {
                p.defaultFloat = 1f;
            }

            ctrl.parameters = ps;
            var sm = ctrl.layers[0].stateMachine;
            var state = sm.AddState("Groove");
            state.motion = clip;
            state.speedParameterActive = true;
            state.speedParameter = "SpeedAdjustment";
            sm.defaultState = state;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        public static (float t, float v)[] Keys(params (float t, float v)[] k) => k;

        /// <summary>Euler rotation curves for a transform; missing axes are held at zero.</summary>
        public static void Rot(AnimationClip clip, string path, (float t, float v)[] x = null, (float t, float v)[] y = null,
            (float t, float v)[] z = null)
        {
            var zero = Keys((0, 0), (1, 0));
            Curve(clip, path, "localEulerAnglesRaw.x", x ?? zero);
            Curve(clip, path, "localEulerAnglesRaw.y", y ?? zero);
            Curve(clip, path, "localEulerAnglesRaw.z", z ?? zero);
        }

        public static void Curve(AnimationClip clip, string path, string property, (float t, float v)[] keys)
        {
            var curve = new AnimationCurve(keys.Select(k => new Keyframe(k.t, k.v)).ToArray());
            for (int i = 0; i < curve.length; i++)
            {
                AnimationUtility.SetKeyLeftTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
                AnimationUtility.SetKeyRightTangentMode(curve, i, AnimationUtility.TangentMode.ClampedAuto);
            }

            AnimationUtility.SetEditorCurve(clip, EditorCurveBinding.FloatCurve(path, typeof(Transform), property), curve);
        }
    }
}
