using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature is no longer fatigued.
    /// </summary>
    public sealed class EndFatigueEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street End Fatigue";

        public EndFatigueEffect()
            : this(null)
        {
        }

        public EndFatigueEffect(SorcererStreetBattleParams Params)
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
            AIExpectedCreatureState ExpectedCreatureState = Params.AIEffectPreview.ExpectedCreatureState;
            if (Params.AIEffectPreview.SpellContext == null || ExpectedCreatureState == null)
            {
                return false;
            }

            if (ExpectedCreatureState.Creature.IsFatigued)
            {
                long CommandValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(Params.AIEffectPreview.SpellContext, FatigueCreatureEffect.GetCommandValueAI(ExpectedCreatureState.Territory));
                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(CommandValue);
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.IsFatigued = false;
            return "No longer fatigued";
        }

        protected override BaseEffect DoCopy()
        {
            return new EndFatigueEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
