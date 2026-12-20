using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a hostile opponent moving in a way that provokes reactions enters a space, standing in it, as a creature stepping next to the character.
    public sealed class OpponentEntersSpaceRequirement : LifeSimRequirement
    {
        public OpponentEntersSpaceRequirement()
            : this(null)
        {
        }

        public OpponentEntersSpaceRequirement(LifeSimCharacterParams Params)
            : base(OpponentEntersSpaceRequirementName, Params)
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
            return new OpponentEntersSpaceRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
