using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //The player's next turn is skipped.
    public sealed class EnchantBindEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Bind";

        public EnchantBindEffect()
            : base(Name, false)
        {
        }

        public EnchantBindEffect(SorcererStreetBattleParams Params)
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
            Player.PlayerAbilities TargetAbilities = SpellContext.Target.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            decimal MovementValue = Params.AIEffectPreview.GetMovementForecastForAI(Params.Map, SpellContext.Target).GetExpectedRollValue(TargetAbilities);
            long SkippedTurnValue = SpellBoardValue.GetExpectedDrawValue(SpellContext.Target.ListRemainingCardInDeck) + decimal.ToInt64(decimal.Truncate(MovementValue));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -SkippedTurnValue));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            TurnSkipEffect SkippedTurn = new TurnSkipEffect(Params);
            SkippedTurn.Lifetime[0].LifetimeType = EnchantHelper.NextMoveLifetimeType;
            SkippedTurn.Lifetime[0].LifetimeTypeValue = 1;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreatePassiveEnchant(Name, SkippedTurn, IconHolder.Icons.sprPlayerImprisonment);
            return "Bind";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantBindEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
