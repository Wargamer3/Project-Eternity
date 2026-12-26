using System;
using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Effects;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Protection: Transforms into Tyrannosaurus for 3 rounds.
    public sealed class EnchantMesozoicSongEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Mesozoic Song";


        private string _CreaturePath = string.Empty;

        public EnchantMesozoicSongEffect()
            : base(Name, false)
        {
        }

        public EnchantMesozoicSongEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            CreaturePath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(CreaturePath);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            // The enchantment already on a player is estimated with the effect as it is before its settings are read, so without a creature.
            if (Params.AIEffectPreview.SpellContext == null || CreaturePath.Length == 0)
            {
                return false;
            }

            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            CreatureCard Replacement = new CreatureCard(CreaturePath, null, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            long Gain = 0;

            foreach (TerrainSorcererStreet ActiveTerritory in SpellContext.Target.ListSummonedCreature)
            {
                AIExpectedCreatureState Defender = new AIExpectedCreatureState(ActiveTerritory);
                Gain += Defender.EstimateBattleStatChangeInGold(Params.Map, Replacement.CurrentHP - Defender.HP, Replacement.CurrentST - Defender.ST);
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(SpellBoardValue.GetTargetGoldEstimateForSpellUser(SpellContext, Gain));
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            TransformCreatureEffect NewTransformCreatureEffect = new TransformCreatureEffect(Params);
            NewTransformCreatureEffect.Lifetime[0].LifetimeType = SkillEffect.LifetimeTypeTurns;
            NewTransformCreatureEffect.Lifetime[0].LifetimeTypeValue = 3;
            NewTransformCreatureEffect.CreatureName = CreaturePath;
            NewTransformCreatureEffect.IsTemporary = true;

            Params.GlobalPlayerContext.ActivePlayer.Enchant = EnchantHelper.CreateEnchant(Name, new SorcererStreetPlayerTransformationRequirement(Params), NewTransformCreatureEffect, IconHolder.Icons.sprPlayerMesozoicSong);
            return "Mesozoic Song";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantMesozoicSongEffect NewEffect = new EnchantMesozoicSongEffect(Params) { CreaturePath = CreaturePath };

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            EnchantMesozoicSongEffect Source = (EnchantMesozoicSongEffect)Copy;
            CreaturePath = Source.CreaturePath;
        }

        #region Properties

        [Category("Transformation")]
        [Description("The path of the creature used as the replacement.")]
        [DefaultValue("")]
        public string CreaturePath
        {
            get
            {
                return _CreaturePath;
            }
            set
            {
                _CreaturePath = value;
            }
        }

        #endregion
    }
}
