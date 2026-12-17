using System;
using System.Globalization;
using Newtonsoft.Json;

namespace BandCareer.Sim
{
    /// <summary>
    /// A day in the career. Day 0 is Monday 1 January, Year 1. Real weekdays and months, shown as "Year N".
    /// </summary>
    [JsonConverter(typeof(GameDateJsonConverter))]
    public readonly struct GameDate : IEquatable<GameDate>, IComparable<GameDate>
    {
        private static readonly DateTime Epoch = new DateTime(2001, 1, 1); // a Monday

        public readonly int Day;

        public GameDate(int day) => Day = day;

        public DateTime Calendar => Epoch.AddDays(Day);
        public DayOfWeek Weekday => Calendar.DayOfWeek;
        public bool IsMonday => Weekday == DayOfWeek.Monday;
        public int Year => Calendar.Year - 2000;

        public GameDate AddDays(int days) => new GameDate(Day + days);
        public int DaysSince(GameDate earlier) => Day - earlier.Day;

        /// <summary>This day if it is a <paramref name="weekday"/>, else the next one.</summary>
        public GameDate OnOrAfter(DayOfWeek weekday) => AddDays(((int) weekday - (int) Weekday + 7) % 7);

        /// <summary>"Year 1 · Tue 13 June"</summary>
        public override string ToString()
        {
            var c = Calendar;
            return "Year " + Year + " · " + c.ToString("ddd d MMMM", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// The date as a person says it in a sentence: "Sunday 7 January", "Sunday 6 January next year", or with ", Year 4" when it's
        /// any other year than <paramref name="today"/>'s. For headings and lists use <see cref="ToString"/>.
        /// </summary>
        public string Spoken(GameDate today)
        {
            string day = Calendar.ToString("dddd d MMMM", CultureInfo.InvariantCulture);
            return Year == today.Year ? day : Year == today.Year + 1 ? day + " next year" : day + ", Year " + Year;
        }

        public bool Equals(GameDate other) => Day == other.Day;
        public override bool Equals(object obj) => obj is GameDate d && Equals(d);
        public override int GetHashCode() => Day;
        public int CompareTo(GameDate other) => Day.CompareTo(other.Day);
        public static bool operator ==(GameDate a, GameDate b) => a.Day == b.Day;
        public static bool operator !=(GameDate a, GameDate b) => a.Day != b.Day;
        public static bool operator <(GameDate a, GameDate b) => a.Day < b.Day;
        public static bool operator >(GameDate a, GameDate b) => a.Day > b.Day;
        public static bool operator <=(GameDate a, GameDate b) => a.Day <= b.Day;
        public static bool operator >=(GameDate a, GameDate b) => a.Day >= b.Day;
    }

    /// <summary>Saves a date as its plain day number; an unset optional date stays null.</summary>
    public sealed class GameDateJsonConverter : JsonConverter
    {
        public override bool CanConvert(System.Type objectType) => objectType == typeof(GameDate) || objectType == typeof(GameDate?);

        public override void WriteJson(JsonWriter writer, object value, JsonSerializer serializer)
        {
            if (value is GameDate d) writer.WriteValue(d.Day);
            else writer.WriteNull();
        }

        public override object ReadJson(JsonReader reader, System.Type objectType, object existingValue, JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                if (objectType == typeof(GameDate?)) return null;
                throw new JsonSerializationException("a date can't be null here");
            }

            return new GameDate(System.Convert.ToInt32(reader.Value, CultureInfo.InvariantCulture));
        }
    }
}
