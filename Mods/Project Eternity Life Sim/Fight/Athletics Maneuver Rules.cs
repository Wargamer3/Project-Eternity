using System;
using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What the Athletics maneuvers share, as a Grapple or a Trip, whether an action, a spell or an attack makes them.
    public static class AthleticsManeuverRules
    {
        // True when the creature reaches the target with the weapon, or its empty hand for a null one, and the feet a lunge adds.
        public static bool IsWithinReach(PlayerCharacter Character, PlayerCharacter Target, Weapon ManeuverWeapon, int ReachBonusFeet)
        {
            float ReachFeet = MeleeReach.GetFeet(Character, ManeuverWeapon) + ReachBonusFeet;
            return CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetReachUnits(Character, Target, ReachFeet);
        }

        public static bool IsWithinSizeLimit(PlayerCharacter Character, PlayerCharacter Target)
        {
            return CountSizesLarger(Character, Target) <= Character.Combat.AthleticsManeuverSizeLimit;
        }

        // A stance can let its user Disarm larger creatures.
        public static bool IsWithinDisarmSizeLimit(PlayerCharacter Character, PlayerCharacter Target)
        {
            return IsWithinSizeLimit(Character, Target) || CountSizesLarger(Character, Target) <= Character.Combat.GetStanceDisarmSizeLimit();
        }

        private static int CountSizesLarger(PlayerCharacter Character, PlayerCharacter Target)
        {
            return Convert.ToInt32(Target.CreatureSize.GetSize()) - Convert.ToInt32(Character.CreatureSize.GetSize());
        }

        // True for a creature that can disarm, grapple, shove or trip without a weapon made for it: it has a free hand, or it needs none.
        public static bool HasManeuverHand(Skirmish Fight, PlayerCharacter Character)
        {
            return NeedsNoFreeHand(Character) || HasFreeHand(Fight, Character);
        }

        // For one maneuver, which some characters make without their hands.
        public static bool HasManeuverHand(Skirmish Fight, PlayerCharacter Character, string ManeuverName)
        {
            return Character.Combat.ListHandlessManeuver.Contains(ManeuverName) || HasManeuverHand(Fight, Character);
        }

        public static void FreeManeuverHand(PlayerCharacter Character, string ManeuverName)
        {
            if (!Character.Combat.ListHandlessManeuver.Contains(ManeuverName))
            {
                FreeManeuverHand(Character);
            }
        }

        private static bool NeedsNoFreeHand(PlayerCharacter Character)
        {
            return Character.Combat.ManeuversWithoutFreeHand
                || (Character.Combat.MonasticManeuversWithoutFreeHand && Character.Combat.GetEquippedMeleeStrikeSubstitution() != null);
        }

        // A second hand on a weapon that can be held in one lets go of it for the maneuver, unless the creature needs no free hand for it.
        public static void FreeManeuverHand(PlayerCharacter Character)
        {
            if (!NeedsNoFreeHand(Character))
            {
                WeaponGrip.FreeHand(Character);
            }
        }

        public static bool HasFreeHand(Skirmish Fight, PlayerCharacter Character)
        {
            return CountFreeHands(Fight, Character) > 0;
        }

        // The hands a maneuver or another action can use: a second hand on a weapon that can be held in one lets go of it for that.
        public static int CountFreeHands(Skirmish Fight, PlayerCharacter Character)
        {
            int FreeHands = WeaponGrip.CountUsableHands(Character);
            foreach (PlayerCharacter Combatant in Fight.Bodies)
            {
                if (Combatant.Combat.IsHeldByHand(Character))
                {
                    FreeHands--;
                }
            }
            return Math.Max(0, FreeHands);
        }

        // The weapons and attacks a creature can use for a maneuver whose trait they have, in the order it picks them: those of its stance, those it holds or those of its
        // battle form, then the other attacks of its body.
        public static List<Weapon> GetManeuverWeapons(PlayerCharacter Character)
        {
            List<Weapon> ListWeapon = new List<Weapon>(Character.Combat.GetStanceWeapons());
            if (Character.Combat.CurrentWeapon() != null)
            {
                ListWeapon.Add(Character.Combat.CurrentWeapon());
            }

            if (Character.Combat.OtherWeapon != null && !Character.Combat.StrikesWithBodyOnly())
            {
                ListWeapon.Add(Character.Combat.OtherWeapon);
            }

            ListWeapon.AddRange(Character.BattleForm.GetWeapons());
            ListWeapon.AddRange(Character.UnarmedAttacks.GetReactionWeapons());
            return ListWeapon;
        }

        // ManeuverName: the action the check is for, whose name a bonus to it alone gives (RollNames).
        public static int GetAthleticsModifier(PlayerCharacter Character, Weapon ManeuverWeapon, string ManeuverName)
        {
            int Penalty = Math.Max(Character.Combat.CircumstancePenalty("Athletics"), Character.Combat.GetWeaponGripPenalty(ManeuverWeapon));
            List<string> ListCheckName = new List<string>();
            ListCheckName.Add(RollNames.AthleticsAttack);
            ListCheckName.Add(ManeuverName);
            int Modifier = Character.Combat.GetSkillAttackModifier("Athletics") + Character.ActiveSpells.GetExtraSkillBonus("Athletics", ListCheckName) - Penalty;
            // The best of the skills it can use for the maneuver counts.
            foreach (ManeuverSkill OtherSkill in Character.Combat.ListManeuverSkill)
            {
                if (OtherSkill.IsFor(Character, ManeuverName))
                {
                    Modifier = Math.Max(Modifier, OtherSkill.GetModifier(Character, ListCheckName) - Character.Combat.GetWeaponGripPenalty(ManeuverWeapon));
                }
            }

            return Modifier;
        }

        // The modifier of an Athletics check to Disarm. The bonus of a stance is a circumstance one, which doesn't stack with those of spells.
        // True when the character disarms better with a sleight of hand than with its strength.
        public static bool DisarmsWithThievery(PlayerCharacter Character, Weapon DisarmWeapon)
        {
            return Character.Combat.DisarmsWithThievery && GetThieveryDisarmModifier(Character, DisarmWeapon) >= GetDisarmModifier(Character, DisarmWeapon);
        }

        public static int GetThieveryDisarmModifier(PlayerCharacter Character, Weapon DisarmWeapon)
        {
            int Penalty = Math.Max(Character.Combat.CircumstancePenalty("Thievery"), Character.Combat.GetWeaponGripPenalty(DisarmWeapon));
            List<string> ListCheckName = new List<string>();
            ListCheckName.Add(RollNames.Disarm);
            return Character.Combat.GetSkillAttackModifier("Thievery") + Character.ActiveSpells.GetExtraSkillBonus("Thievery", ListCheckName) - Penalty;
        }

        public static int GetDisarmModifier(PlayerCharacter Character, Weapon DisarmWeapon)
        {
            CharacterActiveSpells Spells = Character.ActiveSpells;
            int SkillBonus = Math.Max(Spells.GetBonus("Circumstance", "Skill"), Spells.GetBonus("Circumstance", "Athletics"));
            int SpellBonus = Math.Max(SkillBonus, Math.Max(Spells.GetBonus("Circumstance", RollNames.AthleticsAttack), Spells.GetBonus("Circumstance", RollNames.Disarm)));
            int DisarmBonus = Math.Max(Character.Combat.GetStanceDisarmBonus(), Character.Combat.GetUntrainedActionBonus("Athletics"));
            return GetAthleticsModifier(Character, DisarmWeapon, RollNames.Disarm) + Math.Max(0, DisarmBonus - SpellBonus);
        }

        // The modifier of an Athletics check to Escape, which is an attack too.
        public static int GetEscapeModifier(PlayerCharacter Character)
        {
            List<string> ListCheckName = new List<string>();
            ListCheckName.Add(RollNames.AthleticsAttack);
            ListCheckName.Add(RollNames.Escape);
            return Character.Combat.GetSkillAttackModifier("Athletics") + Character.ActiveSpells.GetExtraSkillBonus("Athletics", ListCheckName) - Character.Combat.GetEscapePenalty("Athletics");
        }

        public static int GetMultipleAttackPenalty(PlayerCharacter Character, Weapon ManeuverWeapon)
        {
            int Previous = Character.Combat.ManeuverAttackCount;
            int Penalty = PracticeMath.MapPenalty(Previous);
            if (ManeuverWeapon == null || ManeuverWeapon.ListTraits == null)
            {
                return LowerAttackPenalty(Character, ManeuverWeapon, Penalty);
            }

            StrikeRoll Roll = new StrikeRoll { Who = Character, Weapon = ManeuverWeapon, DamageType = ManeuverWeapon.DamageType, StrikesAlreadyMade = Previous, UntypedPenalty = Penalty };
            LifeSimCombatOperations.RunTraits(ManeuverWeapon.ListTraits, Roll);
            return LowerAttackPenalty(Character, ManeuverWeapon, Roll.UntypedPenalty);
        }

        // The feats of the character can lower the penalty of its maneuvers.
        private static int LowerAttackPenalty(PlayerCharacter Character, Weapon ManeuverWeapon, int Penalty)
        {
            int LoweredPenalty = Penalty;
            foreach (ManeuverAttackPenalty OwnPenalty in Character.Combat.ListManeuverAttackPenalty)
            {
                LoweredPenalty = OwnPenalty.Lower(LoweredPenalty, Character.Combat.ManeuverAttackCount, ManeuverWeapon);
            }

            return LoweredPenalty;
        }

        // True when the AI has the creature use a hand: a character, or a creature that wields a weapon it holds. One that only fights with its body, as a wolf, may have none.
        // It doesn't let go of its weapon with a hand for it, which would weaken its Strikes.
        public static bool HasHandForAI(PlayerCharacter Creature)
        {
            if (Creature.Combat.GetFreeHandCount() <= 0)
            {
                return false;
            }

            List<Weapon> ListHeldWeapon = Creature.Combat.GetHeldWeapons();
            foreach (Weapon HeldWeapon in ListHeldWeapon)
            {
                if (!HeldWeapon.HasPrintedAttackBonus || !string.IsNullOrEmpty(HeldWeapon.Material))
                {
                    return true;
                }
            }

            return ListHeldWeapon.Count == 0;
        }

        private static int GetGrappleModifier(PlayerCharacter Character, Weapon GripWeapon)
        {
            return GetAthleticsModifier(Character, GripWeapon, "Grapple") + Character.Combat.GetStanceGrappleBonus();
        }

        // How likely each degree of a Grapple is, for the AI, which never rolls it.
        public static AIDegreeOdds GetAIGrappleOdds(PlayerCharacter Character, PlayerCharacter Target, Weapon GripWeapon)
        {
            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.AddSkillRoll(Character, "Athletics", GetGrappleModifier(Character, GripWeapon), GetMultipleAttackPenalty(Character, GripWeapon), SaveDifficulty.GetManeuverDC(Target, "Fortitude", "Grapple"));
            return Odds;
        }

        public static StrikeDegree GetGrappleDegree(PlayerCharacter Character, PlayerCharacter Target, Weapon GripWeapon, int Natural, int AttackPenalty)
        {
            int DC = SaveDifficulty.GetManeuverDC(Target, "Fortitude", "Grapple");
            return LifeSimCombatOperations.RollSkillCheckAgainst(Character, Target, "Athletics", Natural, GetGrappleModifier(Character, GripWeapon), AttackPenalty, DC, "Grapple");
        }

        // A Grapple with the attack, or with a free hand when it is null: the target is held as far as it reaches, or restrained, or the character lets go of it.
        public static StrikeDegree Grapple(PlayerCharacter Character, PlayerCharacter Target, Weapon GripWeapon, int Natural, int AttackPenalty)
        {
            if (GripWeapon == null)
            {
                FreeManeuverHand(Character);
            }

            StrikeDegree Degree = GetGrappleDegree(Character, Target, GripWeapon, Natural, AttackPenalty);
            if (Degree == StrikeDegree.CriticalSuccess || Degree == StrikeDegree.Success)
            {
                float Reach = OverworldEncounter.GetMeleeReachUnits(Character, Target, GripWeapon);
                Target.Combat.HoldWithGrapple(Character, Degree == StrikeDegree.CriticalSuccess, Reach, GripWeapon);
                OverworldEncounter.FaceStrikeTarget(Target, Character);
            }
            else
            {
                ApplyGrappleFailure(Character, Target, Degree);
            }

            return Degree;
        }

        // What follows a maneuver that succeeded: what the traits and feats of its user add, as a bruise, then the touch of one made with the body, a hand or an unarmed
        // attack. One with a weapon doesn't touch its target.
        public static void FinishManeuver(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, Weapon ManeuverWeapon, StrikeDegree Degree, string ManeuverName)
        {
            FinishManeuver(Fight, Character, Target, ManeuverWeapon, new CheckEvent(Character, CheckEvent.CheckKinds.Skill, "Athletics", Degree, ManeuverName));
        }

        public static void FinishManeuver(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, Weapon ManeuverWeapon, CheckEvent ManeuverCheck)
        {
            if (ManeuverCheck.Degree < StrikeDegree.Success)
            {
                return;
            }

            TraitMoment.PlayCheck(Fight, Target, LifeSimRequirement.AfterManeuverSuccessRequirementName, ManeuverCheck);
            if (ManeuverWeapon == null || ManeuverWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                Fight.OfferTouch(Character, Target);
            }
        }

        // The same for a Grapple, which also holds its target.
        public static void OfferGrapple(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, Weapon GripWeapon, StrikeDegree Degree)
        {
            FinishManeuver(Fight, Character, Target, GripWeapon, Degree, RollNames.Grapple);
            if (Degree >= StrikeDegree.Success)
            {
                Fight.OfferGrab(Character, Target);
            }
        }

        public static void ApplyGrappleFailure(PlayerCharacter Character, PlayerCharacter Target, StrikeDegree Degree)
        {
            Target.Combat.ReleaseGrapple(Character);
            if (Degree == StrikeDegree.CriticalFailure)
            {
                Character.Combat.Prone = true;
            }
        }
    }
}
