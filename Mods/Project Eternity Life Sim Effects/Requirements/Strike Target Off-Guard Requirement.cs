using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeTargetOffGuardRequirement : LifeSimRequirement
    {
        public StrikeTargetOffGuardRequirement()
            : this(null)
        {
        }

        public StrikeTargetOffGuardRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Target Off-Guard", Params)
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
            return Params.BattleContext.Roll.OffGuard;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeTargetOffGuardRequirement NewRequirement = new StrikeTargetOffGuardRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
