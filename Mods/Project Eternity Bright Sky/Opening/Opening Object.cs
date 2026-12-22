namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// What opening.scr last asked of one of its 23 objects (SCRIPT_OBJ): shown or not, its motion and the one to go to at that motion's end,
    /// how fast motions blend, whether the camera pack's frame moves it, and the eyes and mouth its face shows, with how long they hold.
    /// </summary>
    public class OpeningObject
    {
        public enum EyeStates { Idle, Closing, Opening }

        public const int NoMotion = -1;
        public const int NoLoad = -1;

        private const float DefaultBlendStep = 0.05f;

        public bool IsShown;
        public int Motion;
        public int NextMotion;
        public float BlendStep;

        /// <summary>
        /// move_req: the object follows the frame of its name in the camera's pack from then on.
        /// </summary>
        public bool IsMoved;

        public bool IsTalking;
        public int Eye;
        public float EyeTime;
        public EyeStates EyeState;
        public int Mouth;
        public float MouthTime;

        /// <summary>
        /// LOAD_OBJ: the character file it is to become, until the scene has taken it.
        /// </summary>
        public int LoadNumber;

        public OpeningObject()
        {
            IsShown = true;
            Motion = 0;
            NextMotion = NoMotion;
            BlendStep = DefaultBlendStep;
            IsMoved = false;
            IsTalking = false;
            Eye = 0;
            EyeTime = 0f;
            EyeState = EyeStates.Idle;
            Mouth = 0;
            MouthTime = 0f;
            LoadNumber = NoLoad;
        }
    }
}
