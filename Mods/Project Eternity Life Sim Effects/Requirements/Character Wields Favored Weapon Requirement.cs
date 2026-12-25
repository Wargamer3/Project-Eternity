using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The character fights with a weapon its deity favors.
    public sealed class CharacterWieldsFavoredWeaponRequirement : LifeSimRequirement
    {
        public CharacterWieldsFavoredWeaponRequirement()
            : this(null)
        {
        }

        public CharacterWieldsFavoredWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Wields Favored Weapon", Params)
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
            PlayerCharacter Wielder = Params.BattleContext.Self;
            return Wielder.Deity.DevoteeBenefits.IsFavoriteWeapon(Wielder.Combat.CurrentWeapon());
        }

        public override BaseSkillRequirement Copy()
        {
            CharacterWieldsFavoredWeaponRequirement NewRequirement = new CharacterWieldsFavoredWeaponRequirement(Params);
            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
