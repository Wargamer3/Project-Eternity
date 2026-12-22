using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The town's building mode (ED_MODE_GEORAMA, MoveEditCursor): a cursor the pad moves a cell at a time over a grid, relative to the edit
    /// camera, or freely with the stick; R2 and L2 turn the chosen part a quarter; Cross places it (sound 13) or, with no part chosen, picks up
    /// the part under the cursor to place again; Square takes it away (sound 14). The edit camera follows the cursor from 1000 away and 1000
    /// up (camera_dist_mode never leaves 0), turned by the right stick or L1 and R1.
    /// </summary>
    public class GeoramaEditor
    {
        /// <summary>
        /// EditMenuMode: placing a part from the stock, placing one picked up, or picking up and taking away.
        /// </summary>
        /// <summary>
        /// EDIT_MENU_MODE: with None (closed) the cursor only looks around, until the edit menu gives a part or Move/Remove.
        /// </summary>
        public enum EditModes { None, Place, Replace, Move }

        public const int NoPlot = -1;
        public const int NoSound = 0;
        public const int PlaceSound = 13;
        public const int DeleteSound = 14;
        public const float CameraDistance = 1000f;
        public const float CameraHeight = 1000f;

        /// <summary>
        /// Off a grid the stick moves the cursor ten units a tick at full tilt (cursor_scale 1).
        /// </summary>
        public const float StickStep = 10f;

        /// <summary>
        /// MoveCamera: L1 and R1 turn the camera a degree a tick.
        /// </summary>
        public const float ButtonTurn = MathHelper.Pi / 180f;

        /// <summary>
        /// The edit camera's speed (EditCamera.SetSpeed): 10 for 30 ticks after the mode changes, then 8.
        /// </summary>
        private const float OpeningSpeed = 10f;
        private const float CameraSpeed = 8f;
        private const int OpeningTicks = 30;

        /// <summary>
        /// DrawPartsNameCount: the name of the part under the cursor waits 30 ticks after the mode opens, unless the cursor moves.
        /// </summary>
        private const int NameWaitTicks = 30;

        /// <summary>
        /// ParamDraw: the drawn cursor covers a quarter of what is left to the cursor's place each tick.
        /// </summary>
        private const float DrawnCursorEase = 4f;

        /// <summary>
        /// The cursor turns 0.1 radian a tick toward the chosen turn (AngleInterpolate(..., 0.1, INTERPOLATE_STEP)); L2 and R2 are read only
        /// once it has arrived.
        /// </summary>
        private const float TurnStepAngle = 0.1f;

        /// <summary>
        /// CheckEditToWalk: the four rays it casts down from 500 above the cursor, the ground they must meet at the grid's height (0.1).
        /// </summary>
        private const float WalkRayHeight = 500f;
        private const float WalkRayDepth = 1000f;
        private const float WalkHeightTolerance = 0.1f;
        private const float WalkLift = 1f;
        private static readonly Vector2[] ArrayWalkRayOffset = new Vector2[] { new Vector2(0f, 0f), new Vector2(0.1f, 0.5976f),
            new Vector2(-0.581f, -0.2976f), new Vector2(0.351f, -2.6776f) };

        public bool IsOpen;
        public Vector3 CursorPosition;

        /// <summary>
        /// Where the cursor's picture stands: over the grid's height, easing after the cursor (NowCursorPos).
        /// </summary>
        public Vector3 DrawnCursorPosition;
        public int SelectedPlot;
        public int SelectedTurn;
        public float CursorTurn;
        public EditModes Mode;
        public float CameraAngle;
        public Vector3 CameraEye;
        public Vector3 CameraLookAt;
        public int Sound;
        public bool IsNameShown;
        private int MoveTicks;
        private int NameTicks;

        public GeoramaEditor()
        {
            IsOpen = false;
            CursorPosition = Vector3.Zero;
            DrawnCursorPosition = Vector3.Zero;
            SelectedPlot = NoPlot;
            SelectedTurn = 0;
            CursorTurn = 0f;
            Mode = EditModes.None;
            CameraAngle = 0f;
            CameraEye = Vector3.Zero;
            CameraLookAt = Vector3.Zero;
            Sound = NoSound;
            IsNameShown = false;
            MoveTicks = 0;
            NameTicks = 0;
        }

        /// <summary>
        /// Select while walking: the cursor starts under the player, no part chosen, the edit camera where the walking camera stands.
        /// </summary>
        public void Open(Vector3 PlayerPosition, float WalkCameraAngle, Vector3 WalkEye, Vector3 WalkLookAt)
        {
            IsOpen = true;
            CursorPosition = PlayerPosition;
            DrawnCursorPosition = PlayerPosition;
            SelectedPlot = NoPlot;
            SelectedTurn = 0;
            CursorTurn = 0f;
            Mode = EditModes.None;
            CameraAngle = WalkCameraAngle;
            CameraEye = WalkEye;
            CameraLookAt = WalkLookAt;
            Sound = NoSound;
            IsNameShown = false;
            MoveTicks = OpeningTicks;
            NameTicks = NameWaitTicks;
        }

        /// <summary>
        /// The stand-in for the edit menu's Atla page: the next plot found with a copy left to place, after the chosen one; past the last,
        /// none (picking up). Each choice starts unturned.
        /// </summary>
        public void SelectNextPlot(GeoramaGround Ground)
        {
            for (int P = SelectedPlot + 1; P < GeoramaMapInfo.PlotCount; ++P)
            {
                GeoramaPartState State = Ground.ArrayPartState[P];
                if (Ground.HasPlot(P) && State.IsObtained && State.Placed < State.Stock)
                {
                    SelectedPlot = P;
                    SelectedTurn = 0;
                    CursorTurn = 0f;
                    Mode = EditModes.Place;
                    return;
                }
            }

            SelectedPlot = NoPlot;
            SelectedTurn = 0;
            CursorTurn = 0f;
            Mode = EditModes.Move;
        }

        /// <summary>
        /// One tick of MoveEditCursor. StepForward and StepRight are the pad's presses (1 up or right, -1 down or left); Stick the left stick
        /// (X right, Y up); TurnStep R2 (-1) or L2 (1); CameraTurn the right stick or L1 and R1, in radians.
        /// </summary>
        public void Update(GeoramaGround Ground, int StepForward, int StepRight, Vector2 Stick, int TurnStep, bool IsConfirmPressed, bool IsDeletePressed,
            float CameraTurn)
        {
            Sound = NoSound;
            CameraAngle += CameraTurn;
            MoveCursor(Ground, StepForward, StepRight, Stick);
            DrawnCursorPosition += (GetCursorPoint(Ground) - DrawnCursorPosition) / DrawnCursorEase;
            IsNameShown = NameTicks == 0;
            if (NameTicks > 0)
            {
                --NameTicks;
            }

            UpdateCamera(Ground.Town);
            if (CursorTurn == GeoramaPlacedPart.GetTurnAngle(SelectedTurn) && TurnStep != 0)
            {
                SelectedTurn = GeoramaGround.WrapTurn(SelectedTurn + TurnStep);
            }

            CursorTurn = StepAngle(CursorTurn, GeoramaPlacedPart.GetTurnAngle(SelectedTurn), TurnStepAngle);
            if ((Mode == EditModes.Place || Mode == EditModes.Replace) && IsConfirmPressed)
            {
                Place(Ground);
                return;
            }

            if (Mode != EditModes.Move)
            {
                return;
            }

            if (IsDeletePressed)
            {
                int DeletedPlot;
                int DeletedTurn;
                if (Ground.DeleteMapParts(CursorPosition, out DeletedPlot, out DeletedTurn) >= 0)
                {
                    Sound = DeleteSound;
                }
            }
            else if (IsConfirmPressed)
            {
                PickUp(Ground);
            }
        }

        /// <summary>
        /// The cursor's point, no lower than its grid.
        /// </summary>
        private Vector3 GetCursorPoint(GeoramaGround Ground)
        {
            return new Vector3(CursorPosition.X, MathHelper.Max(CursorPosition.Y, Ground.GetAltitude(CursorPosition)), CursorPosition.Z);
        }

        /// <summary>
        /// CEditGround::SetFocusParts: the part Cross would pick up and Square take away, shown in blue; null in the other modes, or where no part
        /// may be taken.
        /// </summary>
        public GeoramaPlacedPart GetFocusPart(GeoramaGround Ground)
        {
            if (Mode != EditModes.Move || !Ground.CanDelete(CursorPosition))
            {
                return null;
            }

            return Ground.GetPartAt(CursorPosition);
        }

        /// <summary>
        /// Cross while placing: the part goes down where the cursor is. A part picked up, or the last copy of one, leaves the cursor empty.
        /// </summary>
        private void Place(GeoramaGround Ground)
        {
            int Index = Ground.SetMapParts(SelectedPlot, CursorPosition, SelectedTurn);
            if (Index < 0)
            {
                return;
            }

            Sound = Ground.Town.PlaceSound;
            GeoramaPartState State = Ground.ArrayPartState[SelectedPlot];
            if (Mode == EditModes.Replace || (State.Stock > 0 && State.Placed == State.Stock))
            {
                Mode = EditModes.Move;
                SelectedPlot = NoPlot;
                SelectedTurn = 0;
                CursorTurn = 0f;
            }
        }

        /// <summary>
        /// Cross with no part chosen: the part under the cursor is lifted, the cursor goes to its place and it is placed again as it was turned.
        /// </summary>
        private void PickUp(GeoramaGround Ground)
        {
            GeoramaPlacedPart FocusPart = Ground.GetPartAt(CursorPosition);
            Vector3 PickPosition = CursorPosition;
            int TakenPlot;
            int TakenTurn;
            if (Ground.DeleteMapParts(PickPosition, out TakenPlot, out TakenTurn) < 0)
            {
                return;
            }

            if (FocusPart != null && FocusPart.Width * FocusPart.Height > 0)
            {
                CursorPosition = new Vector3(FocusPart.Position.X, CursorPosition.Y, FocusPart.Position.Z);
                DrawnCursorPosition = GetCursorPoint(Ground);
            }

            Mode = EditModes.Replace;
            SelectedPlot = TakenPlot;
            SelectedTurn = TakenTurn;
            CursorTurn = GeoramaPlacedPart.GetTurnAngle(TakenTurn);
        }

        /// <summary>
        /// A pad press steps a cell along the camera's axes and stays on the grids, then the cursor sits in its cell's centre; the stick moves
        /// it freely. EDITAREA_RECT keeps it in (LimitEditCursorPos), at the grid's height.
        /// </summary>
        private void MoveCursor(GeoramaGround Ground, int StepForward, int StepRight, Vector2 Stick)
        {
            float Right = Stick.X;
            float Forward = -Stick.Y;
            GeoramaArea Area = null;
            int AreaIndex = Ground.GetAreaIndex(CursorPosition);
            if ((StepForward != 0 || StepRight != 0) && AreaIndex >= 0)
            {
                Area = Ground.ListArea[AreaIndex];
                Forward = -StepForward * Area.UnitSize;
                Right = StepRight * Area.UnitSize;
            }

            float StepX = Right * (float)Math.Cos(CameraAngle) + Forward * (float)Math.Sin(CameraAngle);
            float StepZ = Forward * (float)Math.Cos(CameraAngle) - Right * (float)Math.Sin(CameraAngle);
            if (Area != null)
            {
                if (Ground.GetAreaIndex(new Vector3(CursorPosition.X + StepX, CursorPosition.Y, CursorPosition.Z + StepZ)) < 0)
                {
                    StepX = 0f;
                    StepZ = 0f;
                }
            }
            else
            {
                StepX *= StickStep * Ground.Town.EditStickScale;
                StepZ *= StickStep * Ground.Town.EditStickScale;
            }

            if (StepX != 0f || StepZ != 0f)
            {
                NameTicks = 0;
            }

            CursorPosition = LimitCursor(Ground.MapInfo, CursorPosition, new Vector3(StepX, 0f, StepZ));
            if (Area != null)
            {
                Vector3 Corner = Area.GetCellCorner(CursorPosition);
                float Half = Area.UnitSize / 2f;
                CursorPosition = new Vector3(Corner.X + Half, CursorPosition.Y, Corner.Z + Half);
            }
        }

        /// <summary>
        /// LimitEditCursorPos over the town's EDITAREA_RECT boxes: a point inside one stays, at the highest lower height of the boxes it is
        /// in (GetMaxHeightCursor); otherwise it is pulled into the box that held it before which needs the least move on the ground, or else
        /// into the box whose nearest X side and nearest Z side are closest together. Overlapping boxes let the cursor go from grid to grid.
        /// </summary>
        public static Vector3 LimitCursor(GeoramaMapInfo MapInfo, Vector3 Position, Vector3 Movement)
        {
            Vector3 Moved = Position + Movement;
            List<BoundingBox> ListRect = MapInfo.ListCursorRect;
            if (ListRect.Count == 0)
            {
                Moved.Y = 0f;
                return Moved;
            }

            foreach (BoundingBox ActiveRect in ListRect)
            {
                if (IsOverRect(ActiveRect, Moved))
                {
                    Moved.Y = GetMaxHeightCursor(ListRect, Moved);
                    return Moved;
                }
            }

            int Nearest = -1;
            float NearestDistance = 0f;
            for (int R = 0; R < ListRect.Count; ++R)
            {
                if (!IsOverRect(ListRect[R], Position))
                {
                    continue;
                }

                Vector3 Displacement = Vector3.Max(Vector3.Min(Moved, ListRect[R].Max), ListRect[R].Min) - Moved;
                Displacement.Y = 0f;
                float Distance = Displacement.Length();
                if (Nearest < 0 || Distance < NearestDistance)
                {
                    Nearest = R;
                    NearestDistance = Distance;
                }
            }

            if (Nearest < 0)
            {
                Nearest = 0;
                NearestDistance = GetSideDistance(ListRect[0], Moved);
                for (int R = 1; R < ListRect.Count; ++R)
                {
                    float Distance = GetSideDistance(ListRect[R], Moved);
                    if (Distance < NearestDistance)
                    {
                        Nearest = R;
                        NearestDistance = Distance;
                    }
                }
            }

            Moved = Vector3.Max(Vector3.Min(Moved, ListRect[Nearest].Max), ListRect[Nearest].Min);
            Moved.Y = GetMaxHeightCursor(ListRect, Moved);
            return Moved;
        }

        private static bool IsOverRect(BoundingBox Rect, Vector3 Point)
        {
            return Point.X <= Rect.Max.X && Point.Z <= Rect.Max.Z && Point.X >= Rect.Min.X && Point.Z >= Rect.Min.Z;
        }

        /// <summary>
        /// GetMaxHeightCursor: the highest lower height of the boxes over the point, 0 at least.
        /// </summary>
        private static float GetMaxHeightCursor(List<BoundingBox> ListRect, Vector3 Point)
        {
            float Height = 0f;
            foreach (BoundingBox ActiveRect in ListRect)
            {
                if (IsOverRect(ActiveRect, Point) && Height < ActiveRect.Min.Y)
                {
                    Height = ActiveRect.Min.Y;
                }
            }

            return Height;
        }

        /// <summary>
        /// The distance to the box's nearest X side plus that to its nearest Z side.
        /// </summary>
        private static float GetSideDistance(BoundingBox Rect, Vector3 Point)
        {
            float XDistance = Math.Min(Math.Abs(Point.X - Rect.Max.X), Math.Abs(Point.X - Rect.Min.X));
            float ZDistance = Math.Min(Math.Abs(Point.Z - Rect.Max.Z), Math.Abs(Point.Z - Rect.Min.Z));
            return XDistance + ZDistance;
        }

        /// <summary>
        /// CCameraFollow toward the cursor: the eye at the distance along the angle and the height above, both easing in by the speed.
        /// </summary>
        private void UpdateCamera(GeoramaTown Town)
        {
            float Speed = CameraSpeed;
            if (MoveTicks > 0)
            {
                Speed = OpeningSpeed;
                --MoveTicks;
            }

            float Distance = CameraDistance * Town.EditCameraDistanceScale;
            Vector3 EyeTarget = CursorPosition + new Vector3(Distance * (float)Math.Sin(CameraAngle), CameraHeight * Town.EditCameraHeightScale,
                Distance * (float)Math.Cos(CameraAngle));
            CameraEye += (EyeTarget - CameraEye) / Speed;
            CameraLookAt += (CursorPosition - CameraLookAt) / Speed;
        }

        /// <summary>
        /// Select while building (CheckEditToWalk): four rays from above the cursor must meet ground at the grid's height on a grid, or a road;
        /// the player then stands there. False keeps building.
        /// </summary>
        public bool CanWalkHere(GeoramaGround Ground, DungeonCollision Collision, out Vector3 PlayerPosition)
        {
            PlayerPosition = CursorPosition;
            bool IsWalkable = true;
            foreach (Vector2 RayOffset in ArrayWalkRayOffset)
            {
                Vector3 From = new Vector3(CursorPosition.X + RayOffset.X, CursorPosition.Y + WalkRayHeight, CursorPosition.Z + RayOffset.Y);
                Vector3 HitPoint;
                CollisionTriangle HitTriangle;
                if (!Collision.GetSegmentHit(From, From - new Vector3(0f, WalkRayDepth, 0f), DungeonCollision.TownMode, out HitPoint, out HitTriangle))
                {
                    IsWalkable = false;
                    continue;
                }

                float Drop = Math.Abs(HitPoint.Y - Ground.GetAltitude(From));
                if (Drop < WalkHeightTolerance && Ground.GetAreaIndex(From) >= 0)
                {
                    PlayerPosition.Y = HitPoint.Y + WalkLift;
                }
                else
                {
                    IsWalkable = false;
                }

                GeoramaPlacedPart Part = Ground.GetPartAt(PlayerPosition);
                if (Part != null && Part.Subtype == GeoramaMapInfo.PartSubtypes.Road)
                {
                    PlayerPosition.Y = HitPoint.Y + WalkLift;
                    IsWalkable = true;
                }
            }

            return IsWalkable;
        }

        /// <summary>
        /// Select while building, once the cursor is somewhere to stand: building ends.
        /// </summary>
        public void Close()
        {
            IsOpen = false;
            SelectedPlot = NoPlot;
            Mode = EditModes.None;
        }

        /// <summary>
        /// AngleInterpolate in INTERPOLATE_STEP: Step radians toward the target the short way round, the target itself once closer than a
        /// step, the angle kept above -pi and up to pi.
        /// </summary>
        public static float StepAngle(float Angle, float Target, float Step)
        {
            float Difference = Target - Angle;
            if (Difference > MathHelper.Pi)
            {
                Difference -= MathHelper.TwoPi;
            }

            if (Difference <= -MathHelper.Pi)
            {
                Difference += MathHelper.TwoPi;
            }

            if (Math.Abs(Difference) < Step)
            {
                return Target;
            }

            float Result = Angle + Step;
            if (Difference < 0f)
            {
                Result = Angle - Step;
            }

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
    }
}
