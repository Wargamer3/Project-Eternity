using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an attack or a spell would deal damage to a creature, rolled with its save known and before the creature's resistances: every creature of the fight
    // is asked, the damaged creature first, as one that shields an ally against fire.
    public sealed class WouldTakeDamageRequirement : LifeSimRequirement
    {
        public WouldTakeDamageRequirement()
            : this(null)
        {
        }

        public WouldTakeDamageRequirement(LifeSimCharacterParams Params)
            : base(WouldTakeDamageRequirementName, Params)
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
            WouldTakeDamageRequirement NewRequirement = new WouldTakeDamageRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
