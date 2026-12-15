using System.Collections.Generic;
using System.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// A made-up magazine, zine, blog, paper or show (specs/S3-albums.md "Publications and reviews"). Data in
    /// publications.json, never code. Everything here is a tendency, not a formula.
    /// </summary>
    public sealed class PublicationDef
    {
        public string Id;
        /// <summary>A made-up name.</summary>
        public string Name;
        /// <summary>What it is, in plain words: "punk zine", "mainstream music magazine"...</summary>
        public string Kind;
        /// <summary>scene id -> share of that scene's people who read it (0..1). Its reviews reach these scenes only.</summary>
        public Dictionary<string, double> Reach = new Dictionary<string, double>();
        public PublicationTaste Taste = new PublicationTaste();
        public PublicationTemperament Temperament = new PublicationTemperament();
        /// <summary>
        /// How well known a band must be before it notices, on the band's relevance scale (0 = notices anyone in its scenes,
        /// ~0.6 = the band must matter already). Zines low, mainstream titles high.
        /// </summary>
        public double AttentionThreshold;
        /// <summary>How its review lines read: "plain" (measured), "fan" (casual, excited), "critic" (considered). Words only.</summary>
        public string Style = "plain";
        /// <summary>
        /// Optional review lines in this publication's own voice, by verdict band ("rave", "warm", "mixed", "cool", "pan").
        /// Used first while one of them is still fresh for this band; the shared <see cref="Style"/> pool is the fallback
        /// (2026-12-16: four fan sites shared one pool, so a punk zine's line could turn up under the pop site).
        /// Same placeholders as the style pools: {record} {song} {band}.
        /// </summary>
        public Dictionary<string, string[]> Lines = new Dictionary<string, string[]>();

        /// <summary>This publication's own lines for a verdict band (empty when it has none).</summary>
        public string[] OwnLines(string band) =>
            Lines != null && band != null && Lines.TryGetValue(band, out var l) && l != null ? l : System.Array.Empty<string>();
        /// <summary>
        /// How much its opinion counts among writers, 0..1 (T44: a rave here builds more artistic reputation than one in a
        /// tiny blog). Its readers count separately (reach).
        /// </summary>
        public double Standing = 0.5;
        /// <summary>How much it looks back at old records, 0..1 (a "classic albums" magazine is near 1). Retrospective reassessment listens to these more.</summary>
        public double Retrospective;

        /// <summary>Its taste's scene weights, normalised to sum 1 (its reach when it lists none).</summary>
        public Dictionary<string, double> TasteScenes()
        {
            var src = Taste?.Scenes != null && Taste.Scenes.Count > 0 ? Taste.Scenes : Reach;
            double sum = src.Values.Where(v => v > 0).Sum();
            return sum <= 0 ? new Dictionary<string, double>() : src.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value / sum);
        }
    }

    /// <summary>
    /// A publication's taste: the scenes whose ears it listens with, plus its own leanings over the 22 attributes and album
    /// shape (independent press: distinctiveness; mainstream: songwriting and accessibility; prog: ambition...).
    /// </summary>
    public sealed class PublicationTaste
    {
        /// <summary>scene id -> weight. Empty = its reach.</summary>
        public Dictionary<string, double> Scenes = new Dictionary<string, double>();
        /// <summary>attribute id -> -1..+1, small leanings on top of the scenes' taste.</summary>
        public Dictionary<string, double> Leanings = new Dictionary<string, double>();
        /// <summary>Its own taste for album shape (null = none).</summary>
        public AlbumShapeTaste Shape;
    }

    /// <summary>How a publication behaves, each 0..1 except generosity (-1 harsh .. +1 kind).</summary>
    public sealed class PublicationTemperament
    {
        public double Generosity;
        /// <summary>Likes what others don't: kinder to the obscure, harder on the hyped.</summary>
        public double Contrarianism;
        /// <summary>Sticks with bands it championed.</summary>
        public double Loyalty;
        /// <summary>Follows buzz.</summary>
        public double Fashion;
    }
}
