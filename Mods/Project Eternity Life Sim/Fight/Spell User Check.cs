using System;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The Perception check the user of a spell makes against a creature as it casts it, as to foresee a foe's moves: against the DC of the creature's save, or of a skill it
    // is trained in when higher.
    public sealed class SpellUserCheck
    {
        private readonly string Save;
        // The skill's proficiency, as the content names it. Empty for a check against the save only.
        private readonly string SkillProficiency;
        // A failure gives what a success does, but not a critical failure.
        private readonly bool FailureSucceeds;

        public SpellUserCheck(string Save, string SkillProficiency, bool FailureSucceeds)
        {
            this.Save = Save;
            this.SkillProficiency = SkillProficiency;
            this.FailureSucceeds = FailureSucceeds;
        }

        public StrikeDegree Roll(PlayerCharacter SpellUser, PlayerCharacter Creature, Skirmish Fight)
        {
            StrikeDegree Degree = FightRoll.RollCheck(SpellUser, CheckEvent.CheckKinds.Perception, "", RandomHelper.Next(20) + 1, StealthRules.GetPerceptionModifier(SpellUser),
                SpellUser.Combat.CircumstancePenalty("Perception"), GetDifficultyClass(Creature));
            Fight.ReportOutcome(new CombatLogLine().AddCombatant(SpellUser).AddText(" rolled ").AddAction("Perception").AddText(" against ").AddCombatant(Creature).AddText(": ")
                .AddDegree(Degree).AddText("."));
            if (FailureSucceeds && Degree == StrikeDegree.Failure)
            {
                return StrikeDegree.Success;
            }

            return Degree;
        }

        private int GetDifficultyClass(PlayerCharacter Creature)
        {
            int DifficultyClass = SaveDifficulty.GetDC(Creature, Save);
            ProficiencyLink Training;
            if (!Creature.DicProficiencyLevelByName.TryGetValue(SkillProficiency, out Training))
            {
                return DifficultyClass;
            }

            string SkillName = SaveEffect.GetTraitName(SkillProficiency);
            int SkillModifier = Training.GetValue(Creature) + Creature.ActiveSpells.GetSkillBonus(SkillName) - Creature.Combat.StatusPenalty(SkillName) - Creature.Combat.CircumstancePenalty(SkillName);
            return Math.Max(DifficultyClass, 10 + SkillModifier);
        }
    }
}
