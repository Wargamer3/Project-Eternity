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
        private enum Steps { Walk, Open }

        private const string WalkMotion = "歩き";
        private const string StandMotion = "立ち";
        private const float WalkStep = 1f;
        private const float TurnStep = 0.3f;
        private const float TurnTolerance = 0.1f;

        /// <summary>
        /// The party does not walk to the middle of a larger box.
        /// </summary>
        private const float LargeBoxSize = 20f;
        private const int WalkTickLimit = 200;
        private const int FadeTick = 15;
        private const int FadeTicks = 30;
        private const int SoundTick = 20;

        /// <summary>
        /// The base bank's sounds of a door that opens and closes, two for each kind of door.
        /// </summary>
        private const int SoundOpen = 0x3C;
        private const int SoundClose = 0x3D;

        private GridPlacedEvent Box;
        private Steps Step;
        private int TickCount;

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
        }

        public string Target
        {
            get
            {
                return Box.Definition.Target;
            }
        }

        public void Start(GridPlacedEvent NewBox, GridFloorCamera Camera)
        {
            Box = NewBox;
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
        /// One tick; whether the party is through.
        /// </summary>
        public bool StepDoor(ActionCharacter Player, ActionSounds Sounds)
        {
            ++TickCount;
            if (Step == Steps.Open)
            {
                if (TickCount == SoundTick)
                {
                    Sounds.Play(BrightSky2Content.BaseSoundBank, SoundOpen + Box.Definition.DoorSound * 2);
                }

                Shade = MathHelper.Clamp((TickCount - FadeTick) / (float)FadeTicks, 0f, 1f);
                return Shade >= 1f;
            }

            Player.SetEventMotion(WalkMotion, 0, StoryEventObject.OwnStep);
            float TargetFacing = Box.GetAngle();
            float Turn = MathHelper.WrapAngle(TargetFacing - Player.Facing);
            Player.Facing = MathHelper.WrapAngle(Player.Facing + MathHelper.Clamp(Turn, -TurnStep, TurnStep));
            float Distance = 0f;
            if (GetBoxSize() < LargeBoxSize)
            {
                Vector3 Way = Box.World.Translation - Player.Position;
                if (Way.Length() > WalkStep)
                {
                    Way *= WalkStep / Way.Length();
                }

                Player.Position += Way;
                Player.OldPosition = Player.Position;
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

        private float GetBoxSize()
        {
            Vector3 Size = Box.Definition.Scale;
            return Math.Max(Size.X, Math.Max(Size.Y, Size.Z));
        }

        public void PlayClose(ActionSounds Sounds)
        {
            Shade = 0f;
            Sounds.Play(BrightSky2Content.BaseSoundBank, SoundClose + Box.Definition.DoorSound * 2);
        }
    }
}
