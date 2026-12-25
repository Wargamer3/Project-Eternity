using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The area of the spell leaves its user alone. Runs at the Spell Cast or the Shapes Spell moment.
    public sealed class SpellSparesUserEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Spares User";

        public SpellSparesUserEffect()
            : base(Name, false)
        {
        }

        public SpellSparesUserEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.SparesSpellUser = true;
            return "Spares its user";
        }

        protected override BaseEffect DoCopy()
        {
            SpellSparesUserEffect NewEffect = new SpellSparesUserEffect(Params);
            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
