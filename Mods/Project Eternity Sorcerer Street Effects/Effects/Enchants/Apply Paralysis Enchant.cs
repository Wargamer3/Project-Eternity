using System;

using System.IO;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // The creature cannot use items or abilities, but still receives Boost and Global Ability effects from other creatures.
    public sealed class ApplyParalysisEnchantEffect : SorcererStreetCreatureEffect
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

        protected override bool PreviewCreatureForAI()
        {
            AIExpectedCreatureState ExpectedCreatureState = Params.AISpellPreview.ExpectedCreatureState;
            int SkillPenalty = Math.Min(30, ExpectedCreatureState.Creature.ListActiveSkill.Count * 10);
            long ItemPenalty = SpellBoardValue.GetHandCost(ExpectedCreatureState.Territory.PlayerOwner, null, ItemCard.ItemCardType);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, -SkillPenalty, -Convert.ToInt32(ItemPenalty / 2)));
            return true;
        }


        protected override string DoExecuteEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext);
            Texture2D Icon = IconHolder.Icons.sprCreatureParalysis;
            Target.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new SetEnchantParalysisEffect(Params), Icon);
            Target.ApplyEnchantParalysis();
            Params.GlobalContext.QueueCreatureStatus(Target, "Sorcerer Street/Paralysis Ability 3D");
            return "Paralysis";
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
