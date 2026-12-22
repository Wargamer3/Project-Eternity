using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character dealt damage to a creature, once it took it: only the creature that dealt it is asked, the damaged creature its opponent, as one
    // that stockpiles the thermal energy of its cold damage.
    public sealed class DealtDamageRequirement : LifeSimRequirement
    {
        public DealtDamageRequirement()
            : this(null)
        {
        }

        public DealtDamageRequirement(LifeSimCharacterParams Params)
            : base(DealtDamageRequirementName, Params)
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
            DealtDamageRequirement NewRequirement = new DealtDamageRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
