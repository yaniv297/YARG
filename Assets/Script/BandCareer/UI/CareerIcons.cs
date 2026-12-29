using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.UI;
using YARG.Core.Logging;

namespace BandCareer.Game.UI
{
    /// <summary>What an icon stands for. Each kind keeps one picture and, where it has one, one colour, on every screen.</summary>
    public enum Glyph
    {
        Gig,
        Song,
        Record,
        Album,
        Fans,
        NewFans,
        Person,
        Money,
        Radio,
        Playlist,
        Press,
        WordOfMouth,
        Tour,
        Festival,
        Studio,
        Video,
        Message,
        Milestone,
        Star,
        Date,
        Time,
        Place,
        Ticket,
        Promotion,
        Up,
        Down,
        Arena,
        Deal,
        Done,
        Warning,
        Heart,
        Route,
        Map,
        World,
        Again,
        New,
        Award,
        Sound,
        Keys,
        Bar,
        Party,
    }

    /// <summary>
    /// The career screens' icons: white shapes from StreamingAssets/BandCareer/icons.json (Material Symbols Rounded,
    /// Apache 2.0), tinted with <see cref="Image.color"/>. Barlow has no symbols in it, so they're pictures, not letters.
    /// </summary>
    public static class CareerIcons
    {
        private sealed class File_
        {
            [JsonProperty("icons")] public Dictionary<string, string> Icons = new Dictionary<string, string>();
        }

        private static readonly Dictionary<Glyph, string> Names = new Dictionary<Glyph, string>
        {
            [Glyph.Gig] = "mic", [Glyph.Song] = "music_note", [Glyph.Record] = "album", [Glyph.Album] = "library_music",
            [Glyph.Fans] = "groups", [Glyph.NewFans] = "group_add", [Glyph.Person] = "person", [Glyph.Money] = "payments",
            [Glyph.Radio] = "radio", [Glyph.Playlist] = "queue_music", [Glyph.Press] = "newspaper", [Glyph.WordOfMouth] = "forum",
            [Glyph.Tour] = "airport_shuttle", [Glyph.Festival] = "festival", [Glyph.Studio] = "headphones", [Glyph.Video] = "movie",
            [Glyph.Message] = "mail", [Glyph.Milestone] = "emoji_events", [Glyph.Star] = "star", [Glyph.Date] = "calendar_month",
            [Glyph.Time] = "schedule", [Glyph.Place] = "location_on", [Glyph.Ticket] = "confirmation_number", [Glyph.Promotion] = "campaign",
            [Glyph.Up] = "arrow_drop_up", [Glyph.Down] = "arrow_drop_down", [Glyph.Arena] = "stadium", [Glyph.Deal] = "handshake",
            [Glyph.Done] = "check_circle", [Glyph.Warning] = "warning", [Glyph.Heart] = "favorite", [Glyph.Route] = "route",
            [Glyph.Map] = "map", [Glyph.World] = "public", [Glyph.Again] = "repeat", [Glyph.New] = "new_releases",
            [Glyph.Award] = "workspace_premium", [Glyph.Sound] = "graphic_eq", [Glyph.Keys] = "piano", [Glyph.Bar] = "local_bar",
            [Glyph.Party] = "celebration",
        };

        private static Dictionary<string, string> _data;
        private static readonly Dictionary<Glyph, Sprite> _sprites = new Dictionary<Glyph, Sprite>();

        /// <summary>The colour a kind of thing always has, or null for the text colour around it.</summary>
        public static Color? ColorOf(Glyph glyph) => glyph switch
        {
            Glyph.Gig or Glyph.Tour or Glyph.Festival or Glyph.Ticket or Glyph.Arena => CareerTheme.LiveColor,
            Glyph.Fans or Glyph.NewFans or Glyph.WordOfMouth or Glyph.Heart => CareerTheme.FansColor,
            Glyph.Record or Glyph.Album or Glyph.Song or Glyph.Studio or Glyph.Video => CareerTheme.RecordsColor,
            Glyph.Radio => CareerTheme.RadioColor,
            Glyph.Playlist => CareerTheme.PlaylistColor,
            Glyph.Press or Glyph.Promotion => CareerTheme.PressColor,
            Glyph.Money or Glyph.Deal => CareerTheme.MoneyColor,
            Glyph.Milestone or Glyph.Star or Glyph.Award => CareerTheme.Gold,
            Glyph.Up or Glyph.Done => CareerTheme.Green,
            Glyph.Down => CareerTheme.Red,
            Glyph.Warning or Glyph.New => CareerTheme.Amber,
            Glyph.Place or Glyph.Route or Glyph.Map or Glyph.World => CareerTheme.Cyan,
            _ => null,
        };

        /// <summary>The icon for a message in the inbox, by what it's about.</summary>
        public static Glyph Of(BandCareer.Sim.Message message)
        {
            if (message.TourId != null) return Glyph.Tour;
            switch (message.Kind)
            {
                case "gig":
                case "show": return Glyph.Gig;
                case "release":
                    // A report on a push names its channel.
                    if (message.Id <= -3000000 && message.Id > -4000000)
                    {
                        var push = CareerApp.State.Promotions.Find(p => p.Id == -3000000 - message.Id);
                        if (push != null)
                        {
                            return push.Kind switch
                            {
                                BandCareer.Sim.PromotionKind.Radio or BandCareer.Sim.PromotionKind.RadioPitch => Glyph.Radio,
                                BandCareer.Sim.PromotionKind.Press => Glyph.Press,
                                BandCareer.Sim.PromotionKind.Video => Glyph.Video,
                                _ => Glyph.Promotion,
                            };
                        }
                    }

                    return message.RecordingId == null && message.ReleaseId != null ? Glyph.Album : Glyph.Record;
                case "album": return Glyph.Album;
                case "radio": return Glyph.Radio;
                case "press":
                case "review":
                case "publication":
                case "reassessment":
                case "reputation": return Glyph.Press;
                case "booking":
                case "week": return Glyph.Date;
                case "offer": return Glyph.Deal;
                case "road":
                case "tour": return Glyph.Tour;
                case "festival": return Glyph.Festival;
                case "scene": return Glyph.Fans; // 12-29: other bands' news
                case "digest":
                case "spark": return Glyph.WordOfMouth;
                case "milestone": return Glyph.Milestone;
                case "money": return Glyph.Money;
                case "announcement": return Glyph.Promotion;
                case "cancel": return Glyph.Warning;
                case "event": return Glyph.Star;
                default: return Glyph.Message;
            }
        }

        /// <summary>The icon's picture, or null when the file is missing (the screen then just goes without).</summary>
        public static Sprite Sprite(Glyph glyph)
        {
            if (_sprites.TryGetValue(glyph, out var sprite) && sprite != null) return sprite;
            sprite = null;
            try
            {
                if (_data == null)
                {
                    string path = Path.Combine(Application.streamingAssetsPath, "BandCareer", "icons.json");
                    _data = File.Exists(path) ? JsonConvert.DeserializeObject<File_>(File.ReadAllText(path))?.Icons : null;
                    _data ??= new Dictionary<string, string>();
                }

                if (Names.TryGetValue(glyph, out string name) && _data.TryGetValue(name, out string png))
                {
                    var texture = new Texture2D(2, 2, TextureFormat.RGBA32, true)
                    {
                        name = "CareerIcon_" + name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear,
                        hideFlags = HideFlags.HideAndDontSave,
                    };
                    if (texture.LoadImage(Convert.FromBase64String(png), false))
                    {
                        texture.Apply(true, true);
                        sprite = UnityEngine.Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                        sprite.hideFlags = HideFlags.HideAndDontSave;
                    }
                }
            }
            catch (Exception e)
            {
                YargLogger.LogWarning($"Band Career icons failed to load: {e.Message}");
                _data ??= new Dictionary<string, string>();
            }

            _sprites[glyph] = sprite;
            return sprite;
        }

        /// <summary>An icon placed like any other piece, in its own colour unless one is given.</summary>
        public static Image Draw(Transform parent, Glyph glyph, float x, float y, float size, Color? color = null)
        {
            var image = Ui.Rect(parent, "Icon").gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.preserveAspect = true;
            Set(image, glyph, color);
            image.rectTransform.Place(x, y, size, size);
            return image;
        }

        /// <summary>Points an existing image at another icon (a pooled list row).</summary>
        public static void Set(Image image, Glyph glyph, Color? color = null)
        {
            var sprite = Sprite(glyph);
            image.sprite = sprite;
            image.enabled = sprite != null;
            image.color = color ?? ColorOf(glyph) ?? CareerTheme.Text;
        }
    }
}
