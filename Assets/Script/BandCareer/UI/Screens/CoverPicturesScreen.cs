using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>One category of the game's free pictures as a grid, to choose a record's cover from.</summary>
    public sealed class CoverPicturesScreen : CareerScreen
    {
        private const int Columns = 5, Rows = 4, PerPage = Columns * Rows;
        private const float Cell = 180f, CellGap = 15f;

        private readonly int _projectId;
        private int _category, _index;

        public CoverPicturesScreen(int projectId, int category, string selectedId = null, bool single = false)
        {
            _single = single;
            _projectId = projectId;
            _category = Mathf.Clamp(category, 0, Math.Max(0, CoverPictures.Categories.Count - 1));
            _index = Math.Max(0, Pictures.FindIndex(p => p.Id == selectedId));
        }

        public override string Title => Category?.Name ?? "Pictures";
        public override string Eyebrow => RecordName + " · The cover";

        private readonly bool _single;
        private Release Single => CareerAlbums.Release(_projectId);
        private AlbumProject Project => _single ? null : CareerAlbums.Project(_projectId);
        private CoverPictures.Category Category => CoverPictures.Categories.Count == 0 ? null : CoverPictures.Categories[_category];
        private List<CoverPictures.Picture> Pictures => Category?.Pictures ?? new List<CoverPictures.Picture>();
        private CoverPictures.Picture Selected => _index < Pictures.Count ? Pictures[_index] : null;
        private string Current => _single ? Single.Artwork : Project.Artwork;
        private string RecordName => _single ? Single.Title : Project.DisplayName();
        private string Words => _single ? Single.Title : Project.Title ?? "";
        private int DrawId => _single ? _projectId + 5 : _projectId;

        private void Keep(string artwork)
        {
            artwork = CareerCover.WithLabels(artwork, CareerCover.Labels(_single ? CareerAlbums.Release(_projectId).Artwork : CareerAlbums.Project(_projectId).Artwork));
            if (_single) CareerApp.Save.Run("cover", x => CareerApp.Career.SetSingleArtwork(x, _projectId, artwork));
            else CareerApp.Save.Run("cover", x => CareerApp.Career.SetArtwork(x, _projectId, artwork));
        }

        protected override void Build(RectTransform body)
        {
            var pictures = Pictures;
            int first = _index / PerPage * PerPage;
            for (int i = first; i < Math.Min(first + PerPage, pictures.Count); i++)
            {
                int at = i - first;
                float x = at % Columns * (Cell + CellGap), y = at / Columns * (Cell + CellGap);
                if (i == _index) Ui.Box(body, "Selected", CareerTheme.SelectedEdge, 8f).rectTransform.Place(x - 6f, y - 6f, Cell + 12f, Cell + 12f);
                var image = Ui.Rect(body, "Picture").gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.texture = CareerCover.Thumbnail(pictures[i].Id);
                if (image.texture == null) image.color = CareerTheme.PanelEdge;
                image.rectTransform.Place(x, y, Cell, Cell);
            }

            var detail = Ui.DetailPanel(body);
            var picture = Selected;
            if (picture == null)
            {
                new CareerStack(detail, CareerTheme.PanelPadding, CareerTheme.PanelPadding, CareerTheme.DetailTextWidth).Body("There are no pictures here.");
                return;
            }

            const float size = 600f;
            CareerCover.Draw(detail, (CareerTheme.DetailWidth - size) / 2f, CareerTheme.PanelPadding, size, CareerCover.Photo(picture.Id), DrawId, Words, CareerApp.State);
            var stack = new CareerStack(detail, CareerTheme.PanelPadding, CareerTheme.PanelPadding + size + 24f, CareerTheme.DetailTextWidth);
            string about = string.Join(", ", picture.About.Concat(picture.Colours).Distinct().Take(4));
            stack.Small((_index + 1) + " of " + pictures.Count + (about.Length > 0 ? " · " + about : ""));
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected != null) yield return new CareerButton(MenuAction.Green, "UseCover", Use);
            if (CoverPictures.Categories.Count > 1) yield return new CareerButton(MenuAction.Yellow, "NextCategory", NextCategory);
            yield return new CareerButton(MenuAction.Left, "Across", () => Step(-1));
            yield return new CareerButton(MenuAction.Right, "Across", () => Step(1));
        }

        public override void Move(int step, bool repeat) => Step(step * Columns);

        private void Step(int by)
        {
            int count = Pictures.Count;
            if (count == 0) return;
            int next = Mathf.Clamp(_index + by, 0, count - 1);
            if (next == _index) return;
            _index = next;
            Redraw();
        }

        private void NextCategory()
        {
            _category = (_category + 1) % CoverPictures.Categories.Count;
            _index = 0;
            Redraw();
        }

        private void Use()
        {
            var picture = Selected;
            if (picture == null) return;
            Keep(CareerCover.Photo(picture.Id));
            Host.Back();
            Host.Back();
        }
    }
}
