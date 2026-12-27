using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a fortune or a misfortune is about to change the roll of a creature of the fight, the opponent or the character itself.
    public sealed class FateTwistedRequirement : LifeSimRequirement
    {
        public FateTwistedRequirement()
            : this(null)
        {
        }

        public FateTwistedRequirement(LifeSimCharacterParams Params)
            : base(FateTwistedRequirementName, Params)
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
            FateTwistedRequirement NewRequirement = new FateTwistedRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
