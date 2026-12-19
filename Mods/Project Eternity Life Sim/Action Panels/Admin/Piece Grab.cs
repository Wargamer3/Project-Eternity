using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A selected piece or group held under the pointer: dragged on the ground plane, along a move handle's axis, or mounted onto the
    // surface under the pointer. The move is applied when the button is released.
    internal sealed class PieceGrab
    {
        internal bool Grabbing;
        // The grab started on a move handle and follows its axis.
        internal bool DraggingAxis;
        Point GrabPixel;
        Vector3 GrabWorld;
        // The pointer moved far enough from the grab to count as a drag.
        internal bool MovedMouse;
        internal Vector3 MoveOffset;
        // The selection moved together, when more than one piece is selected or the piece is mounted.
        internal SceneTransformEdit DraggedGroup;
        internal BuildResult MountPlan;
        internal float MountTurn;
        // The site the mount plan was made on. A single rock piece is fitted to the rock under the pointer, and its planned ghost,
        // tilt included, is drawn instead of the moved selection.
        MapInfo.PieceSelection MountSite;
        bool FitsRock;

        internal void StartAxisDrag(Point Pointer)
        {
            Grabbing = true;
            DraggingAxis = true;
            GrabPixel = Pointer;
            MoveOffset = Vector3.Zero;
        }

        internal void StartGrab(Point Pointer, Vector3 World)
        {
            GrabPixel = Pointer;
            GrabWorld = World;
            Grabbing = true;
            MoveOffset = Vector3.Zero;
        }

        // An exact grid move counts as soon as it leaves zero; a free one once it passes a tenth of a unit.
        internal void DragAxis(Vector3 Offset, bool ExactGrid)
        {
            MoveOffset = Offset;
            MovedMouse = MoveOffset.LengthSquared() > .01f;
            if (ExactGrid)
            {
                MovedMouse = MoveOffset != Vector3.Zero;
            }
        }

        // Moves the grab point across the horizontal plane it was grabbed at.
        internal void DragOnPlane(Point Pointer, Viewport Pane, Matrix View, Matrix Projection, Vector2 Mouse, bool Grid, float Spacing)
        {
            MovedMouse |= Vector2.DistanceSquared(Pointer.ToVector2(), GrabPixel.ToVector2()) > 16f;
            Vector3 DragPoint = GrabWorld;
            Ray DragRay;
            float RayDistance;
            if (MapCursor.TryScreenRay(Pane, View, Projection, Mouse, out DragRay, out RayDistance) && MathF.Abs(DragRay.Direction.Y) > .001f)
            {
                float Reach = (GrabWorld.Y - DragRay.Position.Y) / DragRay.Direction.Y;
                DragPoint = DragRay.Position + DragRay.Direction * Reach;
            }

            Vector3 Delta = DragPoint - GrabWorld;
            MoveOffset = new Vector3(Delta.X, Delta.Z, 0f);
            if (Grid)
            {
                MoveOffset = BuildFloor.SnapCorner(MoveOffset, Spacing, true);
            }
        }

        internal bool HasValidMount()
        {
            return MountPlan != null && MountPlan.Valid;
        }

        // Plans the dragged piece on the surface under the pointer and moves the selection with it. Returns the status line.
        internal string PreviewMount(FurnitureItem Piece, MapInfo PieceChunk, ChunkSurfaceHit Hit, SceneGroup Group, PlaySession Session, bool Grid, float Spacing)
        {
            if (DraggedGroup == null)
            {
                DraggedGroup = new SceneTransformEdit(Group, PieceChunk, Session, "surface drag");
            }
            MountTurn = 0f;
            PlacedPiece SupportPiece = Hit.Furniture;
            if (SupportPiece == null)
            {
                SupportPiece = Hit.Building;
            }
            Structure SupportHouse = null;
            if (SupportPiece != null)
            {
                SupportHouse = SupportPiece.Structure;
            }

            Vector3 Cursor = CursorGround.From(Hit.LocalPosition);
            float Tile = MapCursor.TileOf(Hit.Chunk.MapMapContainer.ActiveMap);
            Vector3 Origin = ChunkOrigin.Shift(Hit.Chunk);
            IList<FurnitureItem> ListSiteFurniture = Hit.Chunk.LooseFurniture;
            IList<BuildingItem> ListSiteBuildings = Hit.Chunk.LooseBuildings;
            BuildingZone Lot = null;
            if (SupportHouse != null)
            {
                Origin = ChunkOrigin.Shift(SupportHouse.OriginX, SupportHouse.OriginY);
                Cursor = CursorGround.From(Hit.WorldPosition - Origin);
                ListSiteFurniture = SupportHouse.Furniture;
                ListSiteBuildings = SupportHouse.Buildings;
                Lot = SupportHouse.Lot;
            }
            int Story = 0;
            if (SupportPiece != null)
            {
                Story = SupportPiece.Floor;
            }

            Vector3 Start = ChunkOrigin.ModelWorld(Piece.Position, ChunkOrigin.Shift(PieceChunk));
            if (Piece.Structure != null)
            {
                Start = ChunkOrigin.ModelWorld(Piece.Position, ChunkOrigin.Shift(Piece.Structure.OriginX, Piece.Structure.OriginY));
            }
            if (BuildCatalog.Find(Piece.Interaction).Rule == PlaceRule.Floor)
            {
                Cursor.X += Start.X - GrabWorld.X;
                Cursor.Y += Start.Z - GrabWorld.Z;
            }

            List<FurnitureItem> ListNeighbours = new List<FurnitureItem>();
            foreach (FurnitureItem Neighbour in ListSiteFurniture)
            {
                if (!Group.DicSelected.ContainsKey(Neighbour))
                {
                    ListNeighbours.Add(Neighbour);
                }
            }
            List<BuildingItem> ListSupports = new List<BuildingItem>();
            foreach (BuildingItem Part in ListSiteBuildings)
            {
                if (!Group.DicSelected.ContainsKey(Part))
                {
                    ListSupports.Add(Part);
                }
            }

            MapInfo.PieceSelection Site = new MapInfo.PieceSelection(Hit.Chunk, Lot, SupportHouse, ListNeighbours, ListSupports, Cursor);
            MountSite = Site;
            MountPlan = BuildPlan.Remount(Piece, Site, Story, Grid, Tile, Spacing);
            FurnitureItem Shown = MountPlan.FurnitureGhost;
            FitsRock = Shown != null && MountPlan.Valid && Group.DicSelected.Count == 1 && RockMount.IsRockPiece(Shown);
            if (FitsRock)
            {
                RockMount.Fit(Shown, Cursor, Hit.Normal);
                DraggedGroup.SetTilt(Shown.Pitch, Shown.Roll);
            }
            if (Shown != null)
            {
                MountTurn = MathHelper.WrapAngle(Shown.Angle - Piece.Angle);
                MoveOffset = ScenePointSnap.MoveFromAnchor(DraggedGroup.CenterWorld, Start, ChunkOrigin.ModelWorld(Shown.Position, Origin), MountTurn);
                if (!DraggedGroup.SetMountDestination(MoveOffset, MountTurn, Shown.Floor - Piece.Floor, Hit.Chunk, SupportHouse) && MountPlan.Valid)
                {
                    MountPlan.Valid = false;
                    MountPlan.Reason = "Check the selection, destination chunk and floor.";
                }
            }

            if (MountPlan.Valid)
            {
                return "Release to mount. Esc cancels.";
            }

            return MountPlan.Reason;
        }

        internal void DrawGroupPreview(GraphicsDevice Device, bool Mounting, Matrix View, Matrix Projection)
        {
            if (Mounting && FitsRock)
            {
                PlacedBoxDraw.Ghost(Device, MountPlan.FurnitureGhost, HasValidMount(), View, Projection, MountSite.RenderShift);
                return;
            }

            DraggedGroup.DrawPreview(Device, MoveOffset, MountTurn, !Mounting || HasValidMount(), View, Projection);
        }

        internal void Clear()
        {
            DraggedGroup = null;
            MountPlan = null;
            MountSite = null;
            FitsRock = false;
            MountTurn = 0f;
            Grabbing = false;
            DraggingAxis = false;
            MovedMouse = false;
        }
    }
}
