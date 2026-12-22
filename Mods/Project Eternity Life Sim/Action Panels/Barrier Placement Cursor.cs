using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The points a player places for the barrier of a spell, as it is cast or as a Sustain raises it: the two ends of a line, the points of a path, the center of a
    // ring, or blocks one by one, on the ground or higher. It gives the placement once it is complete and the barrier can stand there.
    public sealed class BarrierPlacementCursor
    {
        private static readonly Color PlacementColor = new Color(120, 200, 255, 200);

        private readonly OverworldEncounter Encounter;
        private readonly PlayerCharacter SpellUser;
        private readonly string SpellName;
        private readonly SpellBarrierForm Form;
        private readonly int RangeFeet;
        // The points placed so far, in the frame of the spell user's chunk.
        private readonly List<Vector3> ListPoint;
        private SpellBarrierForm.Shapes Shape;
        // The line lies flat between its two points, as a bridge or stairs, when its form can lie.
        private bool IsLaid;
        private Vector3 PointedPoint;
        private bool HasPointedPoint;
        // How far above the pointed ground a block floats.
        private int HeightFeet;

        public BarrierPlacementCursor(OverworldEncounter Encounter, PlayerCharacter SpellUser, string SpellName, SpellBarrierForm Form, int RangeFeet)
        {
            this.Encounter = Encounter;
            this.SpellUser = SpellUser;
            this.SpellName = SpellName;
            this.Form = Form;
            this.RangeFeet = RangeFeet;
            ListPoint = new List<Vector3>();
            Shape = Form.Shape;
        }

        public void Start()
        {
            ListPoint.Clear();
            HasPointedPoint = false;
            Shape = Form.Shape;
            IsLaid = false;
            HeightFeet = 0;
            // A bridge starts beneath the spell user's feet: only its other end is chosen.
            if (Form.Shape == SpellBarrierForm.Shapes.Bridge)
            {
                Shape = SpellBarrierForm.Shapes.Line;
                IsLaid = true;
                ListPoint.Add(SpellUser.Position);
            }

            Encounter.Fight.LastResult = GetPrompt();
        }

        public bool HasPlacedPoint()
        {
            return ListPoint.Count > 0 && Form.Shape != SpellBarrierForm.Shapes.Bridge;
        }

        public void TakeBackPoint()
        {
            ListPoint.RemoveAt(ListPoint.Count - 1);
            Encounter.Fight.LastResult = GetPrompt();
        }

        public void PointAt(Vector3 Point)
        {
            HasPointedPoint = true;
            PointedPoint = Point;
        }

        public bool IsPointing()
        {
            return HasPointedPoint;
        }

        // The pointed point, as high above the ground as the next block floats.
        public Vector3 GetPointedPoint()
        {
            return PointedPoint + Vector3.UnitZ * PracticeMath.ToUnits(HeightFeet);
        }

        // Goes to the other shape the spell allows, as a ring instead of a line.
        public void SwitchShape()
        {
            if (Form.AlternateShape == SpellBarrierForm.Shapes.None)
            {
                return;
            }

            ListPoint.Clear();
            if (Shape == Form.AlternateShape)
            {
                Shape = Form.Shape;
            }
            else
            {
                Shape = Form.AlternateShape;
            }

            IsLaid = false;
            Encounter.Fight.LastResult = GetPrompt();
        }

        // Lays the line flat, or stands it up again.
        public void SwitchLaid()
        {
            if (!Form.CanLieFlat)
            {
                return;
            }

            ListPoint.Clear();
            IsLaid = !IsLaid;
            Shape = Form.Shape;
            if (IsLaid)
            {
                Shape = SpellBarrierForm.Shapes.Line;
            }

            Encounter.Fight.LastResult = GetPrompt();
        }

        public void ChangeHeight(int StepFeet)
        {
            if (Shape == SpellBarrierForm.Shapes.Blocks && HeightFeet + StepFeet >= 0)
            {
                HeightFeet += StepFeet;
            }
        }

        // Places the pointed point: the center of a ring completes the barrier, as the end of a line or the last block does; a path takes it and waits for more. Null
        // while the barrier is incomplete, or when it can't stand there.
        public BarrierPlacement PlacePoint()
        {
            if (SpellBarrierForm.IsAroundPoint(Shape))
            {
                List<Vector3> ListCenter = new List<Vector3>();
                ListCenter.Add(PointedPoint);
                return GetStandingPlacement(new BarrierPlacement(CombatFrame.FrameOf(SpellUser), Shape, ListCenter, false));
            }

            if (Shape == SpellBarrierForm.Shapes.Blocks)
            {
                return PlaceBlock();
            }

            if (ListPoint.Count == 0)
            {
                ListPoint.Add(PointedPoint);
                Encounter.Fight.LastResult = GetPrompt();
                return null;
            }

            ListPoint.Add(GetReachedPoint());
            if (Shape == SpellBarrierForm.Shapes.Line)
            {
                BarrierPlacement LinePlacement = GetStandingPlacement(new BarrierPlacement(CombatFrame.FrameOf(SpellUser), Shape, ListPoint, IsLaid));
                ListPoint.RemoveAt(ListPoint.Count - 1);
                return LinePlacement;
            }

            Encounter.Fight.LastResult = GetPrompt();
            return null;
        }

        private BarrierPlacement PlaceBlock()
        {
            ListPoint.Add(GetPointedPoint());
            BarrierPlacement BlockPlacement = GetStandingPlacement(new BarrierPlacement(CombatFrame.FrameOf(SpellUser), Shape, ListPoint, false));
            if (BlockPlacement == null)
            {
                ListPoint.RemoveAt(ListPoint.Count - 1);
                return null;
            }

            if (ListPoint.Count == Form.MaxBlocks)
            {
                return BlockPlacement;
            }

            Encounter.Fight.LastResult = GetPrompt();
            return null;
        }

        // Ends a path at its last point, or stops at the blocks placed. Null when there are too few, or when the barrier can't stand there.
        public BarrierPlacement FinishPoints()
        {
            bool IsFinishedPath = Shape == SpellBarrierForm.Shapes.Path && ListPoint.Count >= 2;
            if (!IsFinishedPath && (Shape != SpellBarrierForm.Shapes.Blocks || ListPoint.Count == 0))
            {
                return null;
            }

            return GetStandingPlacement(new BarrierPlacement(CombatFrame.FrameOf(SpellUser), Shape, ListPoint, false));
        }

        // The placement, or null when the barrier can't stand there.
        private BarrierPlacement GetStandingPlacement(BarrierPlacement Placement)
        {
            // A line laid flat narrows to the open space, as a bridge across an alley.
            if (Placement.IsLaid && Form.NeedsOpenSpace)
            {
                Placement = BarrierPlacementRules.FitLaidWidth(Encounter.Fight, Form, Placement);
            }

            string PlacementError = BarrierPlacementRules.GetPlacementError(Encounter.Fight, SpellUser, Form, Placement, RangeFeet);
            if (PlacementError.Length > 0)
            {
                Encounter.Fight.LastResult = "It can't stand there: " + PlacementError;
                return null;
            }

            return Placement;
        }

        // The pointed point, brought back along its direction so the line or the path is no longer than the barrier can be: along the ground, or from end to end
        // for a line laid flat.
        private Vector3 GetReachedPoint()
        {
            Vector3 Last = ListPoint[ListPoint.Count - 1];
            float LengthLeft = PracticeMath.ToUnits(Form.MaxLengthFeet) - new BarrierPlacement(CombatFrame.FrameOf(SpellUser), Shape, ListPoint, IsLaid).GetLengthUnits();
            Vector3 Step = PointedPoint - Last;
            float StepLength = new Vector2(Step.X, Step.Y).Length();
            if (IsLaid)
            {
                StepLength = Step.Length();
            }

            if (StepLength <= LengthLeft || StepLength < .01f)
            {
                return PointedPoint;
            }

            return Last + Step * (LengthLeft / StepLength);
        }

        // Shows the barrier where it would stand: the points placed and the pointed one, the ring around the pointed center, or the blocks.
        public void AddPreview(NavMapGameManager MapManager)
        {
            Vector3 Shift = ChunkOrigin.Shift(CombatFrame.FrameOf(SpellUser));
            if (Shape == SpellBarrierForm.Shapes.Square)
            {
                AddSquare(MapManager, PointedPoint, PracticeMath.ToUnits(Form.RadiusFeet), Shift, PlacementColor);
                return;
            }

            if (Shape == SpellBarrierForm.Shapes.Blocks)
            {
                foreach (Vector3 BlockPoint in ListPoint)
                {
                    AddBlock(MapManager, BlockPoint, Form.SectionLengthFeet, Shift, PlacementColor);
                }

                AddBlock(MapManager, GetPointedPoint(), Form.SectionLengthFeet, Shift, PlacementColor);
                return;
            }

            if (SpellBarrierForm.IsAroundPoint(Shape))
            {
                MapManager.AddGroundRing(ChunkOrigin.ModelWorld(PointedPoint, Shift), PracticeMath.ToUnits(Form.RadiusFeet), 3f, PlacementColor);
                return;
            }

            List<Vector3> ListPreview = new List<Vector3>();
            foreach (Vector3 Point in ListPoint)
            {
                ListPreview.Add(ChunkOrigin.ModelWorld(Point, Shift));
            }

            if (ListPoint.Count > 0)
            {
                ListPreview.Add(ChunkOrigin.ModelWorld(GetReachedPoint(), Shift));
            }

            MapManager.AddGroundPath(ListPreview, 3f, PlacementColor);
        }

        // The foot and the top of a block, around the middle of its foot.
        public static void AddBlock(NavMapGameManager MapManager, Vector3 Foot, int SideFeet, Vector3 Shift, Color BlockColor)
        {
            AddSquare(MapManager, Foot, PracticeMath.ToUnits(SideFeet) * .5f, Shift, BlockColor);
            AddSquare(MapManager, Foot + Vector3.UnitZ * PracticeMath.ToUnits(SideFeet), PracticeMath.ToUnits(SideFeet) * .5f, Shift, BlockColor);
        }

        private static void AddSquare(NavMapGameManager MapManager, Vector3 Center, float HalfSideUnits, Vector3 Shift, Color SquareColor)
        {
            List<Vector3> ListSquare = new List<Vector3>();
            ListSquare.Add(ChunkOrigin.ModelWorld(Center + new Vector3(-HalfSideUnits, -HalfSideUnits, 0f), Shift));
            ListSquare.Add(ChunkOrigin.ModelWorld(Center + new Vector3(HalfSideUnits, -HalfSideUnits, 0f), Shift));
            ListSquare.Add(ChunkOrigin.ModelWorld(Center + new Vector3(HalfSideUnits, HalfSideUnits, 0f), Shift));
            ListSquare.Add(ChunkOrigin.ModelWorld(Center + new Vector3(-HalfSideUnits, HalfSideUnits, 0f), Shift));
            ListSquare.Add(ListSquare[0]);
            MapManager.AddGroundPath(ListSquare, 3f, SquareColor);
        }

        private string GetPrompt()
        {
            string Prompt;
            if (Shape == SpellBarrierForm.Shapes.Blocks)
            {
                Prompt = "Place up to " + Form.MaxBlocks + " blocks of " + SpellName + " within " + RangeFeet + " feet, " + ListPoint.Count
                    + " placed. Page Up / Page Down changes the height; Space raises them.";
            }
            else if (SpellBarrierForm.IsAroundPoint(Shape))
            {
                Prompt = "Choose the center of " + SpellName + ", " + Form.RadiusFeet + " feet out from it, within " + RangeFeet + " feet.";
            }
            else if (ListPoint.Count == 0)
            {
                Prompt = "Choose where " + SpellName + " starts, within " + RangeFeet + " feet.";
            }
            else if (Shape == SpellBarrierForm.Shapes.Path)
            {
                Prompt = "Choose the next point of the path, up to " + Form.MaxLengthFeet + " feet in all; Space raises it.";
            }
            else if (Form.Shape == SpellBarrierForm.Shapes.Bridge)
            {
                Prompt = "Choose where " + SpellName + " leads, up to " + Form.MaxLengthFeet + " feet away and no steeper than " + Form.MaxTiltDegrees + " degrees.";
            }
            else if (IsLaid)
            {
                Prompt = "Choose where the flat wall ends, up to " + Form.MaxLengthFeet + " feet away, higher or lower for stairs.";
            }
            else
            {
                Prompt = "Choose where it ends, up to " + Form.MaxLengthFeet + " feet away.";
            }

            if (Form.CanLieFlat)
            {
                Prompt += " L: lay it flat or stand it up.";
            }

            if (Form.AlternateShape != SpellBarrierForm.Shapes.None)
            {
                Prompt += " Tab: " + Form.Shape.ToString().ToLowerInvariant() + " or " + Form.AlternateShape.ToString().ToLowerInvariant() + ".";
            }

            return Prompt;
        }
    }
}
