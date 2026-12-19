using System.Collections.Generic;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The record's name and the band's, put anywhere over the cover's picture, or left off.</summary>
    public sealed class CoverTextScreen : CareerScreen
    {
        private readonly int _projectId;
        private readonly bool _single;
        private readonly CareerCover.Label[] _labels;
        private int _on;

        public CoverTextScreen(int projectId, bool single)
        {
            _projectId = projectId;
            _single = single;
            _labels = CareerCover.Labels(Current);
        }

        private string Current => _single ? CareerAlbums.Release(_projectId).Artwork : CareerAlbums.Project(_projectId).Artwork;
        private string Words => _single ? CareerAlbums.Release(_projectId).Title : CareerAlbums.Project(_projectId).Title ?? "";
        private static readonly string[] Names = { "The title", "The band's name" };

        public override string Title => "Words on the cover";
        public override string Eyebrow => Words;

        protected override void Build(RectTransform body)
        {
            const float size = 700f;
            CareerCover.Draw(body, 0f, 0f, size, CareerCover.WithLabels(Current, _labels), _projectId, Words, CareerApp.State);
            var panel = Ui.DetailPanel(body);
            var stack = new CareerStack(panel, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var label = _labels[_on];
            stack.Eyebrow("Moving").Title(Names[_on]).Heading(label.Shown ? "On the cover" : "Left off").Space(12f);
            stack.Body("Up, down, left and right move it. Switch between the title and the band's name, show or hide each, and change its colour.", CareerTheme.Title);
        }

        private void Nudge(int x, int y)
        {
            var label = _labels[_on];
            label.Shown = true;
            label.X = Mathf.Clamp(label.X + x, 0, CareerCover.Label.Steps);
            label.Y = Mathf.Clamp(label.Y + y, 0, CareerCover.Label.Steps);
            Redraw();
        }

        public override void Move(int step, bool repeat) => Nudge(0, step);
        public override void Tick() { }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "Done", Save);
            yield return new CareerButton(MenuAction.Left, "Move", () => Nudge(-1, 0));
            yield return new CareerButton(MenuAction.Right, "Move", () => Nudge(1, 0));
            yield return new CareerButton(MenuAction.Yellow, "CoverWhich", () => { _on = 1 - _on; Redraw(); });
            yield return new CareerButton(MenuAction.Blue, "CoverShow", () => { _labels[_on].Shown = !_labels[_on].Shown; Redraw(); });
            yield return new CareerButton(MenuAction.Orange, "Colours", () => { _labels[_on].Dark = !_labels[_on].Dark; Redraw(); });
        }

        private void Save()
        {
            string artwork = CareerCover.WithLabels(Current, _labels);
            if (_single) CareerApp.Save.Run("cover", s => CareerApp.Career.SetSingleArtwork(s, _projectId, artwork));
            else CareerApp.Save.Run("cover", s => CareerApp.Career.SetArtwork(s, _projectId, artwork));
            Host.Back();
        }
    }
}
