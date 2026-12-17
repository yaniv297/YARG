using System.Linq;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>Marks a message as read. The value is whether anything changed: false for a message that isn't there or was read already.</summary>
        public Outcome<bool> MarkRead(CareerState state, int messageId)
        {
            int at = state.Inbox.FindIndex(m => m.Id == messageId);
            if (at < 0 || state.Inbox[at].Read) return new Outcome<bool>(state, false);

            var next = state.Clone();
            next.Inbox[at].Read = true;
            return new Outcome<bool>(next, true);
        }

        /// <summary>Marks every message as read. The value is how many were new.</summary>
        public Outcome<int> MarkAllRead(CareerState state)
        {
            int unread = state.Inbox.Count(m => !m.Read);
            if (unread == 0) return new Outcome<int>(state, 0);

            var next = state.Clone();
            foreach (var message in next.Inbox) message.Read = true;
            return new Outcome<int>(next, unread);
        }
    }
}
