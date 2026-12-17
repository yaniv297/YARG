using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class SpokenDateTests
    {
        [TestCase(0, 6, "Sunday 7 January")]
        [TestCase(360, 370, "Sunday 6 January next year")]
        [TestCase(0, 735, "Monday 6 January, Year 3")]
        [TestCase(370, 6, "Sunday 7 January, Year 1")]
        public void ADateInASentence(int today, int day, string expected) =>
            Assert.That(new GameDate(day).Spoken(new GameDate(today)), Is.EqualTo(expected));
    }
}
