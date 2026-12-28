using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell user can't Sustain the spell with the option it used last, as a fountain that never plays the same show twice in a row. Added at the Spell Cast moment with
    // Spell Sustain Choices.
    public sealed class SpellSustainChoicesVaryEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Sustain Choices Vary";

        public SpellSustainChoicesVaryEffect()
            : base(Name, false)
        {
        }

        public SpellSustainChoicesVaryEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.LastingSpell.SustainRules.VariesChoice = true;
            return "Another option each time";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellSustainChoicesVaryEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
