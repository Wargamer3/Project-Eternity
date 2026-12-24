using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user reloads the ranged weapon it holds, as by an action, once it made the moves of the spell. Runs at the Spell Cast moment.
    public sealed class SpellReloadsWeaponEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Reloads Weapon";

        public SpellReloadsWeaponEffect()
            : base(Name, false)
        {
        }

        public SpellReloadsWeaponEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.WeaponHandling.ReloadsWeapon = true;
            return "Reloads";
        }

        protected override BaseEffect DoCopy()
        {
            SpellReloadsWeaponEffect NewEffect = new SpellReloadsWeaponEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
