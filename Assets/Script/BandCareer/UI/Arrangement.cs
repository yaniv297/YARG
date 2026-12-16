using System;
using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Game.UI
{
    /// <summary>One way to put a list in order, with what its column then shows.</summary>
    public sealed class ListOrder<T>
    {
        public readonly string Key, Name, Column;
        public readonly Func<IEnumerable<T>, IEnumerable<T>> Sort;
        public readonly Func<T, string> Shows;

        public ListOrder(string key, string name, string column, Func<T, string> shows, Func<IEnumerable<T>, IEnumerable<T>> sort)
        {
            Key = key;
            Name = name;
            Column = column;
            Shows = shows;
            Sort = sort;
        }
    }

    /// <summary>One way to show only part of a list.</summary>
    public sealed class ListFilter<T>
    {
        public readonly string Section, Key, Name;
        public readonly Func<T, bool> Includes;

        public ListFilter(string section, string key, string name, Func<T, bool> includes)
        {
            Section = section;
            Key = key;
            Name = name;
            Includes = includes;
        }
    }

    /// <summary>
    /// How a long list is sorted and what it's narrowed down to. It's remembered for as long as the band is open, and the
    /// first order and the first filter are the ones a list starts with.
    /// </summary>
    public sealed class Arrangement<T>
    {
        private readonly Func<List<ListOrder<T>>> _orders;
        private readonly Func<List<ListFilter<T>>> _filters;
        private string _band, _order, _filter;

        public Arrangement(Func<List<ListOrder<T>>> orders, Func<List<ListFilter<T>>> filters)
        {
            _orders = orders;
            _filters = filters;
        }

        public ListOrder<T> Order => Orders.FirstOrDefault(o => o.Key == _order) ?? Orders[0];
        public ListFilter<T> Filter => Filters.FirstOrDefault(f => f.Key == _filter) ?? Filters[0];
        public bool IsPlain => Order.Key == Orders[0].Key && Filter.Key == Filters[0].Key;

        /// <summary>The row at the top of the list that says how it's arranged and opens the choices.</summary>
        public ListItem Row(string key)
        {
            // With an order of its own, the list's heading already names the filter.
            string now = Order.Key != Orders[0].Key ? Order.Name : Filter.Key != Filters[0].Key ? Filter.Name : null;
            return new ListItem
            {
                Key = key, Title = "Sort or filter", Right = now, RightColor = CareerTheme.Cyan, TitleColor = CareerTheme.Cyan,
            };
        }

        public List<T> Apply(IEnumerable<T> all) => Order.Sort(all.Where(Filter.Includes)).ToList();

        /// <summary>Opens the choices; the list is drawn again once one is made.</summary>
        public void Choose(CareerMenu host, string eyebrow, IReadOnlyCollection<T> all, string counted) =>
            host.Go(new ArrangeScreen(eyebrow, counted, Orders.Select(o => (o.Key, o.Name)).ToList(), Order.Key,
                Filters.Select(f => (f.Section, f.Key, f.Name, all.Count(f.Includes))).ToList(), Filter.Key, (order, filter) =>
                {
                    _order = order;
                    _filter = filter;
                }));

        private List<ListOrder<T>> Orders
        {
            get
            {
                Follow();
                return _orders();
            }
        }

        private List<ListFilter<T>> Filters
        {
            get
            {
                Follow();
                return _filters();
            }
        }

        /// <summary>Another band's list starts as it comes.</summary>
        private void Follow()
        {
            if (_band == CareerApp.Save.Path) return;
            _band = CareerApp.Save.Path;
            _order = _filter = null;
        }
    }
}
