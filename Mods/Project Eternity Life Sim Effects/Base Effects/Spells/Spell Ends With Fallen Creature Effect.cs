using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell ends for everyone once a creature it affects falls unconscious or dies. Added at the Spell Cast moment.
    public sealed class SpellEndsWithFallenCreatureEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Ends With Fallen Creature";

        public SpellEndsWithFallenCreatureEffect()
            : base(Name, false)
        {
        }

        public SpellEndsWithFallenCreatureEffect(LifeSimCharacterParams Params)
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
            LastingSpell.EndsWithFallenCreature = true;
            return "Ends with a fallen creature";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellEndsWithFallenCreatureEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
