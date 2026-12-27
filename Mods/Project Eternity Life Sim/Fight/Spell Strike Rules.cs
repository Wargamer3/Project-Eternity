using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The rules of a Strike a spell has its user make as part of its cast or of its Sustain: the attack it is made with, how far it reaches and the creature it is made
    /// against (SpellStrikeTargets). The spell user strikes with what it has in hand: a weapon that fits the rules, or an unarmed attack when they allow it.
    /// </summary>
    public sealed class SpellStrikeRules
    {
        // GivenBySpell: the attack of this name the spell itself gives, as a rope that lashes, or what it has its user throw. LastWeapon: what the spell user made its last Strike with.
        // Any: a melee or a ranged Strike, with whatever it has. Thrown: a ranged Strike with a weapon that can be thrown.
        public enum Attacks { Melee, Ranged, Unarmed, GivenBySpell, LastWeapon, Any, Thrown }
        // How the weapon is held. OneHandWithoutShield: in one hand, with nothing or another melee weapon in the other. OneHand: in one hand, whatever the other holds.
        // KeepsHandFree: the other hand holds nothing, once it let go of a weapon that needs only one. FreeHandJoins: the empty hand takes hold of the weapon too, for the
        // Strike alone.
        public enum Grips { Any, TwoHands, OneHandWithoutShield, OneHand, KeepsHandFree, FreeHandJoins }
        // The creature the spell is cast at, one the spell user chooses as it makes the Strike, or one it chooses that no earlier Strike of the spell was made against.
        // EveryEnemy: a Strike against each enemy the attack reaches. EveryCreature: against each creature in the area of the spell, whatever its side.
        // CoveringCreature: one that stands in the way and gives lesser cover to the creature the spell is cast at.
        // AnotherFlanker: another of the enemies that flanked the spell user as it cast the spell.
        public enum Targets { CastTarget, ChosenCreature, AnotherCreature, EveryEnemy, EveryCreature, CoveringCreature, AnotherFlanker }
        // Which of the two melee weapons held one in each hand it is made with, the one with the agile trait last (WeaponGrip.GetMeleePair).
        // FirstHeld, SecondHeld: which of the two weapons held one in each hand, melee or ranged (WeaponGrip.GetHeldPair).
        public enum PairedWeapons { Any, First, Second, FirstHeld, SecondHeld }

        public Attacks Attack;
        public string GivenAttackName;
        // What the spell has its user pick up and throw, as a boulder. Null for a Strike made with an attack of its user.
        public Weapon ThrownObject;
        // False when the Strike can also be made with an unarmed attack.
        public bool NeedsHeldWeapon;
        public Grips Grip;
        // The only group its weapon can be from when it is a ranged one, for a Strike that can also be a melee one. Empty for any.
        public string RangedWeaponGroup;
        // The only group its weapon can be from, as Firearm, and the only base weapon it can be, as a staff. Empty for any.
        public string WeaponGroup;
        public string BaseWeaponPath;
        public bool RequiresTraining;
        // What the spell needs in hand, told when it can't be cast without it, as "a loaded firearm".
        public string WeaponNeeded;
        // How far the Strike reaches whatever its weapon. 0 for the reach or the range of the weapon.
        public float ReachFeet;
        // How much farther than its attack a melee Strike reaches, as a lunge.
        public int ReachBonusFeet;
        public float RangeIncrementMultiplier;
        // How many range increments away its target can be, for a ranged attack. 0 for as many as its weapon reaches.
        public int RangeIncrements;
        // The spell hurls the weapon, whatever it is, and brings it back to the hand.
        public bool HurlsWeapon;
        // The attack is rolled with the spell attack modifier, and the spellcasting attribute adds to its damage instead of Strength.
        public bool UsesSpellAttack;
        public Targets Target;
        // The enemy the Strike can't be made against, as the one its user springs away from. Null for none.
        public PlayerCharacter LeftCreature;
        // The enemies that flank the spell user as the spell is cast, for a Strike against another flanker.
        public readonly List<PlayerCharacter> ListFlanker;
        // The creature struck must stand in the area of the spell, or the spell does nothing.
        public bool TargetMustBeInArea;
        // The only types of damage the Strike can deal, which a versatile weapon turns to. Empty for any.
        public readonly List<string> ListDamageType;
        // What the spell does on a hit also needs the Strike to deal damage.
        public bool NeedsDamage;
        public PairedWeapons PairedWeapon;
        // The actions its ranged weapon takes to reload, at least and at most.
        public int MinimumReload;
        public int MaximumReload;
        // The traits its weapon has at least one of, and the groups it can be from instead. Both empty for any weapon.
        public readonly List<string> ListWeaponTraitPath;
        public readonly List<string> ListWeaponGroup;
        // The names its attack can have, as Horns. Empty for any.
        public readonly List<string> ListAttackName;
        // Its weapon wasn't reloaded since the last turn of its holder.
        public bool NeedsEarlierReload;
        // The spell user draws the weapon it strikes with as part of the spell. Null when it has none to draw.
        public bool DrawsWeapon;
        public Weapon DrawnWeapon;
        // The attacks the multiple attack penalty of the Strike counts before it, whatever their real number, or those it counts on top of them.
        public bool HasFixedEarlierAttacks;
        public int EarlierAttacks;
        // A penalty of its own to the attack roll, which a weapon with one of the spared traits doesn't take.
        public int RollPenalty;
        public readonly List<string> ListSparedTraitPath;
        // The thrown weapon that strikes several creatures before it lands, once it left the hand. Null for none.
        public Weapon FlyingWeapon;
        // The Strike is only made when the one before it hit.
        public bool NeedsPreviousHit;

        public SpellStrikeRules()
        {
            GivenAttackName = string.Empty;
            RangedWeaponGroup = string.Empty;
            WeaponGroup = string.Empty;
            BaseWeaponPath = string.Empty;
            WeaponNeeded = string.Empty;
            RangeIncrementMultiplier = 1f;
            MaximumReload = int.MaxValue;
            ListDamageType = new List<string>();
            ListWeaponTraitPath = new List<string>();
            ListWeaponGroup = new List<string>();
            ListAttackName = new List<string>();
            ListSparedTraitPath = new List<string>();
            ListFlanker = new List<PlayerCharacter>();
        }

        public int GetRollPenalty(Weapon StrikeAttack)
        {
            foreach (string SparedTraitPath in ListSparedTraitPath)
            {
                if (StrikeAttack.HasTraitAsset(SparedTraitPath))
                {
                    return 0;
                }
            }

            return RollPenalty;
        }

        // How many attacks the multiple attack penalty of the Strike counts before it, for a striker that already made some this turn.
        public int GetEarlierAttacks(int AttacksThisTurn)
        {
            if (HasFixedEarlierAttacks)
            {
                return EarlierAttacks;
            }

            return AttacksThisTurn + EarlierAttacks;
        }

        // True for a Strike made once against each of several creatures.
        public bool StrikesEveryTarget()
        {
            return Target == Targets.EveryEnemy || Target == Targets.EveryCreature;
        }

        // The attack the spell user makes the Strike with: a weapon in hand first, one ready to shoot before one that isn't. Null when nothing it has fits.
        public Weapon GetAttack(PlayerCharacter Striker, ActiveSpell StrikingSpell)
        {
            if (FlyingWeapon != null)
            {
                return FlyingWeapon;
            }

            Weapon UnreadyWeapon = null;
            foreach (Weapon UsableAttack in GetUsableAttacks(Striker, StrikingSpell))
            {
                if (!Striker.Combat.AllowsStrike(UsableAttack) || !Fits(Striker, UsableAttack, StrikingSpell))
                {
                    continue;
                }

                if (IsReady(UsableAttack))
                {
                    return UsableAttack;
                }

                if (UnreadyWeapon == null)
                {
                    UnreadyWeapon = UsableAttack;
                }
            }

            return UnreadyWeapon;
        }

        // Why the spell user can't make the Strike with what it has. Empty when it can.
        public string GetWeaponError(PlayerCharacter Striker, ActiveSpell StrikingSpell)
        {
            Weapon StrikeAttack = GetAttack(Striker, StrikingSpell);
            if (StrikeAttack != null && IsReady(StrikeAttack))
            {
                return string.Empty;
            }

            if (WeaponNeeded.Length > 0)
            {
                return "Needs " + WeaponNeeded + ".";
            }

            return "Needs an attack for its Strike.";
        }

        // A weapon that isn't a ranged one is thrown for a ranged Strike.
        public StrikeChoice GetChoice(PlayerCharacter Striker, Weapon StrikeAttack)
        {
            bool IsThrown = HurlsWeapon || Attack == Attacks.Thrown || (Attack == Attacks.Ranged && StrikeAttack.WeaponType != Weapon.WeaponTypes.Range);
            return new StrikeChoice(false, GetChosenDamageType(Striker, StrikeAttack), IsThrown, false);
        }

        // The type a versatile weapon turns to for the Strike. Empty when it keeps its own.
        private string GetChosenDamageType(PlayerCharacter Striker, Weapon StrikeAttack)
        {
            if (ListDamageType.Count == 0 || ListDamageType.Contains(StrikeAttack.DamageType))
            {
                return string.Empty;
            }

            foreach (string VersatileType in PracticeMath.GetVersatileTypes(Striker, StrikeAttack))
            {
                if (ListDamageType.Contains(VersatileType))
                {
                    return VersatileType;
                }
            }

            return string.Empty;
        }

        private bool DealsNeededDamage(PlayerCharacter Striker, Weapon StrikeAttack)
        {
            return ListDamageType.Count == 0 || ListDamageType.Contains(StrikeAttack.DamageType) || GetChosenDamageType(Striker, StrikeAttack).Length > 0;
        }

        public bool CanStrike(PlayerCharacter Striker, PlayerCharacter Target, Weapon StrikeAttack)
        {
            OverworldEncounter Encounter = Striker.Combat.CombatEncounter;
            if (Encounter == null || Target == null || StrikeAttack == null || Striker.CurrentHP <= 0 || !IsReady(StrikeAttack))
            {
                return false;
            }

            StrikeChoice Choice = GetChoice(Striker, StrikeAttack);
            return Encounter.IsStrikeTargetWithin(Striker, Target, StrikeAttack, StrikeAttack.IsRangedStrike(Choice), GetReachUnits(Encounter, Striker, Target, StrikeAttack, Choice));
        }

        // How far the Strike reaches when that isn't the reach or the range of its attack. 0 otherwise.
        public float GetFixedReachFeet(PlayerCharacter Striker, Weapon StrikeAttack)
        {
            if (ReachBonusFeet > 0 && StrikeAttack.WeaponType == Weapon.WeaponTypes.Melee)
            {
                return MeleeReach.GetFeet(Striker, StrikeAttack) + ReachBonusFeet;
            }

            return ReachFeet;
        }

        // The farthest the center of the target can be.
        private float GetReachUnits(OverworldEncounter Encounter, PlayerCharacter Striker, PlayerCharacter Target, Weapon StrikeAttack, StrikeChoice Choice)
        {
            bool IsRanged = StrikeAttack.IsRangedStrike(Choice);
            float FixedReachFeet = GetFixedReachFeet(Striker, StrikeAttack);
            // A bow stands in for an unarmed attack within half its first range increment. A thrown weapon does as far as it goes.
            if (Attack == Attacks.Unarmed && StrikeAttack.WeaponType == Weapon.WeaponTypes.Range && StrikeAttack.WeaponGroup == Weapon.WeaponGroups.Bow)
            {
                return Encounter.Fight.GetRangeIncrement(Striker, StrikeAttack) * .5f;
            }

            if (FixedReachFeet <= 0f)
            {
                float WeaponReach = Encounter.GetStrikeReachUnits(Striker, Target, StrikeAttack, Choice);
                if (!IsRanged)
                {
                    return WeaponReach;
                }

                if (RangeIncrements > 0)
                {
                    return Math.Min(WeaponReach, Encounter.Fight.GetRangeIncrement(Striker, StrikeAttack) * RangeIncrements);
                }

                return WeaponReach * RangeIncrementMultiplier;
            }

            if (IsRanged)
            {
                return PracticeMath.ToUnits(FixedReachFeet) + .01f;
            }

            return Math.Max(OverworldEncounter.GetMeleeReachUnits(Striker, Target, StrikeAttack), OverworldEncounter.GetReachUnits(Striker, Target, FixedReachFeet));
        }

        // The attacks the spell user has: those of its battle form alone, or its weapons in hand, that of its stance, then its unarmed attacks.
        private List<Weapon> GetUsableAttacks(PlayerCharacter Striker, ActiveSpell StrikingSpell)
        {
            List<Weapon> ListAttack = new List<Weapon>();
            if (ThrownObject != null)
            {
                ListAttack.Add(ThrownObject);
                return ListAttack;
            }

            if (DrawsWeapon)
            {
                if (DrawnWeapon != null)
                {
                    ListAttack.Add(DrawnWeapon);
                }

                return ListAttack;
            }

            if (Attack == Attacks.GivenBySpell)
            {
                foreach (GivenUnarmedAttack GivenAttack in StrikingSpell.ListUnarmedAttack)
                {
                    if (GivenAttack.Rules.Name == GivenAttackName && !GivenAttack.IsLost)
                    {
                        ListAttack.Add(GivenAttack.AttackWeapon);
                    }
                }

                return ListAttack;
            }

            if (Striker.BattleForm.HasForm())
            {
                ListAttack.AddRange(Striker.BattleForm.GetWeapons());
                return ListAttack;
            }

            ListAttack.AddRange(Striker.Combat.GetHeldWeapons());
            ListAttack.AddRange(Striker.Combat.GetStanceWeapons());
            ListAttack.AddRange(Striker.UnarmedAttacks.GetWeapons());
            // The attacks of a companion's body are in its hands, but aren't weapons it holds.
            foreach (NaturalAttack OwnedAttack in Striker.ListNaturalAttack)
            {
                if (!ListAttack.Contains(OwnedAttack.GetWeapon()) && !Striker.UnarmedAttacks.IsLost(OwnedAttack))
                {
                    ListAttack.Add(OwnedAttack.GetWeapon());
                }
            }

            return ListAttack;
        }

        private bool Fits(PlayerCharacter Striker, Weapon StrikeAttack, ActiveSpell StrikingSpell)
        {
            if (!DealsNeededDamage(Striker, StrikeAttack))
            {
                return false;
            }

            if (ListAttackName.Count > 0 && !ListAttackName.Contains(StrikeAttack.Name))
            {
                return false;
            }

            // The spell user strikes with what it drew, whatever it is.
            if (DrawsWeapon)
            {
                return true;
            }

            if (PairedWeapon != PairedWeapons.Any && !IsPairedWeapon(Striker, StrikeAttack))
            {
                return false;
            }

            if (!HasNeededTraitOrGroup(StrikeAttack))
            {
                return false;
            }

            if (StrikeAttack.Reload < MinimumReload || StrikeAttack.Reload > MaximumReload || (NeedsEarlierReload && StrikeAttack.Load.ReloadedThisTurn))
            {
                return false;
            }

            bool IsUnarmed = StrikeAttack.WeaponCategory == Weapon.WeaponCategories.Unarmed;
            switch (Attack)
            {
                case Attacks.GivenBySpell:
                    return true;

                case Attacks.Unarmed:
                    if (!IsUnarmed && !StandsInForUnarmed(Striker, StrikeAttack))
                    {
                        return false;
                    }

                    break;

                case Attacks.LastWeapon:
                    StrikeContext FollowedStrike = StrikingSpell.SourceCastableSpell.FollowedStrike;
                    return FollowedStrike != null && FollowedStrike.Attack == StrikeAttack;

                case Attacks.Any:
                    break;

                case Attacks.Thrown:
                    if (!StrikeAttack.CanBeThrown())
                    {
                        return false;
                    }

                    break;

                case Attacks.Ranged:
                    if (StrikeAttack.WeaponType != Weapon.WeaponTypes.Range && !StrikeAttack.CanBeThrown())
                    {
                        return false;
                    }

                    break;

                default:
                    if (StrikeAttack.WeaponType != Weapon.WeaponTypes.Melee)
                    {
                        return false;
                    }

                    break;
            }

            if (NeedsHeldWeapon && (IsUnarmed || !Striker.Combat.IsHoldingWeapon(StrikeAttack)))
            {
                return false;
            }

            if (RangedWeaponGroup.Length > 0 && StrikeAttack.WeaponType == Weapon.WeaponTypes.Range && StrikeAttack.WeaponGroup.ToString() != RangedWeaponGroup)
            {
                return false;
            }

            if (WeaponGroup.Length > 0 && StrikeAttack.WeaponGroup.ToString() != WeaponGroup)
            {
                return false;
            }

            if (BaseWeaponPath.Length > 0 && !string.Equals(StrikeAttack.GetBaseWeaponPath(), BaseWeaponPath, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            if (RequiresTraining && PracticeMath.GetWeaponProficiencyRank(Striker, StrikeAttack) == Proficiency.ProficiencyRanks.None)
            {
                return false;
            }

            return FitsGrip(Striker, StrikeAttack);
        }

        // True for a weapon the feats of the striker let it use where an unarmed attack is asked: a melee weapon of its monastery, or the ranged one its stance is built on.
        private static bool StandsInForUnarmed(PlayerCharacter Striker, Weapon StrikeAttack)
        {
            if (Striker.Combat.GetEquippedMeleeStrikeSubstitution() == StrikeAttack)
            {
                return true;
            }

            CombatStance Stance = Striker.Combat.GetActiveStance();
            return Stance != null && StrikeAttack.WeaponType == Weapon.WeaponTypes.Range && Stance.GetStrikeWeapon(Striker) == StrikeAttack;
        }

        private bool HasNeededTraitOrGroup(Weapon StrikeAttack)
        {
            foreach (string WeaponTraitPath in ListWeaponTraitPath)
            {
                if (StrikeAttack.HasTraitAsset(WeaponTraitPath))
                {
                    return true;
                }
            }

            if (ListWeaponGroup.Count > 0)
            {
                return ListWeaponGroup.Contains(StrikeAttack.WeaponGroup.ToString());
            }

            return ListWeaponTraitPath.Count == 0;
        }

        private bool IsPairedWeapon(PlayerCharacter Striker, Weapon StrikeAttack)
        {
            bool IsAnyPair = PairedWeapon == PairedWeapons.FirstHeld || PairedWeapon == PairedWeapons.SecondHeld;
            List<Weapon> ListPairedWeapon = WeaponGrip.GetMeleePair(Striker);
            if (IsAnyPair)
            {
                ListPairedWeapon = WeaponGrip.GetHeldPair(Striker);
            }

            if (ListPairedWeapon.Count == 0 && Striker.Combat.Owner != null && Striker.ListNaturalAttack.Count > 1)
            {
                ListPairedWeapon.Add(Striker.ListNaturalAttack[0].GetWeapon());
                ListPairedWeapon.Add(Striker.ListNaturalAttack[1].GetWeapon());
            }

            if (ListPairedWeapon.Count == 0)
            {
                return false;
            }

            if (PairedWeapon == PairedWeapons.First || PairedWeapon == PairedWeapons.FirstHeld)
            {
                return ListPairedWeapon[0] == StrikeAttack;
            }

            return ListPairedWeapon[1] == StrikeAttack;
        }

        private bool FitsGrip(PlayerCharacter Striker, Weapon StrikeAttack)
        {
            switch (Grip)
            {
                case Grips.TwoHands:
                    return Striker.Combat.CountHandsOn(StrikeAttack) == 2 && WeaponGrip.GetSecondWeaponFromStance(Striker) == null;

                case Grips.OneHandWithoutShield:
                    if (Striker.Combat.CountHandsOn(StrikeAttack) != 1)
                    {
                        return false;
                    }

                    foreach (Weapon HeldWeapon in Striker.Combat.GetHeldWeapons())
                    {
                        if (HeldWeapon != StrikeAttack)
                        {
                            return HeldWeapon.WeaponType == Weapon.WeaponTypes.Melee;
                        }
                    }

                    return Striker.Combat.GetFreeHandCount() > 0;

                case Grips.OneHand:
                    return Striker.Combat.CountHandsOn(StrikeAttack) == 1;

                case Grips.KeepsHandFree:
                case Grips.FreeHandJoins:
                    return WeaponGrip.CountUsableHands(Striker) > 0;

                default:
                    return true;
            }
        }

        public static bool IsReady(Weapon StrikeAttack)
        {
            return StrikeAttack.WeaponType != Weapon.WeaponTypes.Range || StrikeAttack.Load.IsReady();
        }
    }
}
