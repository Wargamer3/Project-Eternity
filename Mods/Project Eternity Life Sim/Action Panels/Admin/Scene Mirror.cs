using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Mirrored copies of the Scene selection across an upright plane through the pivot, previewed before they are placed.
    // Models are not flipped: each copy is turned so the side it faces is mirrored, which matches symmetric pieces such as railings,
    // walls and chairs around a table.
    internal sealed class SceneMirror
    {
        // Side mirrors across the reference piece's length, swapping left and right. Depth mirrors across its depth, swapping front and back.
        internal enum Axes { Side, Depth }

        internal bool Open;
        internal Axes Axis;
        // The copies relative to the pivot on the lowest floor and height of the selection.
        BuildResult Copies;
        MapInfo Origin;
        Vector3 Pivot;
        int LowestFloor;
        int SelectionCount;

        internal void Begin(SceneGroup Group, MapInfo Origin, PlacedPiece PivotPiece)
        {
            Open = true;
            Build(Group, Origin, PivotPiece);
        }

        internal void Close()
        {
            Open = false;
            Copies = null;
        }

        internal void ToggleAxis(SceneGroup Group, MapInfo Origin, PlacedPiece PivotPiece)
        {
            if (Axis == Axes.Side)
            {
                Axis = Axes.Depth;
            }
            else
            {
                Axis = Axes.Side;
            }
            Build(Group, Origin, PivotPiece);
        }

        // Whether the preview still shows the current selection.
        internal bool Shows(SceneGroup Group)
        {
            return Copies != null && SelectionCount == Group.DicSelected.Count;
        }

        internal string GetAxisLabel()
        {
            if (Axis == Axes.Side)
            {
                return "Left/right";
            }
            return "Front/back";
        }

        // Copies each selected piece, reflected across the plane through the pivot. The plane follows the reference piece's turn.
        void Build(SceneGroup Group, MapInfo Origin, PlacedPiece PivotPiece)
        {
            this.Origin = Origin;
            Copies = null;
            SelectionCount = Group.DicSelected.Count;
            Vector3 GroupPivot = Group.TransformPivot(Origin, PivotPiece);
            float BaseHeight = float.MaxValue;
            LowestFloor = int.MaxValue;
            foreach (KeyValuePair<PlacedPiece, MapInfo> SelectedEntry in Group.DicSelected)
            {
                if (!PieceTransformEdit.Present(SelectedEntry.Value, SelectedEntry.Key))
                {
                    return;
                }
                Vector3 Position = ChunkOrigin.Rebase(ChunkOrigin.PieceToChunk(SelectedEntry.Value, SelectedEntry.Key, SelectedEntry.Key.Position), SelectedEntry.Value, Origin);
                BaseHeight = Math.Min(BaseHeight, Position.Z);
                LowestFloor = Math.Min(LowestFloor, SelectedEntry.Key.Floor);
            }
            Pivot = new Vector3(GroupPivot.X, GroupPivot.Y, BaseHeight);

            float ReferenceAngle = Group.Reference.Angle;
            Vector2 Normal = new Vector2(MathF.Cos(ReferenceAngle), MathF.Sin(ReferenceAngle));
            if (Axis == Axes.Depth)
            {
                Normal = new Vector2(-Normal.Y, Normal.X);
            }

            BuildResult Mirrored = new BuildResult();
            Mirrored.Valid = true;
            foreach (KeyValuePair<PlacedPiece, MapInfo> SelectedEntry in Group.DicSelected)
            {
                PlacedPiece Source = SelectedEntry.Key;
                Vector3 Position = ChunkOrigin.Rebase(ChunkOrigin.PieceToChunk(SelectedEntry.Value, Source, Source.Position), SelectedEntry.Value, Origin);
                Vector2 Arm = Reflect(new Vector2(Position.X - Pivot.X, Position.Y - Pivot.Y), Normal);
                Vector2 Facing = Reflect(new Vector2(-MathF.Sin(Source.Angle), MathF.Cos(Source.Angle)), Normal);
                PlacedPiece Copy = SceneGroup.CopyPiece(Source, Mirrored);
                Copy.SetTransform(new Vector3(Arm.X, Arm.Y, Position.Z - BaseHeight), MathF.Atan2(-Facing.X, Facing.Y));
                Copy.Floor = Source.Floor - LowestFloor;
            }
            Copies = Mirrored;
        }

        static Vector2 Reflect(Vector2 Value, Vector2 Normal)
        {
            return Value - 2f * Vector2.Dot(Value, Normal) * Normal;
        }

        // Places the copies through the group's placement, as a duplicate is placed. Returns the edit to switch, or null when the copies
        // could not be made.
        internal WorldEdit CreateEdit(SceneGroup Group, PlaySession Session)
        {
            if (Copies == null)
            {
                return null;
            }
            MapInfo.PieceSelection Home = Origin.SelectPieces(Pivot);
            Group.Copies = Copies;
            WorldEdit Edit = Group.Place(Home, 0f, LowestFloor, Session);
            Close();
            return Edit;
        }

        internal void Draw(GraphicsDevice Device, Matrix View, Matrix Lens)
        {
            if (Copies == null)
            {
                return;
            }
            Vector3 At = ChunkOrigin.Near(Origin) + new Vector3(Pivot.X, Pivot.Z, Pivot.Y);
            Matrix LocalView = Matrix.CreateTranslation(At) * View;
            foreach (BuildingItem GhostBuilding in Copies.AddBuilding)
            {
                PlacedBoxDraw.Ghost(Device, GhostBuilding, true, LocalView, Lens, Vector3.Zero);
            }
            foreach (FurnitureItem GhostFurniture in Copies.AddFurniture)
            {
                PlacedBoxDraw.Ghost(Device, GhostFurniture, true, LocalView, Lens, Vector3.Zero);
            }
        }
    }
}
