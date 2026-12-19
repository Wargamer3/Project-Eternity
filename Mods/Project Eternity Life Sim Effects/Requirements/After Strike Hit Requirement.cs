using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a Strike of the character has hit and dealt its damage.
    public sealed class AfterStrikeHitRequirement : LifeSimRequirement
    {
        public AfterStrikeHitRequirement()
            : this(null)
        {
        }

        public AfterStrikeHitRequirement(LifeSimCharacterParams Params)
            : base(AfterStrikeHitRequirementName, Params)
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
            AfterStrikeHitRequirement NewRequirement = new AfterStrikeHitRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
