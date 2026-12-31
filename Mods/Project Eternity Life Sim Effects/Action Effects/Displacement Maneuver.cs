using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Shove, or a Reposition, with a free hand or with an attack that has the trait for it.
    public sealed class DisplacementManeuver : EncounterManeuver
    {
        private readonly bool PushAway;
        private readonly string WeaponTraitPath;
        // How much farther than the weapon the maneuver reaches, as a lunge.
        private readonly int ReachBonusFeet;

        public DisplacementManeuver(bool PushAway, string WeaponTraitPath)
            : this(PushAway, WeaponTraitPath, 0)
        {
        }

        public DisplacementManeuver(bool PushAway, string WeaponTraitPath, int ReachBonusFeet)
            : base(true, true, false, false, GetManeuverName(PushAway))
        {
            this.PushAway = PushAway;
            this.WeaponTraitPath = WeaponTraitPath;
            this.ReachBonusFeet = ReachBonusFeet;
        }

        private static string GetManeuverName(bool PushAway)
        {
            if (PushAway)
            {
                return ManeuverNames.Shove;
            }

            return ManeuverNames.Reposition;
        }

        private string GetManeuverName()
        {
            if (PushAway)
            {
                return "Shove";
            }

            return "Reposition";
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
            if ((!PushAway && Target.Combat.IsHeldBy(Character)) || GetManeuverWeapon(Character, Target) != null)
            {
                return true;
            }
            return AthleticsManeuverRules.HasManeuverHand(Fight, Character, GetManeuverName()) && CombatFrame.Distance(Character, Target) <= OverworldEncounter.GetMeleeReachUnits(Character, Target, null);
        }

        public override int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            Weapon ManeuverWeapon = GetManeuverWeapon(Character, Target);
            if (!PushAway || (ManeuverWeapon == null && !AthleticsManeuverRules.HasHandForAI(Character)))
            {
                return 0;
            }

            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.AddSkillRoll(Character, "Athletics", AthleticsManeuverRules.GetAthleticsModifier(Character, ManeuverWeapon, RollNames.Shove),
                AthleticsManeuverRules.GetMultipleAttackPenalty(Character, ManeuverWeapon),
                Target.Combat.GetForcedMovementDefenseDC(SaveDifficulty.GetManeuverDC(Target, "Fortitude", RollNames.Shove)));
            return PushWeakeningAI.GetAIWeakening(Fight, Character, Target, Odds, 1) + Character.Combat.GetAICheckWorth(RollNames.Shove, Odds);
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            ApplyGrantedCheck(Fight, Character, Target, Natural, 0);
        }

        // The maneuver made as an attack, with its multiple attack penalty, and the bonus something grants it, as a Shove an ally's cry grants after a critical hit.
        public void ApplyGrantedCheck(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural, int ExtraBonus)
        {
            Weapon ManeuverWeapon = GetManeuverWeapon(Character, Target);
            int Penalty = AthleticsManeuverRules.GetMultipleAttackPenalty(Character, ManeuverWeapon);
            Character.Combat.CountAttack(Target);
            ApplyAthleticsCheck(Fight, Character, Target, ManeuverWeapon, Natural, Penalty, ExtraBonus);
        }

        // A maneuver granted with the hands full, against a creature just struck in reach: only the size limit counts.
        public bool CanTargetWithHandsFull(PlayerCharacter Character, PlayerCharacter Target)
        {
            return AthleticsManeuverRules.IsWithinSizeLimit(Character, Target);
        }

        public void ApplySubordinateCheck(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural, int Penalty)
        {
            ApplyAthleticsCheck(Fight, Character, Target, GetManeuverWeapon(Character, Target), Natural, Penalty, 0);
        }

        private void ApplyAthleticsCheck(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, Weapon ManeuverWeapon, int Natural, int Penalty, int ExtraBonus)
        {
            string ManeuverName = GetManeuverName();
            if (ManeuverWeapon == null)
            {
                AthleticsManeuverRules.FreeManeuverHand(Character, ManeuverName);
            }

            int DC = Target.Combat.GetForcedMovementDefenseDC(SaveDifficulty.GetManeuverDC(Target, "Fortitude", ManeuverName));
            int Bonus = AthleticsManeuverRules.GetAthleticsModifier(Character, ManeuverWeapon, ManeuverName) + ExtraBonus;
            StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Character, Target, "Athletics", Natural, Bonus, Penalty, DC, ManeuverName);
            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction(ManeuverName).AddText(" on ").AddCombatant(Target).AddText(": ").AddDegree(Degree).AddText("."));
            AthleticsManeuverRules.FinishManeuver(Fight, Character, Target, ManeuverWeapon, Degree, ManeuverName);

            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (Degree == StrikeDegree.CriticalFailure)
            {
                if (PushAway)
                {
                    Character.Combat.Prone = true;
                }
                else
                {
                    Encounter.OfferCombatDisplacement(Target, Character, PracticeMath.ToUnits(5f), OverworldEncounter.GetMeleeReachUnits(Target, Character, null));
                }
            }
            else if (Degree == StrikeDegree.Success || Degree == StrikeDegree.CriticalSuccess)
            {
                if (PushAway)
                {
                    PushAsShove(Fight, Character, Target, Degree == StrikeDegree.CriticalSuccess);
                }
                else
                {
                    int Steps = 1;
                    if (Degree == StrikeDegree.CriticalSuccess)
                    {
                        Steps = 2;
                    }

                    float Reach = OverworldEncounter.GetMeleeReachUnits(Character, Target, ManeuverWeapon);
                    Encounter.OfferCombatDisplacement(Character, Target, PracticeMath.ToUnits(5f * Steps), Reach);
                }
            }
        }

        // What a Shove that succeeded does to its target: the push, with what the traits and feats of its user add, then the Stride after it.
        public static void PushAsShove(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, bool IsCritical)
        {
            PushAsShove(Fight, Character, Target, IsCritical, true, 1);
        }

        // Steps: how many steps of 5 feet the push goes, twice as many when it is critical.
        public static void PushAsShove(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, bool IsCritical, bool FollowTriggersReactions, int Steps)
        {
            OverworldEncounter Encounter = Character.Combat.CombatEncounter;
            if (IsCritical)
            {
                Steps *= 2;
            }

            LifeSimCharacterParams Params = LifeSimCharacterParams.GlobalParams;
            LifeSimShovePushContext PushContext = Params.ShovePushContext;
            PushContext.CriticalSuccess = IsCritical;
            PushContext.ExtraSteps = 0;
            PushContext.PushResult = null;
            foreach (BaseAutomaticSkill TraitSkill in Character.GetTraitSkills())
            {
                Params.BattleContext.Self = Character;
                Params.BattleContext.Opponent = Target;
                Params.BattleContext.Roll = null;
                Params.BattleContext.Fight = Fight;
                TraitSkill.AddSkillEffectsToTarget(LifeSimRequirement.BeforeShovePushRequirementName);
            }

            Steps += PushContext.ExtraSteps;
            Encounter.PushCombatant(Character, Target, Steps, PracticeMath.ToUnits(5f), IsCritical, new ShovePushSkills(Character, FollowTriggersReactions, false));
        }

        private Weapon GetManeuverWeapon(PlayerCharacter Character, PlayerCharacter Target)
        {
            if (string.IsNullOrEmpty(WeaponTraitPath))
            {
                return null;
            }

            foreach (Weapon DisplacingAttack in AthleticsManeuverRules.GetManeuverWeapons(Character))
            {
                if (CanDisplaceWithWeapon(Character, Target, DisplacingAttack))
                {
                    return DisplacingAttack;
                }
            }

            return null;
        }

        private bool CanDisplaceWithWeapon(PlayerCharacter Character, PlayerCharacter Target, Weapon Weapon)
        {
            return Weapon.WeaponType == Weapon.WeaponTypes.Melee && Weapon.HasTraitAsset(WeaponTraitPath)
                && AthleticsManeuverRules.IsWithinReach(Character, Target, Weapon, ReachBonusFeet);
        }
    }
}
