using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// Dark Cloud 2's dungeon camera (CCameraControl under the player's control). Each tick it reads where the player stands and moves
    /// (dng_main's camera block), then MoveCamera: the point it looks at is the follow point plus the follow offset, the eye keeps between
    /// the least and greatest distance on the ground, turns with the controller, rises with it within its limits and drifts back into its rest
    /// range, then CheckGround, CheckCollision and AutoMove keep it clear of the camera polygons (the floor's TYPE 2 meshes) near the player.
    /// The eye and the point move toward where they are going by a sixth of the way each tick (mgCCamera::Step, speed 6).
    /// Ticks are the game's: 30 a second (ActionCharacter.TicksPerSecond).
    /// Angles are where the eye stands from the point it looks at: 0 puts it on +Z, as the game's SetRotate does.
    /// </summary>
    public class GridFloorCamera
    {
        /// <summary>
        /// mgSetRenderInfo: nothing nearer is drawn on a floor (dng_main) or in a finished map of the town (editloop, 3). Some scenes put the eye behind
        /// a wall as near as that. The town drops whole every triangle that goes out of the drawing space too (mgSetAllScissorFlag(0)), as the
        /// shop's low wall 3.3 in front of the eye, hence a little more than 3.
        /// </summary>
        public const float NearPlane = 5f;
        public const float TownNearPlane = 3.5f;
        public const float FarPlane = 5000f;

        /// <summary>
        /// The far plane of the maps in the open.
        /// </summary>
        public const float OpenFarPlane = 30000f;

        /// <summary>
        /// The right stick turns the camera by this much a tick at full tilt (MoveCamera, 0.05 * -stick); the shoulder buttons are cancelled.
        /// </summary>
        public const float StickTurn = 0.05f;

        /// <summary>
        /// The right stick raises the eye by this much a tick at full tilt (2 * -stick).
        /// </summary>
        public const float StickRise = 2f;

        /// <summary>
        /// The floor's projection: d01's program 1000 sets 524.9 (_SET_PROJECTION), which shows 52 degrees across the game's screen.
        /// </summary>
        public const float ProjectionScale = 524.9f;
        private const float HalfFrameHeight = BrightSky2Interface.ModelFrameHeight / 2f;

        /// <summary>
        /// InitDungeonMain's CameraCtrlParam. The least and greatest distances are the active character's (cam_table_dist): Max's 110 and 140.
        /// </summary>
        private const float NearHeight = 18f;
        private const float FarHeight = 10f;
        private const float MaximumHeight = 40f;
        private const float FirstMinimumHeight = -15f;
        private const float FirstRestMaximumHeight = 20f;
        private const float GroundSpace = 25f;
        private const float FrontTargetHeight = 15f;
        private const float FrontRise = 5f;

        /// <summary>
        /// DNG_BATTLE_AREA::camera_mode (_SET_CAMERA_MODE): the usual camera, one that keeps the boss in the picture behind the player, and the usual one
        /// let lower to look up at a tall boss.
        /// </summary>
        public const int ModeFollow = 0;
        public const int ModeBoss = 1;
        public const int ModeFollowLow = 4;
        private const float LowMinimumHeight = -37f;

        /// <summary>
        /// The boss camera: the eye 140 from twice the player's height, away from the boss, whose height counts up to 160; under 20 on the ground from
        /// it, the eye stays.
        /// </summary>
        private const float BossEyeDistance = 140f;
        private const float BossMaximumHeight = 160f;
        private const float BossNearDistance = 20f;
        private const float BossFloorHeight = 1f;
        private const float BossFloorRise = 10f;

        /// <summary>
        /// SetFollowOffset(0, 30, 0) and SetSpeed(6, -1), with mgCCamera's snap range.
        /// </summary>
        public const float FollowOffsetHeight = 30f;
        private const float MoveSpeed = 6f;
        private const float SnapRange = 0.1f;

        /// <summary>
        /// The follow point leads the player by its move: 3 times on the ground, 2 times up and down.
        /// </summary>
        private const float FollowLead = 3f;
        private const float FollowClimb = 2f;

        /// <summary>
        /// Locked on, the follow point moves toward the target by up to this much.
        /// </summary>
        private const float LockedFollowReach = 20f;

        /// <summary>
        /// Locked on, the eye turns to keep the target on the game's 512 wide screen: by up to PI / 24 a tick as it passes 32 from either
        /// side (the whole turn 128 beyond), or by PI / 32 toward it when mgTransWorldScreen fails (behind the eye or off the GS's 4096 wide
        /// drawing space, whose screen starts 1792 in).
        /// </summary>
        private const float LockScreenWidth = 512f;
        private const float LockScreenHeight = 416f;
        private const float LockScreenMargin = 32f;
        private const float LockScreenTurnRange = 128f;
        private const float LockScreenTurn = MathHelper.Pi / 24f;
        private const float LockHiddenTurn = MathHelper.Pi / 32f;
        private const float DrawingSpaceOffsetX = 1792f;
        private const float DrawingSpaceOffsetY = 1840f;
        private const float DrawingSpaceSize = 4095f;

        /// <summary>
        /// The camera polygons gathered for a tick reach this far past the camera's distance around the player.
        /// </summary>
        private const float PolygonReach = 10f;

        /// <summary>
        /// _CTRLC_MOVE_CAMERA gathers them around the point looked at, this many times as far as the eye is going to be from it.
        /// </summary>
        private const float ScriptPolygonReach = 1.2f;

        /// <summary>
        /// A camera that stays in its place (EditControlCamera): the picture jumps when the eye is further than this from it, and the point looked at
        /// moves a fourth of the way to the character a tick.
        /// </summary>
        private const float FixedJumpDistance = 10f;
        private const float TrainDistance = 100f;
        private const float FixedTargetSpeed = 4f;

        /// <summary>
        /// CheckCollision ends its line this far past the eye and puts the eye this far in front of the wall it hits; CheckGround keeps the eye
        /// this far under a ceiling and looks this far above its greatest height.
        /// </summary>
        private const float WallMargin = 5f;
        private const float CeilingSpace = 20f;
        private const float GroundProbeRise = 20f;
        private const int MaximumGroundHitCount = 32;

        /// <summary>
        /// AutoMove: a pipe this wide from a tenth of the way out to the point looked at, turned by this much either way up to 32 times.
        /// </summary>
        private const float PipeRadius = 4f;
        private const float PipeReach = 0.9f;
        private const float AutoTurn = 0.01636246219277382f;
        private const int AutoTurnCount = 32;

        /// <summary>
        /// The swing back behind the player turns at most this much a tick (mgAngleInterpolate's step) and ends this close.
        /// </summary>
        private const float RotBackStep = 1f;
        private const float RotBackTolerance = 0.1f;

        /// <summary>
        /// d01's floor start puts the eye 160 behind Max and 47.61 above the point it looks at (_SET_CAMERA_POS, _SET_CAMERA_REF, _RESET_CAMERA).
        /// </summary>
        private const float EntryDistance = 160f;
        private const float EntryHeight = 77.61f - FollowOffsetHeight;

        public float MinimumDistance;
        public float MaximumDistance;

        /// <summary>
        /// The least height the player may lower the eye to, which is also the least it rests at.
        /// </summary>
        private float MinimumHeight;
        private float NearRise;
        private float FarRise;
        private float HighestHeight;
        private float RestMaximumHeight;

        /// <summary>
        /// The follow offset: how high over the point the camera follows it looks.
        /// </summary>
        private float FollowRise;

        /// <summary>
        /// The camera parameters of the place while the fishing has its own (CameraInfo).
        /// </summary>
        private bool IsViewChanged;
        private float KeptMinimumDistance;
        private float KeptMaximumDistance;
        private float KeptMinimumHeight;
        private float KeptHeight;

        /// <summary>
        /// CAMERA_ROT_CANCEL_AUTO_MOVE, and no_check: the eye stays where it is sent, whatever stands before it.
        /// </summary>
        public bool IsAutoMoveCancelled;
        private bool IsCheckCancelled;

        /// <summary>
        /// The eye's height over the point it looks at, which the controller raises and lowers (CameraCtrlParam's height).
        /// </summary>
        public float Height;

        /// <summary>
        /// The point the camera follows: the player and its lead.
        /// </summary>
        public Vector3 Follow;

        /// <summary>
        /// Where walls and the ground are checked from: the player's feet (SetCheckRef).
        /// </summary>
        public Vector3 CheckReference;

        /// <summary>
        /// The eye and where it is going.
        /// </summary>
        public Vector3 Position;
        public Vector3 NextPosition;

        /// <summary>
        /// The point the eye looks at and where it is going.
        /// </summary>
        public Vector3 Target;
        public Vector3 NextTarget;

        /// <summary>
        /// The eye swings round to RotBackAngle while IsRotatingBack.
        /// </summary>
        public bool IsRotatingBack;
        public float RotBackAngle;

        public float ActiveNearPlane;
        public float ActiveFarPlane;
        public Matrix View;
        public Matrix Projection;

        /// <summary>
        /// The game's picture, 512 pixels wide.
        /// </summary>
        private const float HalfFrameWidth = 256f;

        private float AspectRatio;
        private float LensScale;
        private readonly List<CollisionTriangle> ListNearTriangle;
        private readonly List<CollisionTriangle> ListHitTriangle;
        private readonly List<Vector3> ListHitPoint;
        private readonly List<float> ListHitDistance;

        private Vector3 LastPlayerPosition;

        public GridFloorCamera(float AspectRatio, float MinimumDistance, float MaximumDistance)
        {
            ListNearTriangle = new List<CollisionTriangle>();
            ListHitTriangle = new List<CollisionTriangle>();
            ListHitPoint = new List<Vector3>();
            ListHitDistance = new List<float>();
            this.MinimumDistance = MinimumDistance;
            this.MaximumDistance = MaximumDistance;
            this.AspectRatio = AspectRatio;
            MinimumHeight = FirstMinimumHeight;
            IsViewChanged = false;
            IsAutoMoveCancelled = false;
            FollowRise = FollowOffsetHeight;
            SetRises(NearHeight, FarHeight, MaximumHeight, FirstRestMaximumHeight);
            ActiveNearPlane = NearPlane;
            ActiveFarPlane = FarPlane;
            SetProjection(ProjectionScale);
            Reset(Vector3.Zero, 0f);
        }

        /// <summary>
        /// _SET_PROJECTION: the distance of the PS2's picture, in its pixels.
        /// </summary>
        public void SetProjection(float Scale)
        {
            LensScale = Scale;
            Projection = CreateProjection(Scale, ActiveNearPlane, ActiveFarPlane);
        }

        /// <summary>
        /// The shape of the part of the screen the camera shows, which changes when two players share it.
        /// </summary>
        public void SetAspectRatio(float NewAspectRatio)
        {
            if (NewAspectRatio != AspectRatio)
            {
                AspectRatio = NewAspectRatio;
                SetProjection(LensScale);
            }
        }

        /// <summary>
        /// What the place gave the other player's camera.
        /// </summary>
        public void CopyLens(GridFloorCamera OtherCamera)
        {
            ActiveNearPlane = OtherCamera.ActiveNearPlane;
            ActiveFarPlane = OtherCamera.ActiveFarPlane;
            SetProjection(ProjectionScale);
        }

        public Matrix CreateProjection(float Scale, float NearDistance, float FarDistance)
        {
            float FieldOfView = 2f * (float)Math.Atan(HalfFrameHeight / Scale);
            if (AspectRatio < HalfFrameWidth / HalfFrameHeight)
            {
                // A player's half of the screen is as wide as the game's picture and shows more above and below.
                FieldOfView = 2f * (float)Math.Atan(HalfFrameWidth / Scale / AspectRatio);
            }

            return Matrix.CreatePerspectiveFieldOfView(FieldOfView, AspectRatio, NearDistance, FarDistance);
        }

        /// <summary>
        /// The picture of a story event's camera; where the dungeon's camera was heading is kept.
        /// </summary>
        /// <summary>
        /// The view of a scene of the scene editor, whose lens the game's own frame shows.
        /// </summary>
        public void ShowScene(Matrix SceneView, Matrix SceneProjection)
        {
            Matrix Eye = Matrix.Invert(SceneView);
            Position = Eye.Translation;
            Target = Eye.Translation + Eye.Forward;
            View = SceneView;
            SetProjection(HalfFrameHeight * SceneProjection.M22);
        }

        public void ShowEvent(Vector3 EventPosition, Vector3 EventReference, float Scale)
        {
            Position = EventPosition;
            Target = EventReference;
            View = Matrix.CreateLookAt(EventPosition, EventReference, Vector3.Up);
            SetProjection(Scale);
        }

        /// <summary>
        /// _RESET_CAMERA: the camera follows the player at once from an angle, a height over the point it looks at and a distance.
        /// </summary>
        public void SetFollow(Vector3 PlayerPosition, float Angle, float FollowHeight, float Distance)
        {
            Reset(PlayerPosition, 0f);
            NextPosition = NextTarget + new Vector3((float)Math.Sin(Angle) * Distance, FollowHeight, (float)Math.Cos(Angle) * Distance);
            Position = NextPosition;
            Height = MathHelper.Clamp(FollowHeight, MinimumHeight, HighestHeight);
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// One tick of the camera of the trains' cars, which keeps its angle and its distance from the character.
        /// </summary>
        public void ShowTrain(Vector3 PlayerPosition, float FollowHeight)
        {
            SetFollow(PlayerPosition, MathHelper.Pi, FollowHeight, TrainDistance);
        }

        /// <summary>
        /// The floor start: the eye stands behind the player at the entry distance and height, the point it looks at over the player's feet.
        /// ControlOn takes the height within its limits.
        /// </summary>
        public void Reset(Vector3 PlayerPosition, float PlayerFacing)
        {
            float BehindAngle = MathHelper.WrapAngle(PlayerFacing + MathHelper.Pi);
            LastPlayerPosition = PlayerPosition;
            Follow = PlayerPosition;
            CheckReference = PlayerPosition;
            NextTarget = PlayerPosition + new Vector3(0f, FollowOffsetHeight, 0f);
            NextPosition = NextTarget + new Vector3((float)Math.Sin(BehindAngle) * EntryDistance, EntryHeight, (float)Math.Cos(BehindAngle) * EntryDistance);
            Position = NextPosition;
            Target = NextTarget;
            MinimumHeight = FirstMinimumHeight;
            Height = MathHelper.Clamp(NextPosition.Y - NextTarget.Y, MinimumHeight, HighestHeight);
            IsRotatingBack = false;
            RotBackAngle = 0f;
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// The angle of the eye from the point it looks at, as it is drawn (CCameraControl::Step's angle).
        /// </summary>
        public float GetAngle()
        {
            Vector3 Offset = Position - Target;
            return (float)Math.Atan2(Offset.X, Offset.Z);
        }

        /// <summary>
        /// The follow camera of an event (_SET_CAMERA_CTRL(0), _SET_FCAMERA_FOLLOW_A, _HEIGHT, _DIST, _SPEED): one frame of the eye and the point it
        /// looks at moving a Speed-th of the way to Point, the eye Distance from it at the angle it has, Height above it.
        /// </summary>
        public void FollowEvent(Vector3 Point, float Distance, float Height, float Speed)
        {
            FollowAt(Point, GetAngle(), Distance, Height, Speed);
        }

        /// <summary>
        /// The same with the angle the eye goes to, as over the village the party builds.
        /// </summary>
        public void FollowAt(Vector3 Point, float Angle, float Distance, float Height, float Speed)
        {
            NextTarget = Point;
            NextPosition = Point + new Vector3((float)Math.Sin(Angle) * Distance, Height, (float)Math.Cos(Angle) * Distance);
            Position += (NextPosition - Position) / Math.Max(1f, Speed);
            Target += (NextTarget - Target) / Math.Max(1f, Speed);
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// One tick of a camera that stays in its place and looks at the character.
        /// </summary>
        public void ShowFixed(Vector3 Eye, Vector3 PlayerPosition)
        {
            LastPlayerPosition = PlayerPosition;
            NextPosition = Eye;
            NextTarget = PlayerPosition + new Vector3(0f, FollowOffsetHeight, 0f);
            if (Vector3.Distance(Position, Eye) > FixedJumpDistance)
            {
                Target = NextTarget;
            }

            Position = Eye;
            Target += (NextTarget - Target) / FixedTargetSpeed;
            Height = MathHelper.Clamp(Position.Y - Target.Y, MinimumHeight, MaximumHeight);
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// _SET_CAMERA_CTRL(1) after an event: the eye and the point it looks at back where the dungeon's camera was heading before it
        /// (_GET_BEFORE_CAMERA_NEXT_POS and _REF).
        /// </summary>
        public void Restore(Vector3 SavedPosition, Vector3 SavedTarget)
        {
            Position = SavedPosition;
            NextPosition = SavedPosition;
            Target = SavedTarget;
            NextTarget = SavedTarget;
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// Swings the eye round behind the player (RotBack(player_rot - PI)).
        /// </summary>
        public void FaceBehind(float PlayerFacing)
        {
            IsRotatingBack = true;
            RotBackAngle = MathHelper.WrapAngle(PlayerFacing - MathHelper.Pi);
        }

        /// <summary>
        /// _CTRLC_ROT_BACK: swings the eye round to an angle from the point it looks at.
        /// </summary>
        public void RotateBack(float Angle)
        {
            IsRotatingBack = true;
            RotBackAngle = MathHelper.WrapAngle(Angle);
        }

        /// <summary>
        /// _CTRLC_MOVE_CAMERA and _CTRLC_STEP: one tick of the camera around a point an event gave it (_SET_FCAMERA_FOLLOW), or the player. Walls are
        /// checked from the point the eye looks at as it is drawn.
        /// </summary>
        public void StepScript(Vector3 FollowPoint, DungeonCollision CameraCollision)
        {
            LastPlayerPosition = FollowPoint;
            Follow = FollowPoint;
            CheckReference = Target;
            float PolygonDistance = ScriptPolygonReach * Vector3.Distance(NextTarget, NextPosition);
            Vector3 Reach = new Vector3(PolygonDistance, PolygonDistance, PolygonDistance);
            CameraCollision.GetTrianglesInBox(new BoundingBox(Target - Reach, Target + Reach), ListNearTriangle);
            MoveCamera(0f, 0f);
            Step();
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// One tick of the camera around a point followed in the place of the player.
        /// </summary>
        public void StepEvent(Vector3 FollowPoint, DungeonCollision CameraCollision)
        {
            StepEvent(FollowPoint, 0f, CameraCollision);
        }

        /// <summary>
        /// The same while the pad may turn the eye by Turn.
        /// </summary>
        public void StepEvent(Vector3 FollowPoint, float Turn, DungeonCollision CameraCollision)
        {
            LastPlayerPosition = FollowPoint;
            Update(FollowPoint, 0f, Turn, 0f, 0f, false, Vector3.Zero, CameraCollision);
        }

        /// <summary>
        /// Step(-1): the eye and the point it looks at are at once where they were going.
        /// </summary>
        public void Arrive()
        {
            if (IsRotatingBack)
            {
                SetRotate(RotBackAngle);
            }

            Restore(NextPosition, NextTarget);
        }

        /// <summary>
        /// SetHeight: how high over the point it looks at the eye is.
        /// </summary>
        public void SetFollowHeight(float FollowHeight)
        {
            NextPosition.Y = NextTarget.Y + FollowHeight;
            Height = FollowHeight;
        }

        /// <summary>
        /// _RESET_CAMERA_CTRL_PARAM.
        /// </summary>
        public void ResetHeights()
        {
            MinimumHeight = FirstMinimumHeight;
            Height = FirstMinimumHeight;
        }

        public void LowerHeights()
        {
            MinimumHeight = LowMinimumHeight;
        }

        private void SetRises(float NewNearRise, float NewFarRise, float NewHighestHeight, float NewRestMaximumHeight)
        {
            NearRise = NewNearRise;
            FarRise = NewFarRise;
            HighestHeight = NewHighestHeight;
            RestMaximumHeight = NewRestMaximumHeight;
            IsCheckCancelled = false;
        }

        /// <summary>
        /// _CTRLC_MOVE_RANGE: how high the eye goes over its height as near and as far as an event lets it stay.
        /// </summary>
        public void SetEventRange(float EventNearRise, float EventFarRise, float EventMinimumDistance, float EventMaximumDistance)
        {
            NearRise = EventNearRise;
            FarRise = EventFarRise;
            MinimumDistance = EventMinimumDistance;
            MaximumDistance = EventMaximumDistance;
        }

        /// <summary>
        /// The place's own range, whose rises and follow offset an event changed.
        /// </summary>
        public void ResetRange(float PlaceMinimumDistance, float PlaceMaximumDistance)
        {
            SetEventRange(NearHeight, FarHeight, PlaceMinimumDistance, PlaceMaximumDistance);
            FollowRise = FollowOffsetHeight;
        }

        /// <summary>
        /// _SET_FCAMERA_FOLLOW_OFS.
        /// </summary>
        public void SetFollowRise(float Rise)
        {
            FollowRise = Rise;
        }

        private void KeepView()
        {
            if (IsViewChanged)
            {
                return;
            }

            IsViewChanged = true;
            KeptMinimumDistance = MinimumDistance;
            KeptMaximumDistance = MaximumDistance;
            KeptMinimumHeight = MinimumHeight;
            KeptHeight = Height;
        }

        /// <summary>
        /// The fishing's view: the eye at one distance of what it follows, that much over it.
        /// </summary>
        public void SetView(float Distance, float Rise)
        {
            KeepView();
            MinimumDistance = Distance;
            MaximumDistance = Distance;
            NearRise = Rise;
            FarRise = Rise;
        }

        /// <summary>
        /// SetFixDist, SetFixHeight and no_check: the float seen from over it.
        /// </summary>
        public void SetFixedView(float Distance, float FixedHeight)
        {
            KeepView();
            MinimumDistance = Distance;
            MaximumDistance = Distance;
            MinimumHeight = FixedHeight;
            SetRises(FixedHeight, FixedHeight, FixedHeight, FixedHeight);
            IsCheckCancelled = true;
        }

        /// <summary>
        /// The parameters the place had back.
        /// </summary>
        public void ResetView()
        {
            if (!IsViewChanged)
            {
                return;
            }

            IsViewChanged = false;
            MinimumDistance = KeptMinimumDistance;
            MaximumDistance = KeptMaximumDistance;
            MinimumHeight = KeptMinimumHeight;
            Height = KeptHeight;
            SetRises(NearHeight, FarHeight, MaximumHeight, FirstRestMaximumHeight);
        }

        /// <summary>
        /// Rotate: turns where the eye is going around what it looks at.
        /// </summary>
        public void TurnBy(float Angle)
        {
            Rotate(Angle);
        }

        /// <summary>
        /// The eye at once in front of the character, a little over its chest, as far as it stood (FalseLoop and SuccessLoop).
        /// </summary>
        public void ShowFront(Vector3 PlayerPosition, float Angle)
        {
            LastPlayerPosition = PlayerPosition;
            IsRotatingBack = false;
            NextTarget = PlayerPosition + new Vector3(0f, FrontTargetHeight, 0f);
            NextPosition.Y = NextTarget.Y + FrontRise;
            SetRotate(Angle);
            Position = NextPosition;
            Target = NextTarget;
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// One tick of the boss camera, which goes at once where it stands and looks.
        /// </summary>
        public void WatchBoss(Vector3 PlayerPosition, float PlayerHeight, Vector3 BossPosition, float QuakeLift)
        {
            LastPlayerPosition = PlayerPosition;
            Vector3 PlayerPoint = PlayerPosition + new Vector3(0f, 2f * PlayerHeight, 0f);
            Target = new Vector3(BossPosition.X, Math.Min(BossPosition.Y, BossMaximumHeight), BossPosition.Z);
            Vector3 Away = PlayerPoint - Target;
            float FlatDistance = (float)Math.Sqrt(Away.X * Away.X + Away.Z * Away.Z);
            if (FlatDistance >= BossNearDistance)
            {
                float LowestHeight = BossFloorHeight + BossFloorRise * (float)Math.Atan2(FlatDistance, Away.Y) / MathHelper.Pi / 2f;
                Position = PlayerPoint + Vector3.Normalize(Away) * BossEyeDistance;
                Position.Y = Math.Max(Position.Y, LowestHeight);
            }

            Position.Y += QuakeLift;
            NextPosition = Position;
            NextTarget = Target;
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// One tick led by a script (ControlOff and FollowOff): the eye and the point it looks at move toward where they are sent.
        /// </summary>
        public void StepLed(Vector3 LedPosition, Vector3 LedTarget, Vector3 PlayerPosition)
        {
            LastPlayerPosition = PlayerPosition;
            NextPosition = LedPosition;
            NextTarget = LedTarget;
            Step();
            Height = MathHelper.Clamp(Position.Y - Target.Y, MinimumHeight, MaximumHeight);
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// One tick after the player moved. Turn is the turn asked this tick in radians (StickTurn times the stick, left positive) and Rise
        /// the height asked (StickRise times the stick, up positive). Locked on, the follow point moves toward LockTargetPosition.
        /// QuakeLift is the camera quake of this tick (DNG_BATTLE_AREA::ApplyQuake), added to the follow point's height.
        /// </summary>
        public void Update(Vector3 PlayerPosition, float PlayerFacing, float Turn, float Rise, float QuakeLift, bool IsLockedOn, Vector3 LockTargetPosition,
            DungeonCollision CameraCollision)
        {
            Vector3 PlayerMovement = PlayerPosition - LastPlayerPosition;
            LastPlayerPosition = PlayerPosition;

            CheckReference = PlayerPosition;
            Follow = new Vector3(PlayerPosition.X + FollowLead * PlayerMovement.X, PlayerPosition.Y + FollowClimb * PlayerMovement.Y,
                PlayerPosition.Z + FollowLead * PlayerMovement.Z);
            Follow.Y += QuakeLift;

            if (IsLockedOn)
            {
                Vector3 ToTarget = LockTargetPosition - Follow;
                float Reach = Math.Min(ToTarget.Length(), LockedFollowReach);
                if (ToTarget.LengthSquared() > 0f)
                {
                    ToTarget.Normalize();
                }

                Follow += ToTarget * Reach;
                TurnTowardLockTarget(PlayerPosition, LockTargetPosition);
            }

            float PolygonDistance = Vector3.Distance(NextTarget, NextPosition) + PolygonReach;
            Vector3 Reach3 = new Vector3(PolygonDistance, PolygonDistance, PolygonDistance);
            CameraCollision.GetTrianglesInBox(new BoundingBox(PlayerPosition - Reach3, PlayerPosition + Reach3), ListNearTriangle);

            MoveCamera(Turn, Rise);
            Step();
            View = Matrix.CreateLookAt(Position, Target, Vector3.Up);
        }

        /// <summary>
        /// The lock-on turn of the dungeon's camera step: the target as the last drawn view puts it on the screen. Seen, the eye turns once
        /// it nears either side; unseen, it turns toward the target's direction from the player.
        /// </summary>
        private void TurnTowardLockTarget(Vector3 PlayerPosition, Vector3 LockTargetPosition)
        {
            Vector4 Clip = Vector4.Transform(new Vector4(LockTargetPosition, 1f), View * Projection);
            bool IsSeen = Clip.W >= ActiveNearPlane && Clip.W <= ActiveFarPlane;
            float ScreenX = 0f;
            if (IsSeen)
            {
                ScreenX = (Clip.X / Clip.W + 1f) * 0.5f * LockScreenWidth;
                float ScreenY = (1f - Clip.Y / Clip.W) * 0.5f * LockScreenHeight;
                IsSeen = ScreenX + DrawingSpaceOffsetX >= 0f && ScreenX + DrawingSpaceOffsetX <= DrawingSpaceSize
                    && ScreenY + DrawingSpaceOffsetY >= 0f && ScreenY + DrawingSpaceOffsetY <= DrawingSpaceSize;
            }

            if (IsSeen)
            {
                if (ScreenX > LockScreenWidth - LockScreenMargin)
                {
                    float Rate = Math.Min(1f, (ScreenX - (LockScreenWidth - LockScreenMargin)) / LockScreenTurnRange);
                    Rotate(-(LockScreenTurn * Rate));
                }

                if (ScreenX < LockScreenMargin)
                {
                    float Rate = (ScreenX - LockScreenMargin) / LockScreenTurnRange;
                    Rotate(-(LockScreenTurn * Rate));
                }

                return;
            }

            Vector3 Difference = LockTargetPosition - PlayerPosition;
            float Angle = (float)Math.Atan2(Difference.X, Difference.Z) - GetAngle();
            if (Angle > MathHelper.Pi)
            {
                Angle -= MathHelper.TwoPi;
            }

            if (Angle <= -MathHelper.Pi)
            {
                Angle += MathHelper.TwoPi;
            }

            if (Angle > 0f)
            {
                Rotate(-LockHiddenTurn);
            }

            if (Angle < 0f)
            {
                Rotate(LockHiddenTurn);
            }
        }

        /// <summary>
        /// Direction the stick's up points to on the ground: where the eye looks.
        /// </summary>
        public Vector3 GetGroundForward()
        {
            Vector3 Forward = new Vector3(Target.X - Position.X, 0f, Target.Z - Position.Z);
            if (Forward.LengthSquared() < 0.000001f)
            {
                return Vector3.Forward;
            }

            Forward.Normalize();
            return Forward;
        }

        public Vector3 GetGroundRight()
        {
            Vector3 Forward = GetGroundForward();
            return new Vector3(-Forward.Z, 0f, Forward.X);
        }

        /// <summary>
        /// CCameraControl::MoveCamera.
        /// </summary>
        private void MoveCamera(float Turn, float Rise)
        {
            NextTarget = Follow + new Vector3(0f, FollowRise, 0f);
            Vector3 ToTarget = NextTarget - NextPosition;
            ToTarget.Y = 0f;
            float Distance = ToTarget.Length();
            Vector3 Direction;
            if (Distance <= 0f)
            {
                Distance = 1f;
                Direction = Vector3.Backward;
            }
            else
            {
                Direction = ToTarget / Distance;
            }

            Vector3 Correction = Vector3.Zero;
            if (Distance < MinimumDistance)
            {
                Correction = Direction * (Distance - MinimumDistance);
            }

            if (Distance > MaximumDistance)
            {
                Correction = Direction * (Distance - MaximumDistance);
            }

            float TurnDistance = MinimumDistance;
            if (Distance < MinimumDistance)
            {
                TurnDistance = Distance;
            }

            float ScaledTurn = Turn * MinimumDistance / TurnDistance;
            if (ScaledTurn != 0f)
            {
                Rotate(ScaledTurn);
            }

            Height = MathHelper.Clamp(Height + Rise, MinimumHeight, HighestHeight);
            if (Rise == 0f)
            {
                if (MinimumHeight > Height)
                {
                    Height += (MinimumHeight - Height) / 20f;
                }

                if (RestMaximumHeight < Height)
                {
                    Height += (RestMaximumHeight - Height) / 20f;
                }
            }

            float Ratio = 0f;
            if (MaximumDistance > MinimumDistance)
            {
                Ratio = (Distance - MinimumDistance) / (MaximumDistance - MinimumDistance);
            }

            Correction.Y = NearRise + Ratio * (FarRise - NearRise);
            NextPosition.Y = NextTarget.Y + Height;
            NextPosition += Correction;

            if (IsRotatingBack)
            {
                float Angle = InterpolateAngle(GetAngle(), RotBackAngle, RotBackStep);
                SetRotate(Angle);
                if (Math.Abs(MathHelper.WrapAngle(Angle - RotBackAngle)) <= RotBackTolerance)
                {
                    IsRotatingBack = false;
                }
            }

            if (IsCheckCancelled)
            {
                return;
            }

            CheckGround();
            CheckCollision();
            if (ScaledTurn == 0f && !IsAutoMoveCancelled)
            {
                AutoMove();
            }
        }

        /// <summary>
        /// Turns where the eye is going about the point it looks at.
        /// </summary>
        private void Rotate(float Angle)
        {
            NextPosition = NextTarget + RotateY(NextPosition - NextTarget, MathHelper.WrapAngle(Angle));
        }

        /// <summary>
        /// Puts where the eye is going at Angle about the point it looks at, keeping its distance on the ground and its height.
        /// </summary>
        public void SetRotate(float Angle)
        {
            float GroundDistance = new Vector2(NextTarget.X - NextPosition.X, NextTarget.Z - NextPosition.Z).Length();
            float EyeHeight = NextPosition.Y - NextTarget.Y;
            NextPosition = NextTarget + RotateY(new Vector3(0f, EyeHeight, GroundDistance), MathHelper.WrapAngle(Angle));
        }

        /// <summary>
        /// sceVu0RotMatrixY applied to Offset: x' = x cos + z sin, z' = z cos - x sin.
        /// </summary>
        private static Vector3 RotateY(Vector3 Offset, float Angle)
        {
            float Cosine = (float)Math.Cos(Angle);
            float Sine = (float)Math.Sin(Angle);
            return new Vector3(Offset.X * Cosine + Offset.Z * Sine, Offset.Y, Offset.Z * Cosine - Offset.X * Sine);
        }

        /// <summary>
        /// mgAngleInterpolate by steps: From moves toward To by Step at most, the short way round.
        /// </summary>
        public static float InterpolateAngle(float From, float To, float Step)
        {
            float Delta = MathHelper.WrapAngle(To - From);
            if (Math.Abs(Delta) < Step)
            {
                return To;
            }

            if (Delta < 0f)
            {
                return MathHelper.WrapAngle(From - Step);
            }

            return MathHelper.WrapAngle(From + Step);
        }

        /// <summary>
        /// The point walls and the ground are checked from: the player's feet raised by the follow offset.
        /// </summary>
        private Vector3 GetCheckTarget()
        {
            return CheckReference + new Vector3(0f, FollowRise, 0f);
        }

        /// <summary>
        /// CCameraControl::CheckGround: a vertical line through the eye from above its greatest height to below its least finds the floor and the
        /// ceiling over it; the eye stands GroundSpace over the floor, CeilingSpace under the ceiling, or between both.
        /// </summary>
        private void CheckGround()
        {
            Vector3 CheckTarget = GetCheckTarget();
            Vector3 LineHigh = new Vector3(NextPosition.X, CheckTarget.Y + HighestHeight + GroundProbeRise, NextPosition.Z);
            Vector3 LineLow = new Vector3(NextPosition.X, CheckTarget.Y + MinimumHeight - GroundSpace, NextPosition.Z);
            float Top = LineHigh.Y;
            float Bottom = LineLow.Y;

            Vector3 HitPoint;
            if (GetNearestHit(NextPosition, LineHigh, out HitPoint) != null)
            {
                Top = HitPoint.Y;
            }

            if (GetNearestHit(NextPosition, LineLow, out HitPoint) != null)
            {
                Bottom = HitPoint.Y;
            }

            LineHigh.Y = Top + 2f;
            LineLow.Y = Bottom - 2f;
            GetSortedHits(LineHigh, LineLow, MaximumGroundHitCount);

            int FloorIndex = -1;
            for (int H = 0; H < ListHitPoint.Count; ++H)
            {
                if (ListHitPoint[H].Y <= Top + 1f && NextPosition.Y - ListHitPoint[H].Y < GroundSpace && ListHitTriangle[H].Normal.Y > 0.5f)
                {
                    FloorIndex = H;
                    break;
                }
            }

            int CeilingIndex = -1;
            for (int H = ListHitPoint.Count - 1; H >= 0; --H)
            {
                if (!(ListHitPoint[H].Y < Bottom - 1f) && ListHitPoint[H].Y - NextPosition.Y < CeilingSpace && ListHitTriangle[H].Normal.Y < -0.5f)
                {
                    CeilingIndex = H;
                    break;
                }
            }

            if (FloorIndex >= 0 && CeilingIndex >= 0)
            {
                NextPosition.Y = 0.5f * (GroundSpace + ListHitPoint[FloorIndex].Y + ListHitPoint[CeilingIndex].Y - CeilingSpace);
                return;
            }

            if (FloorIndex >= 0)
            {
                NextPosition.Y = GroundSpace + ListHitPoint[FloorIndex].Y;
            }

            if (CeilingIndex >= 0)
            {
                NextPosition.Y = ListHitPoint[CeilingIndex].Y - CeilingSpace;
            }
        }

        /// <summary>
        /// CCameraControl::CheckCollision: the first wall on the line from the checked point to WallMargin past where the eye is going pulls
        /// where the eye is going in front of it. The game's jump of the drawn eye never happens: it measures after moving the eye.
        /// </summary>
        private void CheckCollision()
        {
            Vector3 CheckTarget = GetCheckTarget();
            Vector3 ToCamera = CheckTarget - NextPosition;
            if (ToCamera.LengthSquared() == 0f)
            {
                return;
            }

            Vector3 ViewDirection = Vector3.Normalize(ToCamera);
            Vector3 ViewEnd = CheckTarget - ToCamera - ViewDirection * WallMargin;

            Vector3 HitPoint;
            if (GetNearestHit(CheckTarget, ViewEnd, out HitPoint) == null)
            {
                return;
            }

            NextPosition = HitPoint + Vector3.Normalize(CheckTarget - ViewEnd) * WallMargin;
        }

        /// <summary>
        /// CCameraControl::AutoMove: when a pipe from near the eye to the checked point meets a polygon, the eye turns a little either way, up to
        /// AutoTurnCount times, until the pipe is clear, and goes there.
        /// </summary>
        private void AutoMove()
        {
            Vector3 CheckTarget = GetCheckTarget();
            Vector3 ToTarget = CheckTarget - NextPosition;
            if (!IsPipeBlocked(CheckTarget - ToTarget * PipeReach, CheckTarget))
            {
                return;
            }

            Vector3 TurnedLeft = ToTarget;
            Vector3 TurnedRight = ToTarget;
            for (int S = 0; S < AutoTurnCount; ++S)
            {
                TurnedLeft = RotateY(TurnedLeft, AutoTurn);
                if (!IsPipeBlocked(CheckTarget - TurnedLeft * PipeReach, CheckTarget))
                {
                    NextPosition = CheckTarget - TurnedLeft;
                    return;
                }

                TurnedRight = RotateY(TurnedRight, -AutoTurn);
                if (!IsPipeBlocked(CheckTarget - TurnedRight * PipeReach, CheckTarget))
                {
                    NextPosition = CheckTarget - TurnedRight;
                    return;
                }
            }
        }

        /// <summary>
        /// mgCCamera::Step for one tick.
        /// </summary>
        private void Step()
        {
            Position = StepToward(Position, NextPosition);
            Target = StepToward(Target, NextTarget);
        }

        private static Vector3 StepToward(Vector3 Current, Vector3 Next)
        {
            return new Vector3(StepToward(Current.X, Next.X), StepToward(Current.Y, Next.Y), StepToward(Current.Z, Next.Z));
        }

        private static float StepToward(float Current, float Next)
        {
            float Moved = Current + (Next - Current) / MoveSpeed;
            if (Math.Abs(Moved - Next) < SnapRange)
            {
                return Next;
            }

            return Moved;
        }

        /// <summary>
        /// CheckHit with the nearest hit: the polygon of the gathered ones that the segment crosses nearest to Start, from either face.
        /// </summary>
        private CollisionTriangle GetNearestHit(Vector3 Start, Vector3 End, out Vector3 HitPoint)
        {
            HitPoint = Vector3.Zero;
            CollisionTriangle NearestTriangle = null;
            float NearestDistance = 0f;
            BoundingBox SegmentBounds = new BoundingBox(Vector3.Min(Start, End), Vector3.Max(Start, End));

            foreach (CollisionTriangle ActiveTriangle in ListNearTriangle)
            {
                Vector3 CrossPoint;
                if (!ActiveTriangle.Bounds.Intersects(SegmentBounds) || !GetSegmentCross(ActiveTriangle, Start, End, out CrossPoint))
                {
                    continue;
                }

                float Distance = Vector3.DistanceSquared(Start, CrossPoint);
                if (NearestTriangle == null || Distance < NearestDistance)
                {
                    NearestTriangle = ActiveTriangle;
                    NearestDistance = Distance;
                    HitPoint = CrossPoint;
                }
            }

            return NearestTriangle;
        }

        /// <summary>
        /// CheckHits sorted nearest first, at most MaximumHitCount, into ListHitTriangle and ListHitPoint.
        /// </summary>
        private void GetSortedHits(Vector3 Start, Vector3 End, int MaximumHitCount)
        {
            ListHitTriangle.Clear();
            ListHitPoint.Clear();
            ListHitDistance.Clear();
            BoundingBox SegmentBounds = new BoundingBox(Vector3.Min(Start, End), Vector3.Max(Start, End));

            foreach (CollisionTriangle ActiveTriangle in ListNearTriangle)
            {
                Vector3 CrossPoint;
                if (!ActiveTriangle.Bounds.Intersects(SegmentBounds) || !GetSegmentCross(ActiveTriangle, Start, End, out CrossPoint))
                {
                    continue;
                }

                if (ListHitTriangle.Count >= MaximumHitCount)
                {
                    break;
                }

                float Distance = Vector3.Distance(Start, CrossPoint);
                int InsertIndex = ListHitDistance.Count;
                while (InsertIndex > 0 && ListHitDistance[InsertIndex - 1] > Distance)
                {
                    --InsertIndex;
                }

                ListHitTriangle.Insert(InsertIndex, ActiveTriangle);
                ListHitPoint.Insert(InsertIndex, CrossPoint);
                ListHitDistance.Insert(InsertIndex, Distance);
            }
        }

        /// <summary>
        /// Where the segment crosses the triangle's plane inside the triangle, from either face. A segment with both ends strictly on one side
        /// misses.
        /// </summary>
        private static bool GetSegmentCross(CollisionTriangle ActiveTriangle, Vector3 Start, Vector3 End, out Vector3 CrossPoint)
        {
            CrossPoint = Vector3.Zero;
            if (ActiveTriangle.IsDegenerate)
            {
                return false;
            }

            float StartSide = Vector3.Dot(ActiveTriangle.Normal, Start - ActiveTriangle.A);
            float EndSide = Vector3.Dot(ActiveTriangle.Normal, End - ActiveTriangle.A);
            if ((StartSide > 0f && EndSide > 0f) || (StartSide < 0f && EndSide < 0f) || StartSide == EndSide)
            {
                return false;
            }

            CrossPoint = Start + (End - Start) * (StartSide / (StartSide - EndSide));
            return IsInsideTriangle(ActiveTriangle, CrossPoint);
        }

        private static bool IsInsideTriangle(CollisionTriangle ActiveTriangle, Vector3 Point)
        {
            Vector3 Normal = ActiveTriangle.Normal;
            if (Vector3.Dot(Vector3.Cross(ActiveTriangle.B - ActiveTriangle.A, Point - ActiveTriangle.A), Normal) < 0f)
            {
                return false;
            }

            if (Vector3.Dot(Vector3.Cross(ActiveTriangle.C - ActiveTriangle.B, Point - ActiveTriangle.B), Normal) < 0f)
            {
                return false;
            }

            return Vector3.Dot(Vector3.Cross(ActiveTriangle.A - ActiveTriangle.C, Point - ActiveTriangle.C), Normal) >= 0f;
        }

        /// <summary>
        /// CheckHitsPipe: whether any gathered polygon comes within PipeRadius of the segment from Start to End, between its ends.
        /// </summary>
        private bool IsPipeBlocked(Vector3 Start, Vector3 End)
        {
            Vector3 Radius = new Vector3(PipeRadius, PipeRadius, PipeRadius);
            BoundingBox PipeBounds = new BoundingBox(Vector3.Min(Start, End) - Radius, Vector3.Max(Start, End) + Radius);
            Vector3 Axis = End - Start;
            float Length = Axis.Length();
            if (Length <= 0f)
            {
                return false;
            }

            Axis /= Length;

            foreach (CollisionTriangle ActiveTriangle in ListNearTriangle)
            {
                if (!ActiveTriangle.Bounds.Intersects(PipeBounds) || ActiveTriangle.IsDegenerate)
                {
                    continue;
                }

                Vector3 CrossPoint;
                if (GetSegmentCross(ActiveTriangle, Start, End, out CrossPoint))
                {
                    return true;
                }

                if (IsNearSegment(ActiveTriangle.A, ActiveTriangle.B, Start, Axis, Length) || IsNearSegment(ActiveTriangle.B, ActiveTriangle.C, Start, Axis, Length)
                    || IsNearSegment(ActiveTriangle.C, ActiveTriangle.A, Start, Axis, Length))
                {
                    return true;
                }

                if (IsNearFace(ActiveTriangle, Start, Axis, Length))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Whether the edge from EdgeStart to EdgeEnd comes within PipeRadius of the axis, at a point of the axis between its ends: the closest
        /// points of the two segments.
        /// </summary>
        private static bool IsNearSegment(Vector3 EdgeStart, Vector3 EdgeEnd, Vector3 AxisStart, Vector3 Axis, float Length)
        {
            Vector3 Edge = EdgeEnd - EdgeStart;
            Vector3 Between = AxisStart - EdgeStart;
            float EdgeLengthSquared = Vector3.Dot(Edge, Edge);
            float AxisEdge = Vector3.Dot(Axis, Edge);
            float AxisBetween = Vector3.Dot(Axis, Between);
            float EdgeBetween = Vector3.Dot(Edge, Between);
            float Denominator = EdgeLengthSquared - AxisEdge * AxisEdge;

            float Along = 0f;
            if (Denominator > 0.000001f)
            {
                Along = MathHelper.Clamp((AxisEdge * EdgeBetween - EdgeLengthSquared * AxisBetween) / Denominator, 0f, Length);
            }

            float EdgeFraction = 0f;
            if (EdgeLengthSquared > 0f)
            {
                EdgeFraction = (Along * AxisEdge + EdgeBetween) / EdgeLengthSquared;
            }

            if (EdgeFraction < 0f || EdgeFraction > 1f)
            {
                EdgeFraction = MathHelper.Clamp(EdgeFraction, 0f, 1f);
                Along = MathHelper.Clamp(Vector3.Dot(EdgeStart + Edge * EdgeFraction - AxisStart, Axis), 0f, Length);
            }

            Vector3 AxisPoint = AxisStart + Axis * Along;
            Vector3 EdgePoint = EdgeStart + Edge * EdgeFraction;
            return Vector3.DistanceSquared(AxisPoint, EdgePoint) <= PipeRadius * PipeRadius;
        }

        /// <summary>
        /// Whether an end of the axis lies within PipeRadius of the triangle's face, over its inside. With the crossing and the edges checked,
        /// the ends are the axis's only other points nearest the face.
        /// </summary>
        private static bool IsNearFace(CollisionTriangle ActiveTriangle, Vector3 AxisStart, Vector3 Axis, float Length)
        {
            return IsNearFacePoint(ActiveTriangle, AxisStart) || IsNearFacePoint(ActiveTriangle, AxisStart + Axis * Length);
        }

        private static bool IsNearFacePoint(CollisionTriangle ActiveTriangle, Vector3 AxisPoint)
        {
            float Side = Vector3.Dot(ActiveTriangle.Normal, AxisPoint - ActiveTriangle.A);
            if (Math.Abs(Side) > PipeRadius)
            {
                return false;
            }

            return IsInsideTriangle(ActiveTriangle, AxisPoint - ActiveTriangle.Normal * Side);
        }
    }
}
