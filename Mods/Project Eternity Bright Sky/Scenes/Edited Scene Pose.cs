namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One step of the pose an edited scene gives a character: a motion of its cfg at a time, blended by its weight into the steps before it.
    /// </summary>
    public struct EditedScenePose
    {
        public readonly int Motion;
        public readonly float Seconds;
        public readonly float Weight;

        public EditedScenePose(int Motion, float Seconds, float Weight)
        {
            this.Motion = Motion;
            this.Seconds = Seconds;
            this.Weight = Weight;
        }
    }
}
