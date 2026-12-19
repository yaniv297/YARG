using System.Collections.Generic;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>What the band is, as a music paper might put it, and what's behind that.</summary>
    public sealed class BandSoundScreen : CareerScreen
    {
        public override CareerTab Tab => CareerTab.Fans;
        public override string Title => "Your sound";
        public override string Eyebrow => CareerApp.State.BandName;

        protected override void Build(RectTransform body)
        {
            var reading = CareerBandSound.Read();
            float width = CareerTheme.Width - 2f * CareerTheme.Margin, pad = CareerTheme.PanelPadding;
            var top = Ui.Panel(body, "Press");
            var press = new CareerStack(top, pad, 32f, width - 2f * pad).Quote(reading?.Press ?? "Nothing to say yet.");
            // The number of fans, under what's said about the band.
            Ui.Text(top, "Fans", CareerFans.Count(CareerFans.Total(CareerApp.State)), new TextStyle("Barlow-Bold", 64f), CareerTheme.Title)
                .rectTransform.Place(pad, press.Y, width - 2f * pad, 78f);
            float tall = Mathf.Max(210f, press.Y + 98f);
            top.Place(0f, 0f, width, tall);
            if (reading == null || reading.Styles.Count + reading.Roles.Count == 0) return;

            float half = (width - CareerTheme.Gap) / 2f, y = tall + CareerTheme.Gap;
            var left = Ui.Panel(body, "Styles");
            left.Place(0f, y, half, 460f);
            var stack = new CareerStack(left, pad, 30f, half - 2f * pad);
            stack.Eyebrow("Your styles", CareerTheme.Pink).Body(string.Join("  ·  ", reading.Styles)).Space(14f);
            if (reading.Ties.Count > 0) stack.Eyebrow("What ties it together", CareerTheme.Pink);
            foreach (var line in reading.Ties) stack.Body(line);

            var right = Ui.Panel(body, "Songs");
            right.Place(half + CareerTheme.Gap, y, half, 460f);
            stack = new CareerStack(right, pad, 30f, half - 2f * pad);
            if (reading.Roles.Count > 0) stack.Eyebrow("Who does what", CareerTheme.Pink);
            foreach (var (role, song) in reading.Roles) stack.Fact(role, song);
            stack.Space(14f);
            if (reading.Stretch.Count > 0) stack.Eyebrow("Room to stretch", CareerTheme.Pink);
            foreach (var line in reading.Stretch) stack.Body(line);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "YourFans", () => Host.Go(new AudienceScreen()));
        }
    }
}
