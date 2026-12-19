using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RefillBookEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Refill Book";

        public RefillBookEffect()
            : base(Name, false)
        {
        }

        public RefillBookEffect(SorcererStreetBattleParams Params)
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

            int RemainingCards = SpellContext.Target.ListRemainingCardInDeck.Count;
            int OriginalCards = SpellContext.Target.ListCardInDeck.Count;

            long DrawValue = SpellBoardValue.GetExpectedDrawValue(SpellContext.Target.ListCardInDeck);
            long BoardGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, Math.Max(0, Math.Min(6, OriginalCards) - RemainingCards) * DrawValue / 2);
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Owner.Refill(Params);
            return "Refill Book";
        }

        protected override BaseEffect DoCopy()
        {
            return new RefillBookEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
