using System;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A Feint: on a success the target is off-guard against the next attacks of the character, usually one, before the end of its turn, and on a critical success against
    // all its melee attacks until the end of its next turn.
    public sealed class FeintManeuver : EncounterManeuver
    {
        private readonly string DeceptionProficiency;
        private readonly int OpeningCount;
        // What the DC comes from: Perception, or a save by its name.
        private readonly string Defense;

        public FeintManeuver(string DeceptionProficiency, int OpeningCount)
            : this(DeceptionProficiency, OpeningCount, RollNames.Perception)
        {
        }

        public FeintManeuver(string DeceptionProficiency, int OpeningCount, string Defense)
            : base(true, false, false, false, ManeuverNames.Feint)
        {
            this.DeceptionProficiency = DeceptionProficiency;
            this.OpeningCount = OpeningCount;
            this.Defense = Defense;
        }

        public override bool CanUse(PlayerCharacter Character)
        {
            return Character.Combat.CanUseTrainedAction("Deception");
        }

        private bool IsTrained(PlayerCharacter Character)
        {
            return Character.DicProficiencyLevelByName.TryGetValue(DeceptionProficiency, out ProficiencyLink Deception) && Deception.ProficiencyRank >= Proficiency.ProficiencyRanks.Trained;
        }

        // An untrained creature a spell lets Feint adds its level instead of a proficiency bonus. One that does without training adds what it has for any skill.
        private int GetDeceptionModifier(PlayerCharacter Character)
        {
            if (IsTrained(Character))
            {
                return Character.DicProficiencyLevelByName[DeceptionProficiency].GetValue(Character);
            }

            if (Character.ActiveSpells.UsesSkillUntrained("Deception"))
            {
                return Character.CHA + Character.Level;
            }

            return Character.CHA + Character.Combat.GetUntrainedBonus("Deception");
        }

        public override bool CanTarget(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            float Distance = CombatFrame.Distance(Character, Target);
            return Distance <= OverworldEncounter.GetReachUnits(Character, Target, MeleeReach.GetFeet(Character)) || Distance <= GetThrownFeintUnits(Fight, Character);
        }

        // How far the character can bounce a weapon it holds off a foe to distract it. 0 for one that doesn't.
        private static float GetThrownFeintUnits(Skirmish Fight, PlayerCharacter Character)
        {
            float FarthestThrow = 0f;
            if (!Character.Combat.FeintsWithThrownWeapons)
            {
                return FarthestThrow;
            }

            foreach (Weapon HeldWeapon in Character.Combat.GetHeldWeapons())
            {
                if (HeldWeapon.CanBeThrown())
                {
                    float RangeUnits = PracticeMath.RangeIncrementUnits(WeaponThrow.GetRangeFeet(Character, HeldWeapon), Character.Combat.FarShot);
                    FarthestThrow = Math.Max(FarthestThrow, RangeUnits);
                }
            }

            return FarthestThrow;
        }

        public override int GetAIWeakening(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target)
        {
            AIDegreeOdds Odds = new AIDegreeOdds();
            Odds.AddSkillRoll(Character, "Deception", GetFeintBonus(Character), GetFeintPenalty(Character), GetDifficultyClass(Target));
            return FeintWeakeningAI.GetAIWeakening(Fight, Character, Target, Odds) + Character.Combat.GetAICheckWorth(RollNames.Feint, Odds);
        }

        private int GetFeintBonus(PlayerCharacter Character)
        {
            List<string> ListCheckName = new List<string>();
            ListCheckName.Add(RollNames.Feint);
            int FeintBonus = Math.Max(Character.Combat.GetStanceFeintBonus(), Character.ActiveSpells.GetExtraSkillBonus("Deception", ListCheckName));
            FeintBonus = Math.Max(FeintBonus, Character.Combat.GetUntrainedActionBonus("Deception"));
            return GetDeceptionModifier(Character) + FeintBonus + Character.ActiveSpells.GetSkillBonus("Deception");
        }

        private static int GetFeintPenalty(PlayerCharacter Character)
        {
            return Math.Max(Character.Combat.StatusPenalty("CHA"), Character.Combat.StatusPenalty("Deception")) + Character.Combat.CircumstancePenalty("Deception");
        }

        private int GetDifficultyClass(PlayerCharacter Target)
        {
            int DefenseBonus = Math.Max(Target.ActiveSpells.GetBonus("Circumstance", RollNames.FeintDefense), Target.ActiveSpells.GetBonus("Circumstance", RollNames.GetSkillDefense("Deception")));
            if (Defense != RollNames.Perception)
            {
                return SaveDifficulty.GetDC(Target, Defense) + DefenseBonus;
            }

            return Target.Combat.GetPerceptionDC() + DefenseBonus;
        }

        public override void Apply(Skirmish Fight, PlayerCharacter Character, PlayerCharacter Target, int Natural)
        {
            int DC = GetDifficultyClass(Target);
            StrikeDegree Degree = LifeSimCombatOperations.RollSkillCheckAgainst(Character, Target, "Deception", Natural, GetFeintBonus(Character), GetFeintPenalty(Character), DC,
                RollNames.Feint);
            switch (Degree)
            {
                case StrikeDegree.CriticalSuccess:
                    Target.Combat.GrantStrikeOpening(Character, Character, 2, false, null);
                    Target.Animation.Flinch();
                    break;

                case StrikeDegree.Success:
                    Target.Combat.GrantStrikeOpening(Character, Character, 1, OpeningCount, null);
                    Target.Animation.Flinch();
                    break;

                case StrikeDegree.CriticalFailure:
                    Character.Combat.GrantStrikeOpening(Target, Character, 2, false, null);
                    break;
            }

            Fight.Report(new CombatLogLine().AddCombatant(Character).AddText(" used ").AddAction("Feint").AddText(": ").AddDegree(Degree).AddText("."));
            TraitMoment.PlayCheck(Fight, Target, LifeSimRequirement.AfterFeintRequirementName, new CheckEvent(Character, CheckEvent.CheckKinds.Skill, "Deception", Degree, RollNames.Feint));
        }
    }
}
