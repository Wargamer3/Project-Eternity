using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // At the Finished A Move moment, valid when the creature moved more than its Speed this round, counted from its turn or from the start of the spell if it is later.
    public sealed class MovedMoreThanSpeedRequirement : LifeSimRequirement
    {
        public MovedMoreThanSpeedRequirement()
            : this(null)
        {
        }

        public MovedMoreThanSpeedRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Moved More Than Speed", Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override bool CanActivatePassive()
        {
            return Params.BattleContext.FinishedMove.ExceedsSpeed();
        }

        public override BaseSkillRequirement Copy()
        {
            return new MovedMoreThanSpeedRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
