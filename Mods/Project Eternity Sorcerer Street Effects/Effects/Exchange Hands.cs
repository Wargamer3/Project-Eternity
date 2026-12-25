using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The spell user and target player exchange their hands.
    public sealed class ExchangeHandsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Exchange Hands";

        public ExchangeHandsEffect()
            : base(Name, false)
        {
        }

        public ExchangeHandsEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void Save(BinaryWriter BW)
        {
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            if (Params.AIEffectPreview.SpellContext == null)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            long GainedValue = GetHandValueForAI(SpellContext.Target, SpellContext) - GetHandValueForAI(SpellContext.SpellUser, SpellContext);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(GainedValue - SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, GainedValue));
            return true;
        }

        private static long GetHandValueForAI(Player HandOwner, SpellActivationContext SpellContext)
        {
            long HandValue = 0;
            foreach (Card HandCard in HandOwner.ListCardInHand)
            {
                if (HandCard != SpellContext.CastingCard)
                {
                    HandValue += SpellBoardValue.GetHandCardValueForAI(HandCard, HandOwner, SpellContext.SpellUser);
                }
            }

            return HandValue;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            Player SpellUser = LocalContext.SpellContext.SpellUser;
            Player OtherPlayer = LocalContext.SelfCreature.Owner;
            List<Card> ListSpellUserCard = new List<Card>(SpellUser.ListCardInHand);

            SpellUser.ListCardInHand.Clear();
            SpellUser.ListCardInHand.AddRange(OtherPlayer.ListCardInHand);
            OtherPlayer.ListCardInHand.Clear();
            OtherPlayer.ListCardInHand.AddRange(ListSpellUserCard);
            return "Exchange hands";
        }

        protected override BaseEffect DoCopy()
        {
            return new ExchangeHandsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
