using System;
using System.Collections.Generic;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>How to sort a list, and which part of it to show. Choosing either goes straight back to the list.</summary>
    public sealed class ArrangeScreen : CareerScreen
    {
        private readonly string _eyebrow, _counted;
        private readonly List<(string key, string name)> _orders;
        private readonly List<(string section, string key, string name, int count)> _filters;
        private readonly string _order, _filter;
        private readonly Action<string, string> _picked;
        private CareerList _list;

        public override string Title => "Sort or filter";
        public override string Eyebrow => _eyebrow;

        public ArrangeScreen(string eyebrow, string counted, List<(string, string)> orders, string order,
            List<(string, string, string, int)> filters, string filter, Action<string, string> picked)
        {
            _eyebrow = eyebrow;
            _counted = counted;
            _orders = orders;
            _order = order;
            _filters = filters;
            _filter = filter;
            _picked = picked;
        }

        protected override void Build(UnityEngine.RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "List").Column(0f, CareerTheme.ListWidth));
            var items = new List<ListItem> { ListItem.Heading("Sort by") };
            foreach (var (key, name) in _orders) items.Add(Choice("sort:" + key, name, null, key == _order, (key, _filter)));

            string section = null;
            foreach (var (under, key, name, count) in _filters)
            {
                // Choices that would show nothing aren't offered.
                if (count == 0 && key != _filter) continue;
                if (under != section) items.Add(ListItem.Heading(under, section == null ? _counted : null));
                section = under;
                items.Add(Choice("show:" + key, name, CareerText.Number(count), key == _filter, (_order, key)));
            }

            _list.SetItems(items, "sort:" + _order);
            _list.Confirmed += Pick;
        }

        private static ListItem Choice(string key, string name, string right, bool now, (string, string) choice) => new ListItem
        {
            Key = key, Title = name, Right = right, Tag = now ? "Now" : null, TagColor = CareerTheme.Cyan, Data = choice,
        };

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "UseThis", Pick);
            yield return new CareerButton(MenuAction.Yellow, "AsItComes", () => Use(_orders[0].key, _filters[0].key));
            yield return new CareerButton(MenuAction.Left, "Section", () => _list.JumpSection(-1));
            yield return new CareerButton(MenuAction.Right, "Section", () => _list.JumpSection(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        private void Pick()
        {
            if (_list.Selected?.Data is ValueTuple<string, string> choice) Use(choice.Item1, choice.Item2);
        }

        private void Use(string order, string filter)
        {
            _picked(order, filter);
            Host.Back();
        }
    }
}
