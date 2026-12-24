using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The Strike at the end of a jump: with any melee attack that reaches its target, or only with an unarmed one, against a foe within 5 feet of where the jump ended. The
    /// attack of a basic Strike comes first.
    /// </summary>
    public sealed class JumpStrikeRules : EncounterJumpStrike
    {
        private readonly bool OnlyUnarmed;

        public JumpStrikeRules(bool OnlyUnarmed)
            : base(true)
        {
            this.OnlyUnarmed = OnlyUnarmed;
        }

        public override Weapon GetAttack(OverworldEncounter Encounter, PlayerCharacter Character, PlayerCharacter Target)
        {
            if (!OnlyUnarmed)
            {
                return MeleeReach.GetReactionWeapon(Character, Target);
            }

            if (CombatFrame.Distance(Character, Target) > PracticeMath.ToUnits(5f))
            {
                return null;
            }

            Weapon Attack = OverworldEncounter.GetEncounterStrikeWeapon(Character);
            if (Attack != null && Attack.WeaponCategory == Weapon.WeaponCategories.Unarmed && Encounter.IsStrikeTarget(Character, Target, Attack))
            {
                return Attack;
            }

            Weapon UnarmedAttack = Character.Combat.UnarmedAttack;
            if (UnarmedAttack != null && UnarmedAttack.WeaponCategory == Weapon.WeaponCategories.Unarmed && Encounter.IsStrikeTarget(Character, Target, UnarmedAttack))
            {
                return UnarmedAttack;
            }

            return null;
        }
    }
}
