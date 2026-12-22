namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// A scene program 100 plays on a random floor itself, at the stairs the player comes down, the first time floor FloorNumber (counted from
    /// 1) starts: it sets GameFlag, then runs either Program or the script's function at CodeFunctionOffset, in the world coord of the stairs'
    /// frame. The player then stands at the floor's arrival with the camera behind. Such as the Divine Beast Cave's combat lessons.
    /// </summary>
    public class DungeonStartScene
    {
        public const int NoProgram = -1;
        public const int NoFunction = -1;

        public readonly int FloorNumber;
        public readonly int GameFlag;
        public readonly int Program;
        public readonly int CodeFunctionOffset;

        /// <summary>
        /// The function takes cur_floor (FloorNumber - 1) and follows the walk in without a fade; before the others the walk in fades out.
        /// </summary>
        public readonly bool FollowsWalkIn;

        public DungeonStartScene(int FloorNumber, int GameFlag, int Program, int CodeFunctionOffset, bool FollowsWalkIn)
        {
            this.FloorNumber = FloorNumber;
            this.GameFlag = GameFlag;
            this.Program = Program;
            this.CodeFunctionOffset = CodeFunctionOffset;
            this.FollowsWalkIn = FollowsWalkIn;
        }
    }
}
