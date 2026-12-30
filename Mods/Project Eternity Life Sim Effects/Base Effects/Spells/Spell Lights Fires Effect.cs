using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Each creature the spell reaches lights the brightest thing it carries that burns, as a torch or a lantern.
    public sealed class SpellLightsFiresEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Lights Fires";

        public SpellLightsFiresEffect()
            : base(Name, false)
        {
        }

        public SpellLightsFiresEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.LightsFires = true;
            return "Lights fires";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellLightsFiresEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
