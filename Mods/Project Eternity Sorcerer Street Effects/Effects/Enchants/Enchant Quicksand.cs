using System;
using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Forces any Player that steps onto target territory to stop. Effect ends when triggered or after 2 rounds.
    public sealed class EnchantQuicksandEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Quicksand";
        private const int OwnLandsOnlyEffectiveness = 7;

        public EnchantQuicksandEffect()
            : base(Name, false)
        {
        }

        public EnchantQuicksandEffect(SorcererStreetBattleParams Params)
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

            AIEffectPreview Preview = Params.AIEffectPreview;
            if (Preview.SpellContext != null)
            {
                int Effectiveness = Preview.SpellUserPreferences.SpellEffectiveness;
                if (ExpectedCreatureState.LandLevel <= Effectiveness / 2 || (Effectiveness >= OwnLandsOnlyEffectiveness && ExpectedCreatureState.Owner != Preview.SpellContext.SpellUser))
                {
                    Preview.TargetExcludedByAI = true;
                }
            }

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.GetTollValue(Params.Map) * 2);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            ForceStopEffect Stop = new ForceStopEffect(Params);
            Stop.EndsWhenTriggered = true;

            Stop.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Stop.Lifetime[0].LifetimeTypeValue = 2;
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetEnchantPhaseRequirement(Params), Stop, IconHolder.Icons.sprCreatureQuicksand);

            return "Quicksand";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantQuicksandEffect NewEffect = new EnchantQuicksandEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
