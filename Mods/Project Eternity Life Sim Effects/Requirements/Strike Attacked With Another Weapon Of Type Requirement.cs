using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the attacker already attacked this turn with another weapon of the same type as the one of the Strike.
    public sealed class StrikeAttackedWithAnotherWeaponOfTypeRequirement : LifeSimRequirement
    {
        public StrikeAttackedWithAnotherWeaponOfTypeRequirement()
            : this(null)
        {
        }

        public StrikeAttackedWithAnotherWeaponOfTypeRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Strike Attacked With Another Weapon Of Type", Params)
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
            return Params.BattleContext.Roll.AttackedWithAnotherWeaponOfType;
        }

        public override BaseSkillRequirement Copy()
        {
            StrikeAttackedWithAnotherWeaponOfTypeRequirement NewRequirement = new StrikeAttackedWithAnotherWeaponOfTypeRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
