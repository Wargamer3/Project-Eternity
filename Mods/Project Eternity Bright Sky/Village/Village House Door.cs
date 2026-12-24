using System;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The way through the door of a house of the village (CEditEvent's EDIT_EVENT_TYPE_DOOR), in or out: the party walks up to it, then the screen goes dark. It keeps who
    /// lives in the house and where the party comes back to.
    /// </summary>
    public class VillageHouseDoor
    {
        private enum Steps { Walk, Open, Return, Refuse }

        private const string WalkMotion = "歩き";
        private const string StandMotion = "立ち";
        private const string RefusalMotion = "だめだめ";
        private const float WalkStep = 1f;
        private const float TurnStep = 0.3f;
        private const float TurnTolerance = 0.1f;

        /// <summary>
        /// The party does not walk to the middle of a larger box.
        /// </summary>
        private const float LargeBoxSize = 20f;
        private const int WalkTickLimit = 200;
        private const float OutsideCameraHeight = 20f;
        private const float OutsideCameraDistance = 80f;
        private const int FadeTick = 15;
        private const int FadeTicks = 30;
        private const int SoundTick = 20;

        /// <summary>
        /// The base bank's sounds of a door that opens and closes, two for each kind of door.
        /// </summary>
        private const int SoundOpen = 0x3C;
        private const int SoundClose = 0x3D;

        /// <summary>
        /// A closed door rattles, then the character goes back to where it was, turned to the view, and shakes its head.
        /// </summary>
        private const int ClosedDoorSound = 0x18;
        private const int ClosedDoorSoundTick = 30;
        private const float ReturnTurnStep = 0.2f;
        private const int RefusalTickLimit = 301;

        private GridPlacedEvent Box;
        private Steps Step;
        private int TickCount;
        private Vector3 StartPosition;
        private float ViewFacing;

        /// <summary>
        /// The house is closed, always or by its program: the party stays outside.
        /// </summary>
        public bool IsClosed;

        public string BaseSoundBank;
        public bool IsExit;

        /// <summary>
        /// The house the party is in, by the name of its part, and who lives there.
        /// </summary>
        public int Resident;

        /// <summary>
        /// Where the party comes back to.
        /// </summary>
        public Vector3 ReturnPosition;
        public float ReturnFacing;
        public Vector3 ReturnCameraPosition;
        public Vector3 ReturnCameraTarget;

        /// <summary>
        /// How dark the screen is.
        /// </summary>
        public float Shade;

        public VillageHouseDoor()
        {
            Resident = VillagePlacedPart.NoResident;
            Shade = 0f;
            IsClosed = false;
            BaseSoundBank = string.Empty;
        }

        /// <summary>
        /// The program of the map that takes the party on from the door, 0 for a door to another map.
        /// </summary>
        public int EventNumber
        {
            get
            {
                return Box.Definition.EventNumber;
            }
        }

        public string Target
        {
            get
            {
                return Box.Definition.Target;
            }
        }

        public void Start(GridPlacedEvent NewBox, bool IsClosed, ActionCharacter Player, GridFloorCamera Camera)
        {
            Box = NewBox;
            this.IsClosed = IsClosed;
            StartPosition = Player.Position;
            Vector3 ViewWay = Camera.Position - Player.Position;
            ViewFacing = (float)Math.Atan2(ViewWay.X, ViewWay.Z);
            IsExit = NewBox.Definition.IsExit;
            Step = Steps.Walk;
            TickCount = 0;
            Shade = 0f;
            if (!IsExit)
            {
                Camera.RotateBack(MathHelper.Pi + NewBox.GetAngle());
            }
        }

        /// <summary>
        /// The party is on its way in: where it stands is where it comes back to.
        /// </summary>
        public void KeepReturn(ActionCharacter Player, GridFloorCamera Camera)
        {
            ReturnPosition = Player.Position;
            ReturnFacing = MathHelper.WrapAngle(Player.Facing + MathHelper.Pi);
            ReturnCameraPosition = Camera.NextPosition;
            ReturnCameraTarget = Camera.NextTarget;
        }

        /// <summary>
        /// Where the party comes out when it did not come in by the door, as from the train.
        /// </summary>
        public void SetReturn(Vector3 Position, float Facing)
        {
            ReturnPosition = Position;
            ReturnFacing = Facing;
            ReturnCameraTarget = Position + new Vector3(0f, OutsideCameraHeight, 0f);
            ReturnCameraPosition = ReturnCameraTarget - new Vector3((float)Math.Sin(Facing), 0f, (float)Math.Cos(Facing)) * OutsideCameraDistance;
        }

        /// <summary>
        /// One tick; whether the party is through.
        /// </summary>
        public bool StepDoor(ActionCharacter Player, ActionSounds Sounds)
        {
            ++TickCount;
            if (Step == Steps.Return)
            {
                StepReturn(Player);
                return false;
            }

            if (Step == Steps.Refuse)
            {
                bool IsRefusing = Player.Motion.NowMotionName == RefusalMotion && Player.Motion.Status != ActionMotion.StatusBlend;
                return (IsRefusing && Player.Motion.CheckMotionEnd()) || TickCount >= RefusalTickLimit;
            }

            if (Step == Steps.Open && IsClosed)
            {
                if (TickCount == ClosedDoorSoundTick)
                {
                    Sounds.Play(BaseSoundBank, SoundOpen + ClosedDoorSound * 2);
                    Step = Steps.Return;
                }

                return false;
            }

            if (Step == Steps.Open)
            {
                if (TickCount == SoundTick)
                {
                    Sounds.Play(BaseSoundBank, SoundOpen + Box.Definition.DoorSound * 2);
                }

                Shade = MathHelper.Clamp((TickCount - FadeTick) / (float)FadeTicks, 0f, 1f);
                return Shade >= 1f;
            }

            Player.SetEventMotion(WalkMotion, 0, StoryEventObject.OwnStep);
            float TargetFacing = Box.GetAngle();
            TurnTo(Player, TargetFacing, TurnStep);
            float Distance = 0f;
            if (GetBoxSize() < LargeBoxSize)
            {
                WalkTo(Player, Box.World.Translation);
                Distance = Vector2.Distance(new Vector2(Box.World.Translation.X, Box.World.Translation.Z), new Vector2(Player.Position.X, Player.Position.Z));
            }

            if ((Math.Abs(MathHelper.WrapAngle(TargetFacing - Player.Facing)) <= TurnTolerance && Distance < WalkStep) || TickCount > WalkTickLimit)
            {
                Step = Steps.Open;
                TickCount = 0;
                Player.SetEventMotion(StandMotion, 0, StoryEventObject.OwnStep);
            }

            return false;
        }

        private void StepReturn(ActionCharacter Player)
        {
            TurnTo(Player, ViewFacing, ReturnTurnStep);
            WalkTo(Player, StartPosition);
            if (Math.Abs(MathHelper.WrapAngle(ViewFacing - Player.Facing)) <= TurnTolerance && Vector3.Distance(Player.Position, StartPosition) < WalkStep)
            {
                Step = Steps.Refuse;
                TickCount = 0;
                Player.SetEventMotion(RefusalMotion, ActionMotion.Hold, StoryEventObject.OwnStep);
                return;
            }

            Player.SetEventMotion(WalkMotion, 0, StoryEventObject.OwnStep);
        }

        private static void TurnTo(ActionCharacter Player, float TargetFacing, float Step)
        {
            float Turn = MathHelper.WrapAngle(TargetFacing - Player.Facing);
            Player.Facing = MathHelper.WrapAngle(Player.Facing + MathHelper.Clamp(Turn, -Step, Step));
        }

        private static void WalkTo(ActionCharacter Player, Vector3 TargetPosition)
        {
            Vector3 Way = TargetPosition - Player.Position;
            if (Way.Length() > WalkStep)
            {
                Way *= WalkStep / Way.Length();
            }

            Player.Position += Way;
            Player.OldPosition = Player.Position;
        }

        private float GetBoxSize()
        {
            Vector3 Size = Box.Definition.Scale;
            return Math.Max(Size.X, Math.Max(Size.Y, Size.Z));
        }

        public void PlayClose(ActionSounds Sounds)
        {
            Shade = 0f;
            Sounds.Play(BaseSoundBank, SoundClose + Box.Definition.DoorSound * 2);
        }
    }
}
