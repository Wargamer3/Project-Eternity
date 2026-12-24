using System;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The check the user of a spell or an action makes against a creature as it uses it, as Perception to foresee a foe's moves or Intimidation to frighten it: against the DC of
    // the creature's save or of its Perception, or of a skill it is trained in when higher.
    public sealed class SpellUserCheck
    {
        public const string PerceptionDefense = "Perception";

        private readonly PlayerCharacter SpellUser;
        // The skill the user rolls, as the content names it, and the attribute that is all an untrained user adds to it. Empty for a Perception check.
        private readonly string RolledSkill;
        private readonly PlayerCharacter.CharacterStats SkillAttribute;
        private readonly string Defense;
        // The skill of the creature whose DC counts when higher. Empty for a check against its defense only.
        private readonly string SkillProficiency;
        // A failure gives what a success does, but not a critical failure.
        private readonly bool FailureSucceeds;
        // The check is rolled once and compared to the DC of every creature, instead of rolled against each.
        private readonly bool RollsOnce;
        private CheckAgainstEachDC SharedCheck;
        // The circumstance penalty against a creature that doesn't understand what the user says. 0 for a check without words.
        public int UnknownLanguagePenalty;
        // The circumstance bonus to the DC of the creatures the user remembers under this name, as those it already tried to divert.
        public string WarinessMemory = "";
        public int WarinessBonus;

        public SpellUserCheck(PlayerCharacter SpellUser, string RolledSkill, PlayerCharacter.CharacterStats SkillAttribute, string Defense, string SkillProficiency, bool FailureSucceeds,
            bool RollsOnce)
        {
            this.SpellUser = SpellUser;
            this.RolledSkill = RolledSkill;
            this.SkillAttribute = SkillAttribute;
            this.Defense = Defense;
            this.SkillProficiency = SkillProficiency;
            this.FailureSucceeds = FailureSucceeds;
            this.RollsOnce = RollsOnce;
        }

        // Natural: the d20 of a check rolled once for every creature.
        public void StartRolls(int Natural)
        {
            SharedCheck = null;
            if (RollsOnce)
            {
                SharedCheck = new CheckAgainstEachDC(SpellUser, GetKind(), RolledSkill, Natural);
            }
        }

        // Natural: the d20 of a check rolled against this creature alone.
        public StrikeDegree Roll(PlayerCharacter Creature, Skirmish Fight, int Natural)
        {
            int Bonus = GetBonus(Creature);
            int Penalty = GetPenalty(Creature);
            int DifficultyClass = GetDifficultyClass(Creature);
            StrikeDegree Degree;
            if (SharedCheck == null)
            {
                Degree = FightRoll.RollCheck(SpellUser, GetKind(), RolledSkill, Natural, Bonus, Penalty, DifficultyClass);
            }
            else
            {
                Degree = PracticeMath.Degree(SharedCheck.RollNatural(), Bonus, Penalty, DifficultyClass);
                if (SharedCheck.RerollsFailure(Degree))
                {
                    Degree = PracticeMath.Degree(SharedCheck.RollNatural(), Bonus, Penalty, DifficultyClass);
                }

                SharedCheck.NoteDegree(Degree);
            }

            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" rolled ").AddAction(GetRollName()).AddText(" against ").AddCombatant(Creature).AddText(": ")
                .AddDegree(Degree).AddText("."));
            if (FailureSucceeds && Degree == StrikeDegree.Failure)
            {
                return StrikeDegree.Success;
            }

            return Degree;
        }

        // Once every creature is compared to the one roll, the others are asked about its worst degree.
        public void OfferResult()
        {
            if (SharedCheck != null)
            {
                SharedCheck.OfferResult();
            }
        }

        // The chance, in percent, that the check is a success or better against the creature: a natural 20 always succeeds and a natural 1 fails.
        public int GetAISuccessChance(PlayerCharacter Creature)
        {
            int NaturalNeeded = GetDifficultyClass(Creature) - GetBonus(Creature) + GetPenalty(Creature);
            return Math.Max(5, Math.Min(95, (21 - NaturalNeeded) * 5));
        }

        private CheckEvent.CheckKinds GetKind()
        {
            if (RolledSkill.Length > 0)
            {
                return CheckEvent.CheckKinds.Skill;
            }

            return CheckEvent.CheckKinds.Perception;
        }

        private string GetRollName()
        {
            if (RolledSkill.Length > 0)
            {
                return RolledSkill;
            }

            return RollNames.Perception;
        }

        private int GetBonus(PlayerCharacter Creature)
        {
            if (RolledSkill.Length == 0)
            {
                return StealthRules.GetPerceptionModifier(SpellUser) + SpellUser.Combat.CircumstancePenalty(RollNames.Perception);
            }

            int MarkedBonus = SpellUser.ActiveSpells.GetExtraSkillBonusAgainst(RolledSkill, Creature);
            if (SpellUser.DicProficiencyLevelByName.ContainsKey(RolledSkill))
            {
                return SpellUser.Combat.GetSkillCheckModifier(RolledSkill) + MarkedBonus;
            }

            int StatusPenalty = Math.Max(SpellUser.Combat.StatusPenalty(RolledSkill), SpellUser.Combat.StatusPenalty(SkillAttribute.ToString()));
            return SpellUser.GetAttributeModifier(SkillAttribute) + SpellUser.ActiveSpells.GetSkillBonus(RolledSkill) + MarkedBonus - StatusPenalty;
        }

        private int GetPenalty(PlayerCharacter Creature)
        {
            int Penalty = SpellUser.Combat.CircumstancePenalty(GetRollName());
            if (UnknownLanguagePenalty > Penalty && !SpokenLanguage.IsUnderstood(SpellUser, Creature))
            {
                return UnknownLanguagePenalty;
            }

            return Penalty;
        }

        private int GetDifficultyClass(PlayerCharacter Creature)
        {
            int DifficultyClass = GetDefenseDC(Creature);
            ProficiencyLink Training;
            if (Creature.DicProficiencyLevelByName.TryGetValue(SkillProficiency, out Training))
            {
                string SkillName = SaveEffect.GetTraitName(SkillProficiency);
                int SkillModifier = Training.GetValue(Creature) + Creature.ActiveSpells.GetSkillBonus(SkillName) - Creature.Combat.StatusPenalty(SkillName)
                    - Creature.Combat.CircumstancePenalty(SkillName);
                DifficultyClass = Math.Max(DifficultyClass, 10 + SkillModifier);
            }

            if (WarinessBonus > 0 && SpellUser.Combat.RememberedCreatures.Remembers(WarinessMemory, Creature, SpellUser.SimHour))
            {
                return DifficultyClass + WarinessBonus;
            }

            return DifficultyClass;
        }

        private int GetDefenseDC(PlayerCharacter Creature)
        {
            if (Defense == PerceptionDefense)
            {
                return Creature.Combat.GetPerceptionDC() + Creature.ActiveSpells.GetExtraBonusAgainst("Status", RollNames.Perception, SpellUser);
            }

            return SaveDifficulty.GetDC(Creature, Defense);
        }
    }
}
