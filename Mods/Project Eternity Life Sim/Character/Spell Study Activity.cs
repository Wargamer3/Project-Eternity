using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// The hours a character spends to learn a spell from a writing it carries. It attempts the skill check at their end, when it can pay for the materials.
    /// </summary>
    public sealed class SpellStudyActivity : TimedActivity
    {
        private readonly SpellStudy Study;

        public SpellStudyActivity(SpellStudy Study, PlayerCharacter Student)
            : base("Learning " + Study.StudiedSpell.Name, Study.GetHours(Student))
        {
            this.Study = Study;
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return Character.Inventory.CarriesItem(Study.SourceWriting);
        }

        public override void Complete(PlayerCharacter Character)
        {
            if (Character.Inventory.GetCarriedCoins() < Study.Price)
            {
                Character.Logs.AddLog("Could not learn " + Study.StudiedSpell.Name + ": the materials cost " + Study.Price + " coins.");
                return;
            }

            StrikeDegree CheckDegree = FightRoll.RollCheck(Character, CheckEvent.CheckKinds.Skill, Study.SkillProficiency, RandomHelper.Next(20) + 1, Study.GetCheckModifier(Character), 0,
                Study.Difficulty);
            Character.StudiedSpells.ApplyStudyDegree(Character, Study, CheckDegree);
        }
    }
}
