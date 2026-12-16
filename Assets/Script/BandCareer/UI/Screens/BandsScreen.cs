using System.Collections.Generic;
using BandCareer.Save;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>"Your bands": every band in its own save, and the way to form another.</summary>
    public sealed class BandsScreen : CareerScreen
    {
        private CareerList _list;
        private RectTransform _detail;
        private string _selected;

        public override string Title => "Your bands";

        protected override void Build(RectTransform body)
        {
            CareerApp.CloseBand();

            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);

            var items = new List<ListItem>();
            var bands = CareerSaves.Library.List();
            if (bands.Count > 0) items.Add(ListItem.Heading("Your bands"));
            foreach (var band in bands)
            {
                items.Add(new ListItem
                {
                    Key = band.Path,
                    Title = band.BandName,
                    Sub = band.Today?.ToString(),
                    Data = band,
                });
            }

            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            _list.Confirmed += OpenSelected;
            ShowDetail();
        }

        private BandSummary SelectedBand => _list?.Selected?.Data as BandSummary;

        public override IEnumerable<CareerButton> Buttons()
        {
            if (SelectedBand != null) yield return new CareerButton(MenuAction.Green, "OpenBand", OpenSelected);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void OpenSelected()
        {
            var band = SelectedBand;
            if (band == null) return;
            CareerApp.OpenBand(band.Path);
            Host.EnterBand();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            var band = SelectedBand;
            if (band == null)
            {
                stack.Title("No bands yet");
                return;
            }

            stack.Title(band.BandName);
            if (band.Today != null) stack.Fact("Date", band.Today.Value.ToString());
            stack.Fact("Cash", CareerApp.Money(band.Funds));
        }
    }
}
