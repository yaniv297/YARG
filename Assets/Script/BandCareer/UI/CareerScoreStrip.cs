using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YARG;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The career's panel on YARG's score screen, after a gig song or a rehearsal: where in the set the band is, the
    /// song's mastery (stage, bar, what this play added) and, at a gig, how the crowd took it. It sits beside YARG's
    /// score cards, which are centred; with three or more cards there's no room at the side, so it goes small at the top.
    /// </summary>
    public static class CareerScoreStrip
    {
        public sealed class Info
        {
            /// <summary>"Song 2 of 5 · The Fleece", or "Rehearsal".</summary>
            public string Eyebrow;
            public string Title;
            /// <summary>Null when the song isn't in the repertoire.</summary>
            public MasteryChange Mastery;
            /// <summary>False when nobody but bots played.</summary>
            public bool AnyHuman = true;
            /// <summary>A whole sentence about the crowd, or null (rehearsals).</summary>
            public string Crowd;
            /// <summary>"Next: ..." at a gig, else null.</summary>
            public string Next;
        }

        private const float SideWidth = 440f, SideX = 44f, SideY = 150f, Pad = 28f;
        private const float TopWidth = 820f, TopHeight = 118f;
        /// <summary>YARG's score cards: about this wide, 25 apart, centred with 25 either side.</summary>
        private const float CardWidth = 440f, CardGap = 25f;

        private static GameObject _strip;

        public static void Hide()
        {
            if (_strip != null) Object.Destroy(_strip);
            _strip = null;
        }

        public static void Show(Info info)
        {
            Hide();
            var go = _strip = new GameObject("Band Career Panel", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CareerTheme.Width, 1080f);
            scaler.matchWidthOrHeight = 0f;

            int cards = GlobalVariables.State.ScoreScreenStats?.PlayerScores?.Length ?? 1;
            float cardsWidth = cards * CardWidth + (cards - 1) * CardGap + 2f * CardGap;
            var root = (RectTransform) go.transform;
            if ((CareerTheme.Width - cardsWidth) / 2f >= SideX + SideWidth + 12f) Side(root, info);
            else Top(root, info);
        }

        /// <summary>The full panel, down the left of the cards.</summary>
        private static void Side(RectTransform root, Info info)
        {
            var box = Ui.Box(root, "Panel", CareerTheme.Background, CareerTheme.PanelRadius).rectTransform;
            box.Place(SideX, SideY, SideWidth, 100f);
            float inner = SideWidth - 2f * Pad;
            var stack = new CareerStack(box, Pad, Pad, inner);
            stack.Eyebrow(info.Eyebrow, CareerTheme.Pink).Heading(info.Title, CareerTheme.Bright).Space(10f);

            var m = info.Mastery;
            if (m != null)
            {
                stack.Eyebrow("Mastery");
                stack.Heading(StageWords(m), StageColor(m.Stage));
                Bar(box, Pad, stack.Y, inner, m);
                stack.Space(24f);
                stack.Body(MasteryWords(m, info.AnyHuman));
                stack.Space(8f);
            }

            if (info.Crowd != null) stack.Eyebrow("The crowd").Body(info.Crowd, CareerTheme.Cyan).Space(8f);
            if (info.Next != null) stack.Small(info.Next, CareerTheme.Muted);

            box.Place(SideX, SideY, SideWidth, stack.Y + Pad - 10f);
            Ui.Outline(box, "Edge", CareerTheme.PanelEdge, CareerTheme.PanelRadius).rectTransform.Fill();
        }

        /// <summary>The same in brief across the top, when the cards fill the width.</summary>
        private static void Top(RectTransform root, Info info)
        {
            var box = Ui.Box(root, "Panel", CareerTheme.Background, CareerTheme.PanelRadius).rectTransform;
            box.Place((CareerTheme.Width - TopWidth) / 2f, 8f, TopWidth, TopHeight);
            Ui.Outline(box, "Edge", CareerTheme.PanelEdge, CareerTheme.PanelRadius).rectTransform.Fill();
            float inner = TopWidth - 40f;
            string eyebrow = info.Eyebrow + (info.Next != null ? " · " + info.Next : "");
            Ui.Text(box, "Place", eyebrow, CareerTheme.EyebrowStyle, CareerTheme.Pink, TextAlignmentOptions.Center).rectTransform.Place(20f, 8f, inner, 26f);

            var m = info.Mastery;
            string line = m == null ? info.Title : info.Title + " · " + StageWords(m) + " · " + MasteryWords(m, info.AnyHuman);
            Ui.Text(box, "Mastery", line, CareerTheme.Small, CareerTheme.Bright, TextAlignmentOptions.Center).rectTransform.Place(20f, 34f, inner, 30f);
            if (m != null) Bar(box, 140f, 68f, TopWidth - 280f, m);
            if (info.Crowd != null)
                Ui.Text(box, "Crowd", info.Crowd, CareerTheme.Small, CareerTheme.Cyan, TextAlignmentOptions.Center).rectTransform.Place(20f, 84f, inner, 30f);
        }

        /// <summary>The mastery bar: what was there before, and in green what this play added.</summary>
        private static void Bar(RectTransform parent, float x, float y, float width, MasteryChange m)
        {
            const float height = 14f;
            Ui.Box(parent, "Meter", CareerTheme.PanelEdge, 6f).rectTransform.Place(x, y, width, height);
            float after = Mathf.Clamp01(m.After / (float) m.Needed) * width;
            float before = Mathf.Clamp01(m.Before / (float) m.Needed) * width;
            if (after > before) Ui.Box(parent, "Gained", CareerTheme.Green, 6f).rectTransform.Place(x, y, Mathf.Max(after, height), height);
            if (before > 0f) Ui.Box(parent, "Before", CareerTheme.Cyan, 6f).rectTransform.Place(x, y, Mathf.Max(before, height), height);
        }

        private static string StageWords(MasteryChange m)
        {
            if (m.JustMastered) return "Mastered!";
            switch (m.Stage)
            {
                case MasteryStage.Mastered: return "Mastered";
                case MasteryStage.Learning: return "Learning";
                default: return "New";
            }
        }

        private static Color StageColor(MasteryStage stage) =>
            stage == MasteryStage.Mastered ? CareerTheme.Green : stage == MasteryStage.Learning ? CareerTheme.Amber : CareerTheme.Muted;

        /// <summary>"60 of 100, up from 35."</summary>
        private static string MasteryWords(MasteryChange m, bool anyHuman)
        {
            if (!anyHuman) return "Nobody but bots played, so it doesn't count.";
            if (m.StageBefore == MasteryStage.Mastered) return "Already mastered. Nothing left to learn here.";
            switch (m.Outcome)
            {
                case SlotOutcome.Rough: return "It fell apart on the way, so no mastery this time. Still " + m.After + " of " + m.Needed + ".";
                case SlotOutcome.Slowed: return "Slowed down, so it doesn't count. Mastery only grows at full speed.";
                case SlotOutcome.Performed: break;
                default: return m.After + " of " + m.Needed + ".";
            }

            if (m.JustMastered) return "Up from " + m.Before + " of " + m.Needed + ". It's in the bag.";
            return m.Gained > 0 ? m.After + " of " + m.Needed + ", up from " + m.Before + "." : m.After + " of " + m.Needed + ".";
        }
    }
}
