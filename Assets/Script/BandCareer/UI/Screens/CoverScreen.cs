using System.Collections.Generic;
using System.IO;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Helpers;
using YARG.Menu.Persistent;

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
        public override string Eyebrow => RecordName;

        /// <summary>The cover of a single: its release, not a record project.</summary>
        public static CoverScreen ForSingle(int releaseId) => new CoverScreen(releaseId, true);

        public CoverScreen(int projectId) : this(projectId, false) { }

        private CoverScreen(int projectId, bool single)
        {
            _projectId = projectId;
            _single = single;
            // Pictures only; a design is used just where there are no pictures to offer.
            _artwork = CareerCover.Picture(Current) ?? CareerCover.Default(DrawId);
            var first = CoverPictures.Categories.FirstOrDefault();
            if (first != null && !CareerCover.IsPhoto(_artwork) && Current == null) _artwork = CareerCover.Photo(first.Pictures[0].Id);
            _selected = CareerCover.TryDesign(_artwork, out int style, out _palette, out _number) ? StyleKey(style)
                : CareerCover.IsPhoto(_artwork) && CoverPictures.Find(CareerCover.PhotoId(_artwork)) is { } picture ? CategoryKey(picture.Category)
                : _artwork;
        }

        private readonly bool _single;
        private Release Single => CareerAlbums.Release(_projectId);
        private AlbumProject Project => _single ? null : CareerAlbums.Project(_projectId);
        private static string StyleKey(int style) => "style:" + style;
        private static string CategoryKey(string category) => "pictures:" + category;
        private string Current => _single ? Single.Artwork : Project.Artwork;
        private string RecordName => _single ? Single.Title : Project.DisplayName();
        private string Words => _single ? Single.Title : Project.Title ?? "";
        private int DrawId => _single ? _projectId + 5 : _projectId;

        private void Keep(string artwork)
        {
            artwork = CareerCover.WithLabels(artwork, CareerCover.Labels(Current));
            if (_single) CareerApp.Save.Run("cover", x => CareerApp.Career.SetSingleArtwork(x, _projectId, artwork));
            else CareerApp.Save.Run("cover", x => CareerApp.Career.SetArtwork(x, _projectId, artwork));
        }

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem>();
            var categories = CoverPictures.Categories;
            if (categories.Count == 0)
            {
                items.Add(ListItem.Heading("Designs", "Colours"));
                for (int i = 0; i < CareerCover.Styles.Length; i++)
                    items.Add(new ListItem { Key = StyleKey(i), Data = i, Title = CareerCover.Styles[i], Right = CareerCover.ColourName(_palette) });
            }
            if (categories.Count > 0)
            {
                items.Add(ListItem.Heading("Pictures", CareerText.Number(categories.Sum(c => c.Pictures.Count))));
                items.AddRange(categories.Select(c => new ListItem { Key = CategoryKey(c.Id), Data = c, Title = c.Name, Right = CareerText.Number(c.Pictures.Count) }));
            }

            var own = CareerCover.OwnPictures();
            items.Add(ListItem.Heading(own.Count == 0 ? "No pictures of your own yet" : "Your own pictures"));
            items.AddRange(own.Select(f => new ListItem { Key = CareerCover.File(f), Title = Path.GetFileNameWithoutExtension(f) }));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Use;
            ShowDetail();
        }

        private bool OnDesign => _list?.Selected?.Data is int;
        private CoverPictures.Category OnCategory => _list?.Selected?.Data as CoverPictures.Category;

        public override IEnumerable<CareerButton> Buttons()
        {
            if (OnCategory != null) yield return new CareerButton(MenuAction.Green, "SeePictures", Use);
            else yield return new CareerButton(MenuAction.Green, "UseCover", Use);
            yield return new CareerButton(MenuAction.Yellow, "CoversFolder", () => FileExplorerHelper.OpenFolder(CareerCover.Folder));
            if (CareerCover.IsPhoto(Current) || CareerCover.IsFile(Current))
                yield return new CareerButton(MenuAction.Orange, "CoverText", () => Host.Go(new CoverTextScreen(_projectId, _single)));
            if (!OnDesign) yield break;
            yield return new CareerButton(MenuAction.Blue, "AnotherLikeIt", () => Change(0, 1));
            yield return new CareerButton(MenuAction.Left, "Colours", () => Change(-1, 0));
            yield return new CareerButton(MenuAction.Right, "Colours", () => Change(1, 0));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);

        // A single doesn't go out bare: no leaving until it has a cover.
        public override void Back()
        {
            if (_single && Single.Artwork == null) ToastManager.ToastWarning("Choose a cover for the single first.");
            else base.Back();
        }
        public override void Tick() => _list?.Tick();

        private void Change(int palette, int number)
        {
            _palette = (_palette + palette + CareerCover.Colours) % CareerCover.Colours;
            _number = (_number + number) % 1000;
            Redraw();
        }

        private void Use()
        {
            if (OnCategory is { } category)
            {
                string current = CareerCover.PhotoId(Current);
                Host.Go(new CoverPicturesScreen(_projectId, CoverPictures.Categories.IndexOf(category), current, _single));
                return;
            }

            Keep(_artwork);
            Host.Back();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            var category = OnCategory;
            _artwork = _list.Selected?.Data is int style ? CareerCover.Design(style, _palette, _number)
                : category != null ? (CareerCover.IsPhoto(Current) && CoverPictures.Find(CareerCover.PhotoId(Current))?.Category == category.Id
                    ? Current : CareerCover.Photo(category.Pictures[0].Id))
                : _selected;
            Ui.Clear(_detail);
            const float size = 600f;
            CareerCover.Draw(_detail, (CareerTheme.DetailWidth - size) / 2f, CareerTheme.PanelPadding, size, _artwork, DrawId, Words, CareerApp.State);
            new CareerStack(_detail, CareerTheme.PanelPadding, CareerTheme.PanelPadding + size + 24f, CareerTheme.DetailTextWidth)
                .Small(category != null ? CareerText.Number(category.Pictures.Count) + " free pictures, cut square. They carry no words."
                    : OnDesign ? "Pictures of your own go in the covers folder, JPG or PNG. Square ones fit best." : "A picture of your own, cut square from the middle.");
        }
    }
}
