using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The local chart: the week's most played songs, the band's among everyone else's.</summary>
    public sealed class ChartScreen : CareerScreen
    {
        private CareerList _list;

        public override string Title => "Local chart";
        public override CareerTab Tab => CareerTab.World;
        public override string Eyebrow => "World · This week";

        private ChartEntry Selected => _list?.Selected?.Data as ChartEntry;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            var chart = CareerApp.Career.LocalChart(CareerApp.State);
            var items = new List<ListItem> { ListItem.Heading(chart.Count == 0 ? "No chart yet" : "Top of the town", chart.Count == 0 ? null : "Listens") };
            int most = chart.Count == 0 ? 1 : Mathf.Max(1, chart[0].Listens);
            foreach (var e in chart)
            {
                bool ours = e.RecordingId.HasValue;
                items.Add(new ListItem
                {
                    Key = e.Place.ToString(CultureInfo.InvariantCulture), Data = e,
                    Title = e.Place + ". " + TitleOf(e), Sub = ours ? CareerApp.State.BandName : e.BandName,
                    TitleColor = ours ? CareerTheme.Green : (Color?) null,
                    Right = e.Listens.ToString("N0", CultureInfo.InvariantCulture), Meter = e.Listens / (float) most,
                    MeterColor = ours ? CareerTheme.Green : CareerTheme.Cyan,
                    Tag = e.LastPlace == null ? "New" : e.LastPlace > e.Place ? "Up " + (e.LastPlace - e.Place) : e.LastPlace < e.Place ? "Down " + (e.Place - e.LastPlace) : null,
                });
            }

            _list.SetItems(items);
        }

        private static string TitleOf(ChartEntry e)
        {
            if (e.RecordingId.HasValue) return CareerRecords.Song(CareerRecords.Recording(e.RecordingId.Value)).Title;
            var songs = CareerBandSongs.Of(e.BandKey)?.songs;
            return songs != null && e.Song < songs.Count ? songs[e.Song] : "A new one";
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected?.RecordingId is int id) yield return new CareerButton(MenuAction.Green, "Open", () => Host.Go(new SongPageScreen(id)));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
