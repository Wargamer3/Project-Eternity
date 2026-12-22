using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid when the opponent holds the weapon of the Strike, one a Disarm can knock away, as opposed to an unarmed attack or a natural weapon.
    public sealed class OpponentHoldsStrikeWeaponRequirement : LifeSimRequirement
    {
        public OpponentHoldsStrikeWeaponRequirement()
            : this(null)
        {
        }

        public OpponentHoldsStrikeWeaponRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Opponent Holds Strike Weapon", Params)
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
            return Params.BattleContext.Opponent.Combat.IsHoldingWeapon(Params.BattleContext.Roll.Weapon);
        }

        public override BaseSkillRequirement Copy()
        {
            OpponentHoldsStrikeWeaponRequirement NewRequirement = new OpponentHoldsStrikeWeaponRequirement(Params);

            return NewRequirement;
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
