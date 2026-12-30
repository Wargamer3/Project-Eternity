using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The dungeon camera of Dark Cloud (CCameraFollow): it circles a point above Toan at an angle, a distance and a height, and each tick
    /// eases its eye and the point it looks at a share of the way to where they should be. The angle is the direction from that point
    /// to the eye, (sin, cos) on the ground, so Toan's facing plus half a turn puts the camera behind him.
    /// Every tick autoCamTrial then keeps it clear of the walls, on the meshes only the camera meets (the floor's PT_CAM meshes): a wall
    /// between the eye and the point pulls the camera in to the wall and swings it a little, the distance eases back out to 80 when nothing
    /// is in the way, and the height settles a little above the point unless Toan is close, which lifts it up to 30.
    /// The game draws from the eye right after its step, which can leave it past the camera wall it was just put on: the step moves it on
    /// toward where the distance puts it, by up to a ninth of 80. The view is drawn from DrawPosition instead, the eye held 2 in front of
    /// any camera wall between it and the point; Position stays the game's eye, which autoCamTrial and the sounds read.
    /// A shake (BtActStatus.camera_shake) moves the point up or down by ShakeOffset, a new amount each tick of the shake.
    /// </summary>
    public class DungeonCamera
    {
        /// <summary>
        /// MGSetRenderInfo's near depth on the floors (movechara), nearer than which nothing is drawn.
        /// </summary>
        public const float NearPlane = 1f;

        /// <summary>
        /// The same in the towns and their houses (EditLoop, EditInLoop), where the scenes set the camera behind walls.
        /// </summary>
        public const float TownNearPlane = 5f;

        /// <summary>
        /// The same there from the character's eyes (EdCheckViewMode).
        /// </summary>
        public const float TownEyeNearPlane = 4f;

        /// <summary>
        /// MGSetRenderInfo's far depth on the floors and the maps: the moon's sky (gedit/s11) stands 12717 around the camera.
        /// </summary>
        public const float FarPlane = 65535f;

        /// <summary>
        /// L1 and R1 turn the camera 2 degrees a tick (movechara), when nothing is locked on.
        /// </summary>
        public const float ButtonTurn = 0.034906585f;

        /// <summary>
        /// The dungeons draw with MGSetRenderInfo(800): 800 pixels for a unit at unit depth, over a frame of 448 lines (the field's 224 lines
        /// drawn at half that scale), so half the frame's height spans 224 / 800.
        /// </summary>
        public const float ProjectionScale = 800f;
        private const float HalfFrameHeight = 224f;

        /// <summary>
        /// A television shows the game\'s picture at 4 by 3.
        /// </summary>
        private const float NarrowestAspectRatio = 4f / 3f;

        /// <summary>
        /// MGSetProjection of a field of view key: 240 / tan(fov / 2), the half height of a 480-line screen.
        /// </summary>
        private const float FieldOfViewHalfHeight = 240f;
        private const float MinimumRollAxis = 0.0001f;

        private const float StartDistance = 60f;

        /// <summary>
        /// movechara caps the height at 30 every tick, where the right stick raises and lowers it.
        /// </summary>
        private const float MaximumHeight = 30f;
        private const float FollowSpeed = 8f;
        private const float LockedFollowSpeed = 14f;
        private const float SnapRange = 0.01f;

        // The point the camera looks at: 6 + 7.5 above Toan, 7 of his last move ahead of him, higher by twice his climb (movechara).
        private const float FollowHeight = 6f + 7.5f;
        private const float FollowLead = 7f;
        private const float FollowClimb = 2f;

        /// <summary>
        /// Locked on, the point is on the way to the monster, at most 20 from Toan.
        /// </summary>
        private const float LockedFollowReach = 20f;

        // autoCamTrial's distances: camera_near_dist, camera_far_dist and camera_up_near_dist.
        private const float NearDistance = 10f;
        private const float FarDistance = 80f;
        private const float RiseDistance = 60f;

        private const float DistanceEase = 10f;
        private const float FloorProbeRise = 20f;
        private const float FloorProbeDepth = 100f;
        private const float FloorClearance = 25f;
        private const float HeightGap = 0.01f;
        private const float RiseStep = 0.5f;
        private const float MinimumHeight = 1.6f;
        private const float RestHeight = 5f;
        private const float LowerRate = 0.05f;
        private const float LowerStepMinimum = 0.15f;
        private const float LowerStepMaximum = 0.5f;

        // Moving sideways swings the camera with Toan: 2.5 degrees a tick at full stick, at least 0.4 of it, once the stick times his
        // speed over 2.6 passes 0.1.
        private const float StickTurn = 2.5f * MathHelper.Pi / 180f;
        private const float StickTurnMinimum = 0.4f;
        private const float StickMoveScale = 1f / 1.3f / 2f;
        private const float StickTurnThreshold = 0.1f;

        // CameraAutoMove's swing, by how far the wall is from the near distance.
        private const float ApproachRate = 20f;
        private const float RecedeRate = 30f;
        private const float AutoStepMinimum = 0.05f;
        private const float AutoStepMaximum = 2f;
        private const float AutoTurnRate = 0.2f;
        private const float AutoDistanceGap = 0.1f;
        private const float CloseFraction = 0.8f;
        private const float CloseRise = 1f;
        private const int MaximumHitCount = 32;

        /// <summary>
        /// How far in front of a camera wall the drawn eye stays, past the near plane.
        /// </summary>
        private const float DrawWallMargin = 2f;

        // The lock-on pull (gameloop's camera step).
        private const float LockedPullDistance = 30f;
        private const float LockedNearDistance = 60f;
        private const float LockedFarDistance = 80f;
        private const float LockedRangePerDistance = 70f / 30f;
        private const float LockedRangeBase = 20f;
        private const float LockedRangeMaximum = 90f;
        private const float LockedFarRange = 10f;
        private const float LockedTurnStep = MathHelper.Pi / 8f;
        private const float LockedSlowRange = MathHelper.PiOver2;

        public float Angle;
        public float NextAngle;
        public float Distance;
        public float Height;
        public float Speed;

        /// <summary>
        /// The point the camera circles.
        /// </summary>
        public Vector3 Follow;

        /// <summary>
        /// The eye and where it is going.
        /// </summary>
        public Vector3 Position;
        public Vector3 NextPosition;

        /// <summary>
        /// Where the view is drawn from: the eye, held in front of the camera walls.
        /// </summary>
        public Vector3 DrawPosition;

        /// <summary>
        /// The point the eye looks at and where it is going.
        /// </summary>
        public Vector3 Target;
        public Vector3 NextTarget;

        public Matrix View;
        public Matrix Projection;
        public float ActiveNearPlane;

        /// <summary>
        /// camera_shake_offset: how far the shake moves the point the camera looks at, up or down.
        /// </summary>
        public float ShakeOffset;

        private float ShakeAmount;
        private float ShakeDecay;
        private int ShakeTicksLeft;
        private Vector3 LastPlayerPosition;
        private Vector3 LastPlayerMovement;
        private float FarDistanceLimit;
        private readonly List<CollisionTriangle> ListNearTriangle;
        private readonly List<CollisionTriangle> ListHitTriangle;
        private readonly List<Vector3> ListHitPoint;
        private readonly List<float> ListHitDistance;
        private float AspectRatio;
        private float ShownProjectionScale;

        public DungeonCamera(float AspectRatio)
        {
            this.AspectRatio = AspectRatio;
            ListNearTriangle = new List<CollisionTriangle>();
            ListHitTriangle = new List<CollisionTriangle>();
            ListHitPoint = new List<Vector3>();
            ListHitDistance = new List<float>();
            ShownProjectionScale = 0f;
            ActiveNearPlane = NearPlane;
            SetProjectionScale(ProjectionScale);
            Reset(Vector3.Zero, 0f);
        }

        /// <summary>
        /// Puts the camera behind Toan at once, 60 away and level with the point it looks at, as a floor starts.
        /// </summary>
        public void Reset(Vector3 PlayerPosition, float PlayerFacing)
        {
            Reset(PlayerPosition, PlayerFacing, MathHelper.Pi);
        }

        /// <summary>
        /// The same, turned Yaw from Toan's facing (SetAngleSoon of his rotation plus reset_camera_yaw): pi puts it behind him.
        /// </summary>
        public void Reset(Vector3 PlayerPosition, float PlayerFacing, float Yaw)
        {
            Angle = MathHelper.WrapAngle(PlayerFacing + Yaw);
            NextAngle = Angle;
            Distance = StartDistance;
            Height = 0f;
            Speed = FollowSpeed;
            LastPlayerPosition = PlayerPosition;
            LastPlayerMovement = Vector3.Zero;
            Follow = PlayerPosition + new Vector3(0f, FollowHeight, 0f);
            SetNextPlaces();
            Position = NextPosition;
            Target = NextTarget;
            DrawPosition = Position;
            View = Matrix.CreateLookAt(DrawPosition, Target, Vector3.Up);
            ShakeOffset = 0f;
            ShakeAmount = 0f;
            ShakeDecay = 0f;
            ShakeTicksLeft = 0;
        }

        /// <summary>
        /// A hit shakes the camera (camera_shake, camera_shake_decay, camera_shake_frames): from Amount, losing Decay a tick, for Ticks ticks.
        /// </summary>
        public void StartShake(float Amount, float Decay, int Ticks)
        {
            ShakeAmount = Amount;
            ShakeDecay = Decay;
            ShakeTicksLeft = Ticks;
        }

        /// <summary>
        /// motionDrive, at the end of a tick the world is not held: while the shake lasts, the offset is drawn at random between -amount and
        /// amount and the amount loses its decay; after, the offset is 0. The camera's next tick reads it.
        /// </summary>
        public void StepShake(Random Randomizer)
        {
            if (ShakeTicksLeft > 0)
            {
                ShakeOffset = 2f * (ShakeAmount * (float)Randomizer.NextDouble()) - ShakeAmount;
                ShakeAmount -= ShakeDecay;
                --ShakeTicksLeft;
                return;
            }

            ShakeOffset = 0f;
        }

        /// <summary>
        /// A scene's camera (the treasure box's SubCamera): the view only moves to the eye and the point given. The following camera keeps its
        /// state and takes the view back at its next Update, as the game's main camera does once the scene lets go of its copy.
        /// </summary>
        public void ShowScene(Vector3 Eye, Vector3 LookAt)
        {
            View = Matrix.CreateLookAt(Eye, LookAt, Vector3.Up);
        }

        /// <summary>
        /// The same, turned Roll about the direction it looks (CCamera::SetRoll, as GetCameraMatrix turns it), and drawn with the projection
        /// scale (MGSetRenderInfo) of the event.
        /// </summary>
        public void ShowScene(Vector3 Eye, Vector3 LookAt, float Roll, float SceneProjectionScale)
        {
            View = GetSceneView(Eye, LookAt, Roll);
            SetProjectionScale(SceneProjectionScale);
        }

        /// <summary>
        /// A house's fixed camera (SetCameraPos: SetPos and SetRef, with FollowOff): the eye stands there and the angle is the one of its view, which
        /// the player's stick counts from (GetAngleH).
        /// </summary>
        public void WatchFrom(Vector3 Eye, Vector3 LookAt, float SceneProjectionScale)
        {
            Position = Eye;
            NextPosition = Eye;
            DrawPosition = Eye;
            Target = LookAt;
            NextTarget = LookAt;
            Vector3 Backward = Eye - LookAt;
            if (Backward.X != 0f || Backward.Z != 0f)
            {
                Angle = (float)Math.Atan2(Backward.X, Backward.Z);
                NextAngle = Angle;
            }

            ShowScene(Eye, LookAt, 0f, SceneProjectionScale);
        }

        /// <summary>
        /// The view and projection of a scene of the scene editor. The next SetProjectionScale takes the projection back.
        /// </summary>
        public void ShowScene(Matrix SceneView, Matrix SceneProjection)
        {
            View = SceneView;
            Projection = SceneProjection;
            ShownProjectionScale = 0f;
        }

        /// <summary>
        /// Has the next views show nothing nearer than that depth, with the projection scale they have.
        /// </summary>
        public void SetNearPlane(float NewNearPlane)
        {
            if (NewNearPlane == ActiveNearPlane)
            {
                return;
            }

            ActiveNearPlane = NewNearPlane;
            float KeptProjectionScale = ShownProjectionScale;
            if (KeptProjectionScale != 0f)
            {
                ShownProjectionScale = 0f;
                SetProjectionScale(KeptProjectionScale);
            }
        }

        /// <summary>
        /// The shape of the picture the view is drawn in, the whole screen or a player's half.
        /// </summary>
        public void SetAspectRatio(float NewAspectRatio)
        {
            if (NewAspectRatio == AspectRatio)
            {
                return;
            }

            AspectRatio = NewAspectRatio;
            float KeptProjectionScale = ShownProjectionScale;
            if (KeptProjectionScale != 0f)
            {
                ShownProjectionScale = 0f;
                SetProjectionScale(KeptProjectionScale);
            }
        }

        /// <summary>
        /// MGSetRenderInfo(Scale): Scale pixels for a unit at unit depth over the 448-line frame; 800 in the dungeons.
        /// </summary>
        public void SetProjectionScale(float Scale)
        {
            if (Scale == ShownProjectionScale)
            {
                return;
            }

            ShownProjectionScale = Scale;
            float FieldOfView = 2f * (float)Math.Atan(HalfFrameHeight / Scale);
            if (AspectRatio < NarrowestAspectRatio)
            {
                // A player's half of the screen is as wide as the game's picture and shows more above and below.
                FieldOfView = 2f * (float)Math.Atan(HalfFrameHeight * NarrowestAspectRatio / Scale / AspectRatio);
            }

            Projection = Matrix.CreatePerspectiveFieldOfView(FieldOfView, AspectRatio, ActiveNearPlane, FarPlane);
        }

        /// <summary>
        /// The look from Eye to LookAt with the world's up, then turned Roll about the view direction: a positive roll brings the right of the
        /// unturned view up.
        /// </summary>
        public static Matrix GetSceneView(Vector3 Eye, Vector3 LookAt, float Roll)
        {
            return Matrix.CreateLookAt(Eye, LookAt, Vector3.Up) * Matrix.CreateRotationZ(Roll);
        }

        /// <summary>
        /// The roll of a camera looking along Forward with Up as its up: the angle from the level up (the world's up kept square to Forward)
        /// toward the level right. A camera looking straight up or down has none.
        /// </summary>
        public static float GetRoll(Vector3 Forward, Vector3 Up)
        {
            Vector3 LevelRight = Vector3.Cross(Forward, Vector3.Up);
            if (LevelRight.LengthSquared() < MinimumRollAxis)
            {
                return 0f;
            }

            LevelRight.Normalize();
            Vector3 LevelUp = Vector3.Cross(LevelRight, Forward);
            LevelUp.Normalize();
            return (float)Math.Atan2(Vector3.Dot(Up, LevelRight), Vector3.Dot(Up, LevelUp));
        }

        /// <summary>
        /// MGSetProjection for a field of view key in radians: 240 / tan(fov / 2).
        /// </summary>
        public static float GetFieldOfViewProjectionScale(float FieldOfView)
        {
            return FieldOfViewHalfHeight / (float)Math.Tan(FieldOfView * 0.5f);
        }

        /// <summary>
        /// Turns where the camera is going by Amount (AddAngle); the camera eases round to it.
        /// </summary>
        public void Turn(float Amount)
        {
            NextAngle += Amount;
        }

        /// <summary>
        /// The lock button with nothing to lock on to: the camera swings round behind Toan.
        /// </summary>
        public void FaceBehind(float PlayerFacing)
        {
            NextAngle = PlayerFacing - MathHelper.Pi;
        }

        /// <summary>
        /// One tick of the game's camera, after Toan has moved: the point to look at (movechara), autoCamTrial, then the step.
        /// The point and the turn with the stick come from where Toan stood before this tick's move, and the move before it, as in the game.
        /// StickX is the stick's left and right, -1 to 1.
        /// </summary>
        public void Update(Vector3 PlayerPosition, float PlayerFacing, float StickX, bool IsLockedOn, Vector3 LockTargetPosition, DungeonCollision CameraCollision)
        {
            Vector3 StoodPosition = LastPlayerPosition;
            Vector3 StoodMovement = LastPlayerMovement;
            LastPlayerMovement = PlayerPosition - LastPlayerPosition;
            LastPlayerPosition = PlayerPosition;

            if (Height >= MaximumHeight)
            {
                Height = MaximumHeight;
            }

            if (IsLockedOn)
            {
                Speed = LockedFollowSpeed;
                Vector3 ToTarget = LockTargetPosition - StoodPosition;
                float Reach = Math.Min(ToTarget.Length(), LockedFollowReach);
                if (ToTarget.LengthSquared() > 0f)
                {
                    ToTarget.Normalize();
                }

                Follow = new Vector3(StoodPosition.X + ToTarget.X * Reach, StoodPosition.Y + FollowHeight + ShakeOffset, StoodPosition.Z + ToTarget.Z * Reach);
            }
            else
            {
                Speed = FollowSpeed;
                Follow = new Vector3(StoodPosition.X + FollowLead * StoodMovement.X, StoodPosition.Y + FollowHeight + FollowClimb * StoodMovement.Y + ShakeOffset,
                    StoodPosition.Z + FollowLead * StoodMovement.Z);
            }

            KeepClear(CameraCollision, StoodPosition, StoodMovement, StickX);

            if (IsLockedOn)
            {
                PullBehind(PlayerFacing, Vector3.Distance(StoodPosition, LockTargetPosition));
            }

            Step();
            DrawPosition = GetDrawnEye(CameraCollision);
            View = Matrix.CreateLookAt(DrawPosition, Target, Vector3.Up);
        }

        /// <summary>
        /// A tick over the angler: the same camera held Height high, looking at FollowPoint when HasFollowPoint, such as between the angler and
        /// his float.
        /// </summary>
        public void UpdateFishing(Vector3 PlayerPosition, float StickX, float FishingHeight, bool HasFollowPoint, Vector3 FollowPoint, DungeonCollision CameraCollision)
        {
            Vector3 StoodPosition = LastPlayerPosition;
            Vector3 StoodMovement = LastPlayerMovement;
            LastPlayerMovement = PlayerPosition - LastPlayerPosition;
            LastPlayerPosition = PlayerPosition;
            Speed = FollowSpeed;
            Height = FishingHeight;
            Follow = FollowPoint;
            if (!HasFollowPoint)
            {
                Follow = new Vector3(StoodPosition.X + FollowLead * StoodMovement.X, StoodPosition.Y + FollowHeight + FollowClimb * StoodMovement.Y,
                    StoodPosition.Z + FollowLead * StoodMovement.Z);
            }

            KeepClear(CameraCollision, StoodPosition, StoodMovement, StickX);
            Step();
            DrawPosition = GetDrawnEye(CameraCollision);
            View = Matrix.CreateLookAt(DrawPosition, Target, Vector3.Up);
        }

        /// <summary>
        /// The camera at once in front of the player at that distance and height (SetAngleSoon, SetDistance, SetHeight and the step skipped).
        /// </summary>
        public void ShowFront(Vector3 PlayerPosition, float PlayerFacing, float FrontDistance, float FrontHeight)
        {
            LastPlayerMovement = Vector3.Zero;
            LastPlayerPosition = PlayerPosition;
            Angle = PlayerFacing;
            NextAngle = PlayerFacing;
            Distance = FrontDistance;
            Height = FrontHeight;
            Follow = PlayerPosition + new Vector3(0f, FollowHeight, 0f);
            SetNextPlaces();
            Position = NextPosition;
            Target = NextTarget;
            DrawPosition = Position;
            View = Matrix.CreateLookAt(DrawPosition, Target, Vector3.Up);
        }

        /// <summary>
        /// autoCamTrial without its lock-on pull. It reads the eye and the point it looks at as they are before this tick's step.
        /// </summary>
        private void KeepClear(DungeonCollision CameraCollision, Vector3 PlayerPosition, Vector3 PlayerMovement, float StickX)
        {
            Vector3 Eye = Position;
            Vector3 Look = Target;
            CameraCollision.GetTrianglesInBox(new BoundingBox(Vector3.Min(Eye, Look), Vector3.Max(Eye, Look)), ListNearTriangle);

            Vector3 Forward = Look - Eye;
            FarDistanceLimit = FarDistance;
            ListHitTriangle.Clear();
            ListHitPoint.Clear();
            ListHitDistance.Clear();

            if (Forward.LengthSquared() > 0f)
            {
                Vector3 Reach = Look - Vector3.Normalize(Forward) * FarDistance;
                GetHits(Look, Reach);
            }

            if (ListHitPoint.Count > 0)
            {
                FarDistanceLimit = ListHitDistance[0];
                KeepInFrontOfWalls(Eye, Forward);
            }

            // The eye keeps its head above whatever floor is under it.
            float FloorHeight;
            if (GetFloorBelow(Eye + new Vector3(0f, FloorProbeRise, 0f), out FloorHeight) && Eye.Y - FloorHeight < FloorClearance)
            {
                Height = FloorHeight + FloorClearance - Look.Y - HeightGap;
            }

            if (Vector3.Distance(PlayerPosition, Position) < RiseDistance)
            {
                Height += RiseStep;
                if (Height <= MinimumHeight)
                {
                    Height = MinimumHeight;
                }
            }
            else
            {
                if (Height <= MinimumHeight)
                {
                    Height = MinimumHeight;
                }

                if (Height > RestHeight)
                {
                    float LowerStep = MathHelper.Clamp((Height - RestHeight) * LowerRate, LowerStepMinimum, LowerStepMaximum);
                    Height -= LowerStep;
                }
            }

            if (Distance > FarDistance)
            {
                Distance -= (Distance - FarDistance) / DistanceEase;
            }

            if (Distance < NearDistance)
            {
                Distance -= (Distance - NearDistance) / DistanceEase;
            }

            if (Distance < FarDistanceLimit)
            {
                Distance -= (Distance - FarDistanceLimit) / DistanceEase;
            }

            if (Distance < FarDistance)
            {
                TurnWithStick(StickX, PlayerMovement);
            }
        }

        /// <summary>
        /// The walls the line from the point to 80 behind it meets, nearest first. The last of them still in front of the eye decides:
        /// facing away from the eye, the camera comes in to the next wall if that one is nearer the eye, else to that one; facing the
        /// eye, a first wall between the near and far distances takes the eye there at once. With every wall behind the eye, the camera
        /// comes in to the first only if it faces the eye.
        /// </summary>
        private void KeepInFrontOfWalls(Vector3 Eye, Vector3 Forward)
        {
            int Last = -1;
            for (int H = 0; H < ListHitPoint.Count; ++H)
            {
                if (Vector3.Dot(Forward, ListHitPoint[H] - Eye) < 0f)
                {
                    break;
                }

                Last = H;
            }

            if (Last >= 0)
            {
                if (Vector3.Dot(Forward, ListHitTriangle[Last].Normal) > 0f)
                {
                    if (Last + 1 < ListHitPoint.Count)
                    {
                        float NextAway = Vector3.Distance(Eye, ListHitPoint[Last + 1]);
                        if (NextAway - Vector3.Distance(Eye, ListHitPoint[Last]) < 0f)
                        {
                            MoveToWall(ListHitPoint[Last + 1]);
                        }
                        else
                        {
                            MoveToWall(ListHitPoint[Last]);
                        }
                    }
                    else if (FarDistanceLimit >= NearDistance && FarDistanceLimit < FarDistance)
                    {
                        Position = ListHitPoint[0];
                        NextPosition = ListHitPoint[0];
                    }
                    else
                    {
                        MoveToWall(ListHitPoint[Last]);
                    }
                }
            }
            else if (Vector3.Dot(Forward, ListHitTriangle[0].Normal) < 0f)
            {
                MoveToWall(ListHitPoint[0]);
            }
        }

        /// <summary>
        /// CameraAutoMove: the camera's distance becomes the wall's from the point on the ground, and it turns to the wall, then a little
        /// further, by more the farther the wall is from the near distance. A wall closer than 8 also lifts it.
        /// </summary>
        private void MoveToWall(Vector3 WallPoint)
        {
            Vector2 Offset = new Vector2(WallPoint.X - Target.X, WallPoint.Z - Target.Z);
            Distance = AutoDistanceGap + Offset.Length();

            float AutoStep = 0f;
            float Over = Distance - NearDistance;
            if (Over < 0f)
            {
                AutoStep = -Over / ApproachRate;
            }

            if (Over > 0f)
            {
                AutoStep = Over / RecedeRate;
            }

            AutoStep = MathHelper.Clamp(AutoStep, AutoStepMinimum, AutoStepMaximum);
            if (Over < 0f)
            {
                AutoStep *= 2f;
            }

            NextAngle = (float)Math.Atan2(Offset.X, Offset.Y);
            NextAngle += AutoTurnRate * AutoStep;

            if (Distance < CloseFraction * NearDistance)
            {
                Height += CloseRise;
            }
        }

        /// <summary>
        /// Moving sideways swings the camera round with Toan.
        /// </summary>
        private void TurnWithStick(float StickX, Vector3 PlayerMovement)
        {
            float StickTurnShare = StickX;
            float Push = StickX * PlayerMovement.Length() * StickMoveScale;

            if (Push > StickTurnThreshold)
            {
                StickTurnShare = MathHelper.Clamp(StickTurnShare, StickTurnMinimum, 1f);
                NextAngle -= StickTurn * StickTurnShare;
            }

            if (Push < -StickTurnThreshold)
            {
                StickTurnShare = MathHelper.Clamp(StickTurnShare, -1f, -StickTurnMinimum);
                NextAngle -= StickTurn * StickTurnShare;
            }
        }

        /// <summary>
        /// A locked-on monster farther than 30 pulls the camera round behind Toan from where it faces now. Turned back by more than a quarter
        /// turn, the camera eases at its normal speed instead of the locked one.
        /// </summary>
        private void PullBehind(float PlayerFacing, float MonsterDistance)
        {
            float PulledAngle = GetPulledYaw(Angle, PlayerFacing, MonsterDistance);
            if (PulledAngle == Angle)
            {
                return;
            }

            NextAngle = PulledAngle;
            float Wanted = MathHelper.WrapAngle(PlayerFacing + MathHelper.Pi);
            if (Math.Abs(MathHelper.WrapAngle(Wanted - PulledAngle)) > LockedSlowRange)
            {
                Speed = FollowSpeed;
            }
        }

        /// <summary>
        /// Where the lock-on pull turns the camera from Yaw. The camera may stray from straight behind Toan by 20 degrees plus 70 for every
        /// 30 units the monster is nearer than 60, at most 90, and only 10 beyond 80; past that it turns back by an eighth of a turn.
        /// </summary>
        public static float GetPulledYaw(float Yaw, float PlayerFacing, float MonsterDistance)
        {
            if (MonsterDistance <= LockedPullDistance)
            {
                return Yaw;
            }

            float Range = LockedRangePerDistance * (LockedNearDistance - MonsterDistance) + LockedRangeBase;
            if (!(Range < LockedRangeMaximum))
            {
                Range = LockedRangeMaximum;
            }

            Range = Math.Max(Range, 0f);
            if (!(MonsterDistance <= LockedFarDistance))
            {
                Range = LockedFarRange;
            }

            float Wanted = MathHelper.WrapAngle(PlayerFacing + MathHelper.Pi);
            float Difference = MathHelper.WrapAngle(Wanted - Yaw);
            if (Math.Abs(Difference) <= MathHelper.ToRadians(Range))
            {
                return Yaw;
            }

            if (Math.Abs(Difference) < LockedTurnStep)
            {
                return Wanted;
            }

            return MathHelper.WrapAngle(Yaw + Math.Sign(Difference) * LockedTurnStep);
        }

        /// <summary>
        /// CCameraFollow::Step then CCamera::Step: the angle eases a share of the way round (a fourth at speed 8), then the eye and the point
        /// move a share of the way to where the angle, distance and height put them (an eighth), each axis snapping on once close.
        /// </summary>
        private void Step()
        {
            if (NextAngle > MathHelper.TwoPi)
            {
                NextAngle -= MathHelper.TwoPi;
            }

            if (NextAngle < 0f)
            {
                NextAngle += MathHelper.TwoPi;
            }

            Angle = GetEasedAngle(Angle, NextAngle, Math.Max(Speed / 2f, 1f));
            if (Speed < 1.1f)
            {
                Angle = NextAngle;
            }

            SetNextPlaces();

            float MoveSpeed = Speed;
            if (MoveSpeed <= 0f)
            {
                MoveSpeed = 1f;
            }

            Position = GetSteppedPlace(Position, NextPosition, MoveSpeed);
            Target = GetSteppedPlace(Target, NextTarget, MoveSpeed);
        }

        private void SetNextPlaces()
        {
            NextPosition = Follow + new Vector3(Distance * (float)Math.Sin(Angle), Height, Distance * (float)Math.Cos(Angle));
            NextTarget = Follow;
        }

        /// <summary>
        /// AngleInterpolate's fraction mode: a share of the shorter way round, kept within half a turn.
        /// </summary>
        private static float GetEasedAngle(float From, float To, float Divisor)
        {
            float Delta = To - From;
            if (Delta > MathHelper.Pi)
            {
                Delta -= MathHelper.TwoPi;
            }

            if (Delta <= -MathHelper.Pi)
            {
                Delta += MathHelper.TwoPi;
            }

            float Result = From + Delta / Divisor;
            if (Result > MathHelper.Pi)
            {
                Result -= MathHelper.TwoPi;
            }

            if (Result <= -MathHelper.Pi)
            {
                Result += MathHelper.TwoPi;
            }

            return Result;
        }

        private static Vector3 GetSteppedPlace(Vector3 Place, Vector3 NextPlace, float MoveSpeed)
        {
            if (MoveSpeed == 1f)
            {
                return NextPlace;
            }

            return new Vector3(GetSteppedAxis(Place.X, NextPlace.X, MoveSpeed), GetSteppedAxis(Place.Y, NextPlace.Y, MoveSpeed),
                GetSteppedAxis(Place.Z, NextPlace.Z, MoveSpeed));
        }

        private static float GetSteppedAxis(float Value, float NextValue, float MoveSpeed)
        {
            Value += (NextValue - Value) / MoveSpeed;
            if (Math.Abs(Value - NextValue) < SnapRange)
            {
                return NextValue;
            }

            return Value;
        }

        /// <summary>
        /// The eye, or when a camera wall facing the point stands between them, a point 2 in front of the nearest such wall, toward the point.
        /// </summary>
        private Vector3 GetDrawnEye(DungeonCollision CameraCollision)
        {
            Vector3 ToEye = Position - Target;
            float EyeDistance = ToEye.Length();
            if (EyeDistance <= NearPlane)
            {
                return Position;
            }

            CameraCollision.GetTrianglesInBox(new BoundingBox(Vector3.Min(Target, Position), Vector3.Max(Target, Position)), ListNearTriangle);
            float WallDistance = EyeDistance;

            foreach (CollisionTriangle ActiveTriangle in ListNearTriangle)
            {
                Vector3 HitPoint;
                if (Vector3.Dot(ActiveTriangle.Normal, ToEye) < 0f && GetSegmentHit(Target, Position, ActiveTriangle, out HitPoint))
                {
                    WallDistance = Math.Min(WallDistance, Vector3.Distance(Target, HitPoint));
                }
            }

            if (WallDistance >= EyeDistance)
            {
                return Position;
            }

            return Target + ToEye / EyeDistance * Math.Max(WallDistance - DrawWallMargin, NearPlane);
        }

        /// <summary>
        /// CheckHits from Start to End over the triangles near the camera, both faces, nearest to Start first, 32 at most.
        /// </summary>
        private void GetHits(Vector3 Start, Vector3 End)
        {
            BoundingBox Line = new BoundingBox(Vector3.Min(Start, End), Vector3.Max(Start, End));

            foreach (CollisionTriangle ActiveTriangle in ListNearTriangle)
            {
                if (!ActiveTriangle.Bounds.Intersects(Line))
                {
                    continue;
                }

                Vector3 HitPoint;
                if (!GetSegmentHit(Start, End, ActiveTriangle, out HitPoint))
                {
                    continue;
                }

                if (ListHitPoint.Count >= MaximumHitCount)
                {
                    break;
                }

                float HitDistance = Vector3.Distance(Start, HitPoint);
                int Index = ListHitDistance.Count;
                while (Index > 0 && ListHitDistance[Index - 1] > HitDistance)
                {
                    --Index;
                }

                ListHitTriangle.Insert(Index, ActiveTriangle);
                ListHitPoint.Insert(Index, HitPoint);
                ListHitDistance.Insert(Index, HitDistance);
            }
        }

        /// <summary>
        /// CheckHitVertical: the highest of the triangles near the camera that the line from Start down 100 meets below Start.
        /// </summary>
        private bool GetFloorBelow(Vector3 Start, out float FloorHeight)
        {
            FloorHeight = 0f;
            bool IsFound = false;
            Vector3 End = Start - new Vector3(0f, FloorProbeDepth, 0f);

            foreach (CollisionTriangle ActiveTriangle in ListNearTriangle)
            {
                Vector3 HitPoint;
                if (GetSegmentHit(Start, End, ActiveTriangle, out HitPoint) && HitPoint.Y < Start.Y && (!IsFound || FloorHeight <= HitPoint.Y))
                {
                    FloorHeight = HitPoint.Y;
                    IsFound = true;
                }
            }

            return IsFound;
        }

        /// <summary>
        /// Where the segment crosses the triangle's plane, when that point is inside the triangle (IntersectionPoint_line_poly3).
        /// </summary>
        private static bool GetSegmentHit(Vector3 Start, Vector3 End, CollisionTriangle ActiveTriangle, out Vector3 HitPoint)
        {
            HitPoint = Start;
            float StartSide = Vector3.Dot(ActiveTriangle.Normal, Start - ActiveTriangle.A);
            float EndSide = Vector3.Dot(ActiveTriangle.Normal, End - ActiveTriangle.A);

            if ((StartSide > 0f && EndSide > 0f) || (StartSide < 0f && EndSide < 0f) || StartSide == EndSide)
            {
                return false;
            }

            HitPoint = Start + (End - Start) * (StartSide / (StartSide - EndSide));
            return IsInside(HitPoint, ActiveTriangle.A, ActiveTriangle.B, ActiveTriangle.Normal) && IsInside(HitPoint, ActiveTriangle.B, ActiveTriangle.C, ActiveTriangle.Normal)
                && IsInside(HitPoint, ActiveTriangle.C, ActiveTriangle.A, ActiveTriangle.Normal);
        }

        private static bool IsInside(Vector3 Point, Vector3 EdgeStart, Vector3 EdgeEnd, Vector3 Normal)
        {
            return Vector3.Dot(Vector3.Cross(EdgeEnd - EdgeStart, Point - EdgeStart), Normal) >= 0f;
        }

        /// <summary>
        /// Direction the stick's up points to on the ground: where the eye looks (GetAngleH).
        /// </summary>
        public Vector3 GetGroundForward()
        {
            Vector3 Forward = new Vector3(Target.X - Position.X, 0f, Target.Z - Position.Z);
            if (Forward.LengthSquared() < 0.000001f)
            {
                return new Vector3(-(float)Math.Sin(Angle), 0f, -(float)Math.Cos(Angle));
            }

            Forward.Normalize();
            return Forward;
        }

        public Vector3 GetGroundRight()
        {
            Vector3 Forward = GetGroundForward();
            return new Vector3(-Forward.Z, 0f, Forward.X);
        }
    }
}
