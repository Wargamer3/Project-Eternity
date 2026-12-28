using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The shield of the spell stands before each creature the spell affects: it stays raised without an action, and a block that ends the spell only ends it for the
    // creature it protected. Added at the Spell Cast moment, after Spell Shield.
    public sealed class SpellShieldStandsByItselfEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Shield Stands By Itself";

        public SpellShieldStandsByItselfEffect()
            : base(Name, false)
        {
        }

        public SpellShieldStandsByItselfEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Shield.StandsByItself = true;
            return "A shield for each creature";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellShieldStandsByItselfEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
