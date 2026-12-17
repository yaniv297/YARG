using BandCareer.Sim;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// The career's line at the top of YARG's score screen, between the songs of a gig: where in the set the band is, what's
    /// next, and how well the song just played is known. How it went down waits for the report.
    /// </summary>
    public static class CareerScoreStrip
    {
        private const float Width = 800f, Height = 104f;

        private static GameObject _strip;

        public static void Hide()
        {
            if (_strip != null) Object.Destroy(_strip);
            _strip = null;
        }

        /// <param name="mastery">Null when nobody but bots played.</param>
        public static void Show(string place, string next, string mastery)
        {
            Hide();
            var go = _strip = new GameObject("Band Career Strip", typeof(RectTransform));
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(CareerTheme.Width, 1080f);
            scaler.matchWidthOrHeight = 0f;

            var panel = Ui.Box(go.transform, "Panel", CareerTheme.Background, 14f).rectTransform;
            panel.Place((CareerTheme.Width - Width) / 2f, 14f, Width, Height);
            Ui.Outline(panel, "Edge", CareerTheme.PanelEdge, 14f).rectTransform.Fill();
            Ui.Text(panel, "Place", place, CareerTheme.EyebrowStyle, CareerTheme.Pink, TextAlignmentOptions.Center).rectTransform.Place(20f, 12f, Width - 40f, 28f);
            Ui.Text(panel, "Next", next, CareerTheme.Heading, CareerTheme.Bright, TextAlignmentOptions.Center).rectTransform.Place(20f, 36f, Width - 40f, 38f);
            if (mastery != null) Ui.Text(panel, "Mastery", mastery, CareerTheme.Small, CareerTheme.Muted, TextAlignmentOptions.Center).rectTransform.Place(20f, 70f, Width - 40f, 30f);
        }

        /// <summary>"Strong · 98.3% · mastery 65 to 100, now mastered"</summary>
        public static string Mastery(string songKey, double percent, bool fullCombo, bool goldStars, bool failed, float speed)
        {
            if (!CareerApp.State.Repertoire.TryGetValue(songKey, out var entry)) return null;
            var tuning = CareerApp.World.Tuning;
            int needed = tuning.Mastery.MasteredAt;
            string name = entry.Song.Title + " · " + (fullCombo ? "full combo" : CareerText.Percent(percent) + (goldStars ? ", gold stars" : "")) + " · ";
            if (entry.MasteryPoints >= needed) return name + "already mastered";
            var outcome = failed ? SlotOutcome.Rough : speed < 0.999f ? SlotOutcome.Slowed : SlotOutcome.Performed;
            int after = entry.MasteryPoints + RepertoireRules.PointsFor(outcome, percent, fullCombo, tuning.Mastery, goldStars);
            return name + (after >= needed ? "now mastered" : "mastery " + after + " of " + needed);
        }
    }
}
