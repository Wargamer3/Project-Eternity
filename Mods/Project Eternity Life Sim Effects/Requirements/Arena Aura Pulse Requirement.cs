using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment of an Outpost match when every aura starts over, once each aura pulse.
    public sealed class ArenaAuraPulseRequirement : LifeSimRequirement
    {
        public ArenaAuraPulseRequirement()
            : this(null)
        {
        }

        public ArenaAuraPulseRequirement(LifeSimCharacterParams Params)
            : base(ArenaAuraPulseRequirementName, Params)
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
            ArenaAuraPulseRequirement NewRequirement = new ArenaAuraPulseRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
