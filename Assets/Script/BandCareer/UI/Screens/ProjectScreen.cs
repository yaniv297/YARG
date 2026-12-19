using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// An EP or album in the making: its running order, the songs still to record, what was recorded and left off, its
    /// cover, and finishing it. The record is the player's, so nothing here says whether a song belongs on it.
    /// </summary>
    public sealed class ProjectScreen : CareerScreen
    {
        private const string AddKey = "add", StudioKey = "studio", CoverKey = "cover", NameKey = "name", FormatKey = "format", AnnounceKey = "announce", FinishKey = "finish";

        private readonly int _projectId;
        private string _selected;
        /// <summary>The track that's been picked up, and the order it's being moved through. Saved when it's put down.</summary>
        private int? _moving;
        private List<int> _order;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;

        public override CareerTab Tab => CareerTab.Records;
        public override string Eyebrow => "Records · " + CareerAlbums.Kind(Project.Format) + " in the works";

        public ProjectScreen(int projectId) => _projectId = projectId;

        private AlbumProject Project => CareerAlbums.Project(_projectId);
        private Recording Track => _list?.Selected?.Data as Recording;
        private string Song => _list?.Selected?.Data as string;
        private bool IsOn(Recording r) => Project.Tracks.Contains(r.Id);
        private List<string> ToRecord => CareerAlbums.ToRecord(_projectId);
        private List<string> Ready => ToRecord.Where(CareerAlbums.IsMastered).ToList();

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            Ui.Text(body, "Title", Project.DisplayName(), new TextStyle("Barlow-Bold", 44f), CareerTheme.Pink).rectTransform.Place(24f, -6f, CareerTheme.ListWidth - 48f, 58f);
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth, 50f));
            _detail = Ui.DetailPanel(body);
            Fill();
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Confirm;
            ShowDetail();
        }

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private static string Key(int recordingId) => recordingId.ToString(CultureInfo.InvariantCulture);

        private void Fill()
        {
            var p = Project;
            var career = CareerApp.Career;
            var state = CareerApp.State;
            var items = new List<ListItem> { ListItem.Heading("The running order", p.Tracks.Count == 0 ? null : CareerAlbums.Size(p)) };
            var order = _order ?? p.Tracks;
            for (int i = 0; i < order.Count; i++)
            {
                var row = Row(CareerRecords.Recording(order[i]));
                row.Title = CareerAlbums.Numbered(i + 1, row.Title);
                if (order[i] == _moving)
                {
                    row.Tag = "Moving";
                    row.TagColor = CareerTheme.Bright;
                }

                items.Add(row);
            }

            items.Add(new ListItem { Key = AddKey, Title = "+ Add songs", TitleColor = CareerTheme.Green });

            if (ToRecord.Count > 0)
            {
                var ready = Ready;
                items.Add(ListItem.Heading("Still to record · " + ToRecord.Count, "Basic studio"));
                foreach (string key in ToRecord)
                {
                    var entry = state.Repertoire[key];
                    bool mastered = ready.Contains(key);
                    items.Add(new ListItem
                    {
                        Key = key, Data = key, Title = entry.Song.Title, Sub = entry.Song.Artist, Right = CareerApp.Money(career.RecordingCost(state, key)),
                        Tag = mastered ? "Ready" : "Learning " + entry.MasteryPoints + " / " + CareerApp.World.Tuning.Mastery.MasteredAt,
                        TagColor = mastered ? CareerTheme.Green : CareerTheme.Amber,
                    });
                }

                if (ready.Count > 0)
                {
                    items.Add(new ListItem
                    {
                        Key = StudioKey, Title = "Go into the studio", TitleColor = CareerTheme.Green,
                        Right = CareerApp.Count(ready.Count, "song") + ", " + CareerApp.Count(CareerAlbums.StudioDays(ready.Count), "day"),
                    });
                }
            }

            var unused = career.UnusedRecordings(state, _projectId);
            if (unused.Count > 0)
            {
                items.Add(ListItem.Heading("Recorded, and left off"));
                items.AddRange(unused.Select(Row));
            }

            items.Add(ListItem.Heading("The record"));
            items.Add(new ListItem { Key = NameKey, Title = "The name", Right = p.HasName() ? p.Title : "Not yet" });
            items.Add(new ListItem { Key = CoverKey, Title = "The cover", Right = CareerCover.NameOf(p.Artwork) });
            items.Add(new ListItem { Key = FormatKey, Title = p.Format == ReleaseKind.EP ? "It's an EP" : "It's an album", Right = CareerAlbums.Guide(p.Format) });
            var announced = CareerAnnouncements.Of(p);
            items.Add(new ListItem { Key = AnnounceKey, Title = announced == null ? "Announce it" : "It's announced", Right = announced == null ? null : CareerText.DateAndYear(announced.Date) });
            bool finished = CareerAlbums.WhyNotFinished(p) == null;
            items.Add(new ListItem
            {
                Key = FinishKey, Title = "Finish it and pick a date", TitleColor = finished ? CareerTheme.Green : CareerTheme.Muted, Right = finished ? null : "Not yet",
            });
            _list.SetItems(items, _moving == null ? _selected : Key(_moving.Value));
        }

        private static ListItem Row(Recording r)
        {
            var song = CareerRecords.Song(r);
            var (tag, color) = CareerAlbums.Label(r);
            return new ListItem { Key = Key(r.Id), Data = r, Title = song.Title, Sub = song.Artist, Right = CareerApp.Length(song.LengthSeconds), Tag = tag, TagColor = color };
        }

        // ---- Buttons ----

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_moving != null)
            {
                yield return new CareerButton(MenuAction.Green, "PutDown", PutDown);
                yield return new CareerButton(MenuAction.Red, "PutBack", Back);
                yield break;
            }

            string key = _list?.Selected?.Key;
            if (key != AddKey) yield return new CareerButton(MenuAction.Yellow, "AddSongs", AddSongs);
            switch (key)
            {
                case null: break;
                case AddKey:
                    yield return new CareerButton(MenuAction.Green, "AddSongs", Confirm);
                    break;
                case StudioKey:
                    yield return new CareerButton(MenuAction.Green, "ToStudio", Confirm);
                    break;
                case CoverKey:
                    yield return new CareerButton(MenuAction.Green, "ChangeCover", Confirm);
                    break;
                case NameKey:
                    yield return new CareerButton(MenuAction.Green, Project.HasName() ? "Rename" : "NameIt", Confirm);
                    break;
                case FormatKey:
                    yield return new CareerButton(MenuAction.Green, Project.Format == ReleaseKind.EP ? "MakeAlbum" : "MakeEP", Confirm);
                    break;
                case AnnounceKey:
                    yield return new CareerButton(MenuAction.Green, CareerAnnouncements.Of(Project) == null ? "Announce" : "SeeNews", Confirm);
                    break;
                case FinishKey:
                    if (CareerAlbums.WhyNotFinished(Project) == null) yield return new CareerButton(MenuAction.Green, "ChooseDate", Confirm);
                    break;
                default:
                    if (Track != null)
                    {
                        if (!IsOn(Track)) yield return new CareerButton(MenuAction.Green, "PutOn", Confirm);
                        else if (Project.Tracks.Count > 1) yield return new CareerButton(MenuAction.Green, "MoveTrack", Confirm);
                        yield return new CareerButton(MenuAction.Blue, Track != null && CareerRecords.Single(Track) == null ? "SingleAndMore" : "TrackOptions", () => Host.Go(new TrackOptionsScreen(_projectId, Track.Id)));
                    }
                    else
                    {
                        yield return new CareerButton(MenuAction.Green, CareerAlbums.IsMastered(Song) ? "ToStudio" : "Rehearse", Confirm);
                        yield return new CareerButton(MenuAction.Blue, "OffTheList", TakeOffList);
                    }

                    yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview", () => _media.Toggle(CareerApp.Song(Track?.SongKey ?? Song)));
                    break;
            }
        }

        public override void Move(int step, bool repeat)
        {
            if (_moving == null)
            {
                _list.Move(step, repeat);
                return;
            }

            int at = _order.IndexOf(_moving.Value), to = at + step;
            if (to < 0 || to >= _order.Count)
            {
                if (repeat) return;
                to = to < 0 ? _order.Count - 1 : 0;
            }

            _order.RemoveAt(at);
            _order.Insert(to, _moving.Value);
            Fill();
        }

        public override void Tick()
        {
            _list?.Tick();
            if (_moving == null && _media?.Playing != null) _media.PlayOn(_list, Project.Tracks.Select(id => (Key(id), CareerRecords.Recording(id).SongKey)).ToList());
        }

        public override void Back()
        {
            if (_moving == null)
            {
                Host.Back();
                return;
            }

            _moving = null;
            _order = null;
            Redraw();
        }

        private void AddSongs() => Host.Go(new AddSongsScreen(_projectId));

        private void Confirm()
        {
            if (_moving != null)
            {
                PutDown();
                return;
            }

            switch (_list.Selected?.Key)
            {
                case null: break;
                case AddKey:
                    AddSongs();
                    break;
                case StudioKey:
                    EnterStudio();
                    break;
                case CoverKey:
                    Host.Go(new CoverScreen(_projectId));
                    break;
                case NameKey:
                    Host.Go(NameScreen.ForRecord("Records · " + Project.DisplayName(), name =>
                    {
                        CareerApp.Save.Run("name record", s => CareerApp.Career.RenameProject(s, _projectId, name));
                        Redraw();
                    }, Project.Tracks.Select(id => CareerRecords.Recording(id).SongKey).ToList()));
                    break;
                case FormatKey:
                    var other = Project.Format == ReleaseKind.EP ? ReleaseKind.Album : ReleaseKind.EP;
                    CareerApp.Save.Run("format", s => CareerApp.Career.SetFormat(s, _projectId, other));
                    Redraw();
                    break;
                case AnnounceKey:
                    Host.Go(new AnnounceScreen(_projectId));
                    break;
                case FinishKey:
                    if (CareerAlbums.WhyNotFinished(Project) == null) Host.Go(new FinishRecordScreen(_projectId));
                    break;
                default:
                    if (Track == null)
                    {
                        if (CareerAlbums.IsMastered(Song)) EnterStudio();
                        else Rehearse();
                    }
                    else if (!IsOn(Track))
                    {
                        AddTrack(_projectId, Track.Id);
                        Redraw();
                    }
                    else if (Project.Tracks.Count > 1) PickUp();

                    break;
            }
        }

        private void Rehearse()
        {
            _media.Stop();
            CareerRehearsal.Start(Song);
        }

        private void PickUp()
        {
            _media.Stop();
            _moving = Track.Id;
            _order = Project.Tracks.ToList();
            Fill();
        }

        private void PutDown()
        {
            int id = _moving.Value, to = _order.IndexOf(id);
            if (Project.Tracks.IndexOf(id) != to) CareerApp.Save.Run("move track", s => CareerApp.Career.MoveTrack(s, _projectId, id, to));
            _moving = null;
            _order = null;
            Redraw();
        }

        /// <summary>Puts a recording at the end of a record, and passes on what the rules have to say about it.</summary>
        public static void AddTrack(int projectId, int recordingId)
        {
            var change = CareerApp.Save.Run("add track", s => CareerApp.Career.AddTrack(s, projectId, recordingId)).Value;
            if (!change.Added) ToastManager.ToastWarning(change.Refusal);
            else if (change.Note != null) ToastManager.ToastInformation(change.Note);
        }

        private void TakeOffList()
        {
            ToRecord.Remove(Song);
            _selected = ToRecord.Count > 0 ? ToRecord[0] : AddKey;
            Redraw();
        }

        /// <summary>The songs that are ready, or as many of them as there are days for before the next gig.</summary>
        private void EnterStudio()
        {
            var ready = Ready;
            int fit = CareerAlbums.Fits(ready.Count);
            if (fit == 0)
            {
                ToastManager.ToastWarning(GigToday);
                return;
            }

            Host.Go(new StudioScreen(new StudioSession(_projectId, ready.Take(fit))));
        }

        private string GigToday => Studio.Refusal(CareerApp.State, Studio.Check(CareerApp.State, CareerAlbums.StudioDays(1)), "project:" + _projectId);

        // ---- Detail ----

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            _media.Stop();
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var p = Project;
            if (Track != null) ShowTrack(_detail, stack, _media, Track);
            else if (Song != null) ShowSong(_detail, stack, _media, Song);
            else if (_selected == StudioKey) ShowStudio(stack);
            else
            {
                CareerAlbums.Card(_detail, stack, p, null, CareerAlbums.Kind(p.Format) + " in the works", CareerAlbums.Size(p));
                stack.Quote(CareerAlbums.Sound(p));
                if (_selected == FinishKey) ShowFinish(stack, p);
                else
                {
                    ShowFacts(stack, p);
                    var keys = p.Tracks.Select(CareerRecords.Recording).Where(r => r != null).Select(r => r.SongKey).ToList();
                    if (keys.Count > 0) stack.Space(10f).Eyebrow("How it sounds").Sound(SoundProfile.Of(CareerApp.World, keys));
                }
                return;
            }

            if (p.Tracks.Count > 0 && _selected != StudioKey) stack.Space(16f).Eyebrow("The record so far").Heading(CareerAlbums.Size(p)).Quote(CareerAlbums.Sound(p));
            string planned = CareerAlbums.SizeWithTheRest(p);
            if (planned != null && _selected != StudioKey) stack.Fact("With everything recorded", planned);
        }

        /// <summary>A recording and how it's getting on, for every screen about a record in the works.</summary>
        public static void ShowTrack(RectTransform panel, CareerStack stack, CareerMedia media, Recording r)
        {
            var state = CareerApp.State;
            bool isOut = CareerRecords.IsOut(r);
            string when = isOut ? "Out " + CareerText.DateAndYear(r.ReleasedOn.Value) : r.ReleasedOn != null ? "Comes out " + CareerApp.ShortDate(r.ReleasedOn.Value) : "Recorded " + CareerApp.ShortDate(r.RecordedOn);
            SongCard.Draw(panel, stack, media, CareerRecords.Song(r), when, isOut ? CareerTheme.Green : CareerTheme.Amber);
            stack.Quote(Words.SongDescription(CareerApp.World, state, r.SongKey));
            stack.Fact("The take", CareerRecords.Take(r));
            stack.Fact("Where", CareerRecords.Studio(r.Studio));
            if (isOut)
            {
                stack.Fact("Popularity", CareerRecords.PopularityInWords(r.SongKey));
                stack.Fact("This week", CareerRecords.ThisWeek(r), CareerRecords.TrendColor(r));
            }

            state.Reputation.TryGetValue(r.SongKey, out var reputation);
            int live = reputation == null ? 0 : reputation.TimesPlayedLive + reputation.TimesSimulated;
            stack.Fact("Played live", live == 0 ? "Not yet" : CareerText.Times(live));
        }

        public static void ShowSong(RectTransform panel, CareerStack stack, CareerMedia media, string key)
        {
            var state = CareerApp.State;
            var entry = state.Repertoire[key];
            bool mastered = CareerAlbums.IsMastered(key);
            SongCard.Draw(panel, stack, media, entry.Song, mastered ? "Ready to record" : "Learning", mastered ? CareerTheme.Green : CareerTheme.Amber);
            stack.Quote(Words.SongDescription(CareerApp.World, state, key));
            int full = CareerApp.World.Tuning.Mastery.MasteredAt;
            if (!mastered)
            {
                stack.Meter(entry.MasteryPoints / (float) full, CareerTheme.Cyan, "Mastery " + entry.MasteryPoints + " of " + full);
                stack.Body("It's recorded once it's mastered.");
            }

            foreach (var level in CareerRecords.Studios) stack.Fact(CareerRecords.Studio(level), CareerApp.Money(CareerApp.Career.RecordingCost(state, key, level)));
        }

        private void ShowStudio(CareerStack stack)
        {
            var state = CareerApp.State;
            var ready = Ready;
            int fit = CareerAlbums.Fits(ready.Count);
            stack.Title("Go into the studio");
            if (fit == 0) stack.Body(GigToday, CareerTheme.Amber);
            else if (fit < ready.Count)
            {
                var gig = Studio.Check(state, CareerAlbums.StudioDays(ready.Count)).GigOn.Value;
                stack.Body("There's a gig on " + CareerApp.ShortDate(gig) + ", with time for " + CareerApp.Count(fit, "song") + " before it.", CareerTheme.Amber);
            }

            stack.Space(6f);
            if (fit > 0) stack.Fact("How long", CareerAlbums.FromToday(CareerAlbums.StudioDays(fit)));
            for (int i = 0; i < ready.Count; i++)
                stack.Fact(state.Repertoire[ready[i]].Song.Title, i < fit ? CareerApp.Money(CareerApp.Career.RecordingCost(state, ready[i])) : "later", i < fit ? (Color?) null : CareerTheme.Muted);
            if (fit > 1) stack.Fact("Altogether, in a basic studio", CareerApp.Money(CareerApp.Career.SessionCost(state, ready.Take(fit))), CareerTheme.Bright);
            stack.Fact("Money available", CareerApp.Money(Money.Available(state)));
        }

        private static void ShowFacts(CareerStack stack, AlbumProject p)
        {
            stack.Fact("Started", CareerText.DateAndYear(p.StartedOn));
            if (p.LastSessionOn != null) stack.Fact("Last day in the studio", CareerApp.ShortDate(p.LastSessionOn.Value));
            int spent = p.Recordings.Select(CareerRecords.Recording).Where(r => r != null).Sum(r => r.RecordingCost);
            if (spent > 0) stack.Fact("Spent recording", CareerApp.Money(spent));
            var left = CareerAlbums.ToRecord(p.Id);
            if (left.Count > 0) stack.Fact("Still to record", CareerApp.Count(left.Count, "song") + ", " + CareerApp.Money(CareerApp.Career.SessionCost(CareerApp.State, left)) + " in a basic studio");
            foreach (var single in p.AdvanceSingles.Select(CareerAlbums.Release).Where(r => r != null).OrderBy(r => r.Date))
                stack.Fact("Single: " + single.Title, (single.Date <= CareerApp.State.Today ? "out " : "comes out ") + CareerApp.ShortDate(single.Date));
        }

        private static void ShowFinish(CareerStack stack, AlbumProject p)
        {
            string problem = CareerAlbums.WhyNotFinished(p);
            if (problem != null) stack.Body(problem, CareerTheme.Amber);
            else stack.Body("Once it has a date, the songs and their order are settled.");
            int left = CareerAlbums.ToRecord(p.Id).Count;
            if (left > 0) stack.Body(CareerApp.Count(left, "song") + (left == 1 ? " hasn't been recorded, so it isn't on it." : " haven't been recorded, so they aren't on it."), CareerTheme.Amber);
        }
    }
}
