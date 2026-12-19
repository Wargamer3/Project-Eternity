using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The moment the turn of the character ends, before the effects that end with its turn.
    public sealed class TurnEndRequirement : LifeSimRequirement
    {
        public TurnEndRequirement()
            : this(null)
        {
        }

        public TurnEndRequirement(LifeSimCharacterParams Params)
            : base(TurnEndRequirementName, Params)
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
            TurnEndRequirement NewRequirement = new TurnEndRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
