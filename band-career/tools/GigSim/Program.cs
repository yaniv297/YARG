using System;
using System.Collections.Generic;
using System.Linq;

namespace GigSim
{
    static class Program
    {
        const string Usage = @"GigSim: balance and exploit checks for the Band Career Sim.

  gig       --venue windmill --songs key1,key2|--top indie:8 [--percent 0.93] [--seed 7] [--fans punk:20:60,...] [--summary]
            Resolve one set at one venue for a new band; print the full breakdown.
            --songs takes song keys or 'artist title' fragments. --fans is scene:devoted:casual.
  matrix    [--seeds 20] [--venues a,b,c] [--set-size 0 (0 = fill the slot)] [--percent 0.93] [--fans ...]
            Best set per scene + a mixed set, at several venues. Mean reaction per set and venue, and per scene.
  scenarios [--seeds 20] [--only 1,2,...]
            The exploit scenarios of S1-rules 4.10, each over many seeds: PASS or FLAG with the numbers.
  pacing    [--scenes indie,punk,folk] [--gigs 60] [--seed 1] [--seeds 10] [--policy best|climb] [--percent 0.93] [--all] [--quiet]
            One band per scene from day 1: per-gig table, then first sell-out and first gig at each tier.
  career    [--scenes ...] [--strategies live,quarterly,onebig,frequent,livefav,untested,niche,crossover] [--years 5] [--seeds 6] [--percent 0.93]
            [--detail --seed 1]  CareerSim (S2): years of weekly gigs plus a release strategy; fans, biggest songs, single shapes.
            S3 (T48): --strategies albums (debut,every18,eproute,albumsonly,a-underground,a-inconsistent,a-reinvention,a-followup),
            q7 (the seven approaches: q7-punk,q7-prog,q7-eclectic,q7-shoegaze,q7-commercial,q7-intimate,q7-reinvent), s2 (the single ones).
            Album runs add record outcomes, story shapes, the resonance check and the artist cap.
            --set Name=value,... overrides tuning (bare = ReleaseTuning field, dotted = Tuning path, Scene.punk.Devotion=1.3).
            --scene-table: per-scene retention, album reception, catalogue longevity, live attendance vs fans, sustainable careers.
  time      Real playing time to each milestone (see TimeCmd.cs for flags).
  hiatus    [--scenes indie] [--types onebig,a-underground,frequent,every18] [--away 2,5,10] [--active 4] [--seeds 6]
            FANS T95: breaks and comebacks: active years, silence, an announcement, four comeback gigs.
  choice    [--scenes ...] [--seeds 100] [--gigs 16] [--weeks 104] [--percent 0.93] [--promo small+pitch] [--set ...] [--no-promo-bench]
            The single-choice experiment: ten mastered songs, each released from the same saved state; picks compared. Plus the promotion benchmark.

  money     [--scenes indie,punk] [--strategies frequent,debut] [--seeds 2] [--years 2] [--gigs weekly] [--promoter auto|never|always]
            MONEY: cash each quarter, income and spending by kind per year, gigs by deal (self-promoted vs promoter-backed).

  road      [--scenes indie,punk,metal] [--policies home,offers,uk,europe,america,festivals,all] [--releases frequent] [--years 8] [--seeds 8]
            [--out band-career/reports/roadsim.md]  The road (S5): careers that take road offers, tour the UK, Europe and America,
            apply to festivals and ask acts. Fans at home and away, money, tours and what they made, offers, festival sets, firsts.

All commands take --root <repo> (default: found from the binary) and are deterministic.
Every band books halls with --promoter auto (default: promoter-backed when a night could cost more than half its money), never or always (T143).";

        static int Main(string[] argv)
        {
            if (argv.Length == 0 || argv[0] == "help" || argv[0] == "--help") { Console.WriteLine(Usage); return 0; }
            try
            {
                var a = Args.Parse(argv);
                var rig = Rig.Load(a.Get("root", null), argv[0] == "road");
                Player.DefPromoterMode = a.Get("promoter", "auto"); // T143: auto, never, always
                Player.DefRecordPromo = double.Parse(a.Get("recpromo", "-1"), System.Globalization.CultureInfo.InvariantCulture); // T131
                Player.DefChannel = a.Get("channel", "sensible");
                Player.DefProShare = double.Parse(a.Get("proshare", "0"), System.Globalization.CultureInfo.InvariantCulture);
                Player.DefShowPromo = double.Parse(a.Get("showpromo", "0"), System.Globalization.CultureInfo.InvariantCulture); // T145, any command that books gigs
                switch (argv[0])
                {
                    case "gig": return GigCmd.Run(rig, a);
                    case "matrix": return MatrixCmd.Run(rig, a);
                    case "scenarios": return ScenariosCmd.Run(rig, a);
                    case "pacing": return PacingCmd.Run(rig, a);
                    case "career": return CareerCmd.Run_(rig, a);
                    case "time": return TimeCmd.Run_(rig, a);
                    case "choice": return ChoiceCmd.Run_(rig, a);
                    case "hiatus": return CareerCmd.Hiatus(rig, a);
                    case "records": return RecordsCmd.Run(rig, a);
                    case "money": return CareerCmd.Money_(rig, a);
                    case "life": return CareerCmd.Life(rig, a);
                    case "road": return RoadCmd.Run(rig, a);
                    case "press": return PressCmd.Run(rig, a);
                    case "promo": return CareerCmd.Promo_(rig, a);
                    default: Console.Error.WriteLine("unknown command " + argv[0]); Console.WriteLine(Usage); return 2;
                }
            }
            catch (ArgumentException e)
            {
                Console.Error.WriteLine(e.Message);
                return 2;
            }
        }

        /// <summary>scene:devoted:casual,...</summary>
        public static void ApplyFans(Player p, string spec)
        {
            if (string.IsNullOrEmpty(spec)) return;
            foreach (var part in spec.Split(','))
            {
                var f = part.Split(':');
                if (f.Length != 3) throw new ArgumentException("--fans wants scene:devoted:casual, got " + part);
                p.R.World.Scene(f[0]);
                p.S.Fans[f[0]] = new BandCareer.Sim.SceneFans { Devoted = int.Parse(f[1]), Casual = int.Parse(f[2]) };
            }
        }
    }
}
