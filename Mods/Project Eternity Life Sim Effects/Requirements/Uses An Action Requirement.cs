using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the creature starts an action, once its cost is spent and before anything of it is rolled: any action, move, spell, Strike or reaction. Only what needs no
    // reaction answers, as a spell on the creature that hurts it each time it speaks.
    public sealed class UsesAnActionRequirement : LifeSimRequirement
    {
        public UsesAnActionRequirement()
            : this(null)
        {
        }

        public UsesAnActionRequirement(LifeSimCharacterParams Params)
            : base(UsesAnActionRequirementName, Params)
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
            UsesAnActionRequirement NewRequirement = new UsesAnActionRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
