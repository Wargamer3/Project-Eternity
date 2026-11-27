using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AbilityOnlyScrollEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Ability Only Scroll";

        public AbilityOnlyScrollEffect()
            : base(Name, false)
        {
        }

        public AbilityOnlyScrollEffect(SorcererStreetBattleParams Params)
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
            CardAbilities Abilities = LocalContext.SelfCreature.Creature.GetCurrentAbilities(LocalContext.EffectActivationPhase);
            Abilities.ScrollAttack = true;
            Abilities.AttackDamageDisabled = true;

            // The scroll itself is never announced, so this effect shows no text.
            return string.Empty;
        }

        protected override BaseEffect DoCopy()
        {
            return new AbilityOnlyScrollEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
