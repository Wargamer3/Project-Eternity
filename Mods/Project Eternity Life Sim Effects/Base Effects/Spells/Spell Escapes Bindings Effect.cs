using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The creatures the spell affects escape every spell that immobilizes, grabs or restrains them, except those of a higher rank than this one.
    public sealed class SpellEscapesBindingsEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Escapes Bindings";

        public SpellEscapesBindingsEffect()
            : base(Name, false)
        {
        }

        public SpellEscapesBindingsEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.EscapesBindings = true;

            return "Escapes";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellEscapesBindingsEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
