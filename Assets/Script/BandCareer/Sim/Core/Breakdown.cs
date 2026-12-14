using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BandCareer.Sim
{
    /// <summary>
    /// The numbers behind a result, as a tree of labelled values. The designer view and GigSim print it;
    /// the player never sees it.
    /// </summary>
    public sealed class Breakdown
    {
        public string Label;
        public double Value;
        public string Note;
        public List<Breakdown> Parts = new List<Breakdown>();

        public Breakdown() { }

        public Breakdown(string label, double value = 0, string note = null)
        {
            Label = label;
            Value = value;
            Note = note;
        }

        public Breakdown Add(string label, double value, string note = null)
        {
            var part = new Breakdown(label, value, note);
            Parts.Add(part);
            return part;
        }

        public Breakdown Add(Breakdown part)
        {
            if (part != null) Parts.Add(part);
            return part;
        }

        public Breakdown Find(string label)
        {
            foreach (var p in Parts)
            {
                if (p.Label == label) return p;
            }

            return null;
        }

        public override string ToString()
        {
            var sb = new StringBuilder();
            Write(sb, 0);
            return sb.ToString();
        }

        private void Write(StringBuilder sb, int depth)
        {
            sb.Append(' ', depth * 2).Append(Label).Append(": ")
                .Append(Value.ToString("0.###", CultureInfo.InvariantCulture));
            if (!string.IsNullOrEmpty(Note)) sb.Append("  (").Append(Note).Append(')');
            sb.Append('\n');
            foreach (var p in Parts) p.Write(sb, depth + 1);
        }
    }
}
