using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the deity of the attacker favors the weapon of the Strike.
    public sealed class StrikeFavoredWeaponRequirement : LifeSimRequirement
    {
        public StrikeFavoredWeaponRequirement()
            : this(null)
        {
        }

        public StrikeFavoredWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Favored Weapon", Params)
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

            return Roll.Who.Deity.DevoteeBenefits.IsFavoriteWeapon(Roll.Weapon);
        }

        public override BaseSkillRequirement Copy()
        {
            return new StrikeFavoredWeaponRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
