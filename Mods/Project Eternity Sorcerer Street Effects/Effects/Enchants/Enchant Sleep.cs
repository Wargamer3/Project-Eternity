using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{//Creature can battle, but cannot collect tolls.
    public sealed class EnchantSleepEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Enchant Sleep";

        public EnchantSleepEffect()
            : base(Name, false)
        {
        }

        public EnchantSleepEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteEffect()
        {
            CreatureCard Target = EnchantHelper.GetCreatureEnchantTarget(LocalContext, true);
            ChangeTollEffect NewChangeTollEffect = new ChangeTollEffect(Params);
            NewChangeTollEffect.SignOperator = Core.Operators.SignOperators.Equal;
            NewChangeTollEffect.TollModifier = "0";

            Target.Enchant = EnchantHelper.CreatePassiveEnchant(Name, NewChangeTollEffect, IconHolder.Icons.sprCreatureSleep);
            if (Target != LocalContext.SelfCreature.Creature)
            {
                Params.GlobalContext.QueueCreatureStatus(Target, "Sorcerer Street/Sleep Ability 3D");
            }

            return "Sleep";
        }

        protected override BaseEffect DoCopy()
        {
            EnchantSleepEffect NewEffect = new EnchantSleepEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
