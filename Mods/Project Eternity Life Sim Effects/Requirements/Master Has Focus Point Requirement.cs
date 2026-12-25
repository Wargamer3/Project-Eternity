using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The master of the creature has a Focus Point left.
    public sealed class MasterHasFocusPointRequirement : LifeSimRequirement
    {
        public MasterHasFocusPointRequirement()
            : this(null)
        {
        }

        public MasterHasFocusPointRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Master Has Focus Point", Params)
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
            PlayerCharacter Master = Params.BattleContext.Self.Combat.Owner;

            return Master != null && Master.Combat.Focus.Points > 0;
        }

        public override BaseSkillRequirement Copy()
        {
            MasterHasFocusPointRequirement NewRequirement = new MasterHasFocusPointRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
