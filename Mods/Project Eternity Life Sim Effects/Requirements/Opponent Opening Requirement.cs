using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment a hostile opponent gives an opening without moving, before it does anything: a manipulate action, or a ranged attack. Opponent Opening Kind tells them apart.
    public sealed class OpponentOpeningRequirement : LifeSimRequirement
    {
        public OpponentOpeningRequirement()
            : this(null)
        {
        }

        public OpponentOpeningRequirement(LifeSimCharacterParams Params)
            : base(OpponentOpeningRequirementName, Params)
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
            OpponentOpeningRequirement NewRequirement = new OpponentOpeningRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
