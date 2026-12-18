using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// Songs for a record. Anything recorded goes straight on; anything else goes on the list for the studio. It stays open,
    /// so a whole album is a press a song. The suggestions are only there to look at, and say nothing about what's on it.
    /// </summary>
    public sealed class AddSongsScreen : CareerScreen
    {
        private const string ArrangeKey = "arrange";

        private static readonly Arrangement<RepertoireEntry> _arrangement = RepertoireScreen.NewArrangement("Recorded, then ready");

        private readonly int _projectId;
        private string _selected;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override string Title => "Add songs";
        public override string Eyebrow => Project.DisplayName() + " · " + CareerAlbums.Size(Project) + (ToRecord.Count > 0 ? " · " + ToRecord.Count + " to record, which makes " + CareerAlbums.SizeWithTheRest(Project) : "");

        public AddSongsScreen(int projectId) => _projectId = projectId;

        private AlbumProject Project => CareerAlbums.Project(_projectId);
        private List<string> ToRecord => CareerAlbums.ToRecord(_projectId);
        private TrackSuggestion Suggested => _list?.Selected?.Data as TrackSuggestion;
        /// <summary>The selected song's key, whichever section it's in.</summary>
        private string SongKey => KeyOf(_list?.Selected);
        private bool OnArrange => _list?.Selected?.Key == ArrangeKey;

        private static string KeyOf(ListItem row) => (row?.Data as Recording)?.SongKey ?? (row?.Data as TrackSuggestion)?.SongKey ?? row?.Data as string;

        /// <summary>The band's songs that aren't on the record yet, before any filter.</summary>
        private List<RepertoireEntry> Songs()
        {
            var on = new HashSet<string>(Project.Tracks.Select(id => CareerRecords.Recording(id).SongKey));
            return CareerApp.State.Repertoire.Values.Where(e => !on.Contains(e.Song.Key)).ToList();
        }

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var state = CareerApp.State;
            var career = CareerApp.Career;
            var order = _arrangement.Order;
            bool own = order.Shows != null;
            var items = new List<ListItem>();
            if (Songs().Count > 1) items.Add(_arrangement.Row(ArrangeKey));
            void Section(string title, string column, IEnumerable<ListItem> rows)
            {
                var list = rows.ToList();
                if (list.Count == 0) return;
                items.Add(ListItem.Heading(title, column));
                items.AddRange(list);
            }

            // Where each song comes in the chosen order; the ones the filter leaves out aren't in here.
            var place = new Dictionary<string, int>();
            if (!_arrangement.IsPlain)
                foreach (var e in _arrangement.Apply(Songs())) place[e.Song.Key] = place.Count;
            IEnumerable<T> Arranged<T>(IEnumerable<T> songs, System.Func<T, string> key)
            {
                if (_arrangement.IsPlain) return songs;
                var shown = songs.Where(s => place.ContainsKey(key(s)));
                return own ? shown.OrderBy(s => place[key(s)]) : shown;
            }

            string Column(string usual) => own ? order.Column : usual;
            ListItem Shown(ListItem row)
            {
                if (own && state.Repertoire.TryGetValue(KeyOf(row), out var entry)) row.Right = order.Shows(entry);
                return row;
            }

            var off = Arranged(state.Recordings.Where(r => !Project.Tracks.Contains(r.Id)).OrderByDescending(r => r.RecordedOn).ThenBy(r => r.Id), r => r.SongKey).ToList();
            Section("Recorded already", Column(null), off.Where(r => !CareerAlbums.RecordsWith(r).Any()).Select(Row).Select(Shown));
            if (_arrangement.IsPlain) Section("Might suit it, if that's any help", null, career.SuggestTracks(state, _projectId).Select(Row));
            var songs = state.Repertoire.Values.Where(e => CareerRecords.RecordingOf(e.Song.Key) == null).ToList();
            Section("Ready to record", Column("Basic studio"), Arranged(songs.Where(e => CareerAlbums.IsMastered(e.Song.Key))
                .OrderByDescending(e => career.Popularity(state, e.Song.Key)).ThenBy(e => e.Song.Title), e => e.Song.Key).Select(Row).Select(Shown));
            Section("Still learning", Column("Mastery"), Arranged(songs.Where(e => !CareerAlbums.IsMastered(e.Song.Key))
                .OrderByDescending(e => e.MasteryPoints).ThenBy(e => e.Song.Title), e => e.Song.Key).Select(Row).Select(Shown));
            Section("On another record", Column(null), off.Where(r => CareerAlbums.RecordsWith(r).Any()).Select(Row).Select(Shown));

            // It opens on a song, with the sorting a step above.
            _list.SetItems(items, _selected ?? items.FirstOrDefault(i => i.Data != null)?.Key);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Pick;
            ShowDetail();
        }

        private static ListItem Row(Recording r)
        {
            var song = CareerRecords.Song(r);
            var (tag, color) = CareerAlbums.Label(r);
            return new ListItem
            {
                Key = "recording:" + r.Id.ToString(CultureInfo.InvariantCulture), Data = r, Title = song.Title, Sub = song.Artist,
                Right = CareerApp.Length(song.LengthSeconds), Tag = tag, TagColor = color,
            };
        }

        private ListItem Row(TrackSuggestion s)
        {
            string tag = "New to the band";
            var color = CareerTheme.Muted;
            if (ToRecord.Contains(s.SongKey)) (tag, color) = ("To record", CareerTheme.Cyan);
            else if (s.RecordingId != null) (tag, color) = ("Recorded", CareerTheme.Green);
            else if (s.Readiness == TrackReadiness.Mastered) (tag, color) = ("Ready", CareerTheme.Green);
            else if (s.Readiness == TrackReadiness.InRepertoire) (tag, color) = ("Learning", CareerTheme.Amber);
            return new ListItem { Key = "idea:" + s.SongKey, Data = s, Title = s.Title, Sub = s.Artist + " · " + s.Reason, Tag = tag, TagColor = color };
        }

        private ListItem Row(RepertoireEntry e)
        {
            bool ready = CareerAlbums.IsMastered(e.Song.Key);
            return new ListItem
            {
                Key = "song:" + e.Song.Key, Data = e.Song.Key, Title = e.Song.Title, Sub = e.Song.Artist,
                Right = ready ? CareerApp.Money(CareerApp.Career.RecordingCost(CareerApp.State, e.Song.Key)) : e.MasteryPoints + " / " + CareerApp.World.Tuning.Mastery.MasteredAt,
                Tag = ToRecord.Contains(e.Song.Key) ? "To record" : null, TagColor = CareerTheme.Cyan,
            };
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (OnArrange) yield return new CareerButton(MenuAction.Green, "SortOrFilter", Pick);
            else if (SongKey != null)
            {
                bool recorded = CareerRecords.RecordingOf(SongKey) != null;
                yield return new CareerButton(MenuAction.Green, recorded ? "PutOn" : ToRecord.Contains(SongKey) ? "OffTheList" : "PutOnList", Pick);
                yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(SongKey)));
            }

            yield return new CareerButton(MenuAction.Yellow, "WholeLibrary", FromLibrary);
            yield return new CareerButton(MenuAction.Left, "Section", () => _list.JumpSection(-1));
            yield return new CareerButton(MenuAction.Right, "Section", () => _list.JumpSection(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick()
        {
            if (OnArrange)
            {
                // The list opens on its first song again, whatever is in it then.
                _selected = null;
                _arrangement.Choose(Host, Project.DisplayName(), Songs(), "Songs");
                return;
            }

            string key = SongKey;
            if (key == null) return;
            if (CareerRecords.RecordingOf(key) != null) StepOn();
            Take(key, true);
            Redraw();
        }

        /// <summary>A recording goes on the record; anything else on the list for the studio, or off it again.</summary>
        private void Take(string key, bool canTakeOff)
        {
            if (CareerRecords.RecordingOf(key) is Recording recording)
            {
                ProjectScreen.AddTrack(_projectId, recording.Id);
                return;
            }

            if (!CareerApp.State.Repertoire.ContainsKey(key))
            {
                var song = CareerApp.World.Songs.Song(key);
                CareerApp.Save.Run("adopt", s => CareerApp.Career.Adopt(s, song));
            }

            if (!ToRecord.Contains(key)) ToRecord.Add(key);
            else if (canTakeOff) ToRecord.Remove(key);
        }

        /// <summary>The row below takes the selection, because this one is about to go.</summary>
        private void StepOn()
        {
            var items = _list.Items;
            int at = _list.Index;
            var next = at + 1 < items.Count && !items[at + 1].IsHeading ? items[at + 1] : at > 0 && !items[at - 1].IsHeading ? items[at - 1] : null;
            _selected = next?.Key;
        }

        private void FromLibrary()
        {
            var taken = Project.Tracks.Select(id => CareerRecords.Recording(id).SongKey).Concat(ToRecord).ToList();
            Host.Go(new SongPickerScreen("Add a song", taken, "Taken", song =>
            {
                Take(song.Key, false);
                _selected = "song:" + song.Key;
            }));
        }

        // ---- Detail ----

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            string key = SongKey;
            if (OnArrange)
            {
                stack.Title("Sort or filter").Body("The songs that aren't on it yet, in another order or only some of them.");
                stack.Fact("Sorted by", _arrangement.Order.Name).Fact("Showing", _arrangement.Filter.Name);
                return;
            }

            if (key == null)
            {
                stack.Title("No songs left").Body("Everything the band has is on it.");
                return;
            }

            if (CareerRecords.RecordingOf(key) is Recording recording)
            {
                ProjectScreen.ShowTrack(_detail, stack, _media, recording);
                var records = CareerAlbums.RecordsWith(recording).Select(r => r.Title).ToList();
                if (records.Count > 0) stack.Fact("On", CareerText.List(records));
            }
            else if (CareerApp.State.Repertoire.ContainsKey(key)) ProjectScreen.ShowSong(_detail, stack, _media, key);
            else
            {
                SongCard.Draw(_detail, stack, _media, CareerApp.World.Songs.Song(key), "In the library", CareerTheme.Muted);
                stack.Body("The band doesn't play this one yet. It joins the repertoire, and gets recorded once it's mastered.");
            }

            if (Suggested != null) stack.Space(10f).Quote(Suggested.Reason);
        }
    }
}
