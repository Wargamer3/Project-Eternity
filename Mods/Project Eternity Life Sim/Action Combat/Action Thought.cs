using System.Diagnostics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // What one combatant of an action fight thinks about before it decides. One with many spells takes a few frames for it, instead of holding up the game in a single one: what it
    // weighed in the first ones is kept until it decided.
    public sealed class ActionThought
    {
        // However slow the game is, it weighs this many things in a frame, or it would never decide.
        private const int LeastWeighed = 4;

        private readonly Stopwatch FrameClock;
        private int WeighedCount;
        // 0 for as long as it takes.
        private double LongestMilliseconds;
        // The combatant is weighing what it can do for its next decision. What others ask of its behaviors meanwhile isn't part of it.
        public bool IsUnderWay;
        // What was weighed for another number is out of date.
        public int Number;
        // Something is left for the next frame.
        public bool IsUnfinished;
        // It began in an earlier frame.
        public bool GoesOn;

        public ActionThought()
        {
            FrameClock = new Stopwatch();
        }

        public void Start(double LongestMilliseconds)
        {
            Number++;
            GoOn(LongestMilliseconds);
            GoesOn = false;
        }

        public void GoOn(double LongestMilliseconds)
        {
            GoesOn = true;
            this.LongestMilliseconds = LongestMilliseconds;
            IsUnfinished = false;
            WeighedCount = 0;
            FrameClock.Restart();
        }

        // False when the rest is for the next frame.
        public bool WeighsOneMore()
        {
            if (!IsUnderWay)
            {
                return true;
            }

            if (LongestMilliseconds > 0d && WeighedCount >= LeastWeighed && FrameClock.Elapsed.TotalMilliseconds >= LongestMilliseconds)
            {
                IsUnfinished = true;
                return false;
            }

            WeighedCount++;
            return true;
        }
    }
}
