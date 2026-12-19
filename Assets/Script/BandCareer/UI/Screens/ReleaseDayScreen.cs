using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using TMPro;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// An EP or album comes out, one page at a time: the cover and its songs, each review as the reviewer put it, then how
    /// it's doing. Shown by itself after the days in which it came out, or its first reviews arrived.
    /// </summary>
    public sealed class ReleaseDayScreen : CareerScreen
    {
        private const float CoverSize = 620f, Gap = 70f;

        private readonly int _releaseId;
        private int _page;

        public ReleaseDayScreen(int releaseId) => _releaseId = releaseId;

        private Release Release => CareerAlbums.Release(_releaseId);
        private AlbumStory Story => CareerApp.Career.AlbumStory(CareerApp.State, _releaseId);
        private int Pages => Story.Reviews.Count + 2;

        public override string Title => Release.Title;
        public override string Eyebrow => (Release.Kind == ReleaseKind.EP ? "Your new EP" : "Your new album") + " · out " + CareerApp.LongDate(Release.Date);

        /// <summary>The record to make an occasion of, if these days brought one out or brought its first reviews.</summary>
        public static int? After(CareerState before, CareerState now)
        {
            int Reviews(CareerState s, int id) => s.Press.Values.Sum(p => p.Reviews.Count(r => r.ReleaseId == id));
            var release = now.Releases.FirstOrDefault(r => CareerAlbums.IsAlbum(r) && r.Date <= now.Today
                && (r.Date > before.Today || (Reviews(before, r.Id) == 0 && Reviews(now, r.Id) > 0)));
            return release?.Id;
        }

        protected override void Build(RectTransform body)
        {
            var story = Story;
            float width = CareerTheme.Width - 2f * CareerTheme.Margin;
            CareerBackdrop.Glow(CareerAlbums.Cover(body, 0f, 0f, CoverSize, Release));
            var panel = Ui.Panel(body, "Page").Column(CoverSize + Gap, width - CoverSize - Gap);
            var stack = new CareerStack(panel, 46f, 40f, width - CoverSize - Gap - 92f);

            if (_page == 0)
            {
                stack.Eyebrow("Out now", CareerTheme.Pink).Title(story.Title).Space(10f);
                var songs = Release.Tracks.Select((id, i) => (i + 1) + ".  " + CareerRecords.Song(CareerRecords.Recording(id)).Title).ToList();
                foreach (var song in songs.Take(16)) stack.Body(song, CareerTheme.Title);
            }
            else if (_page <= story.Reviews.Count)
            {
                var review = story.Reviews[_page - 1];
                var (verdict, color) = CareerAlbums.Verdict(review.Band);
                stack.Eyebrow("Review " + _page + " of " + story.Reviews.Count, CareerTheme.Muted).Title(review.Name).Space(20f);
                stack.Heading(verdict, color).Space(30f);
                stack.Quote("“" + review.Line + "”");
            }
            else
            {
                stack.Eyebrow("So far", CareerTheme.Pink).Title(story.Reviews.Count == 0 ? "No reviews yet" : CareerAlbums.Liked(story.Reviews) + " liked it").Space(20f);
                foreach (var r in story.Reviews)
                {
                    var (verdict, color) = CareerAlbums.Verdict(r.Band);
                    stack.Fact(r.Name, verdict, color);
                }

                stack.Space(30f);
                stack.Fact("Listens", story.WeeklyListens.Count == 0 ? "counted on Monday" : story.WeeklyListens.Sum().ToString("N0", CultureInfo.InvariantCulture), CareerTheme.Bright);
                stack.Fact("Fans", CareerFans.Count(CareerFans.Total(CareerApp.State)), CareerTheme.Bright);
            }
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (_page < Pages - 1) yield return new CareerButton(MenuAction.Green, _page == 0 && Story.Reviews.Count > 0 ? "ReadReviews" : "NextPage", Next);
            else yield return new CareerButton(MenuAction.Green, "CarryOn", () => Host.Back());
            if (_page == Pages - 1 && CareerApp.Career.CanHaveReleaseShow(CareerApp.State, _releaseId))
                yield return new CareerButton(MenuAction.Yellow, "ReleaseShow", () => Host.Replace(new ReleaseShowScreen(_releaseId)));
            yield return new CareerButton(MenuAction.Blue, "Promote", () => Host.Replace(PromoteScreen.ForRecord(_releaseId)));
        }

        public override void Move(int step, bool repeat) { }
        public override void Tick() { }

        private void Next()
        {
            _page++;
            Redraw();
        }
    }
}
