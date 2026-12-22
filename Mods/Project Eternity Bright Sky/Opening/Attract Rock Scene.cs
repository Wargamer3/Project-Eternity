namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The attract movie's rolling rock (InitProcF): the rock of the map gives its place to the one that moves.
    /// </summary>
    public class AttractRockScene : AttractScene
    {
        private const string HiddenRockFrame = "rock1";

        public AttractRockScene(OpeningStage Stage, AttractSetup Setup)
            : base(Stage, Setup)
        {
        }

        public override void Enter(int SceneNumber)
        {
            base.Enter(SceneNumber);
            HidePlaceNodes(Setup.ListPlace, new string[] { HiddenRockFrame });
        }
    }
}
