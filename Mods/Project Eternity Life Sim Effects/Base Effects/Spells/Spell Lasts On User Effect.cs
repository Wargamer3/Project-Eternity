using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the spell gives for its duration goes to its user even when it is cast at a creature, as a crown of snakes that spit at it. Runs at the Spell Cast moment.
    public sealed class SpellLastsOnUserEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lasts On User";

        public SpellLastsOnUserEffect()
            : base(Name, false)
        {
        }

        public SpellLastsOnUserEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.LastsOnSpellUser = true;
            return "Lasts on its user";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellLastsOnUserEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
