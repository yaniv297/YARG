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

    /// <summary>The wash behind a screen: its top, its bottom, and the two soft lights in it.</summary>
    public sealed class CareerMood
    {
        public readonly Color Top, Bottom, Glow, Second;

        public CareerMood(Color top, Color bottom, Color glow, Color second)
        {
            Top = top;
            Bottom = bottom;
            Glow = glow;
            Second = second;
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
        // One set of colours for the whole career. Only the wash behind it shifts a little on stage and in the studio.
        public static readonly CareerMood Everyday = new CareerMood(Hex(0x1D4E7E), Hex(0x0F2A4E), Hex(0x5DB4E6), Hex(0x2C78B8));
        public static readonly CareerMood Stage = new CareerMood(Hex(0x17426F), Hex(0x0B2142), Hex(0x62CBE0), Hex(0x2F7FC4));
        public static readonly CareerMood InStudio = new CareerMood(Hex(0x1F5676), Hex(0x102E4C), Hex(0x63BFD4), Hex(0x2C78B8));

        /// <summary>A solid colour that goes with the wash, for what has to hide something.</summary>
        public static readonly Color Background = Hex(0x0F2A4E);
        public static readonly Color Line = Hex(0x3FA9E4);
        public static readonly Color Selected = Hex(0x0F78BF);
        public static readonly Color SelectedEdge = Hex(0x74E1FF);
        public static readonly Color OnSelected = Hex(0xDDF3FF);
        public static readonly Color Eyebrow = Hex(0xA9D6F3);
        /// <summary>The one to look at: today, this week, the open section.</summary>
        public static readonly Color Now = SelectedEdge;

        // Panels and rows are see-through, so the wash shows in them.
        public static readonly Color HeaderTop = Color.clear;
        public static readonly Color HeaderBar = new Color(0f, 0f, 0f, 0.20f);
        public static readonly Color Panel = new Color(0.02f, 0.06f, 0.14f, 0.46f);
        public static readonly Color PanelEdge = new Color(0.6f, 0.85f, 1f, 0.11f);
        public static readonly Color Row = new Color(0.6f, 0.85f, 1f, 0.045f);
        public static readonly Color TabSelected = new Color(0.6f, 0.85f, 1f, 0.15f);

        public static readonly Color Bright = Color.white;
        public static readonly Color Title = Hex(0xF2F9FF);
        public static readonly Color Pink = Hex(0xFFD6DC);
        public static readonly Color Text = Hex(0xE0ECF9);
        public static readonly Color Muted = Hex(0xB7CFE6);
        public static readonly Color Cyan = Hex(0x6FE3FF);
        public static readonly Color Green = Hex(0x1CE588);
        public static readonly Color Amber = Hex(0xFFC02E);
        public static readonly Color Red = Hex(0xFF6B6B);

        // What a thing is, the same on every screen: green is up and red down, amber wants you, cyan is where you are,
        // gold is a milestone. The rest say which part of the career it's about, and go with its icon (CareerIcons).
        public static readonly Color Gold = Hex(0xFFD65A);
        public static readonly Color LiveColor = Hex(0xFF8C46);
        public static readonly Color FansColor = Hex(0xFF96BE);
        public static readonly Color RecordsColor = Hex(0xFFC8D7);
        public static readonly Color RadioColor = Hex(0x5AA8FF);
        public static readonly Color PlaylistColor = Hex(0x2EE6C8);
        public static readonly Color PressColor = Hex(0xC8A6FF);
        public static readonly Color MoneyColor = Hex(0x96E678);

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
