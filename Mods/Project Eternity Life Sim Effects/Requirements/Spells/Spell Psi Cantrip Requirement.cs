using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid while the spell user casts the spell as one of its psi cantrips, for what the cantrip gains as a psi cantrip, such as a longer range.
    public sealed class SpellPsiCantripRequirement : LifeSimRequirement
    {
        public SpellPsiCantripRequirement()
            : this(null)
        {
        }

        public SpellPsiCantripRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Spell Psi Cantrip", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.SpellCastContext.PsiCantrip;
        }

        public override BaseSkillRequirement Copy()
        {
            return new SpellPsiCantripRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
