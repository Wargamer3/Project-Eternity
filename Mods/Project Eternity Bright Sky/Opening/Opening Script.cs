using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// opening.scr as the game plays it (CScript in game/title/script.cpp): commands run until one that waits. A wait counts frames of the camera
    /// pack, not ticks: each tick takes the camera's step off it. Commands only leave requests here, which the player and the scene playing act
    /// on. Reaching the end of the file ends the opening as END does.
    /// </summary>
    public class OpeningScript
    {
        public enum Fades { None, InFromBlack, OutToBlack, InFromWhite, OutToWhite }

        public enum SoundKinds { All = -1, Effect = 0, Special = 1 }

        /// <summary>
        /// WAIT_KEY's number plus one, 0 when nothing waits: WAIT_KEY 0 holds the camera until the player has read, WAIT_KEY 1 lets it go on.
        /// </summary>
        public const int NoKeyWait = 0;
        public const int HeldCameraKeyWait = 1;

        public const int ObjectCount = 23;
        public const int NoCamera = -1;
        public const int NoScene = -1;
        public const int NoTalker = -1;
        public const int NoMessage = 0;

        private const float DefaultPageWait = 40f;
        private const int SlotCount = 3;
        private const float DemonBeam = -1f;

        public readonly OpeningObject[] ArrayObject;

        /// <summary>
        /// Names of commands the reader does not know; the game stops on one.
        /// </summary>
        public readonly List<string> ListUnknownCommand;

        public bool IsEnded;
        public int SceneNumber;

        /// <summary>
        /// SCENE_LOAD's and SCENE's requests, taken by the player.
        /// </summary>
        public int LoadedScene;
        public int StartedScene;

        public int CameraNumber;
        public float CameraStart;
        public float CameraEnd;
        public float CameraStep;
        public bool IsCameraRequested;

        public int MessageNumber;
        public float MessageTimer;
        public int MessageTalker;
        public Point MessagePosition;
        public Point MessageTail;
        public float MessagePageWait;
        public int KeyWait;

        public Fades Fade;
        public float FadeSpeed;

        public bool IsSoundRequested;
        public bool IsSoundStopRequested;
        public SoundKinds SoundKind;
        public int SoundProgram;
        public int SoundKey;
        public int SoundFade;

        public int Sprite;

        public readonly Vector3[] ArrayBombPosition;
        public readonly float[] ArrayBombSize;
        public int BombSlot;
        public bool IsBombRequested;
        public readonly Vector3[] ArrayBeamStart;
        public readonly Vector3[] ArrayBeamEnd;
        public int BeamSlot;
        public bool IsBeamRequested;
        public bool IsDemonBeam;

        private readonly List<OpeningCommand> ListCommand;
        private int Position;
        private float Wait;

        public OpeningScript(byte[] ArrayFile)
        {
            ListCommand = OpeningCommandReader.Read(ArrayFile);
            ListUnknownCommand = new List<string>();
            ArrayObject = new OpeningObject[ObjectCount];
            for (int O = 0; O < ObjectCount; ++O)
            {
                ArrayObject[O] = new OpeningObject();
            }

            Position = 0;
            Wait = 0f;
            IsEnded = false;
            SceneNumber = 0;
            LoadedScene = NoScene;
            StartedScene = NoScene;
            CameraNumber = NoCamera;
            CameraStart = 0f;
            CameraEnd = 0f;
            CameraStep = 0f;
            IsCameraRequested = false;
            MessageNumber = NoMessage;
            MessageTimer = 0f;
            MessageTalker = NoTalker;
            MessagePosition = Point.Zero;
            MessageTail = Point.Zero;
            MessagePageWait = DefaultPageWait;
            KeyWait = NoKeyWait;
            Fade = Fades.None;
            FadeSpeed = 0f;
            IsSoundRequested = false;
            IsSoundStopRequested = false;
            SoundKind = SoundKinds.Effect;
            SoundProgram = 0;
            SoundKey = 0;
            SoundFade = 0;
            Sprite = 0;
            ArrayBombPosition = new Vector3[SlotCount];
            ArrayBombSize = new float[SlotCount];
            BombSlot = 0;
            IsBombRequested = false;
            ArrayBeamStart = new Vector3[SlotCount];
            ArrayBeamEnd = new Vector3[SlotCount];
            BeamSlot = 0;
            IsBeamRequested = false;
            IsDemonBeam = false;
        }

        /// <summary>
        /// The commands run so far.
        /// </summary>
        public int CommandPosition
        {
            get
            {
                return Position;
            }
        }

        /// <summary>
        /// The commands of the file, for the tests.
        /// </summary>
        public int CommandCount
        {
            get
            {
                return ListCommand.Count;
            }
        }

        public void Step()
        {
            if (IsEnded)
            {
                return;
            }

            if (KeyWait != NoKeyWait)
            {
                Wait = 1f + CameraStep;
            }

            if (Wait >= 1f)
            {
                Wait -= CameraStep;
                return;
            }

            bool IsWaiting = false;
            while (!IsWaiting && !IsEnded)
            {
                if (Position >= ListCommand.Count)
                {
                    IsEnded = true;
                    return;
                }

                IsWaiting = Run(ListCommand[Position]);
                ++Position;
            }
        }

        /// <summary>
        /// One command; true for those the tick stops on.
        /// </summary>
        private bool Run(OpeningCommand Command)
        {
            switch (Command.Name)
            {
                case "OBJ_MOTION2":
                    GetObject(Command).Motion = Command.GetInteger(1);
                    GetObject(Command).NextMotion = Command.GetInteger(2);
                    return false;

                case "OBJ_MOTION":
                    GetObject(Command).Motion = Command.GetInteger(1);
                    GetObject(Command).NextMotion = OpeningObject.NoMotion;
                    return false;

                case "OBJ_MOVE":
                    GetObject(Command).IsMoved = true;
                    return false;

                case "OBJ_TALK":
                    GetObject(Command).IsTalking = true;
                    GetObject(Command).MouthTime = Command.GetValue(2);
                    StartMessage(Command.GetInteger(1), Command.GetValue(2), Command.GetInteger(0), Command, 3);
                    return false;

                case "OBJ_EYE":
                    GetObject(Command).Eye = Command.GetInteger(1);
                    GetObject(Command).EyeTime = Command.GetValue(2);
                    return false;

                case "OBJ_MOUTH":
                    GetObject(Command).Mouth = Command.GetInteger(1);
                    GetObject(Command).MouthTime = Command.GetValue(2);
                    return false;

                case "OBJ_DISP":
                    GetObject(Command).IsShown = Command.GetValue(1) == 1f;
                    return false;

                case "OBJ_STEP":
                    GetObject(Command).BlendStep = Command.GetValue(1);
                    return false;

                case "CAMERA":
                    CameraNumber = Command.GetInteger(0);
                    CameraStart = Command.GetInteger(1);
                    CameraEnd = Command.GetInteger(2);
                    CameraStep = Command.GetValue(3);
                    IsCameraRequested = true;
                    return false;

                case "SE_STOP":
                    SetSound(Command);
                    IsSoundStopRequested = true;
                    return false;

                case "SE":
                    SetSound(Command);
                    IsSoundRequested = true;
                    return false;

                case "SOUND_FADE":
                    SoundKind = (SoundKinds)Command.GetInteger(0);
                    SoundFade = Command.GetInteger(2);
                    return false;

                case "FADE_IN":
                    Fade = GetFade(Command, Fades.InFromBlack, Fades.InFromWhite);
                    FadeSpeed = Command.GetValue(1);
                    return false;

                case "FADE_OUT":
                    Fade = GetFade(Command, Fades.OutToBlack, Fades.OutToWhite);
                    FadeSpeed = Command.GetValue(1);
                    return false;

                case "MESSAGE":
                    StartMessage(Command.GetInteger(0), Command.GetValue(1), NoTalker, Command, 2);
                    return false;

                case "NEXT_MES":
                    MessagePageWait = Command.GetInteger(0);
                    return false;

                case "MES_CLR":
                    MessageNumber = NoMessage;
                    return false;

                case "LOAD_OBJ":
                    ArrayObject[MathHelper.Clamp(Command.GetInteger(1), 0, ObjectCount - 1)].LoadNumber = Command.GetInteger(0);
                    return false;

                case "SPRITE":
                    Sprite = Command.GetInteger(0);
                    return false;

                case "BOM":
                    BombSlot = (BombSlot + 1) % SlotCount;
                    ArrayBombPosition[BombSlot] = GetVector(Command, 0);
                    ArrayBombSize[BombSlot] = Command.GetValue(3);
                    IsBombRequested = true;
                    return false;

                case "BEEM":
                    BeamSlot = (BeamSlot + 1) % SlotCount;
                    IsDemonBeam = Command.GetValue(0) == DemonBeam;
                    if (!IsDemonBeam)
                    {
                        ArrayBeamStart[BeamSlot] = GetVector(Command, 0);
                        ArrayBeamEnd[BeamSlot] = GetVector(Command, 3);
                    }

                    IsBeamRequested = true;
                    return false;

                case "SCENE_LOAD":
                    LoadedScene = Command.GetInteger(0);
                    return false;

                case "SCENE":
                    SceneNumber = Command.GetInteger(0);
                    StartedScene = SceneNumber;
                    return false;

                case "WAIT":
                    Wait = Command.GetValue(0) - 1f;
                    return true;

                case "WAIT_KEY":
                    KeyWait = Command.GetInteger(0) + 1;
                    return true;

                case "END":
                    IsEnded = true;
                    return true;
            }

            ListUnknownCommand.Add(Command.Name);
            return false;
        }

        private OpeningObject GetObject(OpeningCommand Command)
        {
            return ArrayObject[MathHelper.Clamp(Command.GetInteger(0), 0, ObjectCount - 1)];
        }

        private static Vector3 GetVector(OpeningCommand Command, int FirstValue)
        {
            return new Vector3(Command.GetValue(FirstValue), Command.GetValue(FirstValue + 1), Command.GetValue(FirstValue + 2));
        }

        private static Fades GetFade(OpeningCommand Command, Fades Black, Fades White)
        {
            if (Command.GetValue(0) == 0f)
            {
                return Black;
            }

            return White;
        }

        private void SetSound(OpeningCommand Command)
        {
            SoundKind = (SoundKinds)Command.GetInteger(0);
            SoundProgram = Command.GetInteger(1);
            SoundKey = Command.GetInteger(2);
        }

        private void StartMessage(int Number, float Timer, int Talker, OpeningCommand Command, int FirstPlaceValue)
        {
            MessageNumber = Number;
            MessageTimer = Timer;
            MessageTalker = Talker;
            MessagePosition = new Point(Command.GetInteger(FirstPlaceValue), Command.GetInteger(FirstPlaceValue + 1));
            MessageTail = new Point(Command.GetInteger(FirstPlaceValue + 2), Command.GetInteger(FirstPlaceValue + 3));
        }
    }
}
