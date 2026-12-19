using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a character applies its passive bonuses again, after they were all cleared.
    public sealed class RefreshPassiveBonusesRequirement : LifeSimRequirement
    {
        public RefreshPassiveBonusesRequirement()
            : this(null)
        {
        }

        public RefreshPassiveBonusesRequirement(LifeSimCharacterParams Params)
            : base(RefreshPassiveBonusesRequirementName, Params)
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
            RefreshPassiveBonusesRequirement NewRequirement = new RefreshPassiveBonusesRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
