using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the attacker already attacked this turn with another melee weapon it holds than the one of the Strike.
    public sealed class StrikeFollowsAnotherWeaponRequirement : LifeSimRequirement
    {
        public StrikeFollowsAnotherWeaponRequirement()
            : this(null)
        {
        }

        public StrikeFollowsAnotherWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Follows Another Weapon", Params)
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
            PlayerCharacter Attacker = Params.BattleContext.Self;
            foreach (Weapon HeldWeapon in Attacker.Combat.GetHeldWeapons())
            {
                if (HeldWeapon != Params.BattleContext.Roll.Weapon && HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee && Attacker.Combat.HasAttackedWith(HeldWeapon))
                {
                    return true;
                }
            }

            return false;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeFollowsAnotherWeaponRequirement NewRequirement = new StrikeFollowsAnotherWeaponRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
