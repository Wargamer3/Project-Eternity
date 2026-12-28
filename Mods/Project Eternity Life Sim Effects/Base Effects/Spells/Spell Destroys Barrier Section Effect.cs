using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A section of a barrier the spell hits is destroyed at once, whatever its Hardness and Hit Points, as by a beam that disintegrates. Goes with a Spell Targets Barrier
    // Sections effect.
    public sealed class SpellDestroysBarrierSectionEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Destroys Barrier Section";

        public SpellDestroysBarrierSectionEffect()
            : base(Name, false)
        {
        }

        public SpellDestroysBarrierSectionEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.DestroysBarrierSection = true;
            return "Destroys a section";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellDestroysBarrierSectionEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
