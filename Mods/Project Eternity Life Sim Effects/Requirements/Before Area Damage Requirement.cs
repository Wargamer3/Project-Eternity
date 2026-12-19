using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character is about to take the damage of an area, once its save is rolled: it can use a reaction against it.
    public sealed class BeforeAreaDamageRequirement : LifeSimRequirement
    {
        public BeforeAreaDamageRequirement()
            : this(null)
        {
        }

        public BeforeAreaDamageRequirement(LifeSimCharacterParams Params)
            : base(BeforeAreaDamageRequirementName, Params)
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
            BeforeAreaDamageRequirement NewRequirement = new BeforeAreaDamageRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
