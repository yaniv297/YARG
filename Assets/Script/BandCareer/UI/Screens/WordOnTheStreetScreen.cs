using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// What people say about the band (Yaniv, 2026-12-17): the people who were at gigs, the pubs, mates and family, the papers
    /// and the radio, newest first, in their own words. Gathered from the inbox; nothing new is made up here.
    /// </summary>
    public sealed class WordOnTheStreetScreen : CareerScreen
    {
        private static readonly HashSet<string> Voices = new HashSet<string> { "letter", "review", "press", "article", "publication", "radio", "champion", "rising", "spark" };
        private const int Most = 40;

        private string _selected;
        private CareerList _list;
        private RectTransform _detail;

        public override CareerTab Tab => CareerTab.Fans;
        public override string Eyebrow => "The fans · What people say";

        private Message Selected => _list?.Selected?.Data as Message;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            _detail = Ui.DetailPanel(body);
            var said = CareerApp.State.Inbox.Where(m => m != null && Voices.Contains(m.Kind)).OrderByDescending(m => m.Date).ThenByDescending(m => m.Id).Take(Most).ToList();
            var items = new List<ListItem> { ListItem.Heading(said.Count == 0 ? "Nobody's said anything yet" : "What people are saying") };
            items.AddRange(said.Select(m => new ListItem { Key = m.Id.ToString(), Data = m, Title = m.Title, Sub = CareerText.DateAndYear(m.Date) }));
            _list.SetItems(items, _selected);
            _list.SelectionChanged += ShowDetail;
            ShowDetail();
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield break;
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void ShowDetail()
        {
            _selected = _list.Selected?.Key;
            Ui.Clear(_detail);
            var stack = new CareerStack(_detail, CareerTheme.PanelPadding, 36f, CareerTheme.DetailTextWidth);
            if (!(Selected is Message m))
            {
                stack.Body("People talk once there's something to talk about. Gigs and records give them that.");
                return;
            }

            stack.Eyebrow(CareerText.DateAndYear(m.Date)).Title(m.Title).Quote(m.Body)
                .Chips(_detail, CareerTheme.PanelPadding, CareerTheme.DetailTextWidth, CareerWho.In(m.Title + " " + m.Body));
        }
    }
}
