namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// When a motion starts a sword trail (ACTION_SW_EFFECT, _SW_EFFECT): while the named motion's frame ratio is in [Start, End), the trail
    /// of the given number starts between the two frames (CActionChara::StepEffect), then waits 5 ticks before it can start again.
    /// </summary>
    public class ActionSwordCue
    {
        public readonly int SwordNumber;
        public readonly string MotionName;
        public readonly float Start;
        public readonly float End;
        public readonly string Frame0;
        public readonly string Frame1;
        public readonly int Length;
        public readonly int HoldTicks;
        public readonly int FadeTicks;
        public int Wait;

        /// <summary>
        /// The chain part whose motion starts the trail (ACTION_SW_EFFECT::chara), or null for the character's own.
        /// </summary>
        public string PartName;

        public ActionSwordCue(int SwordNumber, string MotionName, float Start, float End, string Frame0, string Frame1, int Length, int HoldTicks, int FadeTicks)
        {
            this.SwordNumber = SwordNumber;
            this.MotionName = MotionName;
            this.Start = Start;
            this.End = End;
            this.Frame0 = Frame0;
            this.Frame1 = Frame1;
            this.Length = Length;
            this.HoldTicks = HoldTicks;
            this.FadeTicks = FadeTicks;
            Wait = 0;
            PartName = null;
        }
    }
}
