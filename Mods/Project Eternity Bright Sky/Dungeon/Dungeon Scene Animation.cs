namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// An object animation of a town map's part (EPARTS_FUNC_OBJ_ANIME, kind 6 of its scene.scn) on one of the part's models: a windmill's
    /// sails, a mill's wheel, the fountain's water, a window's glow. It plays each tick until the map flag it names is set.
    /// </summary>
    public class DungeonSceneAnimation
    {
        public readonly PlacedPartModel PlacedModel;
        public readonly string FrameName;

        /// <summary>
        /// The map flag that stops it, 0 for none.
        /// </summary>
        public readonly int StopFlag;
        public readonly DungeonObjectAnimation Player;

        public DungeonSceneAnimation(PlacedPartModel PlacedModel, string FrameName, DungeonSceneFunction Function)
        {
            this.PlacedModel = PlacedModel;
            this.FrameName = FrameName;
            StopFlag = Function.CompletionFlag;
            Player = new DungeonObjectAnimation();
            Player.Start(Function);
        }
    }
}
