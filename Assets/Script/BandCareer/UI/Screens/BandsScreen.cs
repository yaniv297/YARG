using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Save;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Core.Logging;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>"Your bands": every band in its own save, and the way to form another.</summary>
    public sealed class BandsScreen : CareerScreen
    {
        private const string NewKey = "new";

        private CareerList _list;
        private RectTransform _detail;
        private string _selected;
        private readonly Dictionary<string, CareerState> _states = new Dictionary<string, CareerState>();

        public override string Title => "Your bands";

        protected override void Build(RectTransform body)
        {
            if (CareerApp.Save != null) _selected = CareerApp.Save.Path; // coming back from a band
            CareerApp.CloseBand();
            _states.Clear();

            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);

            var bands = CareerSaves.Library.List();
            var items = new List<ListItem> { new ListItem { Key = NewKey, Title = "+ Form a new band", TitleColor = CareerTheme.Green } };
            AddSection(items, "Bands", bands.Where(CanOpen));
            AddSection(items, "Can't be opened", bands.Where(b => !CanOpen(b)));

            // The band played last is the one most likely wanted.
            _list.SetItems(items, _selected ?? bands.FirstOrDefault(CanOpen)?.Path);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += Confirm;
            ShowDetail();
        }

        private static bool CanOpen(BandSummary b) => b.Status == BandSaveStatus.Ready || b.Status == BandSaveStatus.GigToRecover;

        private static void AddSection(List<ListItem> items, string heading, IEnumerable<BandSummary> bands)
        {
            bool first = true;
            foreach (var band in bands)
            {
                if (first) items.Add(ListItem.Heading(heading));
                first = false;
                string played = LastPlayed(band.SavedAt);
                string date = band.Today == null ? null : "Year " + band.Today.Value.Year + ", " + band.Today.Value.Calendar.ToString("d MMMM", CultureInfo.InvariantCulture);
                items.Add(new ListItem
                {
                    Key = band.Path,
                    Title = band.BandName,
                    Sub = CanOpen(band) ? string.Join(" · ", new[] { date, played }.Where(x => x != null)) : Problem(band),
                    Data = band,
                });
            }
        }

        private static string Problem(BandSummary band) =>
            band.Status == BandSaveStatus.TooNew ? "Saved by a newer version of the game" : "The save file can't be read";

        /// <summary>Real time since the last save: "played today", "2 weeks ago".</summary>
        private static string LastPlayed(string savedAt)
        {
            if (!DateTime.TryParse(savedAt, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var time)) return null;
            int days = (DateTime.Now.Date - time.ToLocalTime().Date).Days;
            if (days <= 0) return "played today";
            if (days == 1) return "played yesterday";
            if (days < 14) return "played " + days + " days ago";
            if (days < 60) return "played " + days / 7 + " weeks ago";
            return "played in " + time.ToLocalTime().ToString("MMMM yyyy", CultureInfo.InvariantCulture);
        }

        private BandSummary SelectedBand => _list?.Selected?.Data as BandSummary;

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_list?.Selected?.Key == NewKey) yield return new CareerButton(MenuAction.Green, "NewBand", Confirm);
            else if (SelectedBand != null && CanOpen(SelectedBand)) yield return new CareerButton(MenuAction.Green, "OpenBand", Confirm);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Confirm()
        {
            if (_list.Selected?.Key == NewKey)
            {
                Host.Go(new NewBandScreen());
                return;
            }

            var band = SelectedBand;
            if (band == null || !CanOpen(band)) return;
            try
            {
                CareerApp.OpenBand(band.Path);
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a band couldn't be opened");
                ToastManager.ToastError(band.BandName + " couldn't be opened. The save hasn't been changed.");
                return;
            }

            Host.EnterBand();

            // The game closed in the middle of a gig last time: opening the band has just worked it out.
            var recovered = CareerApp.Save.Recovered.LastOrDefault(r => r.Status == GigStatus.Resolved);
            CareerApp.Save.Recovered.Clear();
            if (recovered != null) Host.ShowGig(recovered, true);
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var band = SelectedBand;
            if (band == null)
            {
                stack.Title("A new band");
                stack.Body("Four to six songs from your library, a few friends who promised to turn up, and London.");
                stack.Space(16f);
                stack.Small("Each band is its own save. Starting a new one never ends another.");
                return;
            }

            if (!CanOpen(band))
            {
                stack.Title(band.BandName);
                stack.Body(Problem(band) + ". Nothing in it has been changed.");
                return;
            }

            var state = StateOf(band);
            if (state == null)
            {
                stack.Title(band.BandName);
                stack.Body("The save file can't be read. Nothing in it has been changed.");
                return;
            }

            var career = CareerApp.Career;
            stack.Eyebrow("Formed " + state.StartedOn.Calendar.ToString("MMMM", CultureInfo.InvariantCulture) + ", Year " + state.StartedOn.Year +
                " · " + career.World.City.Name);
            stack.Title(state.BandName);
            var audience = career.Audience(state);
            // What they sound like, by their latest EP or album, and until there is one, who comes to see them.
            var album = state.Releases.Where(r => CareerAlbums.IsAlbum(r) && r.Date <= state.Today).OrderByDescending(r => r.Date).ThenByDescending(r => r.Id).FirstOrDefault();
            stack.Quote((album == null ? null : career.AlbumStory(state, album.Id).Sound?.Text) ?? audience.Lines.FirstOrDefault());
            stack.Space(10f);
            stack.Fact("Fans", audience.Headline);
            stack.Fact("Gigs", Gigs(state));
            if (state.Releases.Count > 0) stack.Fact("Releases", CareerApp.Count(state.Releases.Count(r => r.Date <= state.Today), "record"));
            int mastered = state.Repertoire.Values.Count(e => RepertoireRules.IsMastered(e, career.World.Tuning));
            stack.Fact("Repertoire", CareerApp.Count(state.Repertoire.Count, "song") + (mastered > 0 ? " · " + mastered + " mastered" : ""));
            stack.Fact("Cash", CareerApp.Money(BandCareer.Sim.Money.Available(state)), state.Funds < 0 ? CareerTheme.Red : (Color?) null);
            var next = state.Bookings.Where(b => b.Status == BookingStatus.Booked && b.Date >= state.Today).OrderBy(b => b.Date).FirstOrDefault();
            if (next != null) stack.Fact("Next gig", CareerText.WhereName(next) + ", " + CareerApp.ShortDate(next.Date));
            ShowCovers(stack, state);
        }

        /// <summary>The band's latest covers along the bottom, EPs and albums first.</summary>
        private void ShowCovers(CareerStack stack, CareerState state)
        {
            const int across = 4;
            const float gap = 16f, size = (CareerTheme.DetailTextWidth - (across - 1) * gap) / across;
            var latest = state.Releases.Where(r => r.Date <= state.Today).OrderByDescending(CareerAlbums.IsAlbum).ThenByDescending(r => r.Date).ThenByDescending(r => r.Id).Take(across).ToList();
            if (latest.Count == 0) return;
            stack.Space(16f);
            for (int i = 0; i < latest.Count; i++)
                CareerAlbums.Cover(_detail, CareerTheme.PanelPadding + i * (size + gap), stack.Y, size, latest[i], state);
        }

        private static string Gigs(CareerState state)
        {
            if (state.Gigs.Count == 0) return "None yet";
            var sellOut = state.Gigs.FirstOrDefault(g => g.SoldOut);
            return state.Gigs.Count + (sellOut == null ? "" : " · first sell-out on " + CareerText.DateAndYear(sellOut.Date));
        }

        /// <summary>The whole career of a listed band, read without processing anything in it.</summary>
        private CareerState StateOf(BandSummary band)
        {
            if (_states.TryGetValue(band.Path, out var state)) return state;
            try
            {
                using (var save = CareerSaves.Library.Open(band.Path, null)) state = save.State;
            }
            catch (Exception e)
            {
                YargLogger.LogException(e, "Band Career: a band's save couldn't be read");
            }

            _states[band.Path] = state;
            return state;
        }
    }
}
