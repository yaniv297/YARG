using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>One line of a career list: a section heading, or a row that can be selected.</summary>
    public sealed class ListItem
    {
        public string Title;
        public string Sub;
        /// <summary>A second column on a one-line row, or over it on a heading.</summary>
        public string Middle;
        /// <summary>Right-aligned ("68 / 100", "Likely").</summary>
        public string Right;
        /// <summary>A small outlined label left of <see cref="Right"/> ("SINGLE", "LIVE DEBUT").</summary>
        public string Tag;
        public Color? TitleColor;
        public Color? RightColor;
        public Color? TagColor;
        /// <summary>More labels left of <see cref="Tag"/>, each in its colour ("LIVE DEBUT", "SIMULATED").</summary>
        public List<(string Text, Color Color)> Chips;
        /// <summary>A bar under <see cref="Right"/>, 0 to 1, on a tall row.</summary>
        public float? Meter;
        public Color MeterColor;
        /// <summary>When more than 0, the meter is five steps with this many lit, for something said in words (how a song went down).</summary>
        public int MeterSteps;
        public bool IsHeading;
        /// <summary>Moves the text in, for a row that belongs to the one above it.</summary>
        public float Indent;
        /// <summary>Finds the same row again after the list is rebuilt.</summary>
        public string Key;
        public object Data;
        /// <summary>Small mouse-only buttons at the row's right end, e.g. Up, Down, Remove. The controller has its own way.</summary>
        public List<(string Label, Action Act)> Actions;
        /// <summary>What a click on the Right text does, if anything (mouse only).</summary>
        public Action RightClicked;
        /// <summary>A small icon before the title, in its kind's colour unless <see cref="IconColor"/> says otherwise.</summary>
        public Glyph? Icon;
        public Color? IconColor;
        /// <summary>A square picture at the row's left (a cover). Asked for each time the row is drawn, so it can come from a cache.</summary>
        public Func<Texture> Art;
        /// <summary>The art is a picture of a place, drawn wider than tall and cut from its middle, not a square cover.</summary>
        public bool ArtWide;
        /// <summary>A little bar chart left of <see cref="Right"/>, oldest first: the last few weeks of something.</summary>
        public IReadOnlyList<int> Spark;
        public Color? SparkColor;
        /// <summary>An arrow before <see cref="Right"/>: up, down, or none.</summary>
        public int Trend;
        /// <summary>Any other icon before <see cref="Right"/> (a tick for mastered), in its own colour.</summary>
        public Glyph? RightIcon;
        /// <summary>Small round icons before the tag, each in its kind's colour: what's working for a record, say.</summary>
        public List<Glyph> Badges;

        public static ListItem Heading(string title, string right = null, string middle = null) =>
            new ListItem { Title = title, Right = right, Middle = middle, IsHeading = true };

        public float Height => IsHeading ? CareerTheme.RowHeader : string.IsNullOrEmpty(Sub) ? CareerTheme.RowShort : CareerTheme.RowTall;
    }

    /// <summary>
    /// A scrolling list with section headings, moved with strum or D-pad. Only the rows on screen exist, so it's as
    /// quick with six thousand songs as with six.
    /// </summary>
    public sealed class CareerList
    {
        /// <summary>The words in a row's pills: the same as <see cref="Ui.Chip"/>.</summary>
        private static readonly TextStyle ChipStyle = new TextStyle("Barlow-Bold", 17f, 3f, true);

        private const float ScrollMargin = 110f, MeterWidth = 260f, SparkWidth = 112f, SparkHeight = 34f, SparkLow = 26f;
        private const int SparkBars = 10;
        private const float Inset = 24f;
        private const float MiddleAt = 0.5f;

        private sealed class RowView
        {
            public RectTransform Root;
            public Image Back, Edge, TagBox, Track, Fill, Icon, Arrow;
            public RawImage Art;
            public RectTransform Spark;
            public readonly List<Image> Bars = new List<Image>();
            public readonly List<Image> Steps = new List<Image>();
            public readonly List<(Image Box, TextMeshProUGUI Text)> Chips = new List<(Image, TextMeshProUGUI)>();
            public readonly List<(Image Back, Image Icon)> Badges = new List<(Image, Image)>();
            public TextMeshProUGUI Title, Sub, Middle, Right, Tag;
            public List<TextMeshProUGUI> Acts = new List<TextMeshProUGUI>();
            public int Index;
        }

        private readonly RectTransform _view;
        private readonly RectTransform _bar;
        private readonly List<RowView> _rows = new List<RowView>();
        private readonly List<float> _tops = new List<float>();
        private List<ListItem> _items = new List<ListItem>();
        private float _scroll, _total, _lastHeight;
        private int _artVersion;

        public int Index { get; private set; } = -1;
        public ListItem Selected => Index >= 0 && Index < _items.Count ? _items[Index] : null;
        public IReadOnlyList<ListItem> Items => _items;

        /// <summary>False shows the selection as a quiet outline (the other column has the focus).</summary>
        public bool Focused { get; private set; } = true;

        public event Action SelectionChanged;
        /// <summary>The mouse clicked the row that was already selected.</summary>
        public event Action Confirmed;

        public CareerList(RectTransform view)
        {
            _view = view;
            view.gameObject.AddComponent<RectMask2D>();
            var hit = view.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            view.gameObject.AddComponent<CareerScroll>().Scrolled = lines => ScrollBy(-lines * CareerTheme.RowTall);
            _bar = Ui.Box(view, "ScrollBar", CareerTheme.PanelEdge, 3f).rectTransform;
        }

        public void SetItems(List<ListItem> items, string selectKey = null)
        {
            _items = items ?? new List<ListItem>();
            _tops.Clear();
            float y = 0f;
            foreach (var item in _items)
            {
                _tops.Add(y);
                y += item.Height + (item.IsHeading ? 0f : CareerTheme.RowGap);
            }

            _total = y;
            Index = selectKey == null ? -1 : _items.FindIndex(i => !i.IsHeading && i.Key == selectKey);
            if (Index < 0) Index = _items.FindIndex(i => !i.IsHeading);
            ShowSelected();
            Draw();
        }

        public void SetFocused(bool focused)
        {
            Focused = focused;
            Draw();
        }

        public void Move(int step, bool repeat)
        {
            int next = Index;
            for (int tries = 0; tries < _items.Count; tries++)
            {
                next += step;
                if (next < 0 || next >= _items.Count)
                {
                    if (repeat) return; // holding the strum stops at the end; a fresh press goes round
                    next = next < 0 ? _items.Count - 1 : 0;
                }

                if (!_items[next].IsHeading)
                {
                    Select(next);
                    return;
                }
            }
        }

        /// <summary>Goes to the first row of the next section, or back to the start of this one and then the one before.</summary>
        public void JumpSection(int step)
        {
            if (Index < 0) return;
            int First(int heading) => heading + 1 < _items.Count && !_items[heading + 1].IsHeading ? heading + 1 : -1;
            int at = Index;
            while (at >= 0 && !_items[at].IsHeading) at--;
            if (step < 0 && (at < 0 || First(at) == Index))
            {
                for (at--; at >= 0 && (!_items[at].IsHeading || First(at) < 0); at--)
                {
                }
            }
            else if (step > 0)
            {
                for (at++; at < _items.Count && (!_items[at].IsHeading || First(at) < 0); at++)
                {
                }
            }

            if (at >= 0 && at < _items.Count && First(at) >= 0) Select(First(at));
            else Select(step < 0 ? _items.FindIndex(i => !i.IsHeading) : _items.FindLastIndex(i => !i.IsHeading));
        }

        /// <summary>Called every frame: the view's height is only final once the canvas has been laid out.</summary>
        public void Tick()
        {
            // Album art that has just arrived goes into the rows on show.
            if (_artVersion != CareerSongArt.Version)
            {
                _artVersion = CareerSongArt.Version;
                Draw();
            }

            if (Mathf.Approximately(_lastHeight, _view.rect.height)) return;
            ShowSelected();
            Draw();
        }

        /// <summary>Goes straight to one row, if it's here.</summary>
        public void Select(string key)
        {
            int at = _items.FindIndex(i => !i.IsHeading && i.Key == key);
            if (at >= 0) Select(at);
        }

        private void Select(int index)
        {
            if (index == Index) return;
            Index = index;
            ShowSelected();
            Draw();
            SelectionChanged?.Invoke();
        }

        private void ScrollBy(float amount)
        {
            float height = _view.rect.height;
            _scroll = Mathf.Clamp(_scroll + amount, 0f, Mathf.Max(0f, _total - height));
            // The selection stays among the rows on show, so the highlight and the panel beside the list never part ways.
            if (Index >= 0 && Index < _tops.Count && height > 0f && (_tops[Index] < _scroll || _tops[Index] + _items[Index].Height > _scroll + height))
            {
                int at = -1;
                for (int i = 0; i < _items.Count; i++)
                {
                    if (_items[i].IsHeading || _tops[i] < _scroll || _tops[i] + _items[i].Height > _scroll + height) continue;
                    at = i;
                    if (amount > 0f) break; // scrolling down takes the first row on show, up the last
                }

                if (at >= 0 && at != Index)
                {
                    Index = at;
                    Draw();
                    SelectionChanged?.Invoke();
                    return;
                }
            }

            Draw();
        }

        private void ShowSelected()
        {
            float height = _view.rect.height;
            float max = Mathf.Max(0f, _total - height);
            if (Index >= 0 && Index < _tops.Count)
            {
                float top = _tops[Index] - ScrollMargin, bottom = _tops[Index] + _items[Index].Height + ScrollMargin;
                if (top < _scroll) _scroll = top;
                if (bottom > _scroll + height) _scroll = bottom - height;
            }

            _scroll = Mathf.Clamp(_scroll, 0f, max);
        }

        private void Draw()
        {
            float height = _view.rect.height;
            _lastHeight = height;
            int used = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_tops[i] + _items[i].Height < _scroll) continue;
                if (_tops[i] > _scroll + height) break;
                if (used == _rows.Count) _rows.Add(NewRow());
                Bind(_rows[used++], i);
            }

            for (int i = used; i < _rows.Count; i++) _rows[i].Root.gameObject.SetActive(false);

            bool scrolls = _total > height + 1f && height > 0f;
            _bar.gameObject.SetActive(scrolls);
            if (scrolls)
            {
                float size = Mathf.Max(40f, height * height / _total);
                _bar.Place(_view.rect.width - 8f, (height - size) * _scroll / (_total - height), 6f, size);
                _bar.SetAsLastSibling();
            }
        }

        private RowView NewRow()
        {
            var row = new RowView { Root = Ui.Rect(_view, "Row") };
            row.Back = Ui.Box(row.Root, "Back", CareerTheme.Row);
            row.Back.rectTransform.Fill();
            row.Edge = Ui.Box(row.Root, "Edge", CareerTheme.SelectedEdge);
            row.Edge.rectTransform.Across(0f, 0f, 0f, 5f);
            row.Title = Ui.Text(row.Root, "Title", "", CareerTheme.RowTitle, CareerTheme.Text);
            row.Sub = Ui.Text(row.Root, "Sub", "", CareerTheme.RowSub, CareerTheme.Muted);
            row.Middle = Ui.Text(row.Root, "Middle", "", CareerTheme.RowSub, CareerTheme.Muted, TextAlignmentOptions.Left);
            row.Right = Ui.Text(row.Root, "Right", "", CareerTheme.RowSub, CareerTheme.Muted, TextAlignmentOptions.Right);
            row.TagBox = Ui.Outline(row.Root, "TagBox", CareerTheme.Muted, 6f);
            row.Track = Ui.Box(row.Root, "Track", CareerTheme.PanelEdge, 5f);
            row.Fill = Ui.Box(row.Root, "Fill", CareerTheme.Cyan, 5f);
            row.Tag = Ui.Text(row.TagBox.transform, "Tag", "", ChipStyle, CareerTheme.Muted, TextAlignmentOptions.Center);
            row.Tag.rectTransform.Fill();
            row.Icon = Ui.Rect(row.Root, "Icon").gameObject.AddComponent<Image>();
            row.Icon.raycastTarget = false;
            row.Icon.preserveAspect = true;
            row.Arrow = Ui.Rect(row.Root, "Arrow").gameObject.AddComponent<Image>();
            row.Arrow.raycastTarget = false;
            row.Arrow.preserveAspect = true;
            row.Art = Ui.Rect(row.Root, "Art").gameObject.AddComponent<RawImage>();
            row.Art.raycastTarget = false;
            row.Spark = Ui.Rect(row.Root, "Spark");
            for (int i = 0; i < SparkBars; i++) row.Bars.Add(Ui.Box(row.Spark, "Bar", CareerTheme.Muted, 2f));
            for (int i = 0; i < 5; i++) row.Steps.Add(Ui.Box(row.Root, "Step", CareerTheme.PanelEdge, 5f));
            Ui.OnClick(row.Root, () =>
            {
                if (_items[row.Index].IsHeading) return;
                if (row.Index == Index) Confirmed?.Invoke();
                else Select(row.Index);
            });
            return row;
        }

        private void Bind(RowView row, int index)
        {
            var item = _items[index];
            row.Index = index;
            row.Root.gameObject.SetActive(true);
            row.Root.Across(0f, 16f, _tops[index] - _scroll, item.Height);
            bool selected = index == Index && !item.IsHeading;
            bool bright = selected && Focused;

            row.Back.gameObject.SetActive(!item.IsHeading);
            row.Back.color = bright ? CareerTheme.Selected : selected ? CareerTheme.TabSelected : CareerTheme.Row;
            row.Edge.gameObject.SetActive(selected);
            row.Edge.color = bright ? CareerTheme.SelectedEdge : CareerTheme.Line;

            float width = _view.rect.width - 16f;
            float free = width - Inset; // the right end of what's still free, moving left

            int acts = item.IsHeading || item.Actions == null ? 0 : item.Actions.Count;
            while (row.Acts.Count < acts)
            {
                var t = Ui.Text(row.Root, "Act", "", CareerTheme.RowSub, CareerTheme.Cyan, TextAlignmentOptions.Center);
                row.Acts.Add(t);
            }
            for (int a = row.Acts.Count - 1; a >= 0; a--)
            {
                var t = row.Acts[a];
                t.gameObject.SetActive(a < acts);
                if (a >= acts) continue;
                var (label, act) = item.Actions[a];
                t.text = label;
                t.color = bright ? CareerTheme.OnSelected : CareerTheme.Cyan;
                float w = Ui.WidthOf(t) + 16f;
                t.rectTransform.Place(free - w, (item.Height - 40f) / 2f, w, 40f);
                Ui.OnClick(t.rectTransform, act);
                free -= w + 8f;
            }
            if (acts > 0) free -= 16f;

            SetColumn(row.Right, item.IsHeading, item.Right,
                item.IsHeading ? CareerTheme.Muted : bright ? CareerTheme.OnSelected : item.RightColor ?? CareerTheme.Muted);
            if (!string.IsNullOrEmpty(item.Right))
            {
                float w = Mathf.Min(Ui.WidthOf(row.Right) + 4f, width * 0.5f);
                float y = item.IsHeading ? item.Height - 38f : (item.Height - 40f) / 2f;
                row.Right.rectTransform.Place(free - w, y, w, item.IsHeading ? 30f : 40f);
                if (item.RightClicked != null) Ui.OnClick(row.Right.rectTransform, item.RightClicked);
                else if (row.Right.TryGetComponent<CareerClick>(out var rc)) { rc.Clicked = null; row.Right.raycastTarget = false; }
                // On a tall row the little chart goes under the number, so the words beside them keep their room.
                if (SparkUnder(item))
                {
                    w = Mathf.Max(w, SparkWidth);
                    row.Right.rectTransform.Place(free - w, 10f, w, 40f);
                }

                // Badges line up down the list, whatever the width of the number beside them.
                if (item.Meter.HasValue)
                {
                    w = Mathf.Max(w, MeterWidth);
                    row.Right.rectTransform.Place(free - w, 12f, w, 40f);
                }

                free -= Mathf.Max(w, item.Tag == null ? 0f : 74f) + 20f;
            }

            // Up or down, right before the number it's about.
            bool arrow = !item.IsHeading && (item.Trend != 0 || item.RightIcon != null) && !string.IsNullOrEmpty(item.Right) && !item.Meter.HasValue;
            row.Arrow.gameObject.SetActive(arrow);
            if (arrow)
            {
                var glyph = item.RightIcon ?? (item.Trend > 0 ? Glyph.Up : Glyph.Down);
                CareerIcons.Set(row.Arrow, glyph, bright ? CareerTheme.Bright : item.RightIcon != null ? CareerIcons.ColorOf(glyph) : item.RightColor ?? CareerIcons.ColorOf(glyph));
                float right = row.Right.rectTransform.anchoredPosition.x + row.Right.rectTransform.sizeDelta.x - Ui.WidthOf(row.Right);
                // An arrow is drawn big, as its shape is small; another icon at the size of the words.
                float size = item.RightIcon != null ? 30f : 48f, room = item.RightIcon != null ? 38f : 40f;
                float top = SparkUnder(item) ? 6f + (48f - size) / 2f : (item.Height - size) / 2f;
                row.Arrow.rectTransform.Place(right - room, top, size, size);
                free = Mathf.Min(free, right - room - 20f);
            }

            bool spark = !item.IsHeading && item.Spark != null && item.Spark.Count > 1;
            row.Spark.gameObject.SetActive(spark);
            if (spark)
            {
                if (SparkUnder(item))
                {
                    float edge = row.Right.rectTransform.anchoredPosition.x + row.Right.rectTransform.sizeDelta.x;
                    row.Spark.Place(edge - SparkWidth, 54f, SparkWidth, SparkLow);
                    DrawSpark(row, item, bright, SparkLow);
                }
                else
                {
                    row.Spark.Place(free - SparkWidth, (item.Height - SparkHeight) / 2f, SparkWidth, SparkHeight);
                    DrawSpark(row, item, bright, SparkHeight);
                    free -= SparkWidth + 24f;
                }
            }

            // The bar sits against the same right edge as the words over it.
            bool metered = item.Meter.HasValue && !item.IsHeading;
            bool stepped = metered && item.MeterSteps > 0;
            row.Track.gameObject.SetActive(metered && !stepped);
            row.Fill.gameObject.SetActive(metered && !stepped);
            for (int i = 0; i < row.Steps.Count; i++) row.Steps[i].gameObject.SetActive(stepped);
            if (stepped)
            {
                float edge = row.Right.rectTransform.anchoredPosition.x + row.Right.rectTransform.sizeDelta.x;
                const float gap = 6f;
                float w = (MeterWidth - 4f * gap) / 5f;
                for (int i = 0; i < 5; i++)
                {
                    row.Steps[i].rectTransform.Place(edge - MeterWidth + i * (w + gap), 62f, w, 12f);
                    row.Steps[i].color = i < item.MeterSteps ? (bright ? CareerTheme.Bright : item.MeterColor) : bright ? new Color(1f, 1f, 1f, 0.25f) : CareerTheme.PanelEdge;
                }
            }
            else if (metered)
            {
                float edge = row.Right.rectTransform.anchoredPosition.x + row.Right.rectTransform.sizeDelta.x;
                row.Track.rectTransform.Place(edge - MeterWidth, 62f, MeterWidth, 12f);
                row.Fill.rectTransform.Place(edge - MeterWidth, 62f, Mathf.Max(12f, Mathf.Clamp01(item.Meter.Value) * MeterWidth), 12f);
                row.Fill.color = item.MeterColor;
            }

            int badges = item.IsHeading || item.Badges == null ? 0 : item.Badges.Count;
            while (row.Badges.Count < badges)
            {
                var back = Ui.Box(row.Root, "Badge", Color.white, 18f);
                var glyph = Ui.Rect(back.transform, "Icon").gameObject.AddComponent<Image>();
                glyph.raycastTarget = false;
                glyph.preserveAspect = true;
                glyph.rectTransform.Fill(7f, 7f, 7f, 7f);
                row.Badges.Add((back, glyph));
            }

            for (int b = 0; b < row.Badges.Count; b++)
            {
                var (back, glyph) = row.Badges[b];
                back.gameObject.SetActive(b < badges);
                if (b >= badges) continue;
                var color = bright ? CareerTheme.Bright : CareerIcons.ColorOf(item.Badges[b]) ?? CareerTheme.Text;
                var patch = color;
                patch.a = bright ? 0.22f : 0.16f;
                back.color = patch;
                CareerIcons.Set(glyph, item.Badges[b], color);
                back.rectTransform.Place(free - 36f, (item.Height - 36f) / 2f, 36f, 36f);
                free -= 44f;
            }

            if (badges > 0) free -= 6f;

            bool tagged = !string.IsNullOrEmpty(item.Tag);
            row.TagBox.gameObject.SetActive(tagged);
            if (tagged)
            {
                row.Tag.text = item.Tag;
                var color = bright ? CareerTheme.Bright : item.TagColor ?? CareerTheme.Muted;
                row.Tag.color = color;
                row.TagBox.color = color;
                float w = Ui.WidthOf(row.Tag) + 22f;
                row.TagBox.rectTransform.Place(free - w, (item.Height - 28f) / 2f, w, 28f);
                free -= w + 20f;
            }

            int chips = item.IsHeading || item.Chips == null ? 0 : item.Chips.Count;
            while (row.Chips.Count < chips)
            {
                var box = Ui.Outline(row.Root, "Chip", CareerTheme.Muted, 6f);
                var label = Ui.Text(box.transform, "Text", "", ChipStyle, CareerTheme.Muted, TextAlignmentOptions.Center);
                label.rectTransform.Fill();
                row.Chips.Add((box, label));
            }

            for (int c = 0; c < row.Chips.Count; c++)
            {
                var (box, label) = row.Chips[c];
                box.gameObject.SetActive(c < chips);
                if (c >= chips) continue;
                var (text, chipColor) = item.Chips[c];
                label.text = text;
                var color = bright ? CareerTheme.Bright : chipColor;
                label.color = color;
                box.color = color;
                float w = Ui.WidthOf(label) + 22f;
                box.rectTransform.Place(free - w, (item.Height - 28f) / 2f, w, 28f);
                free -= w + 12f;
            }


            bool hasSub = !item.IsHeading && !string.IsNullOrEmpty(item.Sub);
            SetColumn(row.Middle, item.IsHeading, item.Middle,
                item.IsHeading ? CareerTheme.Muted : bright ? CareerTheme.OnSelected : CareerTheme.Muted);
            float titleEnd = free;
            if (!string.IsNullOrEmpty(item.Middle))
            {
                float x = width * MiddleAt;
                row.Middle.rectTransform.Place(x, item.IsHeading ? item.Height - 38f : (item.Height - 40f) / 2f, Mathf.Max(10f, free - x), item.IsHeading ? 30f : 40f);
                titleEnd = x - 14f;
            }

            float left = Inset + item.Indent;
            var art = item.IsHeading || item.Art == null ? null : item.Art();
            row.Art.gameObject.SetActive(art != null);
            if (art != null)
            {
                float size = item.Height - 16f, artWidth = item.ArtWide ? Mathf.Round(size * 1.55f) : size;
                row.Art.texture = art;
                float box = artWidth / size, picture = art.height > 0 ? (float) art.width / art.height : 1f;
                row.Art.uvRect = box > picture ? new Rect(0f, (1f - picture / box) / 2f, 1f, picture / box) : new Rect((1f - box / picture) / 2f, 0f, box / picture, 1f);
                row.Art.rectTransform.Place(item.Indent + 8f + (item.Indent > 0f ? 0f : 4f), 8f, artWidth, size);
                left = item.Indent + 12f + artWidth + 20f;
            }

            bool icon = item.Icon != null && art == null;
            row.Icon.gameObject.SetActive(icon);
            if (icon)
            {
                float size = item.IsHeading ? 28f : 38f;
                var color = item.IsHeading ? item.IconColor ?? CareerIcons.ColorOf(item.Icon.Value) ?? CareerTheme.Pink
                    : bright ? CareerTheme.Bright : item.IconColor ?? CareerIcons.ColorOf(item.Icon.Value);
                CareerIcons.Set(row.Icon, item.Icon.Value, color);
                float top = item.IsHeading ? item.Height - 38f : hasSub ? 14f : (item.Height - size) / 2f;
                row.Icon.rectTransform.Place(left, top, size, size);
                left += size + (item.IsHeading ? 12f : 16f);
            }

            var style = item.IsHeading ? CareerTheme.EyebrowStyle : CareerTheme.RowTitle;
            SetStyle(row.Title, style);
            row.Title.text = item.Title ?? "";
            row.Title.color = item.IsHeading ? CareerTheme.Pink : bright ? CareerTheme.Bright : item.TitleColor ?? CareerTheme.Text;
            float titleTop = item.IsHeading ? item.Height - 38f : hasSub ? 12f : (item.Height - 38f) / 2f;
            row.Title.rectTransform.Place(left, titleTop, Mathf.Max(10f, titleEnd - left), 40f);
            row.Sub.gameObject.SetActive(hasSub);
            if (hasSub)
            {
                row.Sub.text = item.Sub;
                row.Sub.color = bright ? CareerTheme.OnSelected : CareerTheme.Muted;
                row.Sub.rectTransform.Place(left, 50f, Mathf.Max(10f, titleEnd - left), 34f);
            }
        }

        /// <summary>The last few weeks as bars, the latest in the bright colour; heights are against the row's own best week.</summary>
        private static bool SparkUnder(ListItem item) =>
            !item.IsHeading && !item.Meter.HasValue && !string.IsNullOrEmpty(item.Sub) && !string.IsNullOrEmpty(item.Right) && item.Spark != null && item.Spark.Count > 1;

        private static void DrawSpark(RowView row, ListItem item, bool bright, float sparkHeight)
        {
            var values = item.Spark;
            int count = Mathf.Min(values.Count, SparkBars), from = values.Count - count;
            float most = 1f;
            for (int i = from; i < values.Count; i++) most = Mathf.Max(most, values[i]);
            float gap = 4f, width = (SparkWidth - gap * (SparkBars - 1)) / SparkBars;
            var color = bright ? CareerTheme.OnSelected : item.SparkColor ?? CareerTheme.Muted;
            for (int i = 0; i < row.Bars.Count; i++)
            {
                var bar = row.Bars[i];
                int at = i - (SparkBars - count);
                bar.gameObject.SetActive(at >= 0);
                if (at < 0) continue;
                float height = Mathf.Max(3f, sparkHeight * values[from + at] / most);
                bar.rectTransform.Place(i * (width + gap), sparkHeight - height, width, height);
                bool last = at == count - 1;
                bar.color = last ? (bright ? CareerTheme.Bright : CareerTheme.Now) : new Color(color.r, color.g, color.b, 0.55f);
            }
        }

        private static void SetColumn(TMP_Text text, bool heading, string value, Color color)
        {
            bool shown = !string.IsNullOrEmpty(value);
            text.gameObject.SetActive(shown);
            if (!shown) return;
            SetStyle(text, heading ? CareerTheme.EyebrowStyle : CareerTheme.RowSub);
            text.text = value;
            text.color = color;
        }

        private static void SetStyle(TMP_Text text, TextStyle style)
        {
            text.font = CareerTheme.Font(style.Font);
            text.fontSize = style.Size;
            text.characterSpacing = style.Spacing;
            text.fontStyle = style.Upper ? FontStyles.UpperCase : FontStyles.Normal;
        }
    }

    /// <summary>Mouse wheel on a career list.</summary>
    public sealed class CareerScroll : MonoBehaviour, IScrollHandler
    {
        public Action<float> Scrolled;

        public void OnScroll(PointerEventData eventData) => Scrolled?.Invoke(Mathf.Sign(eventData.scrollDelta.y));
    }
}
