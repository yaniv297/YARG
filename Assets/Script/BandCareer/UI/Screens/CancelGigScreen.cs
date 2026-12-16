using System.Collections.Generic;
using BandCareer.Sim;
using UnityEngine;
using YARG.Core.Input;
using YARG.Menu.Persistent;

namespace BandCareer.Game.UI
{
    /// <summary>Asks before a gig is cancelled, with what it costs the band.</summary>
    public sealed class CancelGigScreen : CareerScreen
    {
        private readonly Booking _booking;

        public override string Title => "Cancel this gig?";
        public override string Eyebrow => "Live";

        public CancelGigScreen(Booking booking) => _booking = booking;

        protected override void Build(RectTransform body)
        {
            var panel = Ui.Panel(body, "Panel");
            panel.Place(0f, 0f, 1100f, 420f);
            var stack = new CareerStack(panel, CareerTheme.PanelPadding, 36f, 1100f - 2f * CareerTheme.PanelPadding);
            string venue = CareerText.WhereName(_booking);
            stack.Eyebrow(CareerApp.LongDate(_booking.Date)).Title(venue);

            // What it would do, asked of the rules and thrown away.
            var result = CareerApp.Career.CancelBooking(CareerApp.State, _booking.Id).Value;
            stack.Body(result.Cost > 0
                ? "It's the day of the gig, so cancelling costs " + CareerApp.Money(result.Cost) + " and people will hear about it."
                : result.Late ? "It's the day of the gig, so people will hear about it." : "Cancelling now costs nothing.");
            stack.Body(venue + " won't book the band again until " + CareerApp.LongDate(result.RefuseUntil) + ".");
        }

        public override IEnumerable<CareerButton> Buttons()
        {
            yield return new CareerButton(MenuAction.Green, "CancelGig", Cancel);
        }

        private void Cancel()
        {
            CareerApp.Save.Run("cancel", s => CareerApp.Career.CancelBooking(s, _booking.Id));
            ToastManager.ToastInformation("Cancelled: " + CareerText.WhereName(_booking) + ", " + CareerApp.LongDate(_booking.Date) + ".");
            Host.Back();
        }
    }
}
