using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Shows a drawn floor from above, in a part of the screen.
    public sealed class DungeonSheet
    {
        // The grid only shows in cells at least this large, in pixels.
        const int LeastGridCell = 6;
        const int HeavyLineSpacing = 8;
        const int StepStripeCount = 3;
        const float WallLineShare = 0.2f;
        const float GateLineShare = 0.3f;

        static readonly Color RockColor = new Color(21, 26, 30);
        static readonly Color EdgeColor = new Color(14, 18, 21);
        static readonly Color GridColor = Color.Black * 0.13f;
        static readonly Color HeavyGridColor = Color.Black * 0.31f;
        static readonly Color RockGridColor = Color.White * 0.05f;
        static readonly Color HeavyRockGridColor = Color.White * 0.11f;
        static readonly Color HallColor = new Color(92, 98, 104);
        static readonly Color WallColor = new Color(232, 236, 230);
        static readonly Color GateColor = new Color(150, 176, 206);
        static readonly Color KeyColor = new Color(250, 214, 90);
        static readonly Color BasinColor = new Color(206, 212, 216);
        static readonly Color WaterColor = new Color(70, 200, 236);

        // In pixels.
        readonly int CellSize;
        readonly Point Corner;

        // The largest whole cells that fit, in the middle of the bounds.
        public DungeonSheet(Rectangle Bounds)
        {
            CellSize = Math.Max(1, Math.Min(Bounds.Width, Bounds.Height) / DungeonDrawnFloor.Size);
            Corner = Bounds.Center - new Point(CellSize * DungeonDrawnFloor.Size / 2);
        }

        // The cell under the point. It may be past the edge of the sheet.
        public Point GetCell(Point Pointer)
        {
            Vector2 FromCorner = (Pointer - Corner).ToVector2() / CellSize;
            return new Point(Convert.ToInt32(MathF.Floor(FromCorner.X)), Convert.ToInt32(MathF.Floor(FromCorner.Y)));
        }

        public void DrawFloor(CustomSpriteBatch g, DungeonDrawnFloor Drawn)
        {
            FillCells(g, new Rectangle(0, 0, DungeonDrawnFloor.Size, DungeonDrawnFloor.Size), EdgeColor);
            int DugSize = DungeonDrawnFloor.Size - DungeonDrawnFloor.EdgeCells * 2;
            FillCells(g, new Rectangle(DungeonDrawnFloor.EdgeCells, DungeonDrawnFloor.EdgeCells, DugSize, DugSize), RockColor);
            DrawGrid(g, RockGridColor, HeavyRockGridColor);
            for (int Y = 0; Y < DungeonDrawnFloor.Size; Y++)
            {
                for (int X = 0; X < DungeonDrawnFloor.Size; X++)
                {
                    DrawCell(g, Drawn, new Point(X, Y));
                }
            }

            DrawGrid(g, GridColor, HeavyGridColor);
            foreach (DungeonDrawnMark FloorMark in Drawn.ListMark)
            {
                DrawMark(g, FloorMark.Kind, GetBounds(FloorMark.Cell));
            }
        }

        void DrawCell(CustomSpriteBatch g, DungeonDrawnFloor Drawn, Point Cell)
        {
            DungeonDrawnFloor.Grounds Ground = Drawn.GetGround(Cell);
            if (Ground == DungeonDrawnFloor.Grounds.Rock)
            {
                return;
            }

            Color GroundColor = HallColor;
            int RoomId = Drawn.GetRoomId(Cell);
            if (RoomId >= 0)
            {
                GroundColor = Drawn.ListRoom[RoomId].Theme.SheetColor;
            }

            Rectangle Bounds = GetBounds(Cell);
            if (Ground == DungeonDrawnFloor.Grounds.Raised)
            {
                GroundColor = Color.Lerp(GroundColor, Color.White, 0.35f);
            }

            WorldEditorUI.Fill(g, Bounds, GroundColor);
            if (Ground == DungeonDrawnFloor.Grounds.Step)
            {
                DrawSteps(g, Drawn, Cell, Color.Lerp(GroundColor, Color.White, 0.6f));
            }
        }

        // Stripes across the way up.
        void DrawSteps(CustomSpriteBatch g, DungeonDrawnFloor Drawn, Point Cell, Color StripeColor)
        {
            Rectangle Bounds = GetBounds(Cell);
            bool ClimbsAlongX = IsRaised(Drawn, Cell + new Point(1, 0)) || IsRaised(Drawn, Cell + new Point(-1, 0));
            int Thickness = Math.Max(1, CellSize / 8);
            for (int S = 0; S < StepStripeCount; S++)
            {
                int Shift = (S * 2 + 1) * CellSize / (StepStripeCount * 2) - Thickness / 2;
                Rectangle Stripe = new Rectangle(Bounds.X, Bounds.Y + Shift, CellSize, Thickness);
                if (ClimbsAlongX)
                {
                    Stripe = new Rectangle(Bounds.X + Shift, Bounds.Y, Thickness, CellSize);
                }

                WorldEditorUI.Fill(g, Stripe, StripeColor);
            }
        }

        static bool IsRaised(DungeonDrawnFloor Drawn, Point Cell)
        {
            return DungeonDrawnFloor.IsInside(Cell) && Drawn.GetGround(Cell) == DungeonDrawnFloor.Grounds.Raised;
        }

        void DrawGrid(CustomSpriteBatch g, Color LineColor, Color HeavyLineColor)
        {
            if (CellSize < LeastGridCell)
            {
                return;
            }

            Point Start = Corner + new Point(DungeonDrawnFloor.EdgeCells * CellSize);
            int Length = CellSize * (DungeonDrawnFloor.Size - DungeonDrawnFloor.EdgeCells * 2);
            for (int L = DungeonDrawnFloor.EdgeCells; L <= DungeonDrawnFloor.Size - DungeonDrawnFloor.EdgeCells; L++)
            {
                Color ShownColor = LineColor;
                if (L % HeavyLineSpacing == 0)
                {
                    ShownColor = HeavyLineColor;
                }

                WorldEditorUI.Fill(g, new Rectangle(Corner.X + L * CellSize, Start.Y, 1, Length), ShownColor);
                WorldEditorUI.Fill(g, new Rectangle(Start.X, Corner.Y + L * CellSize, Length, 1), ShownColor);
            }
        }

        // Each one across its hall, on the side it closes off.
        public void DrawGates(CustomSpriteBatch g, List<DungeonGate> ListGate)
        {
            float Thickness = Math.Max(2f, CellSize * GateLineShare);
            foreach (DungeonGate HungGate in ListGate)
            {
                Vector2 Outward = DungeonSides.GetOutward(HungGate.ClosedSide).ToVector2();
                Vector2 Along = DungeonGate.GetAlong(HungGate.ClosedSide).ToVector2();
                Vector2 Middle = Corner.ToVector2() + (HungGate.GetMiddle() / DungeonKit.CellSize + Outward * 0.5f) * CellSize;
                Vector2 Size = Along * HungGate.CellCount * CellSize + new Vector2(MathF.Abs(Outward.X), MathF.Abs(Outward.Y)) * Thickness;
                g.Draw(GameScreen.sprPixel, Middle, null, GateColor, 0f, new Vector2(0.5f), Size, SpriteEffects.None, 0f);
            }
        }

        // The walls the way they will stand, rounded and slanted.
        public void DrawWalls(CustomSpriteBatch g, List<DungeonWallRun> ListWall)
        {
            float Thickness = Math.Max(1f, CellSize * WallLineShare);
            foreach (DungeonWallRun Wall in ListWall)
            {
                Vector2 Start = Corner.ToVector2() + Wall.Start / DungeonKit.CellSize * CellSize;
                Vector2 Span = (Wall.End - Wall.Start) / DungeonKit.CellSize * CellSize;
                Vector2 Size = new Vector2(Span.Length() + 1f, Thickness);
                g.Draw(GameScreen.sprPixel, Start, null, WallColor, MathF.Atan2(Span.Y, Span.X), new Vector2(0f, 0.5f), Size, SpriteEffects.None, 0f);
            }
        }

        public void TintCells(CustomSpriteBatch g, IEnumerable<Point> ListCell, Color Tint)
        {
            foreach (Point Cell in ListCell)
            {
                WorldEditorUI.Fill(g, GetBounds(Cell), Tint);
            }
        }

        public static void DrawMark(CustomSpriteBatch g, DungeonDrawnMark.Kinds Kind, Rectangle Bounds)
        {
            switch (Kind)
            {
                case DungeonDrawnMark.Kinds.StairsUp:
                    DrawMarkPart(g, Bounds, 0.1f, 0.65f, 0.27f, 0.25f, Color.Gold);
                    DrawMarkPart(g, Bounds, 0.37f, 0.4f, 0.26f, 0.5f, Color.Gold);
                    DrawMarkPart(g, Bounds, 0.63f, 0.1f, 0.27f, 0.8f, Color.Gold);
                    break;

                case DungeonDrawnMark.Kinds.StairsDown:
                    DrawMarkPart(g, Bounds, 0.1f, 0.1f, 0.27f, 0.8f, Color.DarkOrange);
                    DrawMarkPart(g, Bounds, 0.37f, 0.4f, 0.26f, 0.5f, Color.DarkOrange);
                    DrawMarkPart(g, Bounds, 0.63f, 0.65f, 0.27f, 0.25f, Color.DarkOrange);
                    break;

                case DungeonDrawnMark.Kinds.Chest:
                    DrawMarkPart(g, Bounds, 0.1f, 0.2f, 0.8f, 0.6f, new Color(104, 62, 26));
                    DrawMarkPart(g, Bounds, 0.1f, 0.2f, 0.8f, 0.24f, new Color(214, 150, 60));
                    DrawMarkPart(g, Bounds, 0.4f, 0.4f, 0.2f, 0.24f, Color.Gold);
                    break;

                case DungeonDrawnMark.Kinds.Creatures:
                    DrawPerson(g, Bounds, 0.05f, new Color(226, 70, 60));
                    DrawPerson(g, Bounds, 0.55f, new Color(226, 70, 60));
                    break;

                case DungeonDrawnMark.Kinds.Captive:
                    DrawPerson(g, Bounds, 0.3f, Color.Cyan);
                    DrawMarkPart(g, Bounds, 0.05f, 0.05f, 0.12f, 0.9f, Color.Cyan);
                    DrawMarkPart(g, Bounds, 0.83f, 0.05f, 0.12f, 0.9f, Color.Cyan);
                    break;

                case DungeonDrawnMark.Kinds.Gate:
                    DrawMarkPart(g, Bounds, 0.12f, 0.1f, 0.12f, 0.8f, GateColor);
                    DrawMarkPart(g, Bounds, 0.44f, 0.1f, 0.12f, 0.8f, GateColor);
                    DrawMarkPart(g, Bounds, 0.76f, 0.1f, 0.12f, 0.8f, GateColor);
                    DrawMarkPart(g, Bounds, 0.05f, 0.25f, 0.9f, 0.12f, GateColor);
                    DrawMarkPart(g, Bounds, 0.05f, 0.6f, 0.9f, 0.12f, GateColor);
                    break;

                case DungeonDrawnMark.Kinds.Key:
                    DrawMarkPart(g, Bounds, 0.05f, 0.3f, 0.35f, 0.4f, KeyColor);
                    DrawMarkPart(g, Bounds, 0.4f, 0.43f, 0.55f, 0.14f, KeyColor);
                    DrawMarkPart(g, Bounds, 0.62f, 0.57f, 0.1f, 0.18f, KeyColor);
                    DrawMarkPart(g, Bounds, 0.83f, 0.57f, 0.12f, 0.22f, KeyColor);
                    break;

                case DungeonDrawnMark.Kinds.Fountain:
                    DrawMarkPart(g, Bounds, 0.05f, 0.6f, 0.9f, 0.32f, BasinColor);
                    DrawMarkPart(g, Bounds, 0.17f, 0.6f, 0.66f, 0.18f, WaterColor);
                    DrawMarkPart(g, Bounds, 0.42f, 0.08f, 0.16f, 0.52f, WaterColor);
                    DrawMarkPart(g, Bounds, 0.22f, 0.2f, 0.12f, 0.24f, WaterColor);
                    DrawMarkPart(g, Bounds, 0.66f, 0.2f, 0.12f, 0.24f, WaterColor);
                    break;

                default:
                    DrawPerson(g, Bounds, 0.3f, Color.LightGreen);
                    break;
            }
        }

        // A head over a body.
        static void DrawPerson(CustomSpriteBatch g, Rectangle Bounds, float Left, Color PersonColor)
        {
            DrawMarkPart(g, Bounds, Left + 0.08f, 0.12f, 0.24f, 0.24f, PersonColor);
            DrawMarkPart(g, Bounds, Left, 0.42f, 0.4f, 0.46f, PersonColor);
        }

        // Left, Top, Width and Height are shares of the bounds.
        static void DrawMarkPart(CustomSpriteBatch g, Rectangle Bounds, float Left, float Top, float Width, float Height, Color PartColor)
        {
            Vector2 Size = Bounds.Size.ToVector2();
            Point Start = Bounds.Location + (Size * new Vector2(Left, Top)).ToPoint();
            Point End = Bounds.Location + (Size * new Vector2(Left + Width, Top + Height)).ToPoint();
            WorldEditorUI.Fill(g, new Rectangle(Start.X, Start.Y, Math.Max(1, End.X - Start.X), Math.Max(1, End.Y - Start.Y)), PartColor);
        }

        void FillCells(CustomSpriteBatch g, Rectangle Cells, Color CellsColor)
        {
            WorldEditorUI.Fill(g, new Rectangle(Corner.X + Cells.X * CellSize, Corner.Y + Cells.Y * CellSize, Cells.Width * CellSize, Cells.Height * CellSize), CellsColor);
        }

        Rectangle GetBounds(Point Cell)
        {
            return new Rectangle(Corner.X + Cell.X * CellSize, Corner.Y + Cell.Y * CellSize, CellSize, CellSize);
        }
    }
}
