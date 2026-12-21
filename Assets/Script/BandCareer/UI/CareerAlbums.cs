using System;
using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>Facts about EPs and albums, in the making and out, in the words the screens use.</summary>
    public static class CareerAlbums
    {
        /// <summary>
        /// Songs put down to be recorded for a project, in order. The save has no place for a song on a record before it's
        /// recorded, so the list only lasts while the game is open.
        /// </summary>

        private static CareerState State => CareerApp.State;
        private static AlbumTuning Tuning => CareerApp.World.Tuning.Album;

        public static AlbumProject Project(int id) => State.Projects.FirstOrDefault(p => p.Id == id);
        public static Release Release(int id) => State.Releases.FirstOrDefault(r => r.Id == id);
        public static bool IsAlbum(Release r) => r.Kind != ReleaseKind.Single;
        public static bool InTheWorks(AlbumProject p) => p.Status == ProjectStatus.InDevelopment;

        /// <summary>"3  Lilacs".</summary>
        public static string Numbered(int number, string title) => number + "   " + title;

        /// <summary>Recordings that aren't on an EP or album, out or in the works.</summary>
        public static int SpareRecordings() =>
            State.Recordings.Count(r => !RecordsWith(r).Any() && !State.Projects.Any(p => InTheWorks(p) && p.Tracks.Contains(r.Id)));

        /// <summary>The EPs and albums a recording is on, oldest first.</summary>
        public static IEnumerable<Release> RecordsWith(Recording r) => State.Releases.Where(x => IsAlbum(x) && x.Tracks.Contains(r.Id)).OrderBy(x => x.Date);

        /// <summary>The songs on an era's records, singles and B-sides included.</summary>
        public static IEnumerable<string> SongsOf(Era era) =>
            era.Releases.Concat(era.Departures).Select(Release).Where(r => r != null)
                .SelectMany(r => IsAlbum(r) ? r.Tracks : r.BSide == null ? new List<int> { r.ASide } : new List<int> { r.ASide, r.BSide.Value })
                .Select(CareerRecords.Recording).Where(r => r != null).Select(r => r.SongKey);

        public static string Kind(ReleaseKind kind) => kind == ReleaseKind.EP ? "EP" : kind == ReleaseKind.Album ? "Album" : "Single";

        // ---- What's on it ----

        /// <summary>"10 tracks, 44 minutes"</summary>
        public static string Size(int tracks, double minutes) =>
            CareerApp.Count(tracks, "track") + ", " + CareerApp.Count(Math.Max(1, (int) Math.Round(minutes)), "minute");

        public static double Minutes(Release r) =>
            r.Tracks.Select(CareerRecords.Recording).Where(t => t != null).Sum(t => CareerRecords.Song(t).LengthSeconds) / 60.0;

        /// <summary>"10 tracks, 44 minutes: an album", or just its size while it's neither.</summary>
        public static string Size(AlbumProject p)
        {
            if (p.Tracks.Count == 0) return "Nothing on it yet";
            var check = CareerApp.Career.CheckFormat(State, p.Id);
            string size = Size(check.Tracks, check.Minutes);
            return !check.Valid(p.Format) ? size : size + ": " + (p.Format == ReleaseKind.EP ? "an EP" : check.Long ? "a double album" : "an album");
        }

        /// <summary>"9 tracks, 28 minutes": the size once the songs still to record are on it too, or null when there are none.</summary>
        public static string SizeWithTheRest(AlbumProject p)
        {
            var left = ToRecord(p.Id);
            if (left.Count == 0) return null;
            double minutes = p.Tracks.Count == 0 ? 0 : CareerApp.Career.CheckFormat(State, p.Id).Minutes;
            return Size(p.Tracks.Count + left.Count, minutes + left.Sum(key => State.Repertoire[key].Song.LengthSeconds) / 60.0);
        }

        /// <summary>"3 to 6 tracks, or 12 to 30 minutes"</summary>
        public static string Guide(ReleaseKind kind)
        {
            var f = kind == ReleaseKind.EP ? Tuning.Formats.Ep : Tuning.Formats.Album;
            return f.MinTracks + " to " + f.MaxTracks + " tracks, or " + f.MinMinutes + " to " + f.MaxMinutes + " minutes";
        }

        /// <summary>Why the record can't be finished as it is, or null.</summary>
        public static string WhyNotFinished(AlbumProject p)
        {
            if (p.Tracks.Count == 0) return "There's nothing on it yet.";
            var check = CareerApp.Career.CheckFormat(State, p.Id);
            if (check.Valid(p.Format)) return null;
            string other = p.Format == ReleaseKind.EP && check.Album ? "That's an album by now, not an EP." : p.Format == ReleaseKind.Album && check.Ep ? "That's the size of an EP." : "That's the size of a single.";
            return other + " " + (p.Format == ReleaseKind.EP ? "An EP is " : "An album is ") + Guide(p.Format) + ".";
        }

        /// <summary>The record's sound in words, or null before there's anything on it.</summary>
        public static string Sound(AlbumProject p)
        {
            if (p == null || p.Tracks.Count == 0) return null;
            string text = CareerApp.Career.AlbumSound(State, p.Id).Text;
            return string.IsNullOrEmpty(text) ? null : text;
        }

        public static AlbumProject ProjectOf(Release r) => r.ProjectId == null ? null : Project(r.ProjectId.Value);

        /// <summary>A short label for a recording beside its title: the single it's on, or the take it came from.</summary>
        public static (string text, Color color) Label(Recording r)
        {
            var single = CareerRecords.Single(r);
            if (single != null)
            {
                string side = single.BSide == r.Id ? "B-side" : "Single";
                return single.Date > State.Today ? (side + " out " + Day(single.Date), CareerTheme.Amber) : (side + " " + Day(single.Date), CareerTheme.Pink);
            }

            return ((r.TakeSimulated ? "Usual take " : "Your take ") + CareerText.Percent(Math.Floor(r.TakePercent * 100) / 100), CareerTheme.Green);
        }

        private static string Day(GameDate date) => date.Calendar.ToString("d MMM", System.Globalization.CultureInfo.InvariantCulture);

        // ---- Songs still to record ----

        public static List<string> ToRecord(int projectId)
        {
            var list = CareerPlans.ToRecord(projectId);
            list.RemoveAll(k => !State.Repertoire.ContainsKey(k) || CareerRecords.RecordingOf(k) != null);
            return list;
        }

        public static bool IsMastered(string songKey) => RepertoireRules.IsMastered(State.Repertoire[songKey], CareerApp.World.Tuning);

        /// <summary>The days a session with this many songs takes, as the rules count them.</summary>
        public static int StudioDays(int songs) => Math.Max(1, (int) Math.Ceiling(songs * Math.Max(0, Tuning.StudioDaysPerTrack) - 1e-9));

        /// <summary>How many of these songs fit in the studio from today before a gig gets in the way.</summary>
        public static int Fits(int songs)
        {
            while (songs > 0 && !Studio.Check(State, StudioDays(songs)).Free) songs--;
            return songs;
        }

        /// <summary>"today", "today and tomorrow", "today until Fri 1 February"</summary>
        public static string FromToday(int days) =>
            days <= 1 ? "today" : days == 2 ? "today and tomorrow" : "today until " + CareerApp.ShortDate(State.Today.AddDays(days - 1));

        // ---- Listens and money ----

        public static int LastListens(Release r) => r.Album == null || r.Album.WeeklyListens.Count == 0 ? 0 : r.Album.WeeklyListens[r.Album.WeeklyListens.Count - 1];

        public static IEnumerable<Promotion> Promotions(Release r) => State.Promotions.Where(p => p.ReleaseId == r.Id);

        /// <summary>One word or two on where an album stands, or null.</summary>
        public static (string text, Color color)? Status(Release r)
        {
            if (Promotions(r).Any(CareerRecords.IsRunning)) return ("Promoted", CareerTheme.Cyan);
            return State.Today.DaysSince(r.Date) < 28 ? ("New", CareerTheme.Bright) : ((string, Color)?) null;
        }

        /// <summary>The verdict of a review in a word or two.</summary>
        public static (string text, Color color) Verdict(VerdictBand band)
        {
            switch (band)
            {
                case VerdictBand.Rave: return ("Loved it", CareerTheme.Green);
                case VerdictBand.Warm: return ("Liked it", CareerTheme.Cyan);
                case VerdictBand.Mixed: return ("Mixed", CareerTheme.Amber);
                case VerdictBand.Cool: return ("Cool on it", CareerTheme.Amber);
                default: return ("Didn't like it", CareerTheme.Red);
            }
        }

        /// <summary>How many of these papers liked it, or loved it.</summary>
        public static int Liked(IEnumerable<ReviewView> reviews) => reviews.Count(r => r.Band == VerdictBand.Rave || r.Band == VerdictBand.Warm);

        /// <summary>The verdict as part of a sentence: "8 liked it", "2 were mixed".</summary>
        public static string VerdictOf(VerdictBand band, int papers)
        {
            switch (band)
            {
                case VerdictBand.Rave: return "loved it";
                case VerdictBand.Warm: return "liked it";
                case VerdictBand.Mixed: return papers == 1 ? "was mixed" : "were mixed";
                case VerdictBand.Cool: return papers == 1 ? "was cool on it" : "were cool on it";
                default: return "didn't like it";
            }
        }

        /// <summary>Draws a record's cover.</summary>
        public static RawImage Cover(RectTransform parent, float x, float y, float size, AlbumProject p) =>
            CareerCover.Draw(parent, x, y, size, p.Artwork, p.Id, p.Title ?? "", State);

        public static RawImage Cover(RectTransform parent, float x, float y, float size, Release r) => Cover(parent, x, y, size, r, State);

        /// <summary>The cover of any band's record, whether or not that band is open.</summary>
        public static RawImage Cover(RectTransform parent, float x, float y, float size, Release r, CareerState of) =>
            CareerCover.Draw(parent, x, y, size, r.Artwork, IsAlbum(r) ? r.ProjectId ?? r.Id : r.Id + 5, r.Title, of);

        /// <summary>A record's cover as a picture only, for a thumbnail in a list.</summary>
        public static Texture CoverPicture(Release r) =>
            CareerCover.Small(r.Artwork, IsAlbum(r) ? r.ProjectId ?? r.Id : r.Id + 5, State);

        public static Texture CoverPicture(AlbumProject p) => CareerCover.Small(p.Artwork, p.Id, State);

        /// <summary>The top of a record's detail: its cover, a line over the title, the title and a line under it.</summary>
        public static void Card(RectTransform panel, CareerStack stack, AlbumProject p, Release r, string over, string under, Color? underColor = null)
        {
            const float size = 210f;
            float x = CareerTheme.PanelPadding, y = stack.Y, textX = x + size + 28f, width = CareerTheme.DetailTextWidth - size - 28f;
            CareerBackdrop.Glow(r != null ? Cover(panel, x, y, size, r) : Cover(panel, x, y, size, p));
            var text = new CareerStack(panel, textX, y, width);
            text.Eyebrow(over);
            var title = Ui.Text(panel, "RecordTitle", r?.Title ?? p.DisplayName(), new TextStyle("Barlow-Bold", 40f), CareerTheme.Bright, TMPro.TextAlignmentOptions.TopLeft, true);
            float height = Mathf.Min(Ui.HeightOf(title, width), 98f) + 2f;
            title.rectTransform.Place(textX, text.Y, width, height);
            text.Space(height + 6f).Body(under, underColor);
            stack.Space(Mathf.Max(size, text.Y - y) + 24f);
        }
    }
}
