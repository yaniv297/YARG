using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    /// <summary>
    /// Loads and checks the S4 data files (events.json, cast.json, real_artists.json). Never touches files. Every problem throws an
    /// <see cref="EventDataException"/> naming the archetype (or role, media item, artist) and what's wrong: unknown condition,
    /// selector or consequence names, follow-ups to archetypes that don't exist, real artists or real media in a negative
    /// archetype or a dilemma, specificity that doesn't match the subjects.
    /// </summary>
    public static class EventsLoader
    {
        /// <summary>events.json. Null or empty text = no events. <paramref name="scope"/> gives the scenes, attributes, cast roles and tuning to check against.</summary>
        public static EventsData Events(string json, CompileScope scope)
        {
            if (string.IsNullOrWhiteSpace(json)) return EventsData.Empty;
            var root = new DataArgs(JObject.Parse(json), "events.json");
            root.Int("format");
            root.String("note");
            var data = new EventsData();
            scope = scope.At("events.json");
            scope.Data = data;

            foreach (var t in root.Array("families"))
            {
                var f = new DataArgs(t, "events.json family");
                var fam = new FamilyDef { Id = f.Required("id"), Name = f.Required("name") };
                f.String("note");
                f.Done();
                if (data.Families.Any(x => x.Id == fam.Id)) throw f.Fail("family '" + fam.Id + "' twice");
                data.Families.Add(fam);
            }

            foreach (var t in root.Array("media"))
                data.Media.Add(Media(new DataArgs(t, "events.json media"), scope, data));

            var raw = root.Array("archetypes");
            root.Done();
            foreach (var t in raw)
                data.Archetypes.Add(Archetype(t, scope, data));

            foreach (var a in data.Archetypes)
            foreach (var f in a.FollowUps.Concat(a.Variants.SelectMany(v => v.FollowUps)))
                if (data.Archetypes.All(x => x.Id != f.Archetype))
                    throw new EventDataException("archetype " + a.Id + ": follow-up '" + f.Archetype + "' isn't an archetype");
            return data;
        }

        private static MediaDef Media(DataArgs m, CompileScope scope, EventsData data)
        {
            var item = new MediaDef
            {
                Id = m.Required("id"), Name = m.Required("name"), Kind = m.OneOf("kind", EventVocabulary.MediaKinds) ?? throw m.Fail("needs kind"),
                Real = m.Bool("real") ?? throw m.Fail("needs real (true or false)"), Scenes = m.Strings("scenes"), Sizes = m.Strings("sizes"),
            };
            m.String("note");
            m.Done();
            if (data.Media.Any(x => x.Id == item.Id)) throw m.Fail("media '" + item.Id + "' twice");
            foreach (var s in item.Scenes)
                if (scope.SceneIds.Count > 0 && !scope.SceneIds.Contains(s)) throw m.Fail(item.Id + ": unknown scene '" + s + "'");
            foreach (var s in item.Sizes)
                if (!EventVocabulary.SparkSizes.Contains(s)) throw m.Fail(item.Id + ": unknown size '" + s + "'");
            return item;
        }

        private static T Enum<T>(DataArgs a, string key, T? def = null) where T : struct
        {
            var names = System.Enum.GetNames(typeof(T)).Select(n => char.ToLowerInvariant(n[0]) + n.Substring(1)).ToList();
            var v = a.OneOf(key, names);
            if (v == null) return def ?? throw a.Fail("needs " + key + " (" + string.Join(", ", names) + ")");
            return (T) System.Enum.Parse(typeof(T), v, true);
        }

        private static EventArchetype Archetype(JToken t, CompileScope baseScope, EventsData data)
        {
            var id = (t as JObject)?["id"]?.Type == JTokenType.String ? (string) t["id"] : null;
            var where = "archetype " + (id ?? "(no id)");
            var a = new DataArgs(t, where);
            var arch = new EventArchetype { Id = a.Required("id"), Name = a.Required("name") };
            if (data.Archetypes.Any(x => x.Id == arch.Id)) throw a.Fail("id used twice");
            arch.Category = a.OneOf("category", EventVocabulary.Categories) ?? throw a.Fail("needs category");
            arch.Areas = a.Strings("areas");
            if (arch.Areas.Count == 0) throw a.Fail("needs at least one area");
            foreach (var x in arch.Areas)
                if (!EventVocabulary.Areas.Contains(x)) throw a.Fail("unknown area '" + x + "'");
            arch.Source = Enum<EventSource>(a, "source");
            arch.Format = Enum<EventFormat>(a, "format");
            arch.Dilemma = a.Bool("dilemma", false);
            arch.Band = Enum<EventBand>(a, "band");
            arch.Importance = a.Int("importance") ?? throw a.Fail("needs importance (0-3)");
            if (arch.Importance < 0 || arch.Importance > 3) throw a.Fail("importance " + arch.Importance + " isn't 0-3");
            arch.Tone = Enum<EventTone>(a, "tone");
            arch.Specificity = Enum<EventSpecificity>(a, "specificity");
            arch.Weight = a.Double("weight", 1);
            if (!(arch.Weight > 0)) throw a.Fail("weight must be above 0");
            arch.CooldownDays = a.Int("cooldownDays", 0);
            if (arch.CooldownDays < 0) throw a.Fail("cooldownDays below 0");
            arch.OneTime = a.Bool("oneTime", false);
            arch.Rare = a.Bool("rare", false);
            arch.Note = a.String("note");
            arch.Draft = a.Bool("draft", false);
            arch.Family = a.String("family");
            if (arch.Family != null && data.Families.All(f => f.Id != arch.Family)) throw a.Fail("unknown family '" + arch.Family + "'");
            if (arch.Dilemma && arch.Format != EventFormat.Decision) throw a.Fail("a dilemma is a decision");

            var scope = baseScope.At(where);
            scope.Archetype = arch;
            scope.Slots = new Dictionary<string, SubjectKind>();
            arch.Conditions = EventConditions.Compile(a.Token("conditions"), scope);

            foreach (var st in a.Array("subjects"))
            {
                var s = new DataArgs(st, where + ", subject");
                var spec = new SubjectSpec { Slot = s.Required("slot"), Selector = s.Required("selector") };
                if (scope.Slots.ContainsKey(spec.Slot)) throw s.Fail("slot '" + spec.Slot + "' twice");
                if (!EventSelectors.Has(spec.Selector)) throw s.Fail("unknown selector '" + spec.Selector + "'");
                spec.Kind = EventSelectors.KindOf(spec.Selector);
                var args = s.Token("args");
                s.Done();
                spec.Pick = EventSelectors.Compile(spec.Selector, args, scope.At(where + ", subject " + spec.Slot));
                spec.Args = args as JObject ?? new JObject();
                arch.Subjects.Add(spec);
                scope.Slots = new Dictionary<string, SubjectKind>(scope.Slots) { [spec.Slot] = spec.Kind };
            }

            foreach (var bt in a.Array("boosters"))
            {
                var b = new DataArgs(bt, where + ", booster");
                var booster = new BoosterDef { When = EventConditions.Compile(b.Token("when") ?? throw b.Fail("needs when"), scope.At(where + ", booster")) };
                booster.Factor = b.Double("factor") ?? throw b.Fail("needs factor");
                if (booster.Factor < 1) throw b.Fail("a booster only raises the weight: factor " + booster.Factor + " is below 1");
                b.Done();
                arch.Boosters.Add(booster);
            }

            var offer = a.Object("offer");
            if (offer != null) arch.Offer = Offer(offer, scope);
            if (arch.Format == EventFormat.Opportunity && arch.Offer == null) throw a.Fail("an opportunity needs an offer");
            if (arch.Format != EventFormat.Opportunity && arch.Offer != null) throw a.Fail("only an opportunity has an offer");
            if (arch.Offer != null && arch.Offer.Normal && arch.Offer.Venue == null) throw a.Fail("a normal gig offer needs a venue slot");

            foreach (var ot in a.Array("options"))
            {
                var o = new DataArgs(ot, where + ", option");
                var opt = new OptionSpec { Id = o.Required("id"), Label = o.Required("label") };
                opt.Consequences = Consequences(o.Array("consequences"), scope.At(where + ", option " + opt.Id));
                o.Done();
                if (arch.Options.Any(x => x.Id == opt.Id)) throw o.Fail("option '" + opt.Id + "' twice");
                arch.Options.Add(opt);
            }

            if (arch.Format == EventFormat.Decision && arch.Options.Count < 2) throw a.Fail("a decision needs two or more options");
            if (arch.Format != EventFormat.Decision && arch.Options.Count > 0) throw a.Fail("only a decision has options");

            arch.Consequences = Consequences(a.Array("consequences"), scope.At(where));
            if (arch.Format == EventFormat.Opportunity && arch.Consequences.All(c => c.Op != "offer")) throw a.Fail("an opportunity needs an offer consequence");
            arch.FollowUps = FollowUps(a.Array("followUps"), where);

            foreach (var vt in a.Array("variants"))
            {
                var vid = (vt as JObject)?["id"]?.Type == JTokenType.String ? (string) vt["id"] : "(no id)";
                var v = new DataArgs(vt, where + ", variant " + vid);
                var variant = new VariantDef { Id = v.Required("id") };
                variant.Conditions = EventConditions.Compile(v.Token("conditions"), scope.At(v.Where));
                variant.Lines = v.Strings("lines");
                if (variant.Lines.Count == 0) throw v.Fail("needs at least one line");
                variant.FollowUps = FollowUps(v.Array("followUps"), v.Where);
                v.Done();
                if (arch.Variants.Any(x => x.Id == variant.Id)) throw v.Fail("variant id used twice");
                arch.Variants.Add(variant);
            }

            if (arch.Variants.Count == 0) throw a.Fail("needs at least one variant");
            a.Done();

            // Real people and real productions only in positive and neutral events.
            if (EventSelectors.Complication(arch) && arch.HasSubject(SubjectKind.Artist))
                throw a.Fail("a real artist appears only in positive or neutral events, never a negative one or a dilemma");
            bool names = arch.HasSubject(SubjectKind.Song) || arch.HasSubject(SubjectKind.Recording) || arch.HasSubject(SubjectKind.Album);
            if (arch.Specificity == EventSpecificity.Specific && !names) throw a.Fail("specific, but names no song, recording or album");
            if (arch.Specificity == EventSpecificity.Broad && names) throw a.Fail("broad, but names a song, recording or album: mark it specific");
            return arch;
        }

        private static OfferSpec Offer(DataArgs o, CompileScope scope)
        {
            var spec = new OfferSpec { Kind = o.Required("kind"), Normal = o.OneOf("gig", new[] { "normal", "special" }, "special") == "normal" };
            if (!scope.Tuning.Events.Windows.ContainsKey(spec.Kind)) throw o.Fail("offer kind '" + spec.Kind + "' has no window in events.windows");
            spec.Venue = scope.Slot(o, "venue", SubjectKind.Venue);
            spec.Place = scope.Slot(o, "place", SubjectKind.Place);
            spec.Headliner = scope.Slot(o, "headliner", SubjectKind.Artist, SubjectKind.Person);
            spec.Person = scope.Slot(o, "person", SubjectKind.Person, SubjectKind.Artist);
            spec.Brief = o.OneOf("brief", EventVocabulary.Briefs);
            spec.Idea = o.OneOf("idea", EventVocabulary.ReleaseIdeas);
            var r = o.Object("request");
            if (r != null)
            {
                spec.Request = new RequestSpec { Kind = r.OneOf("kind", EventVocabulary.Requests) ?? throw r.Fail("needs kind") };
                spec.Request.Slot = spec.Request.Kind == "album"
                    ? scope.Slot(r, "slot", SubjectKind.Album)
                    : scope.Slot(r, "slot", SubjectKind.Song, SubjectKind.Recording);
                if (spec.Request.Kind != "firstSetlist" && spec.Request.Slot == null) throw r.Fail("needs slot");
                r.Done();
            }

            o.Done();
            return spec;
        }

        private static List<ConsequenceSpec> Consequences(List<JToken> list, CompileScope scope)
        {
            var res = new List<ConsequenceSpec>();
            foreach (var t in list)
            {
                if (!(t is JObject o) || o.Count != 1) throw new EventDataException(scope.Where + ": a consequence is an object with one key, its name");
                var p = o.Properties().First();
                if (!EventConsequences.Has(p.Name)) throw new EventDataException(scope.Where + ": unknown consequence '" + p.Name + "'");
                var run = EventConsequences.Compile(p.Name, p.Value, scope);
                res.Add(new ConsequenceSpec { Op = p.Name, Args = p.Value as JObject ?? new JObject(), Run = run });
            }

            return res;
        }

        private static List<FollowUpDef> FollowUps(List<JToken> list, string where)
        {
            var res = new List<FollowUpDef>();
            foreach (var t in list)
            {
                var f = new DataArgs(t, where + ", follow-up");
                var fu = new FollowUpDef
                {
                    Archetype = f.Required("archetype"), MinDays = f.Int("minDays", 0), MaxDays = f.Int("maxDays") ?? throw f.Fail("needs maxDays"),
                    SameThread = f.Bool("sameThread", true),
                };
                f.Done();
                if (fu.MinDays < 0 || fu.MaxDays < fu.MinDays) throw f.Fail("minDays..maxDays out of order");
                res.Add(fu);
            }

            return res;
        }

        // ---- cast.json ----

        public static CastData Cast(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return CastData.Empty;
            var root = new DataArgs(JObject.Parse(json), "cast.json");
            root.Int("format");
            root.String("note");
            root.String("localsNote");
            var data = new CastData();
            foreach (var t in root.Array("roles"))
            {
                var rid = (t as JObject)?["id"]?.Type == JTokenType.String ? (string) t["id"] : "(no id)";
                var r = new DataArgs(t, "cast.json role " + rid);
                var role = new CastRoleDef { Id = r.Required("id"), Name = r.Required("name"), Linked = r.OneOf("linked", CastTraits.Links), Band = r.Bool("band", false) };
                if (data.Roles.Any(x => x.Id == role.Id)) throw r.Fail("role used twice");
                foreach (var st in r.Array("ladder"))
                {
                    var s = new DataArgs(st, r.Where + ", ladder");
                    var step = new CastStepDef { Id = s.Required("id"), Name = s.Required("name"), Influence = s.Double("influence") ?? throw s.Fail("needs influence") };
                    s.Done();
                    if (step.Influence < 0 || step.Influence > 1) throw s.Fail("influence isn't 0-1");
                    role.Ladder.Add(step);
                }

                if (role.Ladder.Count == 0) throw r.Fail("needs a career ladder");
                var p = r.Object("personality");
                if (p != null)
                {
                    foreach (var trait in CastTraits.All)
                    {
                        var range = p.Range(trait);
                        if (range == null) continue;
                        if (range[0] < 0 || range[1] > 1) throw p.Fail(trait + " isn't within 0-1");
                        role.Personality[trait] = range;
                    }

                    p.Done();
                }

                r.String("note");
                r.Done();
                data.Roles.Add(role);
            }

            var n = root.Object("names") ?? throw root.Fail("needs names");
            data.Names = new CastNames { First = n.Strings("first"), Last = n.Strings("last"), BandWords = n.Strings("bandWords"), BandNouns = n.Strings("bandNouns") };
            n.Done();
            foreach (var t in root.Array("locals"))
            {
                var key = (t as JObject)?["key"]?.Type == JTokenType.String ? (string) t["key"] : "(no key)";
                var l = new DataArgs(t, "cast.json local " + key);
                var local = new CastLocalDef
                {
                    Key = l.Required("key"), City = l.Required("city"), Role = l.Required("role"), Name = l.Required("name"), Scene = l.String("scene"),
                    Size = l.Int("size", 0), Venue = l.String("venue"), Step = l.Int("step", 0), About = l.String("about"),
                };
                if (data.Locals.Any(x => x.Key == local.Key)) throw l.Fail("key used twice");
                if (data.Locals.Any(x => x.City == local.City && x.Name == local.Name)) throw l.Fail("name used twice in " + local.City);
                var role = data.Roles.FirstOrDefault(r => r.Id == local.Role) ?? throw l.Fail("unknown role '" + local.Role + "'");
                if (local.Step < 0 || local.Step >= role.Ladder.Count) throw l.Fail("step " + local.Step + " isn't on the " + role.Id + " ladder");
                var p = l.Object("personality");
                if (p != null)
                {
                    foreach (var trait in CastTraits.All)
                    {
                        var v = p.Double(trait);
                        if (!v.HasValue) continue;
                        if (v < 0 || v > 1) throw p.Fail(trait + " isn't within 0-1");
                        local.Personality[trait] = v.Value;
                    }

                    p.Done();
                }

                l.String("note");
                l.Done();
                data.Locals.Add(local);
            }

            if (data.Names.First.Count == 0 || data.Names.Last.Count == 0 || data.Names.BandWords.Count == 0 || data.Names.BandNouns.Count == 0)
                throw n.Fail("every name list needs names");
            root.Done();
            if (data.Roles.Count == 0) throw root.Fail("needs roles");
            return data;
        }

        // ---- real_artists.json (written by band-career/artist-rating/import_artists.py) ----

        /// <summary>The real artists. Null or empty text (the file isn't written yet) = none: events about real artists simply aren't eligible.</summary>
        public static List<RealArtistDef> RealArtists(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return new List<RealArtistDef>();
            var root = JObject.Parse(json);
            var list = new List<RealArtistDef>();
            foreach (var t in root["artists"] as JArray ?? new JArray())
            {
                var a = t.ToObject<RealArtistDef>();
                var where = "real_artists.json " + (a?.Name ?? a?.Key ?? "(no name)");
                if (a == null || string.IsNullOrWhiteSpace(a.Key)) throw new EventDataException(where + ": needs a key");
                if (list.Any(x => x.Key == a.Key)) throw new EventDataException(where + ": key '" + a.Key + "' twice");
                a.Aliases = (a.Aliases ?? new List<string>()).Select(SongKey.Normalize).Where(x => x.Length > 0).Distinct().ToList();
                a.Events ??= new List<string>();
                a.Affinities ??= new Dictionary<string, int>();
                a.Credibility ??= new Dictionary<string, int>();
                a.CrossScene ??= new List<string>();
                a.KnownIn = (a.KnownIn ?? new List<string>()).Select(x => x.ToLowerInvariant()).ToList();
                a.Branches ??= new List<string>();
                a.Era ??= new RealArtistEra();
                a.Overridden ??= new List<string>();
                foreach (var role in a.Events)
                    if (!EventVocabulary.ArtistRoles.Contains(role)) throw new EventDataException(where + ": unknown role '" + role + "'");
                if (a.Stature < 1 || a.Stature > 5) throw new EventDataException(where + ": stature " + a.Stature + " isn't 1-5");
                if (a.SoundLeaning < 0 || a.SoundLeaning > 10) throw new EventDataException(where + ": soundLeaning " + a.SoundLeaning + " isn't 0-10");
                if (a.Acclaim < 0 || a.Acclaim > 3 || a.Openness < 0 || a.Openness > 3)
                    throw new EventDataException(where + ": acclaim and openness are 0-3");
                if (a.Affinities.Values.Concat(a.Credibility.Values).Any(v => v < 0 || v > 3))
                    throw new EventDataException(where + ": affinities and credibility are 0-3");
                list.Add(a);
            }

            return list;
        }

        /// <summary>The scope a world's events data is checked against.</summary>
        public static CompileScope ScopeFor(IEnumerable<SceneDef> scenes, IEnumerable<AttributeDef> attributes, Tuning tuning, CastData cast) =>
            new CompileScope
            {
                SceneIds = scenes.Select(s => s.Id).ToList(), AttributeIds = attributes.Select(x => x.Id).ToList(), Tuning = tuning,
                Cast = cast ?? CastData.Empty,
            };
    }
}
