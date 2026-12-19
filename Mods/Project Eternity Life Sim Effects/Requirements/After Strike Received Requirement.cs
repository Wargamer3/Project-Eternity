using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character has been hit by a Strike, for the traits of the weapons of its stance.
    public sealed class AfterStrikeReceivedRequirement : LifeSimRequirement
    {
        public AfterStrikeReceivedRequirement()
            : this(null)
        {
        }

        public AfterStrikeReceivedRequirement(LifeSimCharacterParams Params)
            : base(AfterStrikeReceivedRequirementName, Params)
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
            AfterStrikeReceivedRequirement NewRequirement = new AfterStrikeReceivedRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
