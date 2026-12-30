using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid once the Strike of the character critically failed.
    public sealed class StrikeFailedCriticallyRequirement : LifeSimRequirement
    {
        public StrikeFailedCriticallyRequirement()
            : this(null)
        {
        }

        public StrikeFailedCriticallyRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Failed Critically", Params)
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
            StrikeRoll Roll = Params.BattleContext.Roll;
            return Roll != null && Roll.FailedCritically;
        }

        public override BaseSkillRequirement Copy()
        {
            return new StrikeFailedCriticallyRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
