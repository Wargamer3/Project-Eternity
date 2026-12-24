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

        public static int GetAthleticsModifier(PlayerCharacter Character, Weapon ManeuverWeapon)
        {
            int Penalty = Math.Max(Character.Combat.CircumstancePenalty("Athletics"), Character.Combat.GetWeaponGripPenalty(ManeuverWeapon));
            List<string> ListCheckName = new List<string>();
            ListCheckName.Add(RollNames.AthleticsAttack);
            return Character.Combat.GetAthleticsModifier() + Character.ActiveSpells.GetExtraSkillBonus("Athletics", ListCheckName) - Penalty;
        }

        // The modifier of an Athletics check to Disarm. The bonus of a stance is a circumstance one, which doesn't stack with those of spells.
        public static int GetDisarmModifier(PlayerCharacter Character, Weapon DisarmWeapon)
        {
            CharacterActiveSpells Spells = Character.ActiveSpells;
            int SkillBonus = Math.Max(Spells.GetBonus("Circumstance", "Skill"), Spells.GetBonus("Circumstance", "Athletics"));
            int SpellBonus = Math.Max(SkillBonus, Spells.GetBonus("Circumstance", RollNames.AthleticsAttack));
            return GetAthleticsModifier(Character, DisarmWeapon) + Math.Max(0, Character.Combat.GetStanceDisarmBonus() - SpellBonus);
        }

        // The modifier of an Athletics check to Escape, which is an attack too.
        public static int GetEscapeModifier(PlayerCharacter Character)
        {
            List<string> ListCheckName = new List<string>();
            ListCheckName.Add(RollNames.AthleticsAttack);
            ListCheckName.Add(RollNames.Escape);
            return Character.Combat.GetAthleticsModifier() + Character.ActiveSpells.GetExtraSkillBonus("Athletics", ListCheckName)
                - Character.Combat.CircumstancePenalty("Athletics");
        }

        public static int GetMultipleAttackPenalty(PlayerCharacter Character, Weapon ManeuverWeapon)
        {
            int Previous = Character.Combat.ManeuverAttackCount;
            int Penalty = PracticeMath.MapPenalty(Previous);
            if (ManeuverWeapon == null || ManeuverWeapon.ListTraits == null)
            {
                return Penalty;
            }

            StrikeRoll Roll = new StrikeRoll { Who = Character, Weapon = ManeuverWeapon, DamageType = ManeuverWeapon.DamageType, StrikesAlreadyMade = Previous, UntypedPenalty = Penalty };
            LifeSimCombatOperations.RunTraits(ManeuverWeapon.ListTraits, Roll);
            return Roll.UntypedPenalty;
        }

        public static StrikeDegree GetGrappleDegree(PlayerCharacter Character, PlayerCharacter Target, Weapon GripWeapon, int Natural, int AttackPenalty)
        {
            int DC = SaveDifficulty.GetManeuverDC(Target, "Fortitude", "Grapple");
            return LifeSimCombatOperations.RollSkillCheckAgainst(Character, Target, "Athletics", Natural, GetAthleticsModifier(Character, GripWeapon) + Character.Combat.GetStanceGrappleBonus(), AttackPenalty, DC);
        }

        // A Grapple with the attack, or with a free hand when it is null: the target is held as far as it reaches, or restrained, or the character lets go of it.
        public static StrikeDegree Grapple(PlayerCharacter Character, PlayerCharacter Target, Weapon GripWeapon, int Natural, int AttackPenalty)
        {
            if (GripWeapon == null)
            {
                WeaponGrip.FreeHand(Character);
            }

            StrikeDegree Degree = GetGrappleDegree(Character, Target, GripWeapon, Natural, AttackPenalty);
            if (Degree == StrikeDegree.CriticalSuccess || Degree == StrikeDegree.Success)
            {
                float Reach = OverworldEncounter.GetMeleeReachUnits(Character, Target, GripWeapon);
                Target.Combat.HoldWithGrapple(Character, Degree == StrikeDegree.CriticalSuccess, Reach, GripWeapon == null);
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
        public static void FinishManeuver(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, Weapon ManeuverWeapon, StrikeDegree Degree)
        {
            if (Degree < StrikeDegree.Success)
            {
                return;
            }

            PlaySuccessMoment(Fight, Character, Target);
            if (ManeuverWeapon == null || ManeuverWeapon.WeaponCategory == Weapon.WeaponCategories.Unarmed)
            {
                Fight.OfferTouch(Character, Target);
            }
        }

        private static void PlaySuccessMoment(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            LifeSimBattleContext BattleContext = LifeSimCharacterParams.GlobalParams.BattleContext;
            foreach (BaseAutomaticSkill ActiveSkill in Character.GetTraitSkills())
            {
                // Written before each skill: an effect can start damage, whose reactions use the context.
                BattleContext.Self = Character;
                BattleContext.Opponent = Target;
                BattleContext.Roll = null;
                BattleContext.Fight = Fight;
                ActiveSkill.AddSkillEffectsToTarget(LifeSimRequirement.AfterManeuverSuccessRequirementName);
            }
        }

        // The same for a Grapple, which also holds its target.
        public static void OfferGrapple(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, Weapon GripWeapon, StrikeDegree Degree)
        {
            FinishManeuver(Fight, Character, Target, GripWeapon, Degree);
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
