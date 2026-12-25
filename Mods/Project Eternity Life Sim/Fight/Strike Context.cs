using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>One Strike from its preparation to its damage. Each stage of the Strike reads what the previous ones left here and writes its own part.</summary>
    public sealed class StrikeContext
    {
        public readonly PlayerCharacter Attacker;
        // A reaction of the target can redirect the Strike to another creature (Strike.RedirectStrike).
        public PlayerCharacter Target;
        public readonly Weapon Attack;
        public readonly StrikeRoll Roll;
        // The weapon the Strike throws, which falls beside the target or comes back to its thrower later. Null for any other Strike.
        public EncounterWeaponFlight ThrownWeapon;

        // The projectile goes on to other creatures: whoever makes the Strikes spends the shot or lands the weapon once they are all over.
        public bool SharesProjectile;

        // What the Strike was asked with.
        public int DieFace;
        public bool Hold;
        public bool UseLethalDamage;
        public StrikeAugmentation Augmentation;
        public bool TriggeredByMovement;
        public int ExtraAttackPenalty;

        // What the preparation measured.
        public bool Ranged;
        public float ReachFeet;
        public float FixedRangeFeet;
        public float Distance;
        public int CoverArmorBonus;
        public bool StrikeOpening;
        public bool OnOwnTurn;
        // Whether the Strike is an action of its own, a part of another one or a reaction (CreatureAction).
        public CreatureAction.Scopes ActionScope;
        public int StatusPenalty;
        // The damage the spells affecting the attacker add to the Strike on a hit.
        public readonly List<DamagePacket> ListSpellStrikeDamage;
        public bool ForcesLethalStrikes;

        // The reactions used against this Strike, by its target and by the creatures around it.
        public readonly AttackReactions Reactions;

        // The attack roll. Natural is the roll the degree is read from: a fortune or a defensive reroll replaces it.
        public int RolledNatural;
        public int NaturalBeforeDefense;
        public int Natural;
        public bool UsesFortune;
        // The attack critically fails whatever its roll, as a lucky number that came up twice (SpellReroll).
        public bool FailsCritically;
        public int AttackBonus;
        public int AttackPenalty;
        public int Armor;
        // The circumstance bonus to its Armor Class the target has against this attacker alone. It counts for the whole Strike, even when the attack roll used it.
        public int TargetArmorAgainstAttacker;
        public StrikeDegree Degree;

        // The damage rolled, before the target's resistances.
        public int Damage;
        public DamagePacket AugmentedDamage;
        public int AugmentedAmount;
        // Damage of other types a Strike adds on a hit, such as a battle form's poison or an ally's spell, each with its amount before the target's resistance to its type.
        public readonly List<DamagePacket> ListExtraDamage;
        public readonly List<int> ListExtraAmount;
        public bool Nonlethal;
        // The damage gives the target no flat check to end its conditions, such as confused, as when a confused creature strikes itself.
        public bool SkipsDamageFlatCheck;
        public bool CountStrike;
        public bool ExpendsLoadedShot;
        // Made at a space the attacker guessed for a creature it can't detect (EncounterGuessedSpace): a miss is told without its reason or the creature.
        public bool AtGuessedSpace;
        // The attack of a Strike that missed another creature first, rolled again against this one: it costs and counts nothing more.
        public bool IsRedirected;

        public StrikeContext(PlayerCharacter Attacker, PlayerCharacter Target, Weapon Attack, StrikeRoll Roll)
        {
            this.Attacker = Attacker;
            this.Target = Target;
            this.Attack = Attack;
            this.Roll = Roll;
            Reactions = new AttackReactions();
            ListSpellStrikeDamage = new List<DamagePacket>();
            ListExtraDamage = new List<DamagePacket>();
            ListExtraAmount = new List<int>();
        }

        // The attacker answered about its failed attack roll: the natural it keeps, with the bonus of its reroll when the Strike has no better circumstance bonus.
        public void KeepReroll(DefensiveRollChoice Reroll)
        {
            if (!Reroll.IsRerolled)
            {
                return;
            }

            AttackBonus += Math.Max(0, Reroll.CircumstanceBonus - Roll.CircumstanceBonus);
            Roll.RaiseCircumstanceBonus(Reroll.CircumstanceBonus);
            Natural = Reroll.SelectedNatural;
            NaturalBeforeDefense = Natural;
            UsesFortune = true;
            Degree = GetDegree();
        }

        // The degree of the attack roll as it stands, once a fortune, a defensive reroll or a raised Armor Class changed it.
        public StrikeDegree GetDegree()
        {
            return GetDegreeAgainst(Armor);
        }

        // The degree the attack roll would have against another Armor Class.
        public StrikeDegree GetDegreeAgainst(int OtherArmor)
        {
            if (FailsCritically)
            {
                return StrikeDegree.CriticalFailure;
            }

            StrikeDegree RolledDegree = Roll.GetDegree(Natural, AttackBonus, AttackPenalty, OtherArmor);
            if (RolledDegree == StrikeDegree.CriticalSuccess && Reactions.LowersCriticalHit())
            {
                return StrikeDegree.Success;
            }

            return RolledDegree;
        }

        // True when the numbers rolled are a critical hit, whatever turns the hits of the attacker into critical ones.
        public bool IsCriticalByRoll()
        {
            return PracticeMath.Degree(Natural, AttackBonus, AttackPenalty, Armor) == StrikeDegree.CriticalSuccess;
        }
    }
}
