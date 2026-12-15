using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace BandCareer.Sim
{
    /// <summary>A problem in an events data file. The message names the archetype (or role, artist, media) and what's wrong.</summary>
    public sealed class EventDataException : Exception
    {
        public EventDataException(string message) : base(message)
        {
        }
    }

    /// <summary>
    /// A strict reader over one JSON object of the events data (an archetype, a condition's arguments, a selector's). It remembers
    /// what was read, so <see cref="Done"/> refuses a key nobody asked for: a typo fails the load instead of being ignored.
    /// </summary>
    public sealed class DataArgs
    {
        private readonly JObject _o;
        private readonly HashSet<string> _read = new HashSet<string>();

        /// <summary>Where this object is, for messages ("archetype support-slot, condition gigsPlayed").</summary>
        public string Where { get; }

        public DataArgs(JToken token, string where)
        {
            Where = where;
            if (token == null || token.Type == JTokenType.Null) _o = new JObject();
            else if (token is JObject o) _o = o;
            else throw Fail("expected an object, got " + token.Type);
        }

        public JObject Raw => _o;

        public EventDataException Fail(string what) => new EventDataException(Where + ": " + what);

        public bool Has(string key) => _o.Property(key) != null && _o[key].Type != JTokenType.Null;

        public JToken Token(string key)
        {
            _read.Add(key);
            return Has(key) ? _o[key] : null;
        }

        public string String(string key, string def = null)
        {
            var t = Token(key);
            if (t == null) return def;
            if (t.Type != JTokenType.String) throw Fail(key + " should be text");
            return (string) t;
        }

        public string Required(string key)
        {
            var v = String(key);
            if (string.IsNullOrWhiteSpace(v)) throw Fail("needs " + key);
            return v;
        }

        /// <summary>A text value that must be one of <paramref name="allowed"/>.</summary>
        public string OneOf(string key, IEnumerable<string> allowed, string def = null)
        {
            var v = String(key, def);
            if (v != null && !allowed.Contains(v)) throw Fail("unknown " + key + " '" + v + "' (one of " + string.Join(", ", allowed) + ")");
            return v;
        }

        public double? Double(string key)
        {
            var t = Token(key);
            if (t == null) return null;
            if (t.Type != JTokenType.Float && t.Type != JTokenType.Integer) throw Fail(key + " should be a number");
            return (double) t;
        }

        public double Double(string key, double def) => Double(key) ?? def;

        public int? Int(string key)
        {
            var t = Token(key);
            if (t == null) return null;
            if (t.Type != JTokenType.Integer) throw Fail(key + " should be a whole number");
            return (int) t;
        }

        public int Int(string key, int def) => Int(key) ?? def;

        public bool? Bool(string key)
        {
            var t = Token(key);
            if (t == null) return null;
            if (t.Type != JTokenType.Boolean) throw Fail(key + " should be true or false");
            return (bool) t;
        }

        public bool Bool(string key, bool def) => Bool(key) ?? def;

        /// <summary>A list of text values; a single text value counts as a list of one.</summary>
        public List<string> Strings(string key)
        {
            var t = Token(key);
            if (t == null) return new List<string>();
            if (t.Type == JTokenType.String) return new List<string> { (string) t };
            if (t is JArray a && a.All(x => x.Type == JTokenType.String)) return a.Select(x => (string) x).ToList();
            throw Fail(key + " should be a list of text");
        }

        /// <summary>A [min, max] pair of numbers.</summary>
        public double[] Range(string key)
        {
            var t = Token(key);
            if (t == null) return null;
            if (t is JArray a && a.Count == 2 && a.All(x => x.Type == JTokenType.Float || x.Type == JTokenType.Integer))
            {
                var r = new[] { (double) a[0], (double) a[1] };
                if (r[0] > r[1]) throw Fail(key + " has min above max");
                return r;
            }

            throw Fail(key + " should be [min, max]");
        }

        public DataArgs Object(string key) => Has(key) ? new DataArgs(Token(key), Where + ", " + key) : Mark(key);

        public List<JToken> Array(string key)
        {
            var t = Token(key);
            if (t == null) return new List<JToken>();
            if (t is JArray a) return a.ToList();
            throw Fail(key + " should be a list");
        }

        private DataArgs Mark(string key)
        {
            _read.Add(key);
            return null;
        }

        /// <summary>Refuses any key that wasn't read.</summary>
        public void Done()
        {
            var extra = _o.Properties().Select(p => p.Name).Where(n => !_read.Contains(n)).ToList();
            if (extra.Count > 0) throw Fail("unknown " + (extra.Count == 1 ? "field '" + extra[0] + "'" : "fields " + string.Join(", ", extra)));
        }
    }
}
