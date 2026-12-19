using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeAttackedAnotherTargetRequirement : LifeSimRequirement
    {
        public StrikeAttackedAnotherTargetRequirement()
            : this(null)
        {
        }

        public StrikeAttackedAnotherTargetRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Attacked Another Target", Params)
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
            return Params.BattleContext.Roll.AttackedAnotherTargetWithThisWeapon;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeAttackedAnotherTargetRequirement NewRequirement = new StrikeAttackedAnotherTargetRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
