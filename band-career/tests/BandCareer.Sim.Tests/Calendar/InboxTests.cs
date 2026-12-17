using BandCareer.Sim;
using NUnit.Framework;

namespace BandCareer.Sim.Tests
{
    public class InboxTests
    {
        private static CareerState WithMessages(Career c)
        {
            var s = TestWorld.NewBand(c);
            s.Inbox.Clear();
            s.Inbox.Add(new Message { Id = 9001, Date = s.Today, Title = "One" });
            s.Inbox.Add(new Message { Id = 9002, Date = s.Today, Title = "Two" });
            return s;
        }

        [Test] public void OnlyTheMessageThatWasReadIsMarked()
        {
            var c = TestWorld.Career();
            var s = WithMessages(c);
            var r = c.MarkRead(s, 9002);
            Assert.That(r.Value, Is.True);
            Assert.That(r.State.Inbox[0].Read, Is.False);
            Assert.That(r.State.Inbox[1].Read, Is.True);
            Assert.That(s.Inbox[1].Read, Is.False, "the state it was given stays as it was");
        }

        [Test] public void AnUnknownOrAlreadyReadMessageChangesNothing()
        {
            var c = TestWorld.Career();
            var s = WithMessages(c);
            s.Inbox[0].Read = true;
            var before = s.ToJson();
            foreach (int id in new[] { 9001, 12345 })
            {
                var r = c.MarkRead(s, id);
                Assert.That(r.Value, Is.False);
                Assert.That(r.State.ToJson(), Is.EqualTo(before));
            }
        }

        [Test] public void EveryMessageCanBeMarkedAtOnce()
        {
            var c = TestWorld.Career();
            var s = WithMessages(c);
            s.Inbox[0].Read = true;
            var r = c.MarkAllRead(s);
            Assert.That(r.Value, Is.EqualTo(1), "only the new one counts");
            Assert.That(r.State.Inbox.TrueForAll(m => m.Read), Is.True);
            Assert.That(s.Inbox[1].Read, Is.False, "the state it was given stays as it was");
            Assert.That(c.MarkAllRead(r.State).Value, Is.Zero);
        }
    }
}
