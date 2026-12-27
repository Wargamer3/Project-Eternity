using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the character just escaped what held it. The creature that held it is the threatened creature of the trigger, which has none when no creature did.
    public sealed class EscapesRequirement : LifeSimRequirement
    {
        public EscapesRequirement()
            : this(null)
        {
        }

        public EscapesRequirement(LifeSimCharacterParams Params)
            : base(EscapesRequirementName, Params)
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
            EscapesRequirement NewRequirement = new EscapesRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
