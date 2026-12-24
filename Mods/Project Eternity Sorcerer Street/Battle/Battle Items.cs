using System;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleItems
    {
        public sealed class BattleItemPayment
        {
            public readonly Player Owner;
            public readonly Card Item;
            public readonly int Cost;

            public BattleItemPayment(Player Owner, Card Item, SorcererStreetBattleContext Battle)
            {
                this.Owner = Owner;
                this.Item = Item;
                if (Item != null)
                {
                    Cost = Owner.GetFinalCardCost(Item, null, Battle);
                }
            }

            public BattleItemPayment(Player Owner, Card Item, int QuotedCost)
            {
                this.Owner = Owner;
                this.Item = Item;
                Cost = QuotedCost;
            }
        }

        private readonly SorcererStreetBattleContext Context;

        public BattleItems(SorcererStreetBattleContext Context)
        {
            this.Context = Context;
        }

        public void Reset()
        {
            Context.BattleItemsCommitted = false;
            Context.InvaderItemPayment = Context.DefenderItemPayment = null;
        }

        public bool CanEquipBattleItem(BattleCreatureInfo EquippingCreature, Card Item)
        {
            return CanEquipBattleItem(EquippingCreature, Item, out _);
        }

        public bool CanEquipBattleItem(BattleCreatureInfo EquippingCreature, Card Item, out bool InsufficientGold)
        {
            return EquippingCreature.Owner.CanEquipBattleItem(EquippingCreature.Creature, Item, Context.DefenderCreature.Creature, Context, out InsufficientGold);
        }

        public void ConfirmBattleItem(BattleCreatureInfo EquippingCreature, Card Item)
        {
            BattleItemPayment PreviousPayment = Context.DefenderItemPayment;
            if (EquippingCreature == Context.InvaderCreature)
            {
                PreviousPayment = Context.InvaderItemPayment;
            }

            if (Context.BattleItemsCommitted)
            {
                if (PreviousPayment != null && PreviousPayment.Item == Item && PreviousPayment.Owner == EquippingCreature.Owner)
                {
                    return;
                }
            }

            if (PreviousPayment != null && PreviousPayment.Item == Item && PreviousPayment.Owner == EquippingCreature.Owner)
            {
                return;
            }

            BattleItemPayment Payment = new BattleItemPayment(EquippingCreature.Owner, Item, Context);
            if (EquippingCreature == Context.InvaderCreature)
            {
                Context.InvaderItemPayment = Payment;
            }
            else
            {
                Context.DefenderItemPayment = Payment;
            }

            EquippingCreature.Item = Item;
        }

        public void RestoreBattleItemQuotes(int InvaderCost, int DefenderCost)
        {
            if (Context.BattleItemsCommitted)
            {
                return;
            }

            BattleItemPayment InvaderQuote = new BattleItemPayment(Context.InvaderCreature.Owner, Context.InvaderCreature.Item, InvaderCost);
            BattleItemPayment DefenderQuote = new BattleItemPayment(Context.DefenderCreature.Owner, Context.DefenderCreature.Item, DefenderCost);
            Context.InvaderItemPayment = InvaderQuote;
            Context.DefenderItemPayment = DefenderQuote;
        }

        public void CommitBattleItems()
        {
            if (Context.BattleItemsCommitted)
            {
                return;
            }

            BattleItemPayment InvaderPayment = Context.InvaderItemPayment;
            if (InvaderPayment == null)
            {
                InvaderPayment = new BattleItemPayment(Context.InvaderCreature.Owner, Context.InvaderCreature.Item, Context);
            }

            BattleItemPayment DefenderPayment = Context.DefenderItemPayment;
            if (DefenderPayment == null)
            {
                DefenderPayment = new BattleItemPayment(Context.DefenderCreature.Owner, Context.DefenderCreature.Item, Context);
            }

            PayBattleItems(InvaderPayment, DefenderPayment);
            Context.InvaderItemPayment = InvaderPayment;
            Context.DefenderItemPayment = DefenderPayment;
            Context.BattleItemsCommitted = true;
        }

        private static void PayBattleItems(BattleItemPayment InvaderPayment, BattleItemPayment DefenderPayment)
        {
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

        public bool GivesCreatureStats(BattleCreatureInfo ItemHolder)
        {
            return ItemHolder.Item is CreatureCard && Context.CanUseBattleEffects && ItemHolder.FinalHP > 0 && !ItemHolder.DisplacedFromBattle
                && !SorcererStreetBattleContext.IsBattleParalyzed(ItemHolder);
        }

        public void AddCreatureStats(BattleCreatureInfo ItemHolder)
        {
            if (!GivesCreatureStats(ItemHolder))
            {
                return;
            }

            CreatureCard SupportingCreature = ItemHolder.Item as CreatureCard;
            ItemHolder.BonusST += SupportingCreature.OriginalST;
            ItemHolder.BonusHP += SupportingCreature.OriginalMaxHP;
        }

        public bool CanRecycleEquippedItem(BattleCreatureInfo ItemHolder)
        {
            if (Context.EffectActivationPhase != SorcererStreetBattleContext.EffectActivationPhases.Battle || !Context.CanUseBattleEffects || Context.ActiveSkillActivation == null
                || Context.ActiveSkillSource == null || ItemHolder == null || ItemHolder.FinalHP <= 0 || ItemHolder.DisplacedFromBattle
                || ItemHolder.Item == null || ItemHolder.Owner == null || ItemHolder.PendingReturnToHand
                || ItemHolder.DefeatReturnSucceeded)
            {
                return false;
            }

            return Context.SkillActivation.HasCurrentSkillActivation(ItemHolder);
        }
    }
}
