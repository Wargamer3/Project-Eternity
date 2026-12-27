using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character finds creatures that were hidden from it or undetected with a Seek. They are the threatened creatures of the trigger.
    public sealed class SeekFindsRequirement : LifeSimRequirement
    {
        public SeekFindsRequirement()
            : this(null)
        {
        }

        public SeekFindsRequirement(LifeSimCharacterParams Params)
            : base(SeekFindsRequirementName, Params)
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
            SeekFindsRequirement NewRequirement = new SeekFindsRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
