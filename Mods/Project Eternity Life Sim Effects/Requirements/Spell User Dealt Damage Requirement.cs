using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A moment of a lasting spell: its user dealt damage, as a wheel that gains thermal energy from the cold it deals. The damaged creature is the threatened
    // creature.
    public sealed class SpellUserDealtDamageRequirement : LifeSimRequirement
    {
        public SpellUserDealtDamageRequirement()
            : this(null)
        {
        }

        public SpellUserDealtDamageRequirement(LifeSimCharacterParams Params)
            : base(SpellUserDealtDamageRequirementName, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override BaseSkillRequirement Copy()
        {
            SpellUserDealtDamageRequirement NewRequirement = new SpellUserDealtDamageRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
