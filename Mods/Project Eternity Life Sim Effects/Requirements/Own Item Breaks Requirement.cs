using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a thing the character uses breaks without being destroyed, as a wand it overcharges.
    public sealed class OwnItemBreaksRequirement : LifeSimRequirement
    {
        public OwnItemBreaksRequirement()
            : this(null)
        {
        }

        public OwnItemBreaksRequirement(LifeSimCharacterParams Params)
            : base(OwnItemBreaksRequirementName, Params)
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
            OwnItemBreaksRequirement NewRequirement = new OwnItemBreaksRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
