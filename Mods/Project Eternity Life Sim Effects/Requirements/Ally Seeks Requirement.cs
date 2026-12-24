using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment an ally that sees or hears the character fails to find a creature as it Seeks: the opponent.
    public sealed class AllySeeksRequirement : LifeSimRequirement
    {
        public AllySeeksRequirement()
            : this(null)
        {
        }

        public AllySeeksRequirement(LifeSimCharacterParams Params)
            : base(AllySeeksRequirementName, Params)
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
            AllySeeksRequirement NewRequirement = new AllySeeksRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
