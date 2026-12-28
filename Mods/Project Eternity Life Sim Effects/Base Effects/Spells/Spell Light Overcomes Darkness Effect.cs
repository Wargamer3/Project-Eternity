using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The light of the spell also shines through magical darkness of its own rank, and not only of a lower one. Added at the Spell Cast moment, after Spell Light.
    public sealed class SpellLightOvercomesDarknessEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Light Overcomes Darkness";

        public SpellLightOvercomesDarknessEffect()
            : base(Name, false)
        {
        }

        public SpellLightOvercomesDarknessEffect(LifeSimCharacterParams Params)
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
            LastingSpell.Light.OvercomesOwnRank = true;
            return "Overcomes darkness";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellLightOvercomesDarknessEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
