using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Starting an EP or an album. Which one it is can change until it's finished; the name comes next.</summary>
    public sealed class NewRecordScreen : CareerScreen
    {
        private static readonly ReleaseKind[] Kinds = { ReleaseKind.EP, ReleaseKind.Album };

        private string _selected = ReleaseKind.Album.ToString();
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => "An EP or an album?";
        public override string Eyebrow => "Records";

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            _list.SetItems(Kinds.Select(k => new ListItem
            {
                Key = k.ToString(), Data = k, Title = k == ReleaseKind.EP ? "An EP" : "An album", Sub = CareerAlbums.Guide(k),
            }).ToList(), _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Pick;
            ShowDetail();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "NameIt", Pick);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick()
        {
            if (!(_list.Selected?.Data is ReleaseKind kind)) return;
            Host.Go(NameScreen.ForRecord(kind == ReleaseKind.EP ? "A new EP" : "A new album", name =>
            {
                // The cover it starts with is written down, so it stays the same until the player picks another.
                var project = CareerApp.Save.Run("start record", s =>
                {
                    var started = CareerApp.Career.StartProject(s, name, kind);
                    return CareerApp.Career.SetArtwork(started.State, started.Value.Id, CareerCover.Default(started.Value.Id));
                }).Value;
                Host.Replace(new ProjectScreen(project.Id));
            }));
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            bool ep = _selected == ReleaseKind.EP.ToString();
            stack.Title(ep ? "An EP" : "An album");
            stack.Body(ep ? "A handful of songs. Quick to make, and people get through it in one sitting."
                : "The big one. People live with it, the papers might write about it, and it takes a while to find its crowd.");
            stack.Space(8f);
            stack.Fact("Usually", CareerAlbums.Guide(ep ? ReleaseKind.EP : ReleaseKind.Album));
            stack.Fact("In the studio", "about a day for each song");
            stack.Fact("Already recorded", CareerApp.Count(CareerAlbums.SpareRecordings(), "song") + " not on an EP or album");
            stack.Small("Singles that are out already can go on it too. It can change from one to the other until it's finished.");
        }
    }
}
