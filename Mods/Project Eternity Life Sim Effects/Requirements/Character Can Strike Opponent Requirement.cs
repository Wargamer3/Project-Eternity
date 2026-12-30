using System.IO;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Valid in a fight when a Strike the spell makes with any attack (Life Sim Spell Strike) would reach the opponent from where both stand.
    public sealed class CharacterCanStrikeOpponentRequirement : LifeSimRequirement
    {
        public CharacterCanStrikeOpponentRequirement()
            : this(null)
        {
        }

        public CharacterCanStrikeOpponentRequirement(LifeSimCharacterParams Params)
            : base("Life Sim Character Can Strike Opponent", Params)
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
            // A cast is prepared without a target to know what it needs, before its user chooses one.
            if (Params.BattleContext.Opponent == null)
            {
                return false;
            }

            PlayerCharacter Attacker = Params.BattleContext.Self;
            OverworldEncounter Encounter = Attacker.Combat.CombatEncounter;
            if (Encounter == null)
            {
                return false;
            }

            SpellStrikeRules OwnStrike = new SpellStrikeRules();
            OwnStrike.Attack = SpellStrikeRules.Attacks.Any;
            Weapon StrikeAttack = OwnStrike.GetAttack(Attacker, Params.SpellCastContext.LastingSpell);
            return StrikeAttack != null && Encounter.IsStrikeTarget(Attacker, Params.BattleContext.Opponent, StrikeAttack);
        }

        public override BaseSkillRequirement Copy()
        {
            return new CharacterCanStrikeOpponentRequirement(Params);
        }

        public override void CopyMembers(BaseSkillRequirement Copy)
        {
        }
    }
}
