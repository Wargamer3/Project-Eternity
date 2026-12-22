using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an attack or a spell, or a persistent damage, dealt damage to a creature, once it took it after its defenses: every creature of the fight is asked,
    // the damaged creature first and the one that dealt it last, as one that retaliates against its attacker.
    public sealed class TookDamageRequirement : LifeSimRequirement
    {
        public TookDamageRequirement()
            : this(null)
        {
        }

        public TookDamageRequirement(LifeSimCharacterParams Params)
            : base(TookDamageRequirementName, Params)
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
            TookDamageRequirement NewRequirement = new TookDamageRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
