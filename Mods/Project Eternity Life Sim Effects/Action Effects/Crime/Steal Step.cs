using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The thief walks up to someone who isn't on guard, and slips a hand in their pocket.
    public sealed class StealStep : LifeSimStep
    {
        private const double StealSeconds = 1d;

        private readonly PlayerCharacter Victim;
        // Null for the coins of the purse.
        private readonly Item WantedItem;
        private readonly TheftRules Rules;

        public StealStep(PlayerCharacter Owner, PlayerCharacter Victim, Item WantedItem, TheftRules Rules)
            : base(TheftRules.ActionName, Owner, StealSeconds)
        {
            this.Victim = Victim;
            this.WantedItem = WantedItem;
            this.Rules = Rules;
        }

        public void Order()
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            if (!LifePlan.AppendMeetingTravel(Owner, Victim, ListStep))
            {
                Owner.Logs.AddLog(Owner.Name + " can't get to " + Victim.Name + ".");
                return;
            }

            ListStep.Add(this);
            Owner.Orders.GiveOrder(TheftRules.ActionName, StanceSequence.Splice(Owner.Movement.CurrentPose, ListStep));
        }

        public override bool Update(GameTime gameTime)
        {
            if (!SocialStep.CanMeet(Owner, Victim) || !SocialStep.InReach(Owner, Victim))
            {
                Owner.Logs.AddLog(Victim.Name + " is out of reach.");
                return false;
            }

            return base.Update(gameTime);
        }

        protected override void OnFinished()
        {
            if (!SocialStep.CanMeet(Owner, Victim) || !SocialStep.InReach(Owner, Victim))
            {
                return;
            }

            string Text = Victim.Name + " notices the hand of " + Owner.Name + ".";
            if (Rules.Steal(Owner, Victim))
            {
                Text = Take();
            }

            Owner.Logs.AddLog(Text);
            TownLife.ShowMessage(Owner, Text);
        }

        private string Take()
        {
            if (WantedItem == null)
            {
                int Coins = Victim.Inventory.GetCarriedCoins();
                if (!Owner.Inventory.SetCarriedCoins(Owner.Inventory.GetCarriedCoins() + Coins))
                {
                    return Owner.Name + " can't carry more coins.";
                }

                Victim.Inventory.SetCarriedCoins(0);
                Owner.StolenGoods.Coins += Coins;
                return Owner.Name + " steals " + Coins + " coins from " + Victim.Name + ".";
            }

            ItemInfo StolenItem = new ItemInfo(WantedItem, 1);
            if (!Owner.Inventory.CanAddItem(StolenItem) || !Victim.Inventory.ConsumeOne(WantedItem))
            {
                return Owner.Name + " can't carry it.";
            }

            Owner.Inventory.AddItem(StolenItem);
            Owner.StolenGoods.ListItem.Add(WantedItem);
            return Owner.Name + " steals " + WantedItem.Name + " from " + Victim.Name + ".";
        }

        public override void OnCancel()
        {
        }

        protected override AutomatedAction Copy()
        {
            return new StealStep(Owner, Victim, WantedItem, Rules);
        }
    }
}
