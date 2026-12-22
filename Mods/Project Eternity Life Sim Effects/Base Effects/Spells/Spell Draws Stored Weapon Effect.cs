using System.IO;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user draws the weapon the spell that granted this one keeps aside, as a vanished weapon taken back. Added at the Spell Cast moment of a granted spell.
    public sealed class SpellDrawsStoredWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Draws Stored Weapon";

        public SpellDrawsStoredWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellDrawsStoredWeaponEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.DrawsStoredWeapon = true;

            return "Draws the stored weapon";
        }

        protected override BaseEffect DoCopy()
        {
            SpellDrawsStoredWeaponEffect NewEffect = new SpellDrawsStoredWeaponEffect(Params);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
