using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>The last look at a record before its songs are settled and it gets a release date.</summary>
    public sealed class FinishRecordScreen : CareerScreen
    {
        private const int Fridays = 16, SearchWeeks = 60, SongsShown = 12;

        private readonly int _projectId;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override string Title => "Pick a release date";
        public override string Eyebrow => "Records · " + Project.DisplayName();

        public FinishRecordScreen(int projectId) => _projectId = projectId;

        private AlbumProject Project => CareerAlbums.Project(_projectId);
        private GameDate? Selected => _list?.Selected?.Data as GameDate?;

        /// <summary>The next Fridays the rules allow, asked on a copy: the first one that's allowed, and the ones after it.</summary>
        private List<GameDate> Days()
        {
            var friday = CareerApp.State.Today.OnOrAfter(DayOfWeek.Friday);
            for (int i = 0; i < SearchWeeks; i++, friday = friday.AddDays(7))
                if (Allowed(friday)) return Enumerable.Range(0, Fridays).Select(n => friday.AddDays(7 * n)).ToList();
            return new List<GameDate>();
        }

        private bool Allowed(GameDate date)
        {
            try
            {
                // The name is asked for last, so a record with none yet is checked as if it had one.
                var state = Project.HasName() ? CareerApp.State : CareerApp.Career.RenameProject(CareerApp.State, _projectId, "Untitled").State;
                CareerApp.Career.FinalizeProject(state, _projectId, date);
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var items = new List<ListItem> { ListItem.Heading("Fridays") };
            items.AddRange(Days().Select(d => new ListItem { Key = d.Day.ToString(), Title = CareerApp.LongDate(d), Right = ReleaseDateScreen.Note(d, null), Data = (GameDate?) d }));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Finish;
            ShowDetail();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected != null) yield return new CareerButton(MenuAction.Green, "FinishRecord", Finish);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Finish()
        {
            if (!(Selected is GameDate date)) return;
            if (Project.HasName())
            {
                Done(CareerApp.Save.Run("finish record", s => CareerApp.Career.FinalizeProject(s, _projectId, date)).Value, date);
                return;
            }

            // It comes out with a name: asked for now, and saved with the date in one go.
            Host.Go(NameScreen.ForRecord("Records · " + Project.DisplayName(), name => Done(CareerApp.Save.Run("finish record", s =>
                CareerApp.Career.FinalizeProject(CareerApp.Career.RenameProject(s, _projectId, name).State, _projectId, date)).Value, date),
                Project.Tracks.Select(id => CareerRecords.Recording(id).SongKey).ToList()));
        }

        private void Done(Release release, GameDate date)
        {
            ToastManager.ToastSuccess(release.Title + " is finished. It comes out " + CareerApp.LongDate(date) + ".");
            Host.ShowAlbum(release.Id);
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var p = Project;
            CareerAlbums.Card(_detail, stack, p, null, Selected == null ? "No date" : "Out " + CareerApp.ShortDate(Selected.Value) + ", Year " + Selected.Value.Year, CareerAlbums.Size(p));
            stack.Quote(CareerAlbums.Sound(p));
            for (int i = 0; i < p.Tracks.Count && i < SongsShown; i++)
            {
                var song = CareerRecords.Song(CareerRecords.Recording(p.Tracks[i]));
                stack.Fact(CareerAlbums.Numbered(i + 1, song.Title), CareerApp.Length(song.LengthSeconds)).Space(-9f);
            }

            if (p.Tracks.Count > SongsShown) stack.Small("and " + (p.Tracks.Count - SongsShown) + " more");
            stack.Space(18f).Small("Once it's finished, the songs, the order and the date are settled.", CareerTheme.Amber);
        }
    }
}
