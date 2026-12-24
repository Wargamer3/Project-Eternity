using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character failed to find creatures it can't detect as it was Seeking. They are the creatures the trigger threatens
    // (ReactionTrigger.ListThreatenedCreature).
    public sealed class SeekFailsRequirement : LifeSimRequirement
    {
        public SeekFailsRequirement()
            : this(null)
        {
        }

        public SeekFailsRequirement(LifeSimCharacterParams Params)
            : base(SeekFailsRequirementName, Params)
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
            SeekFailsRequirement NewRequirement = new SeekFailsRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
