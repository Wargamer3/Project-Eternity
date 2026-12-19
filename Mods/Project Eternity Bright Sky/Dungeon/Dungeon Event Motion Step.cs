namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One motion an action sequence queues (_ASQ_MOTION_PLAY, _STOP, _NEXT): a played motion loops until the next trigger, a stopped one
    /// plays once and holds its last frame, a next one plays once and lets the queue move on by itself. Restart starts it at its first key
    /// without blending into it (flag 4). A speed above 0 replaces the cfg's (SetMotionSpeed; -1 keeps it).
    /// </summary>
    public class DungeonEventMotionStep
    {
        public enum StepModes { Play, Stop, Next }

        public readonly int Motion;
        public readonly StepModes Mode;
        public readonly float Speed;
        public readonly bool Restarts;

        public DungeonEventMotionStep(int Motion, StepModes Mode, float Speed, bool Restarts)
        {
            this.Motion = Motion;
            this.Mode = Mode;
            this.Speed = Speed;
            this.Restarts = Restarts;
        }
    }
}
