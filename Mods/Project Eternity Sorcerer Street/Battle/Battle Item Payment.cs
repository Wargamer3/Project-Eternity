using System;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>The gold a combatant pays to equip a battle item, including a simulated payment that does not spend the live player's gold.</summary>
    public sealed class BattleItemPayment
    {
        public Player Owner { get; }
        public Card Item { get; }
        public int Cost { get; }
        internal BattleItemPayment(Player Owner, Card Item, int? QuotedCost = null, SorcererStreetBattleContext Battle = null)
        {
            this.Owner = Owner;
            this.Item = Item;
            if (Item != null && Owner == null)
            {
                throw new InvalidOperationException("A selected battle item requires its owner.");
            }

            if (QuotedCost.HasValue)
            {
                Cost = QuotedCost.Value;
            }
            else if (Item == null)
            {
                Cost = 0;
            }
            else
            {
                Cost = Owner.GetFinalCardCost(Item, null, Battle);
            }

            if (Cost < 0)
            {
                throw new InvalidOperationException("A battle item cannot have a negative payment.");
            }

            if (Item == null && Cost != 0)
            {
                throw new InvalidOperationException("An absent item cannot have a payment.");
            }
        }

        internal static void Pay(BattleCreatureInfo Invader, BattleCreatureInfo Defender, BattleItemPayment InvaderPayment, BattleItemPayment DefenderPayment, bool Simulation)
        {
            ValidateBattleItemSelection(Invader, InvaderPayment, Simulation);
            ValidateBattleItemSelection(Defender, DefenderPayment, Simulation);
            if (InvaderPayment.Item != null && InvaderPayment.Item == DefenderPayment.Item)
            {
                throw new InvalidOperationException("One card cannot equip both combatants.");
            }

            bool InvaderUsesItem = InvaderPayment.Item != null;
            bool DefenderUsesItem = DefenderPayment.Item != null;
            bool SameOwner = InvaderUsesItem && DefenderUsesItem && InvaderPayment.Owner == DefenderPayment.Owner;
            long InvaderCost = InvaderPayment.Cost;
            long DefenderCost = DefenderPayment.Cost;
            if (SameOwner)
            {
                InvaderCost += DefenderCost;
            }

            long InvaderBalance = 0;
            if (InvaderUsesItem)
            {
                InvaderBalance = InvaderPayment.Owner.Gold - InvaderCost;
            }
            long DefenderBalance = 0;
            if (DefenderUsesItem && !SameOwner)
            {
                DefenderBalance = DefenderPayment.Owner.Gold - DefenderCost;
            }

            if (!Simulation && (InvaderBalance < 0 || DefenderBalance < 0))
            {
                throw new InvalidOperationException("The owner can no longer afford the confirmed battle items.");
            }

            int InvaderGoldAfterPayment = Convert.ToInt32(InvaderBalance);
            int DefenderGoldAfterPayment = Convert.ToInt32(DefenderBalance);
            if (InvaderUsesItem)
            {
                InvaderPayment.Owner.Gold = InvaderGoldAfterPayment;
                InvaderPayment.Owner.ListCardInHand.Remove(InvaderPayment.Item);
            }
            if (DefenderUsesItem)
            {
                if (!SameOwner)
                {
                    DefenderPayment.Owner.Gold = DefenderGoldAfterPayment;
                }
                DefenderPayment.Owner.ListCardInHand.Remove(DefenderPayment.Item);
            }
        }

        private static void ValidateBattleItemSelection(BattleCreatureInfo Combatant, BattleItemPayment Payment, bool Simulation)
        {
            if (Combatant.Owner != Payment.Owner || Combatant.Item != Payment.Item)
            {
                throw new InvalidOperationException("A confirmed battle selection changed before commitment.");
            }
            if (!Simulation && Payment.Item != null && !Payment.Owner.ListCardInHand.Contains(Payment.Item))
            {
                throw new InvalidOperationException("The confirmed item is no longer in its owner's hand.");
            }
        }
    }
}
