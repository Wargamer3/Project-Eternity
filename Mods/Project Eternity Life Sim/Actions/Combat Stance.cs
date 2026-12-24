using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class ActiveStanceEffect
    {
        public readonly string StancePath;

        protected ActiveStanceEffect(string StancePath)
        {
            this.StancePath = StancePath;
        }

        public abstract bool IsFinished { get; }
        public abstract void OnTurnStart(PlayerCharacter Combatant);
        public abstract void OnTurnEnd(PlayerCharacter Combatant);
        public abstract void AlterHitDamage(PlayerCharacter Target, StrikeRoll Roll);
        public abstract void End();
    }

    public abstract class CombatStance
    {
        public readonly Weapon Attack;
        public readonly bool RestrictsStrikes;
        public readonly int CircumstanceArmor;
        /// <summary>
        /// The spell cast to enter a stance that is a spell. Null for a stance that is not a spell.
        /// </summary>
        public readonly CastableSpell StanceSpell;
        public readonly IReadOnlyList<CharacterCapability> ListComponent;
        // The stance ends once its user stands somewhere else.
        public readonly bool EndsOnMove;

        protected CombatStance(Weapon Attack, bool RestrictsStrikes, int CircumstanceArmor, CastableSpell StanceSpell)
            : this(Attack, RestrictsStrikes, CircumstanceArmor, StanceSpell, null, false)
        {
        }

        protected CombatStance(Weapon Attack, bool RestrictsStrikes, int CircumstanceArmor, CastableSpell StanceSpell, IReadOnlyList<CharacterCapability> ListComponent, bool EndsOnMove)
        {
            this.Attack = Attack;
            this.RestrictsStrikes = RestrictsStrikes;
            this.CircumstanceArmor = CircumstanceArmor;
            this.StanceSpell = StanceSpell;
            this.ListComponent = ListComponent;
            this.EndsOnMove = EndsOnMove;
        }

        public abstract bool CanMaintain(PlayerCharacter Character);

        public virtual Weapon GetStrikeWeapon(PlayerCharacter Character)
        {
            return Attack;
        }

        // A part of the weapon held that strikes as a second one, as the haft of a spear. Null for a stance that makes none of it.
        public virtual Weapon GetSecondWeapon(PlayerCharacter Character)
        {
            return null;
        }

        // The range increment, in feet, of a weapon thrown in this stance that comes back to the hand at the end of the turn. 0 for a weapon the stance doesn't bring back.
        public virtual float GetReturningThrowRangeFeet(Weapon ThrownWeapon)
        {
            return 0f;
        }
    }
}
