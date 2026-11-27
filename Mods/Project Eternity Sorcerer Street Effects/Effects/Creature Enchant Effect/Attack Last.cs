using System;
using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AttackLastEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Attack Last";

        public AttackLastEffect()
            : base(Name, false)
        {
        }

        public AttackLastEffect(SorcererStreetBattleParams Params)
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

        protected override string DoExecuteSorcererStreetEffect()
        {
            // A creature attacks first or last, never both: the latest ability replaces the other.
            CardAbilities SelfAbilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            SelfAbilities.AttackLast = true;
            SelfAbilities.AttackFirst = false;
            return "Attacks Last";
        }

        protected override BaseEffect DoCopy()
        {
            AttackLastEffect NewEffect = new AttackLastEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
