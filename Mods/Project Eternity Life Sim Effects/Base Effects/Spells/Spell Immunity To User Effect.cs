using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The temporary immunity the action gives is only against that action when this same creature uses it, as the medicine of one healer. Goes with Life Sim Spell Temporary Immunity.
    public sealed class SpellImmunityToUserEffect : LifeSimEffect
    {
        public const string Name = "Life Sim Spell Immunity To User";

        public SpellImmunityToUserEffect()
            : base(Name, false)
        {
        }

        public SpellImmunityToUserEffect(LifeSimCharacterParams Params)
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
            Params.SpellCastContext.Outcome.ImmunityIsToSpellUser = true;
            return "Immune to this user";
        }

        protected override BaseEffect DoCopy()
        {
            return new SpellImmunityToUserEffect(Params);
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
        }
    }
}
