using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>A text size and weight.</summary>
    public readonly struct TextStyle
    {
        public readonly string Font;
        public readonly float Size;
        public readonly float Spacing;
        public readonly bool Upper;

        public TextStyle(string font, float size, float spacing = 0f, bool upper = false)
        {
            Font = font;
            Size = size;
            Spacing = spacing;
            Upper = upper;
        }
    }

    /// <summary>
    /// Every colour, font and layout number of the career screens, for a 1920 x 1080 canvas (it scales with the
    /// screen's width). Secondary text is kept large and light so it can be read from a sofa.
    /// </summary>
    public static class CareerTheme
    {
        // ---- Layout ----
        public const float Width = 1920f;
        public const float Margin = 54f;
        public const float Gap = 24f;
        /// <summary>Room kept free at the bottom for YARG's help bar.</summary>
        public const float HelpBarHeight = 92f;
        public const float TitleHeaderHeight = 114f;
        public const float BandHeaderHeight = 186f;
        public const float HeaderLine = 5f;
        public const float TabBarTop = 96f;
        public const float BodyTop = 28f;
        public const float ListWidth = 960f;
        /// <summary>The detail panel fills what's right of the list.</summary>
        public const float DetailX = ListWidth + Gap;
        public const float DetailWidth = Width - 2 * Margin - DetailX;
        public const float PanelRadius = 14f;
        public const float PanelPadding = 42f;
        public const float DetailTextWidth = DetailWidth - 2 * PanelPadding;

        public const float RowTall = 92f;
        public const float RowShort = 66f;
        public const float RowHeader = 62f;
        public const float RowGap = 5f;

        // ---- Colours ----
        public static readonly Color Background = Hex(0x020408);
        public static readonly Color HeaderTop = Hex(0x030509);
        public static readonly Color HeaderBar = Hex(0x080C14);
        public static readonly Color Line = Hex(0x1070B8);
        public static readonly Color Panel = Hex(0x030812);
        public static readonly Color PanelEdge = Hex(0x1B3350);
        public static readonly Color Row = Hex(0x0C121E);
        public static readonly Color Selected = Hex(0x006CB0);
        public static readonly Color SelectedEdge = Hex(0x00D0FF);
        public static readonly Color TabSelected = Hex(0x0F1C2E);

        public static readonly Color Bright = Color.white;
        public static readonly Color Title = Hex(0xCFE3FF);
        public static readonly Color Pink = Hex(0xFFD6DC);
        public static readonly Color Eyebrow = Hex(0xC08C98);
        public static readonly Color Text = Hex(0xC6D2F0);
        public static readonly Color Muted = Hex(0x9DB0DA);
        public static readonly Color OnSelected = Hex(0xB4F1FF);
        public static readonly Color Cyan = Hex(0x2ED9FF);
        public static readonly Color Green = Hex(0x1CE588);
        public static readonly Color Amber = Hex(0xFFC02E);
        public static readonly Color Red = Hex(0xFF6B6B);

        // ---- Text ----
        private const string MediumFont = "Barlow-Medium", SemiBold = "Barlow-SemiBold", Bold = "Barlow-Bold",
            Italic = "Barlow-SemiBoldItalic";

        public static readonly TextStyle EyebrowStyle = new TextStyle(SemiBold, 21f, 12f, true);
        public static readonly TextStyle ScreenTitle = new TextStyle(Bold, 46f);
        public static readonly TextStyle PanelTitle = new TextStyle(Bold, 52f);
        public static readonly TextStyle Heading = new TextStyle(SemiBold, 31f);
        public static readonly TextStyle RowTitle = new TextStyle(SemiBold, 31f);
        public static readonly TextStyle RowSub = new TextStyle(MediumFont, 24f);
        public static readonly TextStyle Body = new TextStyle(MediumFont, 27f);
        public static readonly TextStyle Quote = new TextStyle(Italic, 30f);
        public static readonly TextStyle Small = new TextStyle(MediumFont, 24f);
        public static readonly TextStyle Tag = new TextStyle(Bold, 20f, 6f, true);
        public static readonly TextStyle Tab = new TextStyle(SemiBold, 28f);
        public static readonly TextStyle HeaderFact = new TextStyle(SemiBold, 31f);
        public static readonly TextStyle Day = new TextStyle(Bold, 18f, 2f, true);

        private static readonly Dictionary<string, TMP_FontAsset> _fonts = new Dictionary<string, TMP_FontAsset>();

        /// <summary>One of YARG's Barlow fonts, by asset name. They're loaded by the menus; the default font is the fallback.</summary>
        public static TMP_FontAsset Font(string name)
        {
            if (_fonts.TryGetValue(name, out var font) && font != null) return font;
            var loaded = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
            font = loaded.FirstOrDefault(f => f.name == name)
                ?? loaded.FirstOrDefault(f => f.name == MediumFont)
                ?? loaded.FirstOrDefault(f => f.name == "Barlow")
                ?? TMP_Settings.defaultFontAsset;
            _fonts[name] = font;
            return font;
        }

        private static Color Hex(int rgb) =>
            new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);
    }
}
