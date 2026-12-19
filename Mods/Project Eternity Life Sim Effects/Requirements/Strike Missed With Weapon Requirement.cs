using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public sealed class StrikeMissedWithWeaponRequirement : LifeSimRequirement
    {
        public StrikeMissedWithWeaponRequirement()
            : this(null)
        {
        }

        public StrikeMissedWithWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Missed With Weapon", Params)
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
            return Params.BattleContext.Roll.MissedWithThisWeapon;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeMissedWithWeaponRequirement NewRequirement = new StrikeMissedWithWeaponRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
