using System.Collections.Generic;
using System.Linq;
using BandCareer.Sim;

namespace BandCareer.Game.UI
{
    /// <summary>How many fans the band has, and which kind. Counted everywhere, not only in London.</summary>
    public static class CareerFans
    {
        /// <summary>Everybody who follows the band, with the friends and family it started with.</summary>
        public static int Total(CareerState state) => Friends(state) + state.Fans.Values.Where(f => f != null).Sum(f => f.Everywhere);

        public static int Friends(CareerState state) => CareerApp.Career.FriendsNow(state);

        /// <summary>Fans of each kind of music, most first. Only the kinds there are any of.</summary>
        public static List<(string name, int fans)> Kinds(CareerState state) => state.Fans
            .Where(f => f.Value != null && f.Value.Everywhere > 0).OrderByDescending(f => f.Value.Everywhere)
            .Select(f => (CareerApp.World.Scene(f.Key).Name, f.Value.Everywhere)).ToList();

        public static string Count(int fans) => fans == 0 ? "No fans yet" : CareerText.Number(fans) + (fans == 1 ? " fan" : " fans");

        public static int Unread(CareerState state) => state.Inbox.Count(m => m != null && !m.Read);
    }
}
