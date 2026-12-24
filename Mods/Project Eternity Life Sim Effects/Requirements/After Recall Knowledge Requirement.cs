using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character made a Recall Knowledge check about its opponent, whatever its degree (Life Sim Check Degree).
    public sealed class AfterRecallKnowledgeRequirement : LifeSimRequirement
    {
        public AfterRecallKnowledgeRequirement()
            : this(null)
        {
        }

        public AfterRecallKnowledgeRequirement(LifeSimCharacterParams Params)
            : base(AfterRecallKnowledgeRequirementName, Params)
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
            AfterRecallKnowledgeRequirement NewRequirement = new AfterRecallKnowledgeRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
