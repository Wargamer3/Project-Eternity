using System;

using System.IO;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // The creature cannot use items or abilities, but still receives Boost and Global Ability effects from other creatures.
    public sealed class ApplyParalysisEnchantEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Apply Paralysis Enchant";

        public ApplyParalysisEnchantEffect()
            : this(null)
        {
        }

        public ApplyParalysisEnchantEffect(SorcererStreetBattleParams Params)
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

            int SkillPenalty = Math.Min(30, ExpectedCreatureState.Creature.ListActiveSkill.Count * 10);
            long ItemPenalty = SpellBoardValue.GetHandCost(ExpectedCreatureState.Owner, null, ItemCard.ItemCardType);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -SkillPenalty, -Convert.ToInt32(ItemPenalty / 2)));
            return true;
        }


        protected override string DoExecuteSorcererStreetEffect()
        {
            ParalyzeCreature(Params, EnchantHelper.GetCreatureEnchantTarget(LocalContext), -1, 0);
            return "Afflicted with \"Paralysis\"";
        }

        public static void ParalyzeCreature(SorcererStreetBattleParams Params, CreatureCard Target, int CreatureOwnerIndex, int DurationInTurns)
        {
            SetEnchantParalysisEffect Paralysis = new SetEnchantParalysisEffect(Params);
            if (DurationInTurns > 0)
            {
                Paralysis.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns + CreatureOwnerIndex;
                Paralysis.Lifetime[0].LifetimeTypeValue = DurationInTurns;
                Paralysis.Lifetime[0].Lifetime = DurationInTurns;
            }

            Target.Enchant = EnchantHelper.CreatePassiveEnchant(Name, Paralysis, IconHolder.Icons.sprCreatureParalysis);
            Target.ApplyEnchantParalysis();
        }

        protected override BaseEffect DoCopy()
        {
            ApplyParalysisEnchantEffect NewEffect = new ApplyParalysisEnchantEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
