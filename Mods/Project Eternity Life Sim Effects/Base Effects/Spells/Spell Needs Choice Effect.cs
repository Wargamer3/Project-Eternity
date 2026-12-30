using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The spell can't be cast while it offers no option, as one that calls a weapon when none lies on the ground.
    public sealed class SpellNeedsChoiceEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Needs Choice";

        public SpellNeedsChoiceEffect()
            : base(Name, false)
        {
        }

        public SpellNeedsChoiceEffect(LifeSimCharacterParams Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            SpellCastContext.NeedsCastChoice = true;
            return "Needs an option";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellNeedsChoiceEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
