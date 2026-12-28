using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects are inside the spell user: nobody sees them, and once the spell ends they come out beside it. What keeps them from acting is a
    // condition of the spell. Added at the Spell Cast moment.
    public sealed class SpellHoldsCreatureInsideEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Holds Creature Inside";

        public SpellHoldsCreatureInsideEffect()
            : base(Name, false)
        {
        }

        public SpellHoldsCreatureInsideEffect(LifeSimCharacterParams Params)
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
            ActiveSpell LastingSpell = Params.SpellCastContext.LastingSpell;
            LastingSpell.HoldsCreatureInside = true;
            return "Holds the creature inside";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellHoldsCreatureInsideEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
