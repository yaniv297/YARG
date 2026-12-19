using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using BandCareer.Sim;
using TMPro;
using UnityEngine;

namespace BandCareer.Game.UI
{
    /// <summary>Who a name belongs to, as a small pill: people by role, bands by genre colour, venues apart.</summary>
    public static class CareerWho
    {
        public static Color Genre(string scene)
        {
            switch (scene)
            {
                case "indie": return new Color(0.62f, 0.83f, 1f);
                case "rock": return new Color(1f, 0.62f, 0.35f);
                case "punk": return new Color(1f, 0.45f, 0.65f);
                case "metal": return new Color(0.75f, 0.64f, 1f);
                case "folk": return new Color(0.68f, 0.90f, 0.45f);
                case "pop": return new Color(1f, 0.86f, 0.35f);
                case "prog": return new Color(0.35f, 0.92f, 0.80f);
                default: return CareerTheme.Muted;
            }
        }

        public static string Role(CastMember person) =>
            person.Role == "fellowBand" ? person.Scene + " band" : Regex.Replace(person.Role ?? "", "([a-z])([A-Z])", "$1 $2").ToLowerInvariant();

        /// <summary>"punk and metal venue": the one or two kinds of night a place puts on.</summary>
        public static string Kind(VenueDef venue)
        {
            var scenes = venue.Scenes.Where(s => s.Value > 0).OrderByDescending(s => s.Value).ToList();
            if (scenes.Count == 0) return "venue";
            bool two = scenes.Count > 1 && scenes[1].Value >= 0.5 * scenes[0].Value;
            return (two ? scenes[0].Key + " and " + scenes[1].Key : scenes[0].Key) + " venue";
        }

        public static Color ColourOf(CastMember person) => person.Role == "fellowBand" ? Genre(person.Scene) : CareerTheme.Pink;

        /// <summary>A pill for everyone and everywhere the text names.</summary>
        public static List<(string Text, Color Color)> In(string text)
        {
            var list = new List<(string, Color)>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (var c in CareerApp.State.Cast.Where(c => c != null && !string.IsNullOrEmpty(c.Name) && text.Contains(c.Name)))
                list.Add((c.Name + " · " + Role(c), ColourOf(c)));
            foreach (var v in CareerApp.World.City.Venues.Where(v => text.Contains(v.Name)))
                list.Add((v.Name + " · " + Kind(v), CareerTheme.Cyan));
            return list;
        }

        /// <summary>What the other band's crowd is likely to make of the band's songs, or null.</summary>
        public static string Hint(Booking booking)
        {
            var guest = CareerApp.Career.GuestSetOf(CareerApp.State, booking);
            var scene = guest == null ? null : CareerApp.World.Scenes.FirstOrDefault(s => s.Id == guest.Scene);
            if (scene == null || CareerApp.State.Repertoire.Count == 0) return null;
            double fit = CareerApp.State.Repertoire.Values.Average(e => Fit.Of(CareerApp.World.Songs.Profile(e.Song), scene));
            string words = fit > 0.25 ? "your songs suit their crowd" : fit > 0 ? "pick the songs their crowd would like" : "a tough crowd for your songs";
            return guest.Name + " bring a " + guest.Scene + " crowd: " + words + ".";
        }
    }
}
