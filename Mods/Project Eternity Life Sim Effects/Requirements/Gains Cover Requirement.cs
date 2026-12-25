using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character gains cover: it took cover, or it ended a move beside a wall or behind something that covers it from a foe. The opponent is the character itself.
    public sealed class GainsCoverRequirement : LifeSimRequirement
    {
        public GainsCoverRequirement()
            : this(null)
        {
        }

        public GainsCoverRequirement(LifeSimCharacterParams Params)
            : base(GainsCoverRequirementName, Params)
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
            GainsCoverRequirement NewRequirement = new GainsCoverRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
