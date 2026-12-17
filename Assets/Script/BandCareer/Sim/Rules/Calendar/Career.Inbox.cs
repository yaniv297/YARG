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
    }
}
