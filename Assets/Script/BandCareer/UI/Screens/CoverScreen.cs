using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Helpers;

namespace BandCareer.Game.UI
{
    /// <summary>Choosing a record's cover: a design in any of its colours, or a picture of the player's own. It changes nothing but the look.</summary>
    public sealed class CoverScreen : CareerScreen
    {
        private readonly int _projectId;
        private string _artwork;
        private int _palette, _number;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => "The cover";
        public override string Eyebrow => Project.Title;

        public CoverScreen(int projectId)
        {
            _projectId = projectId;
            _artwork = Project.Artwork ?? CareerCover.Default(projectId);
            _selected = CareerCover.TryDesign(_artwork, out int style, out _palette, out _number) ? StyleKey(style) : _artwork;
        }

        private AlbumProject Project => CareerAlbums.Project(_projectId);
        private static string StyleKey(int style) => "style:" + style;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem> { ListItem.Heading("Designs", "Colours") };
            for (int i = 0; i < CareerCover.Styles.Length; i++)
                items.Add(new ListItem { Key = StyleKey(i), Data = i, Title = CareerCover.Styles[i], Right = CareerCover.ColourName(_palette) });
            var own = CareerCover.OwnPictures();
            items.Add(ListItem.Heading(own.Count == 0 ? "No pictures of your own yet" : "Your own pictures"));
            items.AddRange(own.Select(f => new ListItem { Key = CareerCover.File(f), Title = Path.GetFileNameWithoutExtension(f) }));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Use;
            ShowDetail();
        }

        private bool OnDesign => _list?.Selected?.Data is int;

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "UseCover", Use);
            yield return new CareerButton(MenuAction.Yellow, "CoversFolder", () => FileExplorerHelper.OpenFolder(CareerCover.Folder));
            if (!OnDesign) yield break;
            yield return new CareerButton(MenuAction.Blue, "AnotherLikeIt", () => Change(0, 1));
            yield return new CareerButton(MenuAction.Left, "Colours", () => Change(-1, 0));
            yield return new CareerButton(MenuAction.Right, "Colours", () => Change(1, 0));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Change(int palette, int number)
        {
            _palette = (_palette + palette + CareerCover.Colours) % CareerCover.Colours;
            _number = (_number + number) % 1000;
            Redraw();
        }

        private void Use()
        {
            CareerApp.Save.Run("cover", s => CareerApp.Career.SetArtwork(s, _projectId, _artwork));
            Host.Back();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _artwork = _list.Selected?.Data is int style ? CareerCover.Design(style, _palette, _number) : _selected;
            Ui.Clear(_detail);
            const float size = 600f;
            CareerCover.Draw(_detail, (CareerTheme.DetailWidth - size) / 2f, CareerTheme.PanelPadding, size, _artwork, _projectId, Project.Title, CareerApp.State.BandName);
            new CareerStack(_detail, CareerTheme.PanelPadding, CareerTheme.PanelPadding + size + 24f, CareerTheme.DetailTextWidth)
                .Small(OnDesign ? "Pictures of your own go in the covers folder, JPG or PNG. Square ones fit best." : "A picture of your own, cut square from the middle.");
        }
    }
}
