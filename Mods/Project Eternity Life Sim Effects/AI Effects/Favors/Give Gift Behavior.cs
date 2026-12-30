using System.Collections.Generic;
using System.ComponentModel;
using System.IO;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// In a town that reveres the household, a resident gives a little something to a character who comes by.
    /// </summary>
    public sealed class GiveGiftBehavior : ReactionBehavior
    {
        private const string GiveGiftGoalName = "Give";
        private const string GiveGiftBehaviorName = "Give Gift";

        private int _Coins = 5;

        public GiveGiftBehavior()
            : base(GiveGiftGoalName, GiveGiftBehaviorName)
        {
        }

        public override AIBehavior Copy()
        {
            GiveGiftBehavior Clone = new GiveGiftBehavior();
            CopyReaction(Clone);
            Clone._Coins = _Coins;
            return Clone;
        }

        public override void WriteConfiguration(BinaryWriter BW)
        {
            base.WriteConfiguration(BW);
            BW.Write(_Coins);
        }

        public override void ReadConfiguration(BinaryReader BR)
        {
            base.ReadConfiguration(BR);
            _Coins = BR.ReadInt32();
        }

        public override void UpdatePrecondition(string Event, NavMapGameManager Map)
        {
            EligibilityWeight = 0;
            TownPerson Resident = WorkSchedule.GetPerson(Params.Owner);
            if (Resident != null && Resident.Town >= 0 && TownLife.Book.Towns[Resident.Town].Reputation.GetTier() == ReputationTier.Tiers.Revered
                && Params.Owner.Inventory.GetCarriedCoins() >= _Coins)
            {
                base.UpdatePrecondition(Event, Map);
            }
        }

        public override List<AutomatedAction> GetAIExecutionPlan(NavMapGameManager Map)
        {
            List<AutomatedAction> ListStep = new List<AutomatedAction>();
            PlayerCharacter Giver = Params.Owner;
            PlayerCharacter SeenPerson = GetSeenPerson();
            if (SeenPerson != null && SeenPerson.Inventory.SetCarriedCoins(SeenPerson.Inventory.GetCarriedCoins() + _Coins))
            {
                Giver.Inventory.SetCarriedCoins(Giver.Inventory.GetCarriedCoins() - _Coins);
                TownLife.TellPlayers(Giver.Name + " gives " + _Coins + " coins to " + SeenPerson.Name + ".");
                ListStep.Add(CreateReaction(SeenPerson));
            }

            return ListStep;
        }

        protected override bool ReactsTo(Attitudes Attitude)
        {
            return Attitude == Attitudes.Helpful;
        }

        #region Properties

        [Category("Gift")]
        [Description("How many coins the resident gives.")]
        [DefaultValue(5)]
        public int Coins
        {
            get
            {
                return _Coins;
            }

            set
            {
                _Coins = value;
            }
        }

        #endregion
    }
}
