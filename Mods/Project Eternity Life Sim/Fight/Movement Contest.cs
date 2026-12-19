using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The contest a protector opposes to a creature that moves away within its reach. The effects of a skill of the protector give its values.
    public sealed class MovementContest
    {
        public readonly PlayerCharacter Protector;
        public readonly string Name;
        public readonly float Reach;
        public readonly int Difficulty;
        // The checks the mover chooses from.
        public readonly List<MovementContestCheck> ListCheck;

        public MovementContest(PlayerCharacter Protector, string Name, float Reach, int Difficulty, List<MovementContestCheck> ListCheck)
        {
            this.Protector = Protector;
            this.Name = Name;
            this.Reach = Reach;
            this.Difficulty = Difficulty;
            this.ListCheck = new List<MovementContestCheck>(ListCheck);
        }
    }

    public sealed class MovementContestCheck
    {
        internal readonly string Name;
        internal readonly int Bonus;
        internal readonly int Penalty;
        internal readonly bool IsSave;

        public MovementContestCheck(string Name, int Bonus, int Penalty, bool IsSave)
        {
            this.Name = Name;
            this.Bonus = Bonus;
            this.Penalty = Penalty;
            this.IsSave = IsSave;
        }
    }

    internal sealed class MovementContestChoice
    {
        internal readonly MovementContest Contest;
        internal readonly PlayerCharacter Protector;
        internal readonly PlayerCharacter Mover;
        internal readonly Vector3 Stop;
        internal readonly Vector3 Resume;
        internal bool ChoosingCheck;
        // The check whose save waits for the reroll of the mover, with that save. Null while no save is waiting.
        public MovementContestCheck PendingSaveCheck;
        public DefensiveSave PendingSave;

        internal MovementContestChoice(MovementContest Contest, PlayerCharacter Mover, Vector3 Stop, Vector3 Resume)
        {
            this.Contest = Contest;
            Protector = Contest.Protector;
            this.Mover = Mover;
            this.Stop = Stop;
            this.Resume = Resume;
        }
    }
}
