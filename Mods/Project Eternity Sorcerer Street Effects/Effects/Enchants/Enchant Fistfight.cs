using System;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//No effects or abilities can be used during battle on the target territory. / Doublecast
    public sealed class EnchantFistfightEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Fistfight";

        private sealed class FistfightEffect : SorcererStreetEffect
        {
            public FistfightEffect(SorcererStreetBattleParams Params)
                : base("Sorcerer Street Battle Suppression", false, Params)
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

            protected override string DoExecuteSorcererStreetEffect()
            {
                LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase).EffectLimit = true;
                return "Fistfight";
            }

            protected override BaseEffect DoCopy()
            {
                FistfightEffect NewEffect = new FistfightEffect(Params);

                return NewEffect;
            }

            protected override void DoCopyMembers(BaseEffect Copy)
            {
            }
        }

        public EnchantFistfightEffect()
            : base(Name, false)
        {
        }

        public EnchantFistfightEffect(SorcererStreetBattleParams Params)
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

            long FistfightGoldEstimate = 0;
            if (ExpectedCreatureState.Creature.ListActiveSkill.Count != 0)
            {
                // Value the loss of abilities like a loss of 10 HP and 10 ST.
                FistfightGoldEstimate = -ExpectedCreatureState.EstimateBattleStatChangeInGold(Params.Map, 10, 10);
            }

            ExpectedCreatureState.SetEnchantmentGoldEstimate(Name, FistfightGoldEstimate);
            return true;
        }


        protected override string DoExecuteSorcererStreetEffect()
        {
            Texture2D Icon = IconHolder.Icons.sprCreatureFistfight;
            LocalContext.SelfCreature.Creature.Enchant = EnchantHelper.CreatePassiveEnchant(Name, new FistfightEffect(Params), Icon);
            return "Fistfight";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantFistfightEffect NewEffect = new EnchantFistfightEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
