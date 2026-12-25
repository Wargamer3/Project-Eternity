using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Shapes Spell moment, valid when the spell is cast at one creature, without an area.
    public sealed class ShapedSpellSingleTargetRequirement : LifeSimRequirement
    {
        public ShapedSpellSingleTargetRequirement()
            : this(null)
        {
        }

        public ShapedSpellSingleTargetRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Shaped Spell Single Target", Params)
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
            LifeSimSpellCastContext SpellCastContext = Params.SpellCastContext;
            return SpellCastContext.Area == Spell.Areas.None && SpellCastContext.CastSpell.TargetType != Spell.TargetTypes.None && SpellCastContext.MaxTargets <= 1;
        }

        public override BaseSkillRequirement Copy()
        {
            ShapedSpellSingleTargetRequirement NewRequirement = new ShapedSpellSingleTargetRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
