using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a Sneak of the character ends with its opponent, the nearest foe, not knowing where it is.
    public sealed class AfterSneakRequirement : LifeSimRequirement
    {
        public AfterSneakRequirement()
            : this(null)
        {
        }

        public AfterSneakRequirement(LifeSimCharacterParams Params)
            : base(AfterSneakRequirementName, Params)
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
            AfterSneakRequirement NewRequirement = new AfterSneakRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
