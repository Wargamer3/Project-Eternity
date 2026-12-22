using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The opening's camera: 125 packs of opdat/scene played one after the other, one for each CAMERA command, whatever number the command gives
    /// (the number is for the scenes' own code). A pack's motion moves the eye, the point looked at and the field of view, and the frames the
    /// scenes put their characters on.
    /// </summary>
    public class OpeningCamera
    {
        /// <summary>
        /// The frames of the packs' motions in a second of their glTF (KEY speed 0.5 at 60 ticks a second).
        /// </summary>
        public const float FramesPerSecond = 30f;

        private const string PackFolder = "opdat/scene/";
        private const string PackExtension = ".sne";
        private const string ModelExtension = ".mds";
        private const string CameraFrame = "GameCamera";
        private const string TargetFrame = "int";
        private const float DefaultTargetDistance = 300f;
        private const float HalfFrameHeight = 224f;
        private const float DefaultNearPlane = 6f;
        private const float FarPlane = 65535f;

        /// <summary>
        /// LoadSceneBG's list.
        /// </summary>
        private static readonly string[] ArrayPackName =
        {
            "0101acp", "0101bcp", "0104cp", "0104bcp", "0105cp", "0107cp", "0108cp", "0109cp", "0110cp", "0111cp", "0112cp", "0113cp",
            "0114acp", "0114bcp", "0114ccp", "0114dcp", "0114ecp", "0114gcp", "0114hcp", "0114icp", "0114jcp", "0114kcp", "0114f1cp", "0114f2cp",
            "0115cp", "0116cp", "0117cp", "0118cp", "0119cp", "0119bcp", "0120cp", "0121cp", "0122cp", "0123cp", "0124cp", "0125cp", "0126cp",
            "0120cp", "0128cp", "0129cp", "0126cp", "0130cp", "0126cp", "0132cp", "0132bcp", "0132ccp", "0133cp", "0134cp", "0135cp", "0136cp",
            "0301cp", "0302cp", "0303cp", "0304cp", "0305cp", "0306cp", "0307cp", "0308cp",
            "0401cp", "0402cp", "0403cp", "0404cp", "0405cp", "0406cp", "0407cp", "0408cp", "0409cp", "0410cp", "0411cp", "0412cp", "0413cp",
            "0414cp", "0415cp", "0416cp", "0417cp", "0418cp", "0419cp", "0420cp", "0421cp", "0423cp", "0425cp", "0426cp", "0427cp", "0428cp",
            "0429cp", "0430cp", "0431cp", "0432cp", "0433cp", "0434cp", "0435cp", "0436cp", "0437cp", "0438cp", "0439cp", "0440cp", "0441cp",
            "0442cp", "0443cp",
            "0501cp", "0502cp", "0503cp", "0504cp", "0505cp", "0506cp", "0510cp", "0511cp", "0512cp", "0513cp", "0514cp", "0515cp", "0515bcp",
            "0516cp", "0517cp", "0518cp", "0520cp", "0521cp", "0522cp", "0523cp", "0524cp", "0525cp", "0526cp", "0527cp", "0528cp", "0529cp",
        };

        public static int PackCount
        {
            get
            {
                return ArrayPackName.Length;
            }
        }

        /// <summary>
        /// The pack playing, or -1 before the first CAMERA.
        /// </summary>
        public int PackIndex;

        /// <summary>
        /// The CAMERA command's number, frames and step.
        /// </summary>
        public int Number;
        public float Start;
        public float End;
        public float Speed;
        public float Frame;

        public Vector3 Eye;
        public Vector3 LookAt;
        public float Roll;

        /// <summary>
        /// Pixels for a unit at unit depth over the 448 line frame (MGSetProjection): the scene's until a pack keys a field of view.
        /// </summary>
        public float ProjectionScale;
        public float NearPlane;

        private OpeningCameraPack Pack;

        public OpeningCamera()
        {
            PackIndex = -1;
            Number = OpeningScript.NoCamera;
            Start = 0f;
            End = 0f;
            Speed = 0f;
            Frame = 0f;
            Eye = Vector3.Zero;
            LookAt = Vector3.Forward;
            Roll = 0f;
            ProjectionScale = DungeonCamera.ProjectionScale;
            NearPlane = DefaultNearPlane;
            Pack = null;
        }

        /// <summary>
        /// The glTF of a pack by its place in the list, or empty past its end.
        /// </summary>
        public static string GetPackPath(int Index)
        {
            if (Index < 0 || Index >= ArrayPackName.Length)
            {
                return string.Empty;
            }

            string PackName = ArrayPackName[Index];
            return BrightSkyContent.GetPackedModelPath(PackFolder + PackName + PackExtension, PackName + ModelExtension);
        }

        /// <summary>
        /// A CAMERA command: the next pack starts at its first frame.
        /// </summary>
        public void Play(int NewPackIndex, OpeningCameraPack NewPack, int NewNumber, float NewStart, float NewEnd, float NewSpeed)
        {
            PackIndex = NewPackIndex;
            Pack = NewPack;
            Number = NewNumber;
            Start = NewStart;
            End = NewEnd;
            Speed = NewSpeed;
            Frame = NewStart;
        }

        /// <summary>
        /// One tick: a frame's step on, never past the last frame but one, or held where it is; then the eye and the point it looks at.
        /// </summary>
        public void Step(bool IsHeld)
        {
            Frame = MathHelper.Min(Frame, End - 1f);
            if (!IsHeld)
            {
                Frame += Speed;
            }

            Matrix CameraMatrix;
            if (!GetFrame(CameraFrame, out CameraMatrix))
            {
                return;
            }

            Vector3 Forward = Vector3.Normalize(CameraMatrix.Forward);
            Eye = CameraMatrix.Translation;
            Roll = DungeonCamera.GetRoll(Forward, CameraMatrix.Up);
            float TargetDistance = DefaultTargetDistance;
            Matrix TargetMatrix;
            if (GetFrame(TargetFrame, out TargetMatrix))
            {
                TargetDistance = MathHelper.Max(1f, Vector3.Distance(TargetMatrix.Translation, Eye));
            }

            LookAt = Eye + Forward * TargetDistance;
            float FieldOfView = Pack.GetFieldOfView(Frame / FramesPerSecond);
            if (FieldOfView != CharacterModel.NoFieldOfView)
            {
                ProjectionScale = DungeonCamera.GetFieldOfViewProjectionScale(FieldOfView);
            }
        }

        /// <summary>
        /// A frame of the pack by its name, where its motion puts it now; false for one it lacks (SearchFrame failing).
        /// </summary>
        public bool GetFrame(string FrameName, out Matrix FrameWorld)
        {
            FrameWorld = Matrix.Identity;
            return Pack != null && Pack.GetFrame(FrameName, Frame / FramesPerSecond, out FrameWorld);
        }

        public Matrix View
        {
            get
            {
                return DungeonCamera.GetSceneView(Eye, LookAt, Roll);
            }
        }

        public Matrix GetProjection(float AspectRatio)
        {
            float FieldOfView = 2f * (float)Math.Atan(HalfFrameHeight / ProjectionScale);
            return Matrix.CreatePerspectiveFieldOfView(FieldOfView, AspectRatio, NearPlane, FarPlane);
        }

        /// <summary>
        /// The camera's right, for the sounds' pan.
        /// </summary>
        public Vector3 Right
        {
            get
            {
                return Matrix.Invert(View).Right;
            }
        }
    }
}
