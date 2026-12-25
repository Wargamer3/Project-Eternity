using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character made a Feint against its opponent, whatever its degree (Life Sim Check Degree).
    public sealed class AfterFeintRequirement : LifeSimRequirement
    {
        public AfterFeintRequirement()
            : this(null)
        {
        }

        public AfterFeintRequirement(LifeSimCharacterParams Params)
            : base(AfterFeintRequirementName, Params)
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
            AfterFeintRequirement NewRequirement = new AfterFeintRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
