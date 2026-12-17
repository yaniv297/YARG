using System;

namespace BandCareer.Sim
{
    public sealed partial class Career
    {
        /// <summary>
        /// Whether there's anything on the merch table: T-shirts the band has had made, or a record that's out (Yaniv,
        /// 2026-12-17: "we do not have shirts or records yet. Merchandise will also cost money to make").
        /// </summary>
        public bool HasMerch(CareerState state) => Deals.HasMerch(World, state);

        /// <summary>Has the band's T-shirts made. Once is enough: more are printed out of what they sell for.</summary>
        public Outcome<bool> MakeShirts(CareerState state)
        {
            if (state.ShirtsMadeOn.HasValue) throw new InvalidOperationException("the band already has T-shirts");
            if (Money.Available(state) < Tuning.Money.ShirtsCost) throw new InvalidOperationException("not enough money for T-shirts");
            var next = state.Clone();
            Money.Spend(next, LedgerKinds.Shirts, Tuning.Money.ShirtsCost, "T-shirts");
            next.ShirtsMadeOn = next.Today;
            return new Outcome<bool>(next, true);
        }
    }
}
