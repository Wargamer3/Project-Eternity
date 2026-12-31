using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Trip, with a free hand or with an attack that has the trait for it.
    public sealed class TripManeuver : EncounterManeuver
    {
        // The average of the die of damage of a critical success.
        private const int AverageCriticalDamage = 3;

        private readonly string TripTraitPath;
        private readonly string FlankingTripTraitPath;
        // How much farther than the weapon or the hand the Trip reaches, as a lunge.
        private readonly int ReachBonusFeet;

        public TripManeuver(string TripTraitPath, string FlankingTripTraitPath)
            : this(TripTraitPath, FlankingTripTraitPath, 0)
        {
        }

        public TripManeuver(string TripTraitPath, string FlankingTripTraitPath, int ReachBonusFeet)
            : base(true, false, false, false, ManeuverNames.Trip)
        {
            this.TripTraitPath = TripTraitPath;
            this.FlankingTripTraitPath = FlankingTripTraitPath;
            this.ReachBonusFeet = ReachBonusFeet;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return !Character.Combat.IsRestrained();
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            if (!AthleticsManeuverRules.IsWithinSizeLimit(Character, Target))
            {
                return false;
            }
            if (GetTripWeapon(Fight, Character, Target) != null)
            {
                return true;
            }

            float Reach = OverworldEncounter.GetMeleeReachUnits(Character, Target, null) + PracticeMath.ToUnits(ReachBonusFeet);
            return AthleticsManeuverRules.HasManeuverHand(Fight, Character, RollNames.Trip) && CombatFrame.Distance(Character, Target) <= Reach;
        }

        public override int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon TripWeapon = GetTripWeapon(Fight, Character, Target);
            if (Target.Combat.Prone || (TripWeapon == null && !AthleticsManeuverRules.HasHandForAI(Character)))
            {
                return 0;
            }

            AIDegreeOdds Odds = new AIDegreeOdds();
            int Bonus = AthleticsManeuverRules.GetAthleticsModifier(Character, TripWeapon, RollNames.Trip);
            Odds.AddSkillRoll(Character, "Athletics", Bonus, AthleticsManeuverRules.GetMultipleAttackPenalty(Character, TripWeapon), GetDifficultyClass(Target));
            int Weakening = ManeuverWeakeningAI.GetAIWeakening(Fight, Character, Target, Odds, new ManeuverHarm("Prone", 0), new ManeuverHarm("Prone", AverageCriticalDamage));
            return Weakening + Character.Combat.GetAICheckWorth(RollNames.Trip, Odds);
        }

        private static int GetDifficultyClass(PlayerCharacter Target)
        {
            return Target.Combat.GetForcedMovementDefenseDC(SaveDifficulty.GetManeuverDC(Target, "Reflex", "Trip"));
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            Weapon Weapon = GetTripWeapon(Fight, Character, Target);
            if (Weapon == null)
            {
                AthleticsManeuverRules.FreeManeuverHand(Character, RollNames.Trip);
            }

            int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, Weapon);

            Character.Combat.CountAttack(Target);
            int DC = GetDifficultyClass(Target);
            int Bonus = AthleticsManeuverRules.GetAthleticsModifier(Character, Weapon, RollNames.Trip);
            StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Character, Target, "Athletics", Natural, Bonus, Penalty, DC, RollNames.Trip);
            CheckEvent TripCheck = new CheckEvent(Character, CheckEvent.CheckKinds.Skill, "Athletics", Degree, RollNames.Trip);
            TripCheck.WasOpponentOffGuard = Fight.TargetOffGuard(Character, Target, false) || Target.Combat.HasStrikeOpening(Character, Weapon);
            if (Degree == StrikeDegree.CriticalSuccess || Degree == StrikeDegree.Success)
            {
                KnockDown(Character, Target, Degree == StrikeDegree.CriticalSuccess);
            }
            else if (Degree == StrikeDegree.CriticalFailure)
            {
                GivenUnarmedAttack SpellAttack = Character.UnarmedAttacks.GetGivenAttack(Weapon);
                if (SpellAttack != null && SpellAttack.Rules.IsLostOnFailedTrip)
                {
                    SpellAttack.IsLost = true;
                }
                else
                {
                    Character.Combat.Prone = true;
                }
            }
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Trip").AddText(": ").AddDegree(Degree).AddText("."));
            AthleticsManeuverRules.FinishManeuver(Fight, Character, Target, Weapon, TripCheck);
        }

        // What a Trip that succeeded does to its target.
        public static void KnockDown(PlayerCharacter TripUser, PlayerCharacter Target, bool IsCritical)
        {
            Target.Combat.KnockProne(TripUser);
            if (IsCritical)
            {
                LifeSimCombatOperations.ApplyDamage(Target, "Bludgeoning", RandomHelper.Next(6) + 1);
            }
        }

        private Weapon GetTripWeapon(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            foreach (Weapon TrippingAttack in AthleticsManeuverRules.GetManeuverWeapons(Character))
            {
                if (CanTripWith(Fight, Character, Target, TrippingAttack))
                {
                    return TrippingAttack;
                }
            }

            return null;
        }

        private bool CanTripWith(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, Weapon Weapon)
        {
            if (Weapon.WeaponType != Weapon.WeaponTypes.Melee)
            {
                return false;
            }

            if (!AthleticsManeuverRules.IsWithinReach(Character, Target, Weapon, ReachBonusFeet))
            {
                return false;
            }

            Weapon.EnsureTraits();
            if (Weapon.HasTraitAsset(TripTraitPath) || SpaceSharing.TripsWithAnyAttack(Character, Target))
            {
                return true;
            }

            return Weapon.HasTraitAsset(FlankingTripTraitPath) && Fight.IsFlanked(Target, Character);
        }
    }
}
