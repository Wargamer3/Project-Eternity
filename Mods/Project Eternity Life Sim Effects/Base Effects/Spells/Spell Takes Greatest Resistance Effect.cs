using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // While the spell lasts on a creature, its greatest resistance doesn't count, as when somebody told it a secret at odds with its nature.
    public sealed class SpellTakesGreatestResistanceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Takes Greatest Resistance";

        public SpellTakesGreatestResistanceEffect()
            : base(Name, false)
        {
        }

        public SpellTakesGreatestResistanceEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.TakesGreatestResistance = true;

            return "Its greatest resistance";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellTakesGreatestResistanceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
