using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>Real acts in the band's music: ask one to take you on its next tour.</summary>
    public sealed class ActsScreen : CareerScreen
    {
        private string _selected, _answer, _answerKey;
        private CareerList _list;
        private RectTransform _detail;

        public override CareerTab Tab => CareerTab.Live;
        public override string Title => "Bigger acts";
        public override string Eyebrow => "Live · Ask to support";

        private AskableAct Selected => _list?.Selected?.Data as AskableAct;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var acts = CareerApp.Career.AskableActs(CareerApp.State);
            var items = new List<ListItem> { ListItem.Heading(acts.Count == 0 ? "Nobody in your music is about" : "Acts in your music") };
            items.AddRange(acts.Select(a => new ListItem
            {
                Key = a.Key, Data = a, Title = a.Def.Name, Sub = Size(a.Heat), Tag = a.Problem == null ? null : "Asked",
                TagColor = CareerTheme.Muted, TitleColor = a.Problem == null ? (Color?) null : CareerTheme.Muted,
            }));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            ShowDetail();
        }

        private static string Size(double heat) =>
            heat >= 0.7 ? "One of the biggest around" : heat >= 0.45 ? "Big right now" : heat >= 0.25 ? "Doing well" : "A cult following";

        private static string Odds(double p) =>
            p >= 0.4 ? "Worth a try: you'd fit their crowd" : p >= 0.2 ? "A fair chance" : p >= 0.1 ? "A long shot" : "A very long shot";

        public override IEnumerable<CareerButton> Buttons()
        {
            if (Selected is AskableAct act && act.Problem == null) yield return new CareerButton(MenuAction.Green, "AskSupport", Ask);
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Ask()
        {
            var act = Selected;
            if (act == null) return;
            _answerKey = act.Key;
            _answer = CareerApp.Save.Run("ask-act", s => CareerApp.Career.AskAct(s, act.Key)).Value;
            Redraw();
        }

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            if (!(Selected is AskableAct act))
            {
                stack.Body("When acts in your music are about, you can ask them to take you on tour.");
                return;
            }

            stack.Eyebrow(Size(act.Heat)).Title(act.Def.Name).Chips(new[] { (CareerApp.World.Scenes.FirstOrDefault(x => x.Id == act.Def.Scene)?.Name ?? act.Def.Scene, CareerWho.Genre(act.Def.Scene)) });
            if (_answer != null && _answerKey == _selected) stack.Quote(_answer).Space(8f);
            if (act.Problem != null) stack.Body(act.Problem, CareerTheme.Amber);
            else stack.Fact("Your chances", Odds(CareerApp.Career.ActYesChance(CareerApp.State, act.Key, act.Heat)));
            if (act.Def.KnownIn.Count > 0)
                stack.Fact("Known in", string.Join(", ", act.Def.KnownIn.Select(k => k == "worldwide" ? "everywhere" : BandCareer.Sim.World.CountryName(k.ToUpperInvariant()))));
            stack.Small("A yes is a run of dates opening for them around the country: half an hour a night, a small fee, and their crowd. A no means waiting half a year to ask again.");
        }
    }
}
