using System;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // One attempt to learn a spell for a source: the writing it is learned from, the skill check against the difficulty, the price of the materials and the hours it takes.
    public sealed class SpellStudy
    {
        public readonly Spell StudiedSpell;
        public readonly string SourceName;
        // The magical writing the character keeps in its possession while it learns, such as a scroll of the spell.
        public readonly Item SourceWriting;
        public readonly string SkillProficiency;
        public readonly int Difficulty;
        public readonly int Price;
        public readonly int Hours;

        public SpellStudy(Spell StudiedSpell, string SourceName, Item SourceWriting, string SkillProficiency, int Difficulty, int Price, int Hours)
        {
            this.StudiedSpell = StudiedSpell;
            this.SourceName = SourceName;
            this.SourceWriting = SourceWriting;
            this.SkillProficiency = SkillProficiency;
            this.Difficulty = Difficulty;
            this.Price = Price;
            this.Hours = Hours;
        }

        // The modifier of the character's skill check: its trained proficiency in the skill, its bonuses and its status penalty.
        public int GetCheckModifier(PlayerCharacter Student)
        {
            ProficiencyLink Training = Student.DicProficiencyLevelByName[SkillProficiency];
            int StatusPenalty = Student.Combat.StatusPenalty(SkillProficiency);
            foreach (PlayerCharacter.CharacterStats SkillAttribute in Training.LinkedProficiency.ListStatModifier)
            {
                StatusPenalty = Math.Max(StatusPenalty, Student.Combat.StatusPenalty(SkillAttribute.ToString()));
            }

            return Training.GetValue(Student) + Student.ActiveSpells.GetSkillBonus(SkillProficiency) - StatusPenalty;
        }
    }
}
