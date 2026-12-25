using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature never becomes fatigued.
    /// </summary>
    public sealed class VigorousEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Vigorous";
        private const int AIScore = 10;

        public VigorousEffect()
            : this(null)
        {
        }

        public VigorousEffect(SorcererStreetBattleParams Params)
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
            if (ExpectedCreatureState == null)
            {
                return false;
            }

            if (Params.Map.HasFatigueRule)
            {
                ExpectedCreatureState.SummonScore += AIScore;
                ExpectedCreatureState.ExchangeScore += AIScore;
                ExpectedCreatureState.HandKeepScore += AIScore;
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).Vigorous = true;
            return null;
        }

        protected override BaseEffect DoCopy()
        {
            return new VigorousEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
