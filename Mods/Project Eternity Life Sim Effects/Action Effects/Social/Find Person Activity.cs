using Microsoft.Xna.Framework;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The time someone spends to ask where a person is.
    public sealed class FindPersonActivity : TimedActivity
    {
        private const string ActionName = "Track";

        private readonly TownPerson SoughtPerson;
        private readonly string SkillPath;
        private readonly int Difficulty;

        public FindPersonActivity(TownPerson SoughtPerson, string SkillPath, double Hours, int Difficulty)
            : base("Looking for " + SoughtPerson.Name, Hours)
        {
            this.SoughtPerson = SoughtPerson;
            this.SkillPath = SkillPath;
            this.Difficulty = Difficulty;
        }

        public override bool CanGoOn(PlayerCharacter Character)
        {
            return TownLife.GetTownAround(Character) >= 0;
        }

        // A critical failure sends the character the other way.
        public override void Complete(PlayerCharacter Character)
        {
            StrikeDegree Degree = FightRoll.RollCheck(Character, null, CheckEvent.CheckKinds.Skill, SkillPath, RandomHelper.Next(20) + 1, Character.Combat.GetSkillCheckModifier(SkillPath),
                Character.Combat.CircumstancePenalty(SkillPath), Difficulty, ActionName);
            string News = "Nobody saw " + SoughtPerson.Name + ".";
            if (Degree != StrikeDegree.Failure)
            {
                Vector3 Corner = ChunkOrigin.Shift(Character.SharedMapContex.CurrentMapInfo);
                Vector2 Here = new Vector2(Character.Position.X + Corner.X, Character.Position.Y + Corner.Z);
                News = SoughtPerson.Name + " was seen " + WorldDirections.GetText(TownLife.GetPlace(SoughtPerson) - Here, Degree >= StrikeDegree.Success) + ".";
            }

            Character.Logs.AddLog(News);
            TownLife.ShowMessage(Character, News);
        }
    }
}
