using UnityEngine;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>A page taller than the screen, moved with strum, the D-pad or the mouse wheel.</summary>
    public sealed class CareerPage
    {
        public const float Step = 150f;
        /// <summary>The width its contents have, less the scroll bar.</summary>
        public const float Width = CareerTheme.Width - 2f * CareerTheme.Margin - 20f;

        private readonly RectTransform _view, _bar;
        private float _height;

        public RectTransform Content { get; }
        /// <summary>How far down it is. Kept by the screen, so drawing it again stays in the same place.</summary>
        public float At { get; private set; }

        public CareerPage(RectTransform body, float at)
        {
            At = at;
            _view = Ui.Rect(body, "View").Fill();
            _view.gameObject.AddComponent<RectMask2D>();
            _view.gameObject.AddComponent<Image>().color = Color.clear;
            _view.gameObject.AddComponent<CareerScroll>().Scrolled = lines => Scroll(-lines * Step);
            Content = Ui.Rect(_view, "Content");
            _bar = Ui.Box(_view, "ScrollBar", CareerTheme.PanelEdge, 3f).rectTransform;
        }

        /// <summary>Everything is drawn, down to this height.</summary>
        public void Finish(float height)
        {
            _height = height + 10f;
            Content.Place(0f, 0f, Width, _height);
            Scroll(0f);
        }

        /// <summary>The view's height is only final once the canvas has been laid out.</summary>
        public void Tick()
        {
            if (_view != null) Scroll(0f);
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
