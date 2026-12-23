using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Strike was made with a melee unarmed attack or a melee weapon without reach, so its attacker came as close as a touch.
    public sealed class StrikeByTouchRequirement : LifeSimRequirement
    {
        public StrikeByTouchRequirement()
            : this(null)
        {
        }

        public StrikeByTouchRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike By Touch", Params)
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
            Weapon StrikeWeapon = Params.BattleContext.Roll.Weapon;
            if (StrikeWeapon.WeaponType != Weapon.WeaponTypes.Melee)
            {
                return false;
            }

            return StrikeWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed || !StrikeWeapon.HasTraitNamed("Reach");
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeByTouchRequirement NewRequirement = new StrikeByTouchRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
