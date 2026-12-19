using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Prevents target enemy Player from using creature cards for 2 rounds.
    public sealed class EnchantSilenceEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Silence";

        private int _Duration = 2;

        public EnchantSilenceEffect()
            : base(Name, false)
        {
        }

        public EnchantSilenceEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _Duration = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_Duration);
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
            int Effectiveness = Params.AIEffectPreview.SpellUserPreferences.SpellEffectiveness;
            if (SpellContext.Target.TeamIndex != SpellContext.SpellUser.TeamIndex && SpellContext.Target.GetHandCardCount(CreatureCard.CreatureCardType) <= Effectiveness / 2)
            {
                Params.AIEffectPreview.TargetExcludedByAI = true;
            }

            long SummonCost = SpellBoardValue.GetHandCost(SpellContext.Target, SpellContext.CastingCard, CreatureCard.CreatureCardType);
            int VacantLand = 0;
            foreach (Area ActiveArea in Params.Map.ListArea)
            {
                foreach (TerrainSorcererStreet Territory in ActiveArea.ListTerrainInArea)
                {
                    if (Territory is ElementalTerrain && Territory.PlayerOwner == null)
                    {
                        VacantLand++;
                    }
                }
            }

            long BoardGoldValue = SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, -SummonCost * Math.Min(VacantLand, _Duration));
            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(BoardGoldValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCardUseLimitEffect Restriction = new CreatureCardUseLimitEffect(Params);
            Restriction.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            Restriction.Lifetime[0].LifetimeTypeValue = _Duration;
            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetOnCreateRequirement(Params), Restriction, IconHolder.Icons.sprPlayerSilence);

            return "Silence";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSilenceEffect NewEffect = new EnchantSilenceEffect(Params);
            NewEffect._Duration = _Duration;

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantSilenceEffect SourceEffect = (EnchantSilenceEffect)Copy;
            _Duration = SourceEffect._Duration;
        }

        #region Properties

        [Category("Enchant")]
        [Description("Number of turns the target cannot use creature cards.")]
        [DefaultValue(2)]
        public int Duration
        {
            get
            {
                return _Duration;
            }
            set
            {
                _Duration = value;
            }
        }

        #endregion
    }
}
