using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.BrightSkyScreen
{
    /// <summary>
    /// The party building its village (EditMode): a cursor over the ground that holds a part to place, a brush or the arm that takes parts away, and the
    /// camera above it. It works in the game's ticks.
    /// </summary>
    public class VillageEditor
    {
        public enum EditModes { Place, Paint, Remove }

        /// <summary>
        /// PutSideMode: a part that hangs on a wall first asks for its house, then moves on the wall.
        /// </summary>
        public enum WallModes { None, Select, Move }

        /// <summary>
        /// What the tools do on this tick.
        /// </summary>
        public enum ToolMotions { None, Dig, Clean, Paint }

        /// <summary>
        /// The system's sounds.
        /// </summary>
        private const int SoundSnap = 0x15;
        private const int SoundPlace = 0x14;

        /// <summary>
        /// Where the dust of a stopped geyser rises, around it.
        /// </summary>
        private static readonly Vector3[] ArrayPlugDustOffset = { Vector3.Zero, new Vector3(50f, 0f, 0f), new Vector3(-24f, 0f, -30f), new Vector3(-36f, 0f, 40f) };
        private const int SoundPaint = 22;
        private const int SoundRemove = 0x17;
        private const int SoundDig = 0x22;

        /// <summary>
        /// The menu's messages: something a map keeps is in the river's way, not enough paint.
        /// </summary>
        private const int MessageWasteInWay = 0x3FD;
        private const int MessageWasteTicks = 40;
        private const int MessagePaintShort = 0x3FC;
        private const int MessagePaintTicks = 30;

        /// <summary>
        /// The cursor's move a tick, faster once the stick was held to the end for a second.
        /// </summary>
        private const float MoveSpeed = 10f;
        private const float FastMoveRate = 2.5f;
        private const int FastMoveTicks = 30;
        private const float FullStick = 0.9f;
        private const float WallMoveSpeed = 2f;

        /// <summary>
        /// The cursor and its rays against the walls the map has for the building (geo_check).
        /// </summary>
        private const float CheckHeight = 20f;
        private const float CursorRadius = 50f;
        private const float RayTop = 1000f;
        private const float RayBottom = -2000f;
        private const float RemoveRadius = 10f;
        private const float SelectRadius = 1f;

        /// <summary>
        /// The camera: its distance by the right stick, never lower than MinimumCameraHeight, nor above the village's LimitHeight.
        /// </summary>
        private const float StartCameraDistance = 600f;
        private const float EnterCameraDistance = 300f;
        private const float EnterCameraHeight = 100f;
        private const float MinimumCameraDistance = 400f;
        private const float MaximumCameraDistance = 800f;
        private const float CameraDistanceStep = 15f;
        private const float MinimumCameraHeight = 500f;
        private const float WallCameraDistance = 400f;
        private const float CameraSpeed = 6f;
        private const float CameraMargin = 20f;
        public const float CameraTurnStep = 0.1f;
        public const float ProjectionScale = 400f;

        /// <summary>
        /// The ticks of the tools' motions: the river comes at RiverPlaceTick, the part leaves at RemovePlaceTick, and the cursor waits.
        /// </summary>
        private const int RiverTicks = 50;
        private const int RiverSoundTick = 40;
        private const int RiverPlaceTick = 30;
        private const int RemoveTicks = 18;
        private const int RemovePlaceTick = 3;
        private const int MotionLockTicks = 5;
        private const int PaintLockTicks = 30;

        /// <summary>
        /// Painting a whole fence takes the paint of five of its parts, and its parts meet when their ends are nearer than FenceReach.
        /// </summary>
        private const int FencePaintRate = 5;
        private const float FenceReach = 5f;

        /// <summary>
        /// Where the party may stand (geo_check) and walk away (CheckWalkToEdit, CheckEditToWalk).
        /// </summary>
        private const float EnterProbeBottom = -40f;
        private const float EnterRadius = 20f;
        private const float WalkRadius = 10f;
        private const float WalkSpace = 5f;
        private const float WallNormal = 0.5f;
        private const int WalkGroundKind = 9;
        private const float HalfWay = 0.5f;

        private readonly VillageMap Map;
        private readonly VillageStock Stock;
        private readonly VillagePlaceCheck Check;
        private readonly float LimitHeight;

        /// <summary>
        /// The walls the map keeps the cursor and the camera inside of, and what the characters stand on.
        /// </summary>
        private DungeonCollision CursorWalls;
        private DungeonCollision CameraWalls;
        private DungeonCollision Ground;

        public EditModes EditMode;
        public WallModes WallMode;

        /// <summary>
        /// The part on the cursor, or null, and how many of it are left to place.
        /// </summary>
        public VillagePart HeldPart;
        public int RemainingCount;
        public int PaintNumber;
        public Vector3 CursorPosition;
        public Vector3 HeldPosition;
        private int CursorTurn;
        private float HeldAngle;

        /// <summary>
        /// Where the cursor and its part are drawn, on their way to where they are.
        /// </summary>
        public Vector3 ShownCursorPosition;
        public Vector3 ShownHeldPosition;
        public float ShownHeldAngle;
        public bool IsPlaceAllowed;
        public bool IsSnapEnabled;
        private bool IsSnapped;
        public VillagePlacedPart FocusedPart;

        /// <summary>
        /// The wall a part moves on, and where on it.
        /// </summary>
        private VillagePlacedPart WallHouse;
        private int WallNumber;
        private float WallAcross;
        private float WallUp;

        private int FastMoveCount;
        private int LockTicks;
        private int RiverTicksLeft;
        private Vector3 RiverPosition;
        private int RemoveTicksLeft;
        private Vector3 RemovePosition;
        private Vector3 RemoveCursorPosition;
        private float CameraAngle;
        private float CameraDistance;

        /// <summary>
        /// The last part placed: the only one that can be taken back.
        /// </summary>
        private VillagePart UndoPart;
        private VillagePlacedPart UndoPlacedPart;
        private Vector3 UndoPosition;
        private int UndoTurn;

        /// <summary>
        /// What the tick asks of the screen, which empties it.
        /// </summary>
        public readonly List<int> ListSound;

        /// <summary>
        /// Where dust rises since the last tick.
        /// </summary>
        public readonly List<Vector3> ListDustPosition;

        /// <summary>
        /// The geyser under the mud pile the party holds, or null.
        /// </summary>
        private VillagePlacedPart PluggedGeyser;
        public readonly List<VillagePlacedPart> ListRemovedPart;
        public VillagePlacedPart NewPart;
        public ToolMotions ToolMotion;
        public bool IsChanged;
        public int MessageNumber;
        public int MessageTicks;

        public VillageEditor(VillageMap Map, VillageStock Stock, float LimitHeight)
        {
            this.LimitHeight = LimitHeight;
            this.Map = Map;
            this.Stock = Stock;
            Check = new VillagePlaceCheck();
            ListSound = new List<int>();
            ListDustPosition = new List<Vector3>();
            PluggedGeyser = null;
            ListRemovedPart = new List<VillagePlacedPart>();
            CameraDistance = StartCameraDistance;
            IsSnapEnabled = true;
            Clear();
        }

        /// <summary>
        /// The map's floor is built: its walls for the building and what the characters stand on.
        /// </summary>
        public void SetFloor(DungeonCollision NewCursorWalls, DungeonCollision NewCameraWalls, DungeonCollision NewGround)
        {
            CursorWalls = NewCursorWalls;
            CameraWalls = NewCameraWalls;
            Ground = NewGround;
            Clear();
        }

        /// <summary>
        /// ClearEditFlag.
        /// </summary>
        private void Clear()
        {
            WallMode = WallModes.None;
            HeldPart = null;
            RemainingCount = 0;
            IsPlaceAllowed = false;
            IsSnapped = false;
            FocusedPart = null;
            WallHouse = null;
            FastMoveCount = 0;
            LockTicks = 0;
            RiverTicksLeft = 0;
            RemoveTicksLeft = 0;
            UndoPart = null;
            UndoPlacedPart = null;
            ClearRequests();
        }

        public void ClearRequests()
        {
            ListSound.Clear();
            ListDustPosition.Clear();
            ListRemovedPart.Clear();
            NewPart = null;
            ToolMotion = ToolMotions.None;
            IsChanged = false;
            MessageNumber = 0;
            MessageTicks = 0;
        }

        /// <summary>
        /// CheckWalkToEdit: the party can only start to build where the village's ground is, away from its walls.
        /// </summary>
        public bool IsEnterAllowed(Vector3 PlayerPosition)
        {
            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            Vector3 Center = new Vector3(PlayerPosition.X, CheckHeight, PlayerPosition.Z);
            if (!CursorWalls.GetSegmentHit(Center, new Vector3(Center.X, EnterProbeBottom, Center.Z), DungeonCollision.TownMode, out HitPoint, out HitTriangle))
            {
                return false;
            }

            List<CollisionTriangle> ListTriangle = new List<CollisionTriangle>();
            CursorWalls.GetTrianglesInBox(new BoundingBox(Center - new Vector3(EnterRadius), Center + new Vector3(EnterRadius)), ListTriangle);
            foreach (CollisionTriangle ActiveTriangle in ListTriangle)
            {
                if (Math.Abs(ActiveTriangle.Normal.Y) <= WallNormal && Vector3.Distance(ActiveTriangle.GetClosestPoint(Center), Center) < EnterRadius)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// CheckEditToWalk: the party can walk from the cursor when it is on ground meant for it, out of the river, with nothing above.
        /// </summary>
        public bool GetWalkPosition(out Vector3 WalkPosition)
        {
            WalkPosition = CursorPosition;
            int Column;
            int Row;
            if (Map.River.GetCell(CursorPosition, out Column, out Row) && Map.River.IsRiver(Column, Row))
            {
                return false;
            }

            CollisionTriangle HitTriangle;
            if (!GetGroundHit(CursorPosition, out WalkPosition, out HitTriangle) || HitTriangle.GroundKind != WalkGroundKind)
            {
                return false;
            }

            List<CollisionTriangle> ListTriangle = new List<CollisionTriangle>();
            Vector3 BoxMinimum = new Vector3(WalkPosition.X - WalkRadius, WalkPosition.Y + WalkSpace, WalkPosition.Z - WalkRadius);
            Vector3 BoxMaximum = new Vector3(WalkPosition.X + WalkRadius, RayTop, WalkPosition.Z + WalkRadius);
            Ground.GetTrianglesInBox(new BoundingBox(BoxMinimum, BoxMaximum), ListTriangle);
            foreach (CollisionTriangle ActiveTriangle in ListTriangle)
            {
                Vector3 Nearest = ActiveTriangle.GetClosestPoint(new Vector3(WalkPosition.X, MathHelper.Clamp(ActiveTriangle.Bounds.Max.Y, BoxMinimum.Y, RayTop), WalkPosition.Z));
                if (Nearest.Y > BoxMinimum.Y && GetFlatDistance(Nearest, WalkPosition) < WalkRadius)
                {
                    return false;
                }
            }

            return true;
        }

        private bool GetGroundHit(Vector3 Position, out Vector3 HitPoint, out CollisionTriangle HitTriangle)
        {
            return Ground.GetSegmentHit(new Vector3(Position.X, RayTop, Position.Z), new Vector3(Position.X, RayBottom, Position.Z), DungeonCollision.TownMode,
                out HitPoint, out HitTriangle);
        }

        private static float GetFlatDistance(Vector3 A, Vector3 B)
        {
            return new Vector2(A.X - B.X, A.Z - B.Z).Length();
        }

        /// <summary>
        /// StartEditMode: the cursor starts where the player stands, seen from the same side.
        /// </summary>
        public void Enter(Vector3 PlayerPosition, GridFloorCamera Camera)
        {
            Clear();
            EditMode = EditModes.Place;
            CursorPosition = PlayerPosition;
            HeldPosition = PlayerPosition;
            ShownCursorPosition = PlayerPosition;
            ShownHeldPosition = PlayerPosition;
            CameraAngle = Camera.GetAngle();
            CameraDistance = StartCameraDistance;
            IsSnapEnabled = true;
            Camera.FollowAt(PlayerPosition, CameraAngle, EnterCameraDistance, EnterCameraHeight, CameraSpeed);
        }

        /// <summary>
        /// StartEditModeFromMenu.
        /// </summary>
        public void Hold(VillagePart Part, int Count)
        {
            Clear();
            EditMode = EditModes.Place;
            HeldPart = Part;
            RemainingCount = Count;
        }

        public void HoldPaint(int NewPaintNumber)
        {
            Clear();
            EditMode = EditModes.Paint;
            PaintNumber = NewPaintNumber;
        }

        public void HoldArm()
        {
            Clear();
            EditMode = EditModes.Remove;
        }

        public bool IsUndoAllowed
        {
            get
            {
                return UndoPart != null;
            }
        }

        public bool IsDigging
        {
            get
            {
                return RiverTicksLeft > 0;
            }
        }

        /// <summary>
        /// The brush gives the parts their own colours back (EDIT_MODE_REPAINT).
        /// </summary>
        public bool IsRestoring
        {
            get
            {
                return PaintNumber == VillagePlacedPart.NoPaint;
            }
        }

        /// <summary>
        /// One tick of the building.
        /// </summary>
        public void Step(VillageEditPad Pad, GridFloorCamera Camera)
        {
            ClearRequests();
            if (LockTicks > 0)
            {
                Pad.Clear();
                --LockTicks;
            }

            if (Pad.IsCancelPressed)
            {
                Undo();
            }

            if (HeldPart != null && Stock.GetPolygonLeft() < HeldPart.PolygonCount)
            {
                HeldPart = null;
                RemainingCount = 0;
                IsPlaceAllowed = false;
            }

            bool IsMoving = MoveCursor(Pad);
            StepCamera(Pad, Camera);
            StepGround();
            StepRiver();
            StepRemoval();
            FocusedPart = null;
            if (LockTicks == 0)
            {
                switch (EditMode)
                {
                    case EditModes.Place:
                        StepPlacing(Pad, IsMoving);
                        break;

                    case EditModes.Paint:
                        StepPainting(Pad);
                        break;

                    case EditModes.Remove:
                        StepRemoving(Pad);
                        break;
                }
            }

            ShownHeldPosition += (HeldPosition - ShownHeldPosition) * HalfWay;
            ShownHeldAngle = MathHelper.WrapAngle(ShownHeldAngle + MathHelper.WrapAngle(HeldAngle - ShownHeldAngle) * HalfWay);
            ShownCursorPosition = new Vector3(CursorPosition.X, ShownCursorPosition.Y + (CursorPosition.Y - ShownCursorPosition.Y) * HalfWay, CursorPosition.Z);
        }

        /// <summary>
        /// The stick moves the cursor as the camera sees it and the buttons turn its part. Whether the cursor was moved.
        /// </summary>
        private bool MoveCursor(VillageEditPad Pad)
        {
            Vector3 OldPosition = CursorPosition;
            Vector3 Move = GetMove(Pad);
            int TurnStep = 1;
            if (HeldPart != null && (HeldPart.IsQuarterTurned || (IsSnapped && !HeldPart.IsLine)))
            {
                TurnStep = VillagePlacedPart.QuarterTurn;
            }

            bool IsOnWall = HeldPart != null && HeldPart.IsWall;
            if (IsOnWall && WallMode == WallModes.None)
            {
                WallMode = WallModes.Select;
            }

            if (Pad.IsTurnDownPressed)
            {
                CursorTurn -= TurnStep;
            }

            if (Pad.IsTurnUpPressed)
            {
                CursorTurn += TurnStep;
            }

            CursorTurn = VillagePlacedPart.LimitTurn(CursorTurn);
            if (HeldPart != null && HeldPart.IsQuarterTurned)
            {
                CursorTurn -= CursorTurn % VillagePlacedPart.QuarterTurn;
            }

            if (WallMode == WallModes.Move)
            {
                VillageWall Wall = new VillageWall(WallHouse.Part.Walls, WallNumber);
                WallAcross = MathHelper.Clamp(WallAcross + Pad.StickX * WallMoveSpeed, Wall.Left, Wall.Right);
                WallUp = MathHelper.Clamp(WallUp - Pad.StickY * WallMoveSpeed, Wall.Bottom, Wall.Top);
                return false;
            }

            if (Pad.IsStep && Move != Vector3.Zero)
            {
                CursorPosition = GetWholePosition(CursorPosition);
            }

            Vector3 From = new Vector3(OldPosition.X, CheckHeight, OldPosition.Z);
            Vector3 To = new Vector3(CursorPosition.X + Move.X, CheckHeight, CursorPosition.Z + Move.Z);
            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            To = CursorWalls.PushOutOfWalls(To, CursorRadius, 1f, DungeonCollision.TownMode);
            if (CursorWalls.GetSegmentHit(From, To, DungeonCollision.TownMode, out HitPoint, out HitTriangle))
            {
                To = From;
            }

            CursorPosition = new Vector3(To.X, 0f, To.Z);
            return Move != Vector3.Zero;
        }

        private Vector3 GetMove(VillageEditPad Pad)
        {
            Vector2 Stick = new Vector2(Pad.StickX, Pad.StickY);
            if (Pad.IsStep)
            {
                float QuarterAngle = (float)Math.Round(CameraAngle / MathHelper.PiOver2) * MathHelper.PiOver2;
                Vector3 StepMove = GetTurnedStick(Stick, QuarterAngle);
                return new Vector3((float)Math.Round(StepMove.X), 0f, (float)Math.Round(StepMove.Z));
            }

            if (Stick.Length() > FullStick)
            {
                ++FastMoveCount;
            }
            else
            {
                --FastMoveCount;
            }

            float Speed = MoveSpeed;
            if (FastMoveCount > FastMoveTicks)
            {
                Speed *= FastMoveRate;
            }

            FastMoveCount = Math.Clamp(FastMoveCount, 0, FastMoveTicks);
            return GetTurnedStick(Stick, CameraAngle) * Speed;
        }

        private static Vector3 GetTurnedStick(Vector2 Stick, float Angle)
        {
            float Sine = (float)Math.Sin(Angle);
            float Cosine = (float)Math.Cos(Angle);
            return new Vector3(Stick.X * Cosine + Stick.Y * Sine, 0f, Stick.Y * Cosine - Stick.X * Sine);
        }

        /// <summary>
        /// GetEditPos: placed parts stand on whole units.
        /// </summary>
        private static Vector3 GetWholePosition(Vector3 Position)
        {
            return new Vector3(GetWhole(Position.X), GetWhole(Position.Y), GetWhole(Position.Z));
        }

        private static float GetWhole(float Value)
        {
            if (Value < 0f)
            {
                return (int)(Value - 0.01f);
            }

            return (int)(Value + 0.01f);
        }

        /// <summary>
        /// The camera follows the part on the cursor from above, nearer when the map's walls are in the way.
        /// </summary>
        private void StepCamera(VillageEditPad Pad, GridFloorCamera Camera)
        {
            Vector3 Follow = ShownHeldPosition;
            if (HeldPart != null)
            {
                Follow.Y += HeldPart.Height / 2f;
            }

            CameraDistance = MathHelper.Clamp(CameraDistance + Pad.CameraPull * CameraDistanceStep, MinimumCameraDistance, MaximumCameraDistance);
            CameraAngle = MathHelper.WrapAngle(CameraAngle + Pad.CameraTurn);
            float Distance = CameraDistance;
            Vector3 Away = new Vector3((float)Math.Sin(CameraAngle), 0f, (float)Math.Cos(CameraAngle));
            Vector3 From = new Vector3(Follow.X, 0f, Follow.Z);
            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            if (CameraWalls.GetSegmentHit(From, From + Away * (Distance + CameraMargin), DungeonCollision.TownMode, out HitPoint, out HitTriangle))
            {
                Distance = GetFlatDistance(HitPoint, From);
            }

            float Height = Math.Max(Distance, MinimumCameraHeight);
            if (WallMode == WallModes.Move)
            {
                Distance = WallCameraDistance;
                Height = WallCameraDistance;
            }

            Camera.FollowAt(Follow, CameraAngle, Distance, Math.Min(Height, LimitHeight - Follow.Y), CameraSpeed);
        }

        private void StepGround()
        {
            HeldPosition = CursorPosition;
            HeldAngle = VillagePlacedPart.GetAngle(CursorTurn);
            Vector3 HitPoint;
            CollisionTriangle HitTriangle;
            if (GetGroundHit(CursorPosition, out HitPoint, out HitTriangle))
            {
                CursorPosition = HitPoint;
                HeldPosition.Y = HitPoint.Y;
            }
        }

        private void StepPlacing(VillageEditPad Pad, bool IsMoving)
        {
            if (HeldPart == null)
            {
                return;
            }

            if (HeldPart.IsWall)
            {
                StepWall(Pad);
                return;
            }

            float FloorHeight = CursorPosition.Y;
            Vector3 PlacePosition = GetWholePosition(CursorPosition);
            int PlaceTurn = CursorTurn;
            if (HeldPart.IsRiver)
            {
                PlacePosition.Y = GetWhole(FloorHeight);
                IsPlaceAllowed = Map.Rules.CheckRiverCell(PlacePosition);
            }
            else
            {
                PlacePosition.Y = VillagePlaceRules.LowestHeight;
                PlacePosition.Y = Map.Rules.GetHeight(HeldPart, PlacePosition, PlaceTurn);
                StepSnap(IsMoving, ref PlacePosition, ref PlaceTurn);
                Map.Rules.CheckPart(HeldPart, PlacePosition, PlaceTurn, Check);
                IsPlaceAllowed = Check.IsAllowed && Map.Rules.CheckHeight(HeldPart, PlacePosition.Y - Map.GetGroundHeight(Check.ListBase));
                CursorTurn = PlaceTurn;
            }

            PluggedGeyser = null;
            if (HeldPart.Number == VillagePart.MudPile)
            {
                float Top;
                VillagePlacedPart PointedPart = Map.Rules.GetPartAt(CursorPosition, RemoveRadius, out Top);
                IsPlaceAllowed = PointedPart != null && PointedPart.Part.Number == VillagePart.Geyser;
                if (IsPlaceAllowed)
                {
                    PluggedGeyser = PointedPart;
                    PlacePosition = CursorPosition;
                    PlacePosition.Y = FloorHeight;
                }
            }

            HeldPosition = PlacePosition;
            CursorPosition.Y = PlacePosition.Y;
            if (!IsPlaceAllowed)
            {
                HeldPosition.Y = Math.Max(HeldPosition.Y, FloorHeight);
                CursorPosition.Y = HeldPosition.Y;
            }

            if (Pad.IsConfirmPressed && RemainingCount > 0)
            {
                PlaceHeldPart(PlacePosition, PlaceTurn);
            }

            if (Pad.IsSquarePressed)
            {
                IsSnapped = false;
                IsSnapEnabled = !IsSnapEnabled;
            }
        }

        /// <summary>
        /// The magnet: a fence only goes to its neighbour once the cursor stops, and the cursor goes with it.
        /// </summary>
        private void StepSnap(bool IsMoving, ref Vector3 PlacePosition, ref int PlaceTurn)
        {
            if (!IsSnapEnabled)
            {
                return;
            }

            bool WasSnapped = IsSnapped;
            IsSnapped = false;
            if (HeldPart.IsLine && IsMoving)
            {
                return;
            }

            Vector3 SnapPosition = PlacePosition;
            int SnapTurn = PlaceTurn;
            if (!Map.Rules.SnapPart(HeldPart, ref SnapPosition, ref SnapTurn))
            {
                return;
            }

            IsSnapped = true;
            PlacePosition.X = SnapPosition.X;
            PlacePosition.Z = SnapPosition.Z;
            PlaceTurn = SnapTurn;
            if (HeldPart.IsLine)
            {
                CursorPosition.X = SnapPosition.X;
                CursorPosition.Z = SnapPosition.Z;
            }

            if (!WasSnapped)
            {
                ListSound.Add(SoundSnap);
            }
        }

        private void PlaceHeldPart(Vector3 PlacePosition, int PlaceTurn)
        {
            if (!IsPlaceAllowed)
            {
                if (!HeldPart.IsRiver && Check.IsWasteInWay)
                {
                    OpenMessage(MessageWasteInWay, MessageWasteTicks);
                }

                return;
            }

            if (PluggedGeyser != null)
            {
                PlugGeyser(PlacePosition);
            }
            else if (!HeldPart.IsRiver)
            {
                Place(PlacePosition, PlaceTurn);
            }
            else if (!IsDigging)
            {
                RiverTicksLeft = RiverTicks;
                RiverPosition = PlacePosition;
                LockTicks = MotionLockTicks;
                ToolMotion = ToolMotions.Dig;
            }
        }

        private void OpenMessage(int NewMessageNumber, int NewMessageTicks)
        {
            MessageNumber = NewMessageNumber;
            MessageTicks = NewMessageTicks;
        }

        /// <summary>
        /// PlaceEditParts: one of the held parts, or a cell of the river, leaves the stock for the village.
        /// </summary>
        private void Place(Vector3 PlacePosition, int PlaceTurn)
        {
            UndoPart = HeldPart;
            UndoPlacedPart = null;
            UndoPosition = PlacePosition;
            UndoTurn = PlaceTurn;
            if (HeldPart.IsRiver)
            {
                int Column;
                int Row;
                Map.River.GetCell(PlacePosition, out Column, out Row);
                Map.PlaceRiver(Column, Row);
            }
            else
            {
                UndoPlacedPart = Map.PlacePart(HeldPart, PlacePosition, PlaceTurn, Check.ListBase);
                NewPart = UndoPlacedPart;
                ListSound.Add(SoundPlace);
            }

            IsChanged = true;
            Stock.AddMade(HeldPart, -1);
            --RemainingCount;
            if (RemainingCount <= 0)
            {
                RemainingCount = 0;
                HeldPart = null;
                WallMode = WallModes.None;
            }

            IsPlaceAllowed = false;
        }

        /// <summary>
        /// DeleteKanketuParts: the mud pile stops the geyser up, and both are gone.
        /// </summary>
        private void PlugGeyser(Vector3 PlugPosition)
        {
            Map.RemovePart(PluggedGeyser, ListRemovedPart);
            Stock.TakeBack(ListRemovedPart);
            ListRemovedPart.Clear();
            PluggedGeyser = null;
            ListDustPosition.Clear();
            foreach (Vector3 ActiveOffset in ArrayPlugDustOffset)
            {
                ListDustPosition.Add(PlugPosition + ActiveOffset);
            }

            ListSound.Add(SoundPlace);
            IsChanged = true;
            Stock.AddMade(HeldPart, -1);
            --RemainingCount;
            if (RemainingCount <= 0)
            {
                RemainingCount = 0;
                HeldPart = null;
            }

            IsPlaceAllowed = false;
        }

        /// <summary>
        /// UndoPlaceParts: the last part comes back on the cursor.
        /// </summary>
        private void Undo()
        {
            if (EditMode != EditModes.Place || UndoPart == null)
            {
                return;
            }

            if (UndoPart.IsRiver)
            {
                RemoveRiverAt(UndoPosition);
            }
            else
            {
                Map.RemovePart(UndoPlacedPart, ListRemovedPart);
                Stock.TakeBack(ListRemovedPart);
                ListRemovedPart.Clear();
            }

            IsChanged = true;
            HeldPart = UndoPart;
            RemainingCount = Stock.GetPlaceLimit(HeldPart);
            CursorPosition = UndoPosition;
            CursorTurn = UndoTurn;
            WallMode = WallModes.None;
            IsPlaceAllowed = false;
            UndoPart = null;
            UndoPlacedPart = null;
        }

        private bool RemoveRiverAt(Vector3 Position)
        {
            int Column;
            int Row;
            if (!Map.River.GetCell(Position, out Column, out Row) || !Map.River.IsRiver(Column, Row))
            {
                return false;
            }

            Map.RemoveRiver(Column, Row, ListRemovedPart);
            Stock.TakeBack(ListRemovedPart);
            Stock.AddMade(Map.GetRiverPart(), 1);
            IsChanged = true;
            return true;
        }

        /// <summary>
        /// PlaceRiverStep: the shovel digs before the river comes.
        /// </summary>
        private void StepRiver()
        {
            if (RiverTicksLeft <= 0)
            {
                return;
            }

            --RiverTicksLeft;
            if (RiverTicksLeft >= RiverPlaceTick)
            {
                LockTicks = MotionLockTicks;
            }

            if (RiverTicksLeft == RiverSoundTick)
            {
                ListSound.Add(SoundDig);
            }

            if (RiverTicksLeft == RiverPlaceTick)
            {
                Place(RiverPosition, 0);
            }
        }

        /// <summary>
        /// The house a wall part goes to, then its place on the wall.
        /// </summary>
        private void StepWall(VillageEditPad Pad)
        {
            if (WallMode == WallModes.Select)
            {
                float Top;
                VillagePlacedPart House = Map.Rules.GetPartAt(CursorPosition, SelectRadius, out Top);
                if (Pad.IsConfirmPressed && House != null && House.Part.Walls.WallCount > 0)
                {
                    WallMode = WallModes.Move;
                    WallHouse = House;
                    StartWall(0);
                }

                return;
            }

            Vector3 WallPosition;
            int WallTurn;
            Map.Rules.CheckWallPart(HeldPart, WallHouse, WallNumber, WallAcross, WallUp, Check, out WallPosition, out WallTurn);
            HeldPosition = WallPosition;
            HeldAngle = VillagePlacedPart.GetAngle(WallTurn);
            IsPlaceAllowed = Check.IsAllowed;
            if (IsPlaceAllowed && Pad.IsConfirmPressed)
            {
                Place(WallPosition, WallTurn);
                WallMode = WallModes.None;
                return;
            }

            int WallCount = WallHouse.Part.Walls.WallCount;
            if (Pad.IsTurnUpPressed)
            {
                StartWall((WallNumber + 1) % WallCount);
            }
            else if (Pad.IsTurnDownPressed)
            {
                StartWall((WallNumber + WallCount - 1) % WallCount);
            }
        }

        /// <summary>
        /// StartEditPutWall: the part starts at the wall's middle, and the camera goes in front of the wall.
        /// </summary>
        private void StartWall(int NewWallNumber)
        {
            WallNumber = NewWallNumber;
            WallAcross = 0f;
            WallUp = 0f;
            VillageWall Wall = new VillageWall(WallHouse.Part.Walls, WallNumber);
            Vector3 WorldNormal = Vector3.TransformNormal(Wall.Normal, WallHouse.GetWorld());
            CameraAngle = (float)Math.Atan2(WorldNormal.X, WorldNormal.Z);
        }

        private void StepRemoving(VillageEditPad Pad)
        {
            float Top;
            VillagePlacedPart PointedPart = Map.Rules.GetPartAt(CursorPosition, RemoveRadius, out Top);
            Vector3 PointedPosition = CursorPosition;
            if (PointedPart != null)
            {
                CursorPosition.Y = Math.Max(CursorPosition.Y, Top);
                if (!PointedPart.Part.IsKept)
                {
                    FocusedPart = PointedPart;
                }
            }

            if (Pad.IsConfirmPressed)
            {
                RemoveTicksLeft = RemoveTicks;
                RemovePosition = PointedPosition;
                RemoveCursorPosition = CursorPosition;
                ShownCursorPosition.Y = CursorPosition.Y;
                LockTicks = MotionLockTicks;
                ToolMotion = ToolMotions.Clean;
            }
        }

        /// <summary>
        /// RemoveMtnStep: the arm takes the part, or the river's cell, near the end of its motion.
        /// </summary>
        private void StepRemoval()
        {
            if (RemoveTicksLeft <= 0)
            {
                return;
            }

            --RemoveTicksLeft;
            if (RemoveTicksLeft >= RemovePlaceTick)
            {
                LockTicks = RemovePlaceTick;
            }

            CursorPosition = RemoveCursorPosition;
            if (RemoveTicksLeft != RemovePlaceTick)
            {
                return;
            }

            float Top;
            VillagePlacedPart RemovedPart = Map.Rules.GetPartAt(RemovePosition, RemoveRadius, out Top);
            if (RemovedPart != null && !RemovedPart.Part.IsKept)
            {
                Map.RemovePart(RemovedPart, ListRemovedPart);
                Stock.TakeBack(ListRemovedPart);
                IsChanged = true;
                ListSound.Add(SoundRemove);
            }
            else if (RemoveRiverAt(RemovePosition))
            {
                ListSound.Add(SoundRemove);
            }
        }

        /// <summary>
        /// Confirm paints a part, a house's roof or one fence; Square a house's walls or the whole fence.
        /// </summary>
        private void StepPainting(VillageEditPad Pad)
        {
            float Top;
            VillagePlacedPart PointedPart = Map.Rules.GetPartAt(CursorPosition, RemoveRadius, out Top);
            if (PointedPart == null || PointedPart.Part.PaintCount <= 0)
            {
                return;
            }

            FocusedPart = PointedPart;
            bool IsHousePaint = PointedPart.Part.PaintCount > 1 && !PointedPart.Part.IsFence;
            bool IsFencePaint = PointedPart.Part.IsFence && Pad.IsSquarePressed;
            if (!Pad.IsConfirmPressed && !IsFencePaint && !(IsHousePaint && Pad.IsSquarePressed))
            {
                return;
            }

            int Cost = PointedPart.Part.PaintUsed;
            if (!IsRestoring && Stock.GetPaintCount(PaintNumber) < Cost)
            {
                OpenMessage(MessagePaintShort, MessagePaintTicks);
                return;
            }

            if (IsFencePaint)
            {
                Cost *= FencePaintRate;
                PaintFence(PointedPart);
            }
            else
            {
                int Slot = 0;
                if (IsHousePaint && Pad.IsConfirmPressed)
                {
                    Slot = 1;
                }

                if (PointedPart.ArrayPaint[Slot] == PaintNumber)
                {
                    return;
                }

                Map.PaintPart(PointedPart, Slot, PaintNumber);
            }

            if (!IsRestoring)
            {
                Stock.UsePaint(PaintNumber, Math.Min(Cost, Stock.GetPaintCount(PaintNumber)));
            }

            IsChanged = true;
            LockTicks = PaintLockTicks;
            ToolMotion = ToolMotions.Paint;
            ListSound.Add(SoundPaint);
        }

        /// <summary>
        /// CEditMap::PaintFence: a fence and all that meet it, one after the other.
        /// </summary>
        private void PaintFence(VillagePlacedPart FirstFence)
        {
            List<VillagePlacedPart> ListLeftFence = new List<VillagePlacedPart>();
            foreach (VillagePlacedPart ActivePart in Map.ListPlacedPart)
            {
                if (ActivePart != FirstFence && ActivePart.Part.IsFence && ActivePart.Part.PaintCount > 0)
                {
                    ListLeftFence.Add(ActivePart);
                }
            }

            List<VillagePlacedPart> ListPaintedFence = new List<VillagePlacedPart>();
            ListPaintedFence.Add(FirstFence);
            for (int F = 0; F < ListPaintedFence.Count; ++F)
            {
                Map.PaintPart(ListPaintedFence[F], 0, PaintNumber);
                for (int L = ListLeftFence.Count - 1; L >= 0; --L)
                {
                    if (AreFencesMet(ListPaintedFence[F], ListLeftFence[L]))
                    {
                        ListPaintedFence.Add(ListLeftFence[L]);
                        ListLeftFence.RemoveAt(L);
                    }
                }
            }
        }

        /// <summary>
        /// CheckFenceChain.
        /// </summary>
        private static bool AreFencesMet(VillagePlacedPart FirstFence, VillagePlacedPart SecondFence)
        {
            Vector3 FirstStart = Vector3.Transform(FirstFence.Part.SnapMinimum, FirstFence.GetWorld());
            Vector3 FirstEnd = Vector3.Transform(FirstFence.Part.SnapMaximum, FirstFence.GetWorld());
            Vector3 SecondStart = Vector3.Transform(SecondFence.Part.SnapMinimum, SecondFence.GetWorld());
            Vector3 SecondEnd = Vector3.Transform(SecondFence.Part.SnapMaximum, SecondFence.GetWorld());
            return Vector3.Distance(FirstStart, SecondEnd) < FenceReach || Vector3.Distance(SecondStart, FirstEnd) < FenceReach
                || Vector3.Distance(FirstStart, SecondStart) < FenceReach || Vector3.Distance(FirstEnd, SecondEnd) < FenceReach;
        }

        /// <summary>
        /// DrawEditHelpMes: what the buttons do now, or an empty text.
        /// </summary>
        public string GetHelp()
        {
            string UndoHelp = string.Empty;
            if (IsUndoAllowed)
            {
                UndoHelp = "  Z:Undo";
            }

            if (EditMode == EditModes.Remove)
            {
                return "X:remove";
            }

            if (EditMode == EditModes.Paint)
            {
                return GetPaintHelp();
            }

            if (HeldPart == null)
            {
                return UndoHelp.Trim();
            }

            if (WallMode == WallModes.Select)
            {
                return "X:parts selection";
            }

            if (WallMode == WallModes.Move)
            {
                return "X:put  C/D:switch wall" + UndoHelp;
            }

            string Help = "X:put  C/D:rotate";
            if (HeldPart.IsSnapped && IsSnapEnabled)
            {
                Help += "  S:Magnet off";
            }
            else if (HeldPart.IsSnapped)
            {
                Help += "  S:Magnet on";
            }

            return Help + UndoHelp;
        }

        private string GetPaintHelp()
        {
            if (FocusedPart == null)
            {
                return string.Empty;
            }

            if (IsRestoring)
            {
                return GetRestoreHelp();
            }

            int Cost = FocusedPart.Part.PaintUsed;
            string PaintLeft = "  paint:" + Stock.GetPaintCount(PaintNumber);
            if (FocusedPart.Part.IsFence)
            {
                return "X:paint(" + Cost + ")  S:paint all(" + Cost * FencePaintRate + ")" + PaintLeft;
            }

            if (FocusedPart.Part.PaintCount > 1)
            {
                return "X:paint roof(" + Cost + ")  S:paint wall(" + Cost + ")" + PaintLeft;
            }

            return "X:paint(" + Cost + ")" + PaintLeft;
        }

        private string GetRestoreHelp()
        {
            if (FocusedPart.Part.IsFence)
            {
                return "X:original color  S:all original color";
            }

            if (FocusedPart.Part.PaintCount > 1)
            {
                return "X:original roof color  S:original wall color";
            }

            return "X:original color";
        }
    }
}
