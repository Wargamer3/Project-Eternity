using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// One of the two parts of the summoning dance (LoadMotionData in game/title/op_b.cpp): ten files of motion one after the other, each with
    /// the frames the game plays of it. Until the dance starts a dancer keeps the first frames of the first file.
    /// </summary>
    public class OpeningDancer
    {
        public const int StepCount = 10;

        private const float FramesPerSecond = 30f;
        private const float FramesPerTick = 0.5f;
        private const float BlendStep = 0.1f;
        private const int StillStart = 1;
        private const int StillEnd = 10;

        /// <summary>
        /// The model of each step, the third's being the fourth's too.
        /// </summary>
        private readonly CharacterModel[] ArrayModel;
        private readonly Point[] ArrayRange;
        private int StepIndex;
        private bool IsStill;
        private float Frame;
        private float Blend;
        private float BlendFromFrame;

        public Vector3 Position;
        public float Heading;

        public OpeningDancer(CharacterModel[] ArrayModel, Point[] ArrayRange, float FirstFrame, bool IsStill)
        {
            this.ArrayModel = ArrayModel;
            this.ArrayRange = ArrayRange;
            this.IsStill = IsStill;
            StepIndex = 0;
            Frame = FirstFrame;
            Blend = 1f;
            BlendFromFrame = FirstFrame;
            Position = Vector3.Zero;
            Heading = 0f;
        }

        public CharacterModel Model
        {
            get
            {
                return ArrayModel[StepIndex];
            }
        }

        public float CurrentFrame
        {
            get
            {
                return Frame;
            }
        }

        public bool IsStepDone
        {
            get
            {
                return Frame > ArrayRange[StepIndex].Y - 1;
            }
        }

        public Matrix World
        {
            get
            {
                return Matrix.CreateRotationY(Heading) * Matrix.CreateTranslation(Position);
            }
        }

        /// <summary>
        /// The next file of the dance from its first frame, without a blend.
        /// </summary>
        public void StartStep(int NewStep)
        {
            StepIndex = NewStep;
            Frame = ArrayRange[NewStep].X;
            Blend = 1f;
        }

        /// <summary>
        /// The dance starts: blended in from the still pose.
        /// </summary>
        public void StartDance()
        {
            if (!IsStill)
            {
                return;
            }

            IsStill = false;
            BlendFromFrame = Frame;
            Frame = ArrayRange[StepIndex].X;
            Blend = 0f;
        }

        public void Step()
        {
            if (Blend < 1f)
            {
                Blend += BlendStep;
                return;
            }

            int Start = ArrayRange[StepIndex].X;
            int End = ArrayRange[StepIndex].Y;
            if (IsStill)
            {
                Start = StillStart;
                End = StillEnd;
            }

            Frame += FramesPerTick;
            if (Frame >= End)
            {
                Frame -= End - Start;
            }
        }

        public void Pose()
        {
            CharacterModel PosedModel = Model;
            if (PosedModel == null)
            {
                return;
            }

            if (Blend < 1f)
            {
                PosedModel.PoseBlend(0, BlendFromFrame / FramesPerSecond, 0, Frame / FramesPerSecond, Blend);
                return;
            }

            PosedModel.Pose(0, Frame / FramesPerSecond, false);
        }

        /// <summary>
        /// Where a frame of the posed model is, for a dancer standing at a place.
        /// </summary>
        public Vector3 GetFramePosition(string FrameName, Matrix DancerWorld)
        {
            CharacterModel PosedModel = Model;
            string NodeName = PosedModel.FindNodeName(FrameName);
            if (NodeName.Length == 0)
            {
                return DancerWorld.Translation;
            }

            return (PosedModel.GetNodeMatrix(NodeName) * DancerWorld).Translation;
        }
    }
}
