using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Every music video, most watched first.</summary>
    public sealed class VideosScreen : CareerScreen
    {
        private CareerList _list;

        public override string Title => "Videos";
        public override string Eyebrow => "Records";

        private MusicVideo Selected => _list?.Selected?.Data as MusicVideo;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            var items = new List<ListItem> { ListItem.Heading("Music videos", "Views") };
            items.AddRange(CareerApp.State.Videos.OrderByDescending(v => v.Views).Select(v =>
            {
                var rec = CareerRecords.Recording(v.RecordingId);
                return new ListItem
                {
                    Key = v.Id.ToString(CultureInfo.InvariantCulture), Data = v, Title = CareerRecords.Song(rec).Title,
                    Sub = CareerVideos.Style(v.Style), Right = v.Views.ToString("N0", CultureInfo.InvariantCulture),
                };
            }));
            _list.SetItems(items);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected is MusicVideo v) yield return new CareerButton(MenuAction.Green, "Open", () => Host.Go(new VideoScreen(v.RecordingId)));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
