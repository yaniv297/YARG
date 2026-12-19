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
    /// <summary>A song's music video: chosen and paid for here, and watched here ever after.</summary>
    public sealed class VideoScreen : CareerScreen
    {
        private const float Picture = 420f;
        private const int WeeksShown = 6;

        private readonly int _recordingId;
        private int _budget = 2;
        private CareerList _list;
        private RectTransform _detail;
        private CareerMedia _media;
        private string _selected;

        public VideoScreen(int recordingId) => _recordingId = recordingId;

        private Recording Recording => CareerRecords.Recording(_recordingId);
        private MusicVideo Video => BandCareer.Sim.Career.VideoOf(CareerApp.State, _recordingId);
        private int Cost => BandCareer.Sim.Career.VideoBudgets[_budget];
        private VideoStyle? Selected => _list?.Selected?.Data as VideoStyle?;

        public override string Title => CareerRecords.Song(Recording).Title;
        public override string Eyebrow => "Music video";

        protected override void Build(RectTransform body)
        {
            _media = new CareerMedia();
            _list = null;
            var video = Video;
            var left = Ui.Rect(body, "Left").Column(0f, CareerTheme.ListWidth);
            _detail = Ui.DetailPanel(body);
            if (video == null)
            {
                _list = new CareerList(left);
                var items = new List<ListItem> { ListItem.Heading("What happens in it", "Spend") };
                foreach (VideoStyle style in Enum.GetValues(typeof(VideoStyle)))
                    items.Add(new ListItem { Key = style.ToString(), Data = (VideoStyle?) style, Title = CareerVideos.Style(style), Right = CareerApp.Money(Cost) });
                _list.SetItems(items, _selected);
                _list.SelectionChanged += ShowChoice;
                ShowChoice();
                return;
            }

            // The video itself: the song's cover, with the numbers under it.
            var record = CareerRecords.Single(Recording) ?? CareerAlbums.RecordsWith(Recording).FirstOrDefault();
            CareerCover.Draw(left, 0f, 0f, Picture, record?.Artwork, record?.Id ?? Recording.Id, Title, CareerApp.State);
            var under = new CareerStack(left, 0f, Picture + 24f, CareerTheme.ListWidth - 40f);
            under.Heading(Number(video.Views) + " views");
            under.Small(CareerVideos.Style(video.Style) + " · " + CareerApp.Money(video.Cost) + " · out " + CareerApp.ShortDate(video.Made)
                        + " · " + Number(video.Views * (30 + (int) Recording.Popularity / 2) / 1000) + " likes");
            var comments = CareerVideos.Comments(video.Id, 3);
            if (comments.Count > 0)
            {
                under.Space(16f).Eyebrow("Comments");
                foreach (var c in comments) under.Body(c);
            }

            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            stack.Eyebrow("Views by week");
            if (video.WeeklyViews.Count == 0) stack.Body("Just up. The first numbers come in on Monday.");
            int most = video.WeeklyViews.DefaultIfEmpty(1).Max();
            int from = Math.Max(0, video.WeeklyViews.Count - WeeksShown);
            for (int i = from; i < video.WeeklyViews.Count; i++)
                stack.Bar("Week " + (i + 1), Number(video.WeeklyViews[i]), video.WeeklyViews[i] / (float) Math.Max(1, most), CareerTheme.Cyan);
        }

        private void ShowChoice()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            if (!(Selected is VideoStyle style)) return;
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            stack.Title(CareerVideos.Style(style));
            stack.Quote(style == VideoStyle.Story ? "Actors, a location and a plot of sorts. A touch more likely to get passed round."
                : style == VideoStyle.Odd ? "A borrowed camera and a daft idea. Fewer watch it, unless it catches on."
                : "The band doing what it does, filmed properly. The safe choice.");
            var budgets = BandCareer.Sim.Career.VideoBudgets;
            stack.Bar("Spend (left and right)", CareerApp.Money(Cost), (_budget + 1f) / budgets.Length, CareerTheme.Cyan);
            stack.Small("A song only ever gets one video, and it stays up.");
            if (Cost > Money.Available(CareerApp.State)) stack.Body("The band has " + CareerApp.Money(Money.Available(CareerApp.State)) + " to spend.", CareerTheme.Amber);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Video == null && Selected != null)
            {
                if (Cost <= Money.Available(CareerApp.State)) yield return new CareerButton(MenuAction.Green, "MakeVideo", Make);
                yield return new CareerButton(MenuAction.Left, "Spend", () => Spend(-1));
                yield return new CareerButton(MenuAction.Right, "Spend", () => Spend(1));
            }

            yield return new CareerButton(MenuAction.Orange, _media?.Playing != null ? "StopPreview" : "Preview",
                () => _media.Toggle(CareerApp.Song(Recording.SongKey)));
        }

        public override void Move(int step, bool repeat) => _list?.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        public override void Detach()
        {
            _media?.Dispose();
            _media = null;
            base.Detach();
        }

        private void Spend(int step)
        {
            _budget = Mathf.Clamp(_budget + step, 0, BandCareer.Sim.Career.VideoBudgets.Length - 1);
            Redraw();
        }

        private void Make()
        {
            if (!(Selected is VideoStyle style) || Video != null || Cost > Money.Available(CareerApp.State)) return;
            CareerApp.Save.Run("video", s => CareerApp.Career.MakeVideo(s, _recordingId, style, Cost));
            ToastManager.ToastSuccess("The video for " + Title + " is made.");
            Redraw();
        }

        private static string Number(int n) => n.ToString("N0", CultureInfo.InvariantCulture);
    }
}
