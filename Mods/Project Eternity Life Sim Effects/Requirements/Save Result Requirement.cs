using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the result of a creature's saving throw is known, before its outcome is applied: every creature of the fight is asked, the creature saving first
    // and the source of the effect last, as one that takes a failed save in an ally's place. The Defensive Roll Degree requirement reads the degree.
    public sealed class SaveResultRequirement : LifeSimRequirement
    {
        public SaveResultRequirement()
            : this(null)
        {
        }

        public SaveResultRequirement(LifeSimCharacterParams Params)
            : base(SaveResultRequirementName, Params)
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
            SaveResultRequirement NewRequirement = new SaveResultRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
