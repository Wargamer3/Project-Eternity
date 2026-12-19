using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // Drawing and placing logic areas on the ground, the way weather zones are drawn: drag a rectangle corner to corner or a circle
    // from its center, click a new center, or redraw the boundary.
    sealed class LogicAreaTool
    {
        internal enum Modes { Select, Rectangle, Circle, Move, Reshape }

        internal Modes Mode;
        bool Drawing;
        Vector2 Start;
        Vector2 Pointer;
        float GroundHeight;

        internal LogicAreaTool()
        {
            Mode = Modes.Select;
        }

        internal void Cancel()
        {
            Mode = Modes.Select;
            Drawing = false;
        }

        internal void Aim(Vector3 Ground)
        {
            Pointer = new Vector2(Ground.X, Ground.Z);
            GroundHeight = Ground.Y;
        }

        internal Vector2 GetPointer()
        {
            return Pointer;
        }

        internal bool IsDrawing()
        {
            return Drawing;
        }

        internal void StartDrawing()
        {
            Start = Pointer;
            Drawing = true;
        }

        internal void StopDrawing()
        {
            Drawing = false;
        }

        // The shape being dragged out. A reshape keeps the kind of the area it redraws.
        internal ZoneShape GetOutline(ZoneShape.ZoneShapeTypes ReshapedType)
        {
            if (Mode == Modes.Circle || (Mode == Modes.Reshape && ReshapedType == ZoneShape.ZoneShapeTypes.Oval))
            {
                return new ZoneShape(ZoneShape.ZoneShapeTypes.Oval, Start, Vector2.Zero, Vector2.Distance(Start, Pointer));
            }
            return new ZoneShape(ZoneShape.ZoneShapeTypes.Rectangle, Vector2.Min(Start, Pointer), Vector2.Max(Start, Pointer) - Vector2.Min(Start, Pointer), 0f);
        }

        // The smallest area under the pointer, or -1.
        internal int GetAreaAtPointer(List<WorldArea> ListArea)
        {
            int Smallest = -1;
            for (int A = 0; A < ListArea.Count; A++)
            {
                if (Forecast.Contains(ListArea[A].Shape, Pointer.X, Pointer.Y, 0f, 0f)
                    && (Smallest < 0 || Forecast.AreaOf(ListArea[A].Shape, 0f, 0f) < Forecast.AreaOf(ListArea[Smallest].Shape, 0f, 0f)))
                {
                    Smallest = A;
                }
            }
            return Smallest;
        }

        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix View, Matrix Lens, List<WorldArea> ListArea, int SelectedArea)
        {
            for (int A = 0; A < ListArea.Count; A++)
            {
                Color Tint = Color.Orchid;
                if (A == SelectedArea)
                {
                    Tint = Color.LimeGreen;
                }
                GroundOutline.Draw(Batch, Pane, View, Lens, ListArea[A].Shape, GroundHeight, Tint);
            }
            if (Drawing)
            {
                ZoneShape.ZoneShapeTypes ReshapedType = ZoneShape.ZoneShapeTypes.Rectangle;
                if (SelectedArea >= 0)
                {
                    ReshapedType = ListArea[SelectedArea].Shape.ZoneShapeType;
                }
                GroundOutline.Draw(Batch, Pane, View, Lens, GetOutline(ReshapedType), GroundHeight, Color.Gold);
            }
        }
    }
}
