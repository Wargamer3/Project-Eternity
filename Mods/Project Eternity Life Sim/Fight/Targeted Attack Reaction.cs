using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// A reaction a creature uses against an attack, made against it or against another creature of the fight. The effects of the reaction fill it.
    /// </summary>
    public sealed class TargetedAttackReaction
    {
        public readonly string Name;
        public readonly PlayerCharacter Reactor;
        // A circumstance bonus to the Armor Class of the attack's target against the attack.
        public int CircumstanceArmor;
        // A status bonus to its Armor Class against a spell attack, which doesn't stack with its own.
        public int StatusArmor;
        // The creature the attack is resolved against instead, once the reaction swapped it into the attack's way, as a transposition. Null when it stays on its target.
        public PlayerCharacter RedirectedTarget;
        // The attack that would be a critical hit is only a hit, as when its target changes its shape under the blow.
        public bool LowersCriticalHit;
        // The result of the attack is one degree worse, a hit being a miss, or a miss whatever its roll, as one that strikes an illusory double.
        public bool WorsensDegree;
        public bool MakesAttackMiss;
        // The DC the attack is rolled against instead of the Armor Class of its target, as that of a skill. 0 for the Armor Class.
        public int ReplacementArmor;
        // Once the attack missed, it is sent back at its attacker, who compares the attack roll to its own Armor Class, as a repelling field does to a Strike.
        public bool ReflectsMissedAttack;
        // The attacker's weapon is loaded again once the attack is made, as an ally's quick reload.
        public bool ReloadsWeapon;
        // The attacker rolls the attack twice and keeps the worse result, as fate twisted against it.
        public bool ImposesMisfortune;
        // The attacker rolls the attack twice and keeps the better result, and can ignore its circumstance penalties and the flat check against its target.
        public bool GivesFortune;
        public bool IgnoresHindrances;
        // What the attacker takes when its attack roll ends at a degree or worse.
        public readonly List<AttackBacklash> ListBacklash;
        // The spell that delays the hit's consequence until it ends, as a moment moved later in the target's timestream. Null for none.
        public ActiveSpell DelayingSpell;
        // What takes the hit in the target's place, as a wooden double. Null for none.
        public AttackAbsorber Absorber;
        // The reactor takes all the effects of the hit in the target's place, without its own defenses once the target's applied, as a champion for an ally.
        public bool TakesHit;
        // How much less damage of the attack the target takes once its defenses applied, as a barrier of earth between it and the attacker.
        public int DamageReduction;
        // What the reaction adds once the attack is made. The game activates these skills when the attack missed.
        public readonly List<BaseAutomaticSkill> ListActiveSkill;
        // Damage the reaction adds to the attack's hit, rolled once and not doubled by a critical hit, as a cry that rings with an ally's blow.
        public readonly List<DamagePacket> ListExtraDamage;

        public TargetedAttackReaction(string Name, PlayerCharacter Reactor)
        {
            this.Name = Name;
            this.Reactor = Reactor;
            ListBacklash = new List<AttackBacklash>();
            ListActiveSkill = new List<BaseAutomaticSkill>();
            ListExtraDamage = new List<DamagePacket>();
        }
    }
}
