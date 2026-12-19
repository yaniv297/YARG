using System.Collections.Generic;
using System.Globalization;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;

namespace BandCareer.Game.UI
{
    /// <summary>The numbers behind the screen it was opened on, for whoever is tuning the game. Development builds only (F6).</summary>
    public sealed class DesignerScreen : CareerScreen
    {
        private readonly Breakdown _numbers;
        private CareerList _list;

        public override string Title => _numbers.Label;
        public override string Eyebrow => "Designer view" + (string.IsNullOrEmpty(_numbers.Note) ? "" : " · " + _numbers.Note);

        public DesignerScreen(Breakdown numbers) => _numbers = numbers;

        protected override void Build(RectTransform body)
        {
            _list = new CareerList(Ui.Rect(body, "Numbers").Fill());
            var items = new List<ListItem>();
            foreach (var part in _numbers.Parts) Add(items, part, 0);
            _list.SetItems(items);
        }

        private static void Add(List<ListItem> items, Breakdown part, int depth)
        {
            string value = part.Value.ToString("0.###", CultureInfo.InvariantCulture);
            if (depth == 0 && part.Parts.Count > 0) items.Add(ListItem.Heading(part.Label, part.Note, value));
            else items.Add(new ListItem { Title = new string(' ', depth * 6) + part.Label, Middle = value, Right = part.Note, TitleColor = depth > 1 ? CareerTheme.Muted : (Color?) null });
            foreach (var child in part.Parts) Add(items, child, depth + 1);
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Left, "Section", () => _list.JumpSection(-1));
            yield return new CareerButton(MenuAction.Right, "Section", () => _list.JumpSection(1));
        }

        public override void Move(int step, bool repeat) => _list.Move(step, repeat);
        public override void Tick() => _list?.Tick();

        // ---- Numbers that the rules don't already explain ----

        /// <summary>A song: what it is, how it fits each scene, and what each scene's fans remember of it.</summary>
        public static Breakdown Song(string key)
        {
            var career = CareerApp.Career;
            var world = career.World;
            var state = CareerApp.State;
            var entry = state.Repertoire[key];
            var profile = world.Songs.Profile(entry.Song);
            var numbers = new Breakdown(entry.Song.Title, 0, entry.Song.Artist + (profile.Untagged ? ", not rated: neutral values" : ""));

            var played = numbers.Add("In this career", career.Popularity(state, key), "popularity");
            played.Add("standing", 0, career.Standing(state, key).ToString());
            played.Add("mastery points", entry.MasteryPoints);
            played.Add("best percent", entry.BestPercent);
            played.Add("full combos", entry.FcCount);
            played.Add("times played", entry.TimesPlayed);
            played.Add("times simulated", entry.TimesSimulated);

            state.Reputation.TryGetValue(key, out var reputation);
            if (reputation != null)
            {
                played.Add("best reaction", reputation.BestReaction);
                played.Add("last reaction", reputation.LastReaction);
                played.Add("peak crowd", reputation.PeakCrowd);
            }

            var scenes = numbers.Add("Scenes", world.Scenes.Count, "fit, then what the fans remember");
            foreach (var scene in world.Scenes)
            {
                var line = scenes.Add(scene.Name, Fit.Of(profile, scene), "fit");
                if (reputation == null || !reputation.Scenes.TryGetValue(scene.Id, out var memory)) continue;
                line.Add("known by", memory.Known);
                line.Add("attachment", memory.Attachment);
                line.Add("evidence", memory.Evidence);
            }

            var values = numbers.Add("Attributes", world.Songs.AttributeIds.Count);
            foreach (string id in world.Songs.AttributeIds) values.Add(id, profile[id]);
            return numbers;
        }

        /// <summary>A venue on one date: the booking's sums, the crowd it expects and the money.</summary>
        public static Breakdown Booking(VenueDef venue, GameDate date)
        {
            var career = CareerApp.Career;
            var state = CareerApp.State;
            var answer = career.RequestBooking(state, venue.Id, date).Value;
            var numbers = new Breakdown(venue.Name, 0, CareerApp.LongDate(date) + ", size " + venue.Tier + ", seed " + state.Seed.ToString(CultureInfo.InvariantCulture));
            var booking = numbers.Add("Booking request", answer.Accepted ? 1 : 0, answer.Accepted ? "accepted" : answer.Reason.ToString());
            booking.Parts.AddRange(answer.Breakdown.Parts);
            if (answer.Forecast != null) numbers.Add(answer.Forecast.Breakdown);

            var estimate = career.EstimateGig(state, venue.Id, date);
            var money = numbers.Add("Money", estimate.Expected, "expected");
            money.Add("sold out", estimate.SoldOut);
            money.Add("most it can cost", estimate.MaxLoss);
            money.Add("paid ahead", estimate.Reserved);
            if (estimate.Promoter != null) money.Add("with a promoter", estimate.Promoter.Expected, "expected");

            if (state.Venues.TryGetValue(venue.Id, out var relation))
            {
                var past = numbers.Add("Here before", relation.TimesPlayed, "times played");
                past.Add("sold out", relation.SoldOuts);
                foreach (var reached in relation.Reached) past.Add("regulars reached, " + reached.Key, reached.Value);
            }

            return numbers;
        }
    }
}
