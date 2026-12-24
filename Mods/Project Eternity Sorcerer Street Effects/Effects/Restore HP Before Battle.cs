using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class RestoreHPBeforeBattleEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Restore HP Before Battle";

        public RestoreHPBeforeBattleEffect()
            : this(null)
        {
        }

        public RestoreHPBeforeBattleEffect(SorcererStreetBattleParams Params)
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
            return Params.GlobalContext.SelfCreature.FinalHP > 0;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard SelfCreature = LocalContext.SelfCreature.Creature;
            SelfCreature.CurrentHP = Math.Min(LocalContext.SelfCreature.HPBeforeBattle, SelfCreature.MaxHP);
            return "Ability Value Restored";
        }

        protected override BaseEffect DoCopy()
        {
            return new RestoreHPBeforeBattleEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
