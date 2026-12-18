using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>What a bunch of songs sounds like, in bars, beside the band's whole repertoire for comparison.</summary>
    public sealed class SoundScreen : CareerScreen
    {
        private readonly string _title, _eyebrow, _what;
        private readonly List<string> _keys;

        public override string Title => _title;
        public override string Eyebrow => _eyebrow;

        /// <param name="what">What the songs are, over their bars ("This set").</param>
        public SoundScreen(string title, string eyebrow, string what, IEnumerable<string> songKeys)
        {
            _title = title;
            _eyebrow = eyebrow;
            _what = what;
            _keys = songKeys.ToList();
        }

        protected override void Build(RectTransform body)
        {
            const float width = (CareerTheme.Width - 2f * CareerTheme.Margin - CareerTheme.Gap) / 2f;
            Column(body, 0f, width, _what, _keys);
            Column(body, width + CareerTheme.Gap, width, "All the band's songs", CareerApp.State.Repertoire.Keys);
        }

        private static void Column(RectTransform body, float x, float width, string what, IEnumerable<string> keys)
        {
            var panel = Ui.Panel(body, "Panel");
            panel.Place(x, 0f, width, 640f);
            var stack = new CareerStack(panel, CareerTheme.PanelPadding, 36f, width - 2f * CareerTheme.PanelPadding);
            stack.Heading(what).Space(10f);
            var profile = SoundProfile.Of(CareerApp.World, keys);
            if (profile.IsEmpty) stack.Body("No songs yet.");
            else stack.Sound(profile);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield break;
        }
    }
}
