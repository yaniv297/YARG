using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The band's history in eras, with the records that made each one. The player can name them.</summary>
    public sealed class ErasScreen : CareerScreen
    {
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => "The band's eras";
        public override string Eyebrow => "Records · " + CareerApp.State.BandName;

        private Era Selected => _list?.Selected?.Data as Era;

        internal static string Named(Era era) => char.ToUpperInvariant(era.Name[0]) + era.Name.Substring(1);

        private static string Years(Era era)
        {
            int from = era.Start.Year, to = era.End?.Year ?? 0;
            return era.End == null ? "Year " + from + " to now" : from == to ? "Year " + from : "Year " + from + " to Year " + to;
        }

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = Enumerable.Reverse(CareerApp.State.Identity.Eras).Select(e => new ListItem
            {
                Key = e.Id.ToString(CultureInfo.InvariantCulture), Data = e, Title = Named(e), Sub = Contents(e), Right = Years(e),
                Tag = e.End == null ? "Now" : null, TagColor = CareerTheme.Cyan,
            }).ToList();
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Rename;
            ShowDetail();
        }

        private static IEnumerable<Release> Releases(IEnumerable<int> ids) => ids.Select(CareerAlbums.Release).Where(r => r != null).OrderBy(r => r.Date);

        /// <summary>"2 albums and 3 singles"</summary>
        private static string Contents(Era era)
        {
            var releases = Releases(era.Releases.Concat(era.Departures)).ToList();
            var parts = new List<string>();
            void Count(ReleaseKind kind, string one)
            {
                int n = releases.Count(r => r.Kind == kind);
                if (n > 0) parts.Add(CareerApp.Count(n, one));
            }

            Count(ReleaseKind.Album, "album");
            Count(ReleaseKind.EP, "EP");
            Count(ReleaseKind.Single, "single");
            return CareerText.List(parts);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected != null) yield return new CareerButton(MenuAction.Green, "RenameEra", Rename);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Rename()
        {
            if (Selected != null) Rename(Host, Selected);
        }

        /// <summary>Asks for a new name for an era, from whichever screen it's on.</summary>
        public static void Rename(CareerMenu host, Era era)
        {
            int id = era.Id;
            var records = Releases(era.Releases).Where(CareerAlbums.IsAlbum).Select(r => r.Title).ToList();
            host.Go(NameScreen.ForEra(records, name => CareerApp.Save.Run("rename era", s => CareerApp.Career.RenameEra(s, id, name))));
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var era = Selected;
            if (era == null)
            {
                stack.Title("It's early days").Body("The first era starts with the first record.");
                return;
            }

            stack.Eyebrow(Years(era)).Title(Named(era)).Space(4f);
            foreach (var r in Releases(era.Releases)) stack.Fact(r.Title, CareerAlbums.Kind(r.Kind) + ", " + CareerText.DateAndYear(r.Date));
            var departures = Releases(era.Departures).ToList();
            if (departures.Count > 0)
            {
                stack.Space(12f).Eyebrow("One-offs along the way");
                foreach (var r in departures) stack.Fact(r.Title, CareerAlbums.Kind(r.Kind) + ", " + CareerText.DateAndYear(r.Date));
            }

            if (era.End != null) return;
            stack.Space(14f).Eyebrow("How people see the band");
            stack.Body(CareerApp.Career.ReputationWords(CareerApp.State));
            stack.Body(CareerApp.Career.IdentityWords(CareerApp.State));
        }
    }
}
