using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>A festival edition's lineup: each day, each stage, top of the bill first. An edition the band played shows the poster as it was.</summary>
    public sealed class PosterScreen : CareerScreen
    {
        private sealed class Pick
        {
            public PosterDay Day;
            public PosterStage Stage;
        }

        private readonly string _festivalId;
        private readonly int _year;
        private CareerList _list;
        private RectTransform _detail;
        private string _selected;

        public override CareerTab Tab => CareerTab.Live;
        public override string Eyebrow => "Live · Festivals · Lineup";
        public override string Title => Festival.Name + " " + _year.ToString(CultureInfo.InvariantCulture);

        public PosterScreen(string festivalId, int year)
        {
            _festivalId = festivalId;
            _year = year;
        }

        private FestivalDef Festival => CareerApp.World.Festival(_festivalId);

        private FestivalPoster Poster =>
            CareerApp.State.FestivalHistory.FirstOrDefault(h => h.FestivalId == _festivalId && h.Year == _year)?.Poster
            ?? CareerApp.Career.Poster(CareerApp.State, _festivalId, _year);

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var f = Festival;
            var items = new List<ListItem>();
            foreach (var day in Poster.Days)
            {
                items.Add(ListItem.Heading(CareerApp.LongDate(day.Date), "Stage"));
                foreach (var st in day.Stages)
                {
                    var def = f.Stage(st.StageId);
                    items.Add(new ListItem
                    {
                        Key = day.Date.Day + ":" + st.StageId, Data = new Pick { Day = day, Stage = st }, Title = st.Acts.FirstOrDefault() ?? "",
                        Sub = string.Join(" · ", st.Acts.Skip(1).Where(a => !string.IsNullOrEmpty(a))),
                        Right = def?.Name ?? st.StageId,
                        TitleColor = st.Band == 0 ? CareerTheme.Pink : (Color?) null,
                        Tag = st.Band >= 0 ? "YOU" : null, TagColor = CareerTheme.Pink,
                    });
                }
            }

            _list.SetItems(items, _selected ?? items.FirstOrDefault(i => i.Tag != null)?.Key);
            _list.SelectionChanged += ShowDetail;
            ShowDetail();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            if (!(_list.Selected?.Data is Pick pick)) return;
            var day = pick.Day;
            var st = pick.Stage;
            var def = Festival.Stage(st.StageId);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            stack.Eyebrow(CareerApp.LongDate(day.Date)).Title(def?.Name ?? st.StageId);
            if (def != null) stack.Small(CareerText.Number(def.Capacity) + " people at most").Space(8f);
            for (int i = 0; i < st.Acts.Count; i++)
            {
                if (string.IsNullOrEmpty(st.Acts[i])) continue;
                var color = i == st.Band ? CareerTheme.Pink : i == 0 ? CareerTheme.Title : CareerTheme.Text;
                if (i == 0) stack.Heading(st.Acts[i], color);
                else stack.Body(st.Acts[i], color);
            }
        }

        public override IEnumerable<CareerButton> Buttons() { yield break; }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();
    }
}
