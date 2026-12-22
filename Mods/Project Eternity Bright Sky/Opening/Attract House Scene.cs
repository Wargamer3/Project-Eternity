namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The attract movie's visit to Toan's house (InitProcE and DrawProcE): one of its doors is left out, and Toan's face changes halfway.
    /// </summary>
    public class AttractHouseScene : AttractScene
    {
        private const string HiddenDoorFrame = "door2";
        private const int FaceCamera = 10;
        private const float FaceFrame = 70f;
        private const int FaceAnimation = 3;

        public AttractHouseScene(OpeningStage Stage, AttractSetup Setup)
            : base(Stage, Setup)
        {
        }

        public override void Enter(int SceneNumber)
        {
            base.Enter(SceneNumber);
            HidePlaceNodes(Setup.ListPlace, new string[] { HiddenDoorFrame });
        }

        public override void StepPicture()
        {
            if (Stage.Script.CameraNumber == FaceCamera && Stage.Camera.Frame >= FaceFrame)
            {
                EnableTextureAnimation(0, FaceAnimation);
            }

            base.StepPicture();
        }
    }
}
