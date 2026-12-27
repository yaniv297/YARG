using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BandCareer.Game.UI
{
    /// <summary>Builds the plain pieces the career screens are made of: boxes, outlines and text.</summary>
    public static class Ui
    {
        private static readonly Dictionary<(int, int), Sprite> _sprites = new Dictionary<(int, int), Sprite>();

        public static RectTransform Rect(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer };
            var rect = (RectTransform) go.transform;
            rect.SetParent(parent, false);
            return rect;
        }

        /// <summary>Fixed place and size, measured from the parent's top left corner.</summary>
        public static RectTransform Place(this RectTransform r, float x, float y, float width, float height)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.anchoredPosition = new Vector2(x, -y);
            r.sizeDelta = new Vector2(width, height);
            return r;
        }

        /// <summary>Fixed height across the parent's width, measured from the top.</summary>
        public static RectTransform Across(this RectTransform r, float left, float right, float y, float height)
        {
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.offsetMin = new Vector2(left, -y - height);
            r.offsetMax = new Vector2(-right, -y);
            return r;
        }

        /// <summary>Fills the parent, less these margins.</summary>
        public static RectTransform Fill(this RectTransform r, float left = 0f, float top = 0f, float right = 0f, float bottom = 0f)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.pivot = new Vector2(0f, 1f);
            r.offsetMin = new Vector2(left, bottom);
            r.offsetMax = new Vector2(-right, -top);
            return r;
        }

        /// <summary>Fixed left edge and width, the parent's full height less these margins.</summary>
        public static RectTransform Column(this RectTransform r, float x, float width, float top = 0f, float bottom = 0f)
        {
            r.anchorMin = new Vector2(0f, 0f);
            r.anchorMax = new Vector2(0f, 1f);
            r.pivot = new Vector2(0f, 1f);
            r.offsetMin = new Vector2(x, bottom);
            r.offsetMax = new Vector2(x + width, -top);
            return r;
        }

        public static Image Box(Transform parent, string name, Color color, float radius = 0f)
        {
            var image = Rect(parent, name).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            if (radius > 0f)
            {
                image.sprite = Rounded(Mathf.RoundToInt(radius), 0);
                image.type = Image.Type.Sliced;
            }

            return image;
        }

        public static Image Outline(Transform parent, string name, Color color, float radius, int width = 2)
        {
            var image = Rect(parent, name).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            image.sprite = Rounded(Mathf.RoundToInt(radius), width);
            image.type = Image.Type.Sliced;
            image.fillCenter = true;
            return image;
        }

        /// <summary>
        /// A short word in a pill, the same on every screen: outlined, or filled for the one that matters most. Returns the room it
        /// took with the gap after it; 0, and nothing drawn, when it would run past <paramref name="limit"/>.
        /// </summary>
        public static float Chip(RectTransform parent, string text, Color color, float x, float y, bool filled = false, float limit = float.MaxValue)
        {
            var label = Text(parent, "Chip", text, new TextStyle("Barlow-Bold", 17f, 3f, true), filled ? CareerTheme.Background : color, TextAlignmentOptions.Center);
            float w = WidthOf(label) + 22f;
            if (x + w > limit)
            {
                UnityEngine.Object.Destroy(label.gameObject);
                return 0f;
            }

            if (filled) Box(parent, "ChipBox", color, 6f).rectTransform.Place(x, y, w, 28f);
            else Outline(parent, "ChipBox", color, 6f).rectTransform.Place(x, y, w, 28f);
            label.transform.SetAsLastSibling();
            label.rectTransform.Place(x, y + 1f, w, 28f);
            return w + 10f;
        }

        /// <summary>A stamp set slightly askew ("Sold out"), its right edge at <paramref name="right"/>.</summary>
        public static RectTransform Stamp(RectTransform parent, string text, Color color, float right, float y, float size = 50f)
        {
            var badge = Outline(parent, "Stamp", color, size * 0.2f, size >= 40f ? 4 : 3).rectTransform;
            var label = Text(badge, "Text", text, new TextStyle("Barlow-Bold", size, size * 0.08f, true), color, TextAlignmentOptions.Center);
            float w = WidthOf(label) + size * 1.1f, h = size * 1.76f;
            badge.Place(right - w, y, w, h);
            badge.localRotation = Quaternion.Euler(0f, 0f, 6f);
            label.rectTransform.Fill();
            return badge;
        }

        /// <summary>A rounded dark panel with a thin edge.</summary>
        public static RectTransform Panel(Transform parent, string name)
        {
            var box = Box(parent, name, CareerTheme.Panel, CareerTheme.PanelRadius);
            Outline(box.transform, "Edge", CareerTheme.PanelEdge, CareerTheme.PanelRadius).rectTransform.Fill();
            return box.rectTransform;
        }

        /// <summary>The panel beside a list. Returns an empty area inside it that can be cleared and filled again.</summary>
        public static RectTransform DetailPanel(Transform body)
        {
            var panel = Panel(body, "Detail").Fill(CareerTheme.DetailX);
            return Rect(panel, "Content").Fill();
        }

        /// <summary>The "this is selected" look: blue with a bright top edge, used for rows, cards and the main card.</summary>
        public static RectTransform Highlight(Transform parent, string name, float radius)
        {
            var edge = Box(parent, name, CareerTheme.SelectedEdge, radius);
            Box(edge.transform, "Fill", CareerTheme.Selected, radius).rectTransform.Fill(0f, 5f);
            return edge.rectTransform;
        }

        public static TextMeshProUGUI Text(Transform parent, string name, string text, TextStyle style, Color color,
            TextAlignmentOptions align = TextAlignmentOptions.TopLeft, bool wrap = false)
        {
            var tmp = Rect(parent, name).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.font = CareerTheme.Font(style.Font);
            tmp.fontSize = style.Size;
            tmp.characterSpacing = style.Spacing;
            tmp.fontStyle = style.Upper ? FontStyles.UpperCase : FontStyles.Normal;
            tmp.color = color;
            tmp.alignment = align;
            tmp.raycastTarget = false;
            tmp.richText = false; // names come from players and song files
            tmp.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            tmp.overflowMode = TextOverflowModes.Ellipsis;
            tmp.text = text ?? "";
            return tmp;
        }

        public static float WidthOf(TMP_Text text) => text.GetPreferredValues(text.text, 10000f, 1000f).x;

        public static float HeightOf(TMP_Text text, float width) => text.GetPreferredValues(text.text, width, 10000f).y;

        /// <summary>Lets the mouse click something. Adds an invisible hit area when there's no image.</summary>
        public static void OnClick(RectTransform rect, Action action)
        {
            var graphic = rect.GetComponent<Graphic>();
            if (graphic == null)
            {
                var image = rect.gameObject.AddComponent<Image>();
                image.color = Color.clear;
                graphic = image;
            }

            graphic.raycastTarget = true;
            var click = rect.GetComponent<CareerClick>();
            if (click == null) click = rect.gameObject.AddComponent<CareerClick>();
            click.Clicked = action;
        }

        /// <summary>
        /// A text box that's always on show, for narrowing a list as you type. While it has the keyboard the menu's buttons
        /// are held back (YARG does that for any focused text box); Enter, Escape or a click elsewhere hands them back.
        /// </summary>
        public static TMP_InputField SearchBox(RectTransform area, string placeholder, string text, Action<string> changed)
        {
            var back = Box(area, "Back", CareerTheme.Row, 8f);
            back.rectTransform.Fill();
            back.raycastTarget = true;
            Outline(area, "Edge", CareerTheme.PanelEdge, 8f).rectTransform.Fill();

            // Off while it's put together: the field reads its parts as soon as it's enabled.
            var root = Rect(area, "Field");
            root.gameObject.SetActive(false);
            root.Fill();
            var view = Rect(root, "View");
            view.Fill(24f, 8f, 24f, 8f);
            view.gameObject.AddComponent<RectMask2D>();
            var hint = Text(view, "Placeholder", placeholder, CareerTheme.RowSub, CareerTheme.Muted, TextAlignmentOptions.Left);
            hint.rectTransform.Fill();
            var typed = Text(view, "Text", "", CareerTheme.RowTitle, CareerTheme.Text, TextAlignmentOptions.Left);
            typed.rectTransform.Fill();
            typed.overflowMode = TextOverflowModes.Overflow;

            var field = root.gameObject.AddComponent<TMP_InputField>();
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            field.targetGraphic = hit;
            field.transition = Selectable.Transition.None;
            field.textViewport = view;
            field.textComponent = typed;
            field.placeholder = hint;
            field.richText = false;
            field.customCaretColor = true;
            field.caretColor = CareerTheme.Text;
            field.caretWidth = 2;
            field.restoreOriginalTextOnEscape = false;
            field.onFocusSelectAll = false;
            field.SetTextWithoutNotify(text ?? "");
            field.onValueChanged.AddListener(value => changed(value));
            field.onSubmit.AddListener(_ => EventSystem.current?.SetSelectedGameObject(null));
            root.gameObject.SetActive(true);
            return field;
        }

        public static void Clear(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i).gameObject;
                child.SetActive(false);
                UnityEngine.Object.Destroy(child);
            }
        }

        /// <summary>A white rounded square that stretches (9-slice), drawn at twice the size so it stays sharp. Width 0 = filled.</summary>
        private static Sprite Rounded(int radius, int width)
        {
            if (_sprites.TryGetValue((radius, width), out var cached) && cached != null) return cached;

            const int scale = 2;
            int r = radius * scale, size = r * 2 + 4;
            float line = width * scale;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float dx = Mathf.Max(r - px, px - (size - r), 0f), dy = Mathf.Max(r - py, py - (size - r), 0f);
                    // Distance inside the edge: from the corner's circle, or from the nearest straight side.
                    float inside = dx > 0f && dy > 0f
                        ? r - Mathf.Sqrt(dx * dx + dy * dy)
                        : Mathf.Min(Mathf.Min(px, size - px), Mathf.Min(py, size - py));
                    float alpha = Mathf.Clamp01(inside + 0.5f);
                    if (width > 0) alpha *= Mathf.Clamp01(line - inside + 0.5f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte) Mathf.RoundToInt(alpha * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "CareerRounded" + radius + "_" + width, wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f * scale, 0,
                SpriteMeshType.FullRect, new Vector4(r + 1, r + 1, r + 1, r + 1));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            _sprites[(radius, width)] = sprite;
            return sprite;
        }
    }

    /// <summary>A mouse click on a career screen element.</summary>
    public sealed class CareerClick : MonoBehaviour, IPointerClickHandler
    {
        public Action Clicked;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left) Clicked?.Invoke();
        }
    }
}
