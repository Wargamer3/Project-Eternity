using System.IO;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The creature cannot be the target of spells and cannot move.
    /// </summary>
    public sealed class EnchantMagicShelterEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Magic Shelter";

        public EnchantMagicShelterEffect()
            : this(null)
        {
        }

        public EnchantMagicShelterEffect(SorcererStreetBattleParams Params)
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

            long SpellThreat = SpellBoardValue.GetHighestAffordableEnemySpellCardValue(Params.Map, ExpectedCreatureState.Owner);
            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, SpellThreat - ExpectedCreatureState.ST);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            List<BaseEffect> ListEffect = new List<BaseEffect>() { new TargetProtectionEffect(Params), new DefensiveEffect(Params) };
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, ListEffect, IconHolder.Icons.sprCreatureLandProtection);
            return "Magic Shelter";
        }

        protected override BaseEffect DoCopy()
        {
            return new EnchantMagicShelterEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
