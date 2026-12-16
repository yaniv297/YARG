using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>
    /// A page taller than the screen, moved with strum, the D-pad or the mouse wheel. Lines on it that lead somewhere are
    /// links: strumming goes from one to the next, and the page follows.
    /// </summary>
    public sealed class CareerPage
    {
        public const float Step = 150f;
        /// <summary>The width its contents have, less the scroll bar.</summary>
        public const float Width = CareerTheme.Width - 2f * CareerTheme.Margin - 20f;

        private const float LinkMargin = 120f;

        private sealed class Link
        {
            public Rect Place;
            public string Label;
            public Action Open;
        }

        private readonly RectTransform _view, _bar, _mark;
        private readonly List<Link> _links = new List<Link>();
        /// <summary>The words on the link the player is on, with the colours they had.</summary>
        private readonly List<(TMP_Text text, Color color)> _lit = new List<(TMP_Text, Color)>();
        private float _height;
        private int _link;

        public RectTransform Content { get; }
        /// <summary>How far down it is.</summary>
        public float At { get; private set; }

        /// <param name="before">The same page as it was last drawn, or null. Drawing it again stays in the same place.</param>
        public CareerPage(RectTransform body, CareerPage before)
        {
            At = before?.At ?? 0f;
            _link = before?._link ?? -1;
            _view = Ui.Rect(body, "View").Fill();
            _view.gameObject.AddComponent<RectMask2D>();
            _view.gameObject.AddComponent<Image>().color = Color.clear;
            _view.gameObject.AddComponent<CareerScroll>().Scrolled = lines => Scroll(-lines * Step);
            Content = Ui.Rect(_view, "Content");
            _mark = Ui.Highlight(Content, "Link", 6f);
            _bar = Ui.Box(_view, "ScrollBar", CareerTheme.PanelEdge, 3f).rectTransform;
        }

        /// <summary>Everything is drawn, down to this height.</summary>
        public void Finish(float height)
        {
            _height = height + 10f;
            Content.Place(0f, 0f, Width, _height);
            if (_link >= _links.Count) _link = -1;
            ShowLink();
            Scroll(0f);
        }

        /// <summary>The view's height is only final once the canvas has been laid out.</summary>
        public void Tick()
        {
            if (_view != null) Scroll(0f);
        }

        // ---- Links ----

        /// <summary>Makes a part of the page lead somewhere. They're gone through in the order they're added.</summary>
        public void AddLink(float x, float y, float width, float height, string label, Action open)
        {
            int index = _links.Count;
            var link = new Link { Place = new Rect(x, y, width, height), Label = label, Open = open };
            _links.Add(link);
            var hit = Ui.Rect(Content, "Hit").Place(x, y, width, height);
            Ui.OnClick(hit, () =>
            {
                _link = index;
                ShowLink();
                open();
            });
        }

        /// <summary>The label of the link the player is on, or null on none.</summary>
        public string LinkLabel => _link >= 0 && _link < _links.Count ? _links[_link].Label : null;

        public void OpenLink()
        {
            if (LinkLabel != null) _links[_link].Open();
        }

        public void Move(int step)
        {
            int next = _link + step;
            float height = _view.rect.height;
            if (next < 0 || next >= _links.Count)
            {
                // Above the first link is the top of the page; below the last one is the rest of it.
                if (next < 0) _link = -1;
                ShowLink();
                Scroll(step * Step);
                return;
            }

            // A long stretch without links is scrolled through, not jumped over.
            var place = _links[next].Place;
            if (step > 0 && place.yMax > At + height + Step || step < 0 && place.yMin < At - Step && _links[_link].Place.x == place.x)
            {
                Scroll(step * Step);
                return;
            }

            _link = next;
            ShowLink();
            if (place.yMin - LinkMargin < At) Scroll(place.yMin - LinkMargin - At);
            else if (place.yMax + LinkMargin > At + height) Scroll(place.yMax + LinkMargin - At - height);
        }

        private void ShowLink()
        {
            foreach (var (text, color) in _lit) text.color = color;
            _lit.Clear();
            bool shown = LinkLabel != null;
            _mark.gameObject.SetActive(shown);
            if (!shown) return;
            var place = _links[_link].Place;
            _mark.Place(place.x - 8f, place.y - 4f, place.width + 16f, place.height + 8f);
            foreach (Transform child in Content)
            {
                var at = ((RectTransform) child).anchoredPosition;
                if (!child.TryGetComponent<TMP_Text>(out var text) || at.x < place.x - 1f || at.x > place.xMax || -at.y < place.y - 1f || -at.y > place.yMax - 1f) continue;
                _lit.Add((text, text.color));
                text.color = text.color == CareerTheme.Muted ? CareerTheme.OnSelected : CareerTheme.Bright;
            }
        }

        public void Scroll(float amount)
        {
            float height = _view.rect.height, most = Mathf.Max(0f, _height - height);
            if (height > 0f) At = Mathf.Clamp(At + amount, 0f, most);
            Content.anchoredPosition = new Vector2(0f, At);
            bool scrolls = most > 1f && height > 0f;
            _bar.gameObject.SetActive(scrolls);
            if (!scrolls) return;
            float size = Mathf.Max(40f, height * height / _height);
            _bar.Place(_view.rect.width - 8f, (height - size) * At / most, 6f, size);
        }
    }
}
