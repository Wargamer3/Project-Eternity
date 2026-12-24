using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The cone or the line of the spell starts at its target and goes on away from its user, leaving the target out, as a shockwave behind a creature it strikes.
    // Runs at the Spell Cast moment.
    public sealed class SpellAreaFromTargetEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Area From Target";

        public SpellAreaFromTargetEffect()
            : base(Name, false)
        {
        }

        public SpellAreaFromTargetEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.AreaFromTarget = true;
            return "Area from the target";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellAreaFromTargetEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
