using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell has an amp: cast as a psi cantrip, it can be amped for 1 Focus Point. The activations of its amp ask for the Spell Amped requirement. Added at the Spell Cast moment.
    public sealed class SpellAmpEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Amp";

        public SpellAmpEffect()
            : base(Name, false)
        {
        }

        public SpellAmpEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.HasAmp = true;
            return Name;
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellAmpEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
