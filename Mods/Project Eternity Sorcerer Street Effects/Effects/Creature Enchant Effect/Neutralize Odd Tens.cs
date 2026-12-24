using System.IO;
using ProjectEternity.Core.Item;
using static ProjectEternity.Core.Operators;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ActionPanelBattleAttackDamagePhase;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    //Neutralizes 10-19, 30-39, 50-59... damage from everything but scrolls.
    public sealed class NeutralizeOddTensEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Neutralize Odd Tens";

        public NeutralizeOddTensEffect()
            : base(Name, false)
        {
        }

        public NeutralizeOddTensEffect(SorcererStreetBattleParams Params)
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

            ++ExpectedCreatureState.DefenseAbilityCount;
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CardAbilities Abilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            AttackTypes[] ArrayNeutralizeType = new AttackTypes[] { AttackTypes.NonScrolls };
            Abilities.ListNeutralization.Add(new DamageNeutralization(ArrayNeutralizeType, NumberTypes.Relative, "100", true));
            return "Neutralizes 10, 30, 50, 70 and 90";
        }

        protected override BaseEffect DoCopy()
        {
            return new NeutralizeOddTensEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
