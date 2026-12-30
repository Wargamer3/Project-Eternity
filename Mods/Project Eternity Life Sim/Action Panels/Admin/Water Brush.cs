using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    internal sealed class WaterBrush : PathBrush
    {
        // How much a click changes the width of the gravel, and how wide it can be, in units.
        private const float GravelStep = 4f;
        private const float WidestGravel = 160f;

        internal readonly WaterPicker Picker;
        internal WaterLook Look;
        internal float LoadedRadius;
        WaterVolume Original;
        MapInfo LipChunk;
        // The last preset chosen in the profile cycle.
        int ProfileIndex;

        internal WaterBrush()
        {
            Picker = new WaterPicker();
        }

        internal static bool Uses(TerrainStroke Tool)
        {
            return Tool == TerrainStroke.Pool || Tool == TerrainStroke.River || Tool == TerrainStroke.Waterfall || Tool == TerrainStroke.Drain;
        }

        internal void Cancel()
        {
            ClearPoints();
            Picker.Selected = null;
            Original = null;
            LipChunk = null;
            LoadedRadius = 0f;
        }

        internal string Hint(TerrainStroke Tool)
        {
            if (Tool == TerrainStroke.Drain)
            {
                return "Click water to drain it. Authored rivers and pools drain as a whole. Generated water drains per chunk.";
            }
            if (Tool == TerrainStroke.River)
            {
                if (ListPoints.Count > 0)
                {
                    return "Click to extend   Drag a point   Shift+click inserts   C straight/curve   Backspace removes   Enter applies";
                }
                return "Click river points in flow order. Shift+click an existing river to edit it. C changes the next reach.";
            }
            if (Tool == TerrainStroke.Waterfall)
            {
                return "Click opposite upper and lower corners of the waterfall in the same chunk.";
            }
            return "Click inside a crater to fill it to the rim, or to the level of the water it opens onto. [ ] radius   Page Up/Down water level   L appearance";
        }

        internal void AdjustLevel(int Sign)
        {
            if (Selected >= 0)
            {
                Remember();
            }
            LevelOffset += Sign * 4f;
            if (Selected >= 0)
            {
                RiverPoint Point = ListPoints[Selected];
                Point.Position.Z += Sign * 4f;
                ListPoints[Selected] = Point;
            }
        }

        // Widens or narrows the gravel on the left bank, going down the river. Returns why it could not.
        public string AdjustLeftGravel(int Sign)
        {
            return AdjustGravel(new Vector2(Sign * GravelStep, 0f));
        }

        public string AdjustRightGravel(int Sign)
        {
            return AdjustGravel(new Vector2(0f, Sign * GravelStep));
        }

        // At the selected point, or all along the river when none is.
        private string AdjustGravel(Vector2 Change)
        {
            if (ListPoints.Count == 0)
            {
                return "Place a point of the river first, or Shift+click a river.";
            }

            Remember();
            for (int P = 0; P < ListPoints.Count; P++)
            {
                if (Selected < 0 || Selected == P)
                {
                    RiverPoint ChangedPoint = ListPoints[P];
                    ChangedPoint.Gravel = Vector2.Clamp(ChangedPoint.Gravel + Change, Vector2.Zero, new Vector2(WidestGravel));
                    ListPoints[P] = ChangedPoint;
                }
            }

            return "";
        }

        // Takes the next water preset's look and curve. Returns it so the Terrain tab takes its radius.
        internal WaterProfile TakeNextProfile()
        {
            ProfileIndex = (ProfileIndex + 1) % WaterProfile.ListProfiles.Count;
            WaterProfile Profile = WaterProfile.ListProfiles[ProfileIndex];
            Look = Profile.Look;
            Curved = Profile.Curved;
            return Profile;
        }

        // The preset that has the current radius, look and curve, or Custom.
        internal string GetProfileLabel(float Radius)
        {
            foreach (WaterProfile Profile in WaterProfile.ListProfiles)
            {
                if (Profile.Radius == Radius && Profile.Look == Look && Profile.Curved == Curved)
                {
                    return "Profile: " + Profile.Name;
                }
            }
            return "Profile: Custom";
        }

        // The width, and for a river draft its fall, any rise against the flow, its lowest bank above the water and its deepest water.
        internal void AddReadout(List<string> ListLines, TerrainStroke Tool, float Radius)
        {
            ListLines.Add("Width " + PathReadout.GetLength(Radius * 2f));
            if (Tool != TerrainStroke.River || ListPoints.Count < 2)
            {
                return;
            }

            Vector2 ShownGravel = ListPoints[Math.Max(0, Selected)].Gravel;
            ListLines.Add("Gravel " + PathReadout.GetLength(ShownGravel.X) + " left, " + PathReadout.GetLength(ShownGravel.Y) + " right");
            RiverCourse Route = new RiverCourse(Guid.Empty, ListPoints, 0f, Radius);
            float Length = 0f;
            float LowestBank = float.MaxValue;
            float DeepestWater = 0f;
            for (int S = 0; S < Route.ListSamples.Count; S++)
            {
                Vector3 Center = Route.ListSamples[S];
                if (S > 0)
                {
                    Vector3 Previous = Route.ListSamples[S - 1];
                    Length += Vector2.Distance(new Vector2(Previous.X, Previous.Y), new Vector2(Center.X, Center.Y));
                }
                Vector3 Along = Route.ListSamples[Math.Min(Route.ListSamples.Count - 1, S + 1)] - Route.ListSamples[Math.Max(0, S - 1)];
                Vector2 Side = new Vector2(-Along.Y, Along.X);
                if (Side.LengthSquared() < .0001f)
                {
                    continue;
                }
                Side = Vector2.Normalize(Side) * Radius;
                Vector2 Site = new Vector2(Center.X, Center.Y);
                float Left;
                float Right;
                float Bed;
                if (PathReadout.SampleGround(Site + Side, out Left) && PathReadout.SampleGround(Site - Side, out Right))
                {
                    LowestBank = Math.Min(LowestBank, Math.Min(Left, Right) - Center.Z);
                }
                if (PathReadout.SampleGround(Site, out Bed))
                {
                    DeepestWater = Math.Max(DeepestWater, Center.Z - Bed);
                }
            }

            float Drop = ListPoints[0].Position.Z - ListPoints[ListPoints.Count - 1].Position.Z;
            ListLines.Add("Fall " + Drop.ToString("0.#") + " over " + PathReadout.GetLength(Length));
            for (int P = 1; P < ListPoints.Count; P++)
            {
                if (ListPoints[P].Position.Z > ListPoints[P - 1].Position.Z + .01f)
                {
                    ListLines.Add("Rises against the flow at point " + (P + 1));
                    break;
                }
            }
            if (LowestBank == float.MaxValue)
            {
                ListLines.Add("Banks are outside loaded ground");
            }
            else if (LowestBank < 0f)
            {
                ListLines.Add("Spills over a bank by " + (-LowestBank).ToString("0.#"));
            }
            else
            {
                ListLines.Add("Lowest bank " + LowestBank.ToString("0.#") + " above water");
            }
            ListLines.Add("Deepest water " + DeepestWater.ToString("0.#"));
        }

        internal void NextLook()
        {
            Look = Enum.GetValues<WaterLook>()[(Convert.ToInt32(Look) + 1) % Enum.GetValues<WaterLook>().Length];
        }

        // Reach is how far the water goes from there.
        Vector3 Position(TerrainStroke Tool, ChunkSurfaceHit Hit, float Reach)
        {
            Vector3 Point = CursorGround.From(Hit.WorldPosition);
            if (Tool == TerrainStroke.Waterfall)
            {
                return Point;
            }
            if (OpenWater.Find(WorldStream.Slot, new Vector2(Point.X, Point.Y), Reach, out float OpenLevel, out _))
            {
                // Two waters that touch are a single one.
                Point.Z = OpenLevel;
                return Point;
            }
            if (Tool == TerrainStroke.Pool && Hit.Chunk.Heights != null && Hit.Chunk.Heights.Excavation != null)
            {
                HeightField Field = Hit.Chunk.Heights;
                Vector3 Local = Hit.LocalPosition;
                if (Field.Sample(Local.X, Local.Z, out float Rim, out _, out _) && Rim - Local.Y > 2f && Field.Excavation.GetDensity(Field, new Vector3(Local.X, Rim - 1f, Local.Z)) > 0f)
                {
                    // Keep the default waterline just inside the uncut bank.
                    Point.Z = Rim - 1f + LevelOffset;
                    return Point;
                }
            }
            Point.Z += 4f + LevelOffset;
            return Point;
        }

        static float GetReach(TerrainStroke Tool, float Radius)
        {
            if (Tool == TerrainStroke.Pool)
            {
                return Radius;
            }

            return 0f;
        }

        internal string Click(TerrainStroke Tool, ChunkSurfaceHit Hit, float Radius, WorldEditHistory History, bool Shift, Point Pointer, Viewport Pane, Matrix Camera, Matrix Lens)
        {
            if (Hit.Chunk.Heights == null)
            {
                return "Choose terrain with a height field.";
            }
            if (Tool == TerrainStroke.Drain)
            {
                if (Picker.Selected == null)
                {
                    return "Click the water surface to drain it.";
                }
                WaterEdit Drain = new WaterEdit(WorldStream.Slot, Hit.Chunk, Picker.Selected);
                if (!Drain.Switch())
                {
                    return "This body of water has changed.";
                }
                AddWithBanks(History, "Drain", new List<WorldEdit> { Drain }, Drain.GetCells());
                Cancel();
                return "Water drained.";
            }
            Vector3 At = Position(Tool, Hit, GetReach(Tool, Radius));
            if (Tool == TerrainStroke.Pool)
            {
                WaterVolume Pool = WaterPlace.MakePool(At, Look);
                if (OpenWater.Find(WorldStream.Slot, new Vector2(At.X, At.Y), Radius, out _, out WaterLook OpenLook))
                {
                    Pool.Look = OpenLook;
                }
                Pool.Kind = WaterKind.Basin;
                Pool.Radius = Radius;
                Pool.Width = Radius * 2f;
                Pool.Depth = Math.Max(WaterPlace.Depth, At.Z - Hit.WorldPosition.Y + Radius);
                return Commit(null, Pool, History, "Pool");
            }
            if (Tool == TerrainStroke.Waterfall)
            {
                if (ListPoints.Count == 0)
                {
                    ListPoints.Add(new RiverPoint(At, false));
                    LipChunk = Hit.Chunk;
                    return "Click the opposite corner at a different height. Esc cancels.";
                }
                if (LipChunk.ChunkX != Hit.Chunk.ChunkX || LipChunk.ChunkZ != Hit.Chunk.ChunkZ)
                {
                    return "Choose both waterfall corners in the same chunk.";
                }
                WaterVolume Fall = WaterPlace.MakeWaterfall(ListPoints[0].Position, At, Look);
                if (Fall == null)
                {
                    return "The waterfall needs both width and height.";
                }
                return Commit(null, Fall, History, "Waterfall");
            }
            if (Shift && ListPoints.Count == 0)
            {
                WaterVolume Water = Picker.Selected;
                if (Water != null && Water.Course != null)
                {
                    Original = WaterEdit.Offset(Water, CursorGround.From(ChunkOrigin.Shift(Hit.Chunk)), 0f);
                    ListPoints.AddRange(Original.Course.ListPoints);
                    LoadedRadius = Water.Width * .5f;
                    Look = Water.Look;
                    return Hint(Tool);
                }
                return "Click inside a river drawn with this brush.";
            }
            return PlacePoint(At, Radius, Shift, Pointer, Pane, Camera, Lens, Hint(Tool));
        }

        internal void Drag(ChunkSurfaceHit Hit, Point Pointer)
        {
            DragPoint(Position(TerrainStroke.River, Hit, 0f), Pointer);
        }

        internal string Finish(float Radius, WorldEditHistory History)
        {
            if (ListPoints.Count < 2)
            {
                return "Place at least two points to finish the river.";
            }
            for (int P = 1; P < ListPoints.Count; P++)
            {
                if (Near(ListPoints[P - 1].Position, ListPoints[P].Position))
                {
                    return "Separate adjacent river points before applying.";
                }
            }
            WaterVolume River = WaterPlace.MakeRiver(ListPoints[0].Position, ListPoints[ListPoints.Count - 1].Position, Look, true);
            River.Kind = WaterKind.RiverPath;
            River.Width = Radius * 2f;
            River.Course = new RiverCourse(Guid.NewGuid(), new List<RiverPoint>(ListPoints), 0f, Radius);
            return CommitRiver(Original, River, History);
        }

        // The river digs its bed before its water fills it, both as one undo step. It lies at the level of the lakes it runs through.
        string CommitRiver(WaterVolume Before, WaterVolume DrawnRiver, WorldEditHistory History)
        {
            WorldSlot Slot = WorldStream.Slot;
            WaterVolume River = RiverMouths.GetLevelled(DrawnRiver, Lake.GetLakes(Slot, new List<Point>(WaterEdit.Chunks(Slot, DrawnRiver).Keys)));
            RiverBedEdit Bed = new RiverBedEdit(WorldStream.Slot, River);
            WaterEdit Water = new WaterEdit(WorldStream.Slot, Before, River, "River");
            if (!Bed.Switch())
            {
                return "The river bed could not be dug.";
            }
            if (!Water.Switch())
            {
                Bed.Switch();
                return "One of the affected chunks has changed. The water edit could not be applied.";
            }

            List<WorldEdit> ListEdit = new List<WorldEdit> { Bed, Water };
            ListEdit.AddRange(WaterShoreEdit.Follow(WorldStream.Slot, River));
            AddWithBanks(History, "River", ListEdit, Water.GetCells());
            Cancel();
            return "River applied.";
        }

        string Commit(WaterVolume Before, WaterVolume After, WorldEditHistory History, string Label)
        {
            WaterEdit Edit = new WaterEdit(WorldStream.Slot, Before, After, Label);
            if (!Edit.Switch())
            {
                return "One of the affected chunks has changed. The water edit could not be applied.";
            }
            List<WorldEdit> ListEdit = new List<WorldEdit> { Edit };
            List<Point> ListCell = Edit.GetCells();
            if (After.Kind == WaterKind.Basin)
            {
                LevelRivers(After, ListEdit, ListCell);
            }

            ListEdit.AddRange(WaterShoreEdit.Follow(WorldStream.Slot, After));
            AddWithBanks(History, Label, ListEdit, ListCell);
            Cancel();
            return Label + " applied.";
        }

        // Brings the rivers a new lake is set on to its level.
        static void LevelRivers(WaterVolume Basin, List<WorldEdit> ListEdit, List<Point> ListCell)
        {
            Lake NewLake = new Lake(WorldStream.Slot, Basin);
            foreach (WaterVolume River in RiverMouths.GetRivers(WorldStream.Slot, NewLake))
            {
                WaterVolume Levelled = RiverMouths.GetLevelled(River, new List<Lake> { NewLake });
                WaterEdit Levelling = new WaterEdit(WorldStream.Slot, River, Levelled, "River level");
                if (Levelling.Switch())
                {
                    ListEdit.Add(Levelling);
                    ListCell.AddRange(RiverMouths.GetChangedCells(WorldStream.Slot, River, Levelled));
                }
            }
        }

        // The banks of the rivers and the lakes follow the water, in the same undo step.
        static void AddWithBanks(WorldEditHistory History, string Label, List<WorldEdit> ListEdit, List<Point> ListCell)
        {
            ListEdit.AddRange(WaterBankEdit.Follow(WorldStream.Slot, ListCell));
            History.Add(new WorldEditGroup(Label, ListEdit));
        }

        internal void Draw(CustomSpriteBatch Batch, Viewport Pane, Matrix Camera, Matrix Lens, TerrainStroke Tool, bool Hover, bool InsertPoint, Point Pointer, ChunkSurfaceHit Hit, float Radius)
        {
            Color Ink = new Color(94, 213, 251);
            Vector3 At = Vector3.Zero;
            if (Hover)
            {
                At = Position(Tool, Hit, GetReach(Tool, Radius));
            }
            if (Tool == TerrainStroke.Drain && Hover && Picker.Selected != null)
            {
                WaterVolume Water = Picker.Selected;
                Vector3 Shift = CursorGround.From(ChunkOrigin.Shift(Hit.Chunk));
                Color Tint = Color.Salmon;
                if (Water.Course != null)
                {
                    List<Vector3> Path = Water.Course.ListSamples;
                    for (int P = 1; P < Path.Count; P++)
                    {
                        WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Path[P - 1] + Shift, Path[P] + Shift, Tint);
                    }
                }
                else if (Water.Kind == WaterKind.Pool || Water.Kind == WaterKind.Basin)
                {
                    WorldEditorUI.WorldCircle(Batch, Pane, Camera, Lens, Water.Start + Shift, Water.Radius, Tint);
                }
                else if (Water.Kind == WaterKind.Waterfall)
                {
                    Curtain(Batch, Pane, Camera, Lens, Water.Start + Shift, Water.End + Shift, Tint);
                }
                Mark(Batch, WorldEditorUI.WorldPixel(CursorGround.From(Hit.WorldPosition), Pane, Camera, Lens), Tint);
                return;
            }
            if (Tool == TerrainStroke.Pool && Hover)
            {
                WorldEditorUI.WorldCircle(Batch, Pane, Camera, Lens, At, Radius, Ink);
                WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, CursorGround.From(Hit.WorldPosition), At, Ink);
            }
            if (Tool == TerrainStroke.Waterfall && ListPoints.Count == 1 && Hover)
            {
                Vector3 Start = ListPoints[0].Position;
                if (Hit.Chunk != LipChunk || WaterPlace.MakeWaterfall(Start, At, Look) == null)
                {
                    Ink = Color.Salmon;
                }
                Curtain(Batch, Pane, Camera, Lens, Start, At, Ink);
            }
            if (Tool == TerrainStroke.River)
            {
                List<RiverPoint> Draft = new List<RiverPoint>(ListPoints);
                bool Extend = Hover && !Dragging && (Selected < 0 || InsertPoint);
                if (Extend && !InsertPoint)
                {
                    foreach (RiverPoint Point in ListPoints)
                    {
                        Vector3 Pixel = WorldEditorUI.WorldPixel(Point.Position, Pane, Camera, Lens);
                        if (Vector2.DistanceSquared(new Vector2(Pixel.X, Pixel.Y), Pointer.ToVector2()) <= 100f)
                        {
                            Extend = false;
                            break;
                        }
                    }
                    if (Extend && NearestMiddleHandle(Pointer, Pane, Camera, Lens, Radius) > 0)
                    {
                        Extend = false;
                    }
                }
                if (Extend)
                {
                    int Insert = Draft.Count;
                    if (InsertPoint && Draft.Count >= 2)
                    {
                        RiverCourse Existing = new RiverCourse(Guid.Empty, ListPoints, 0f, Radius);
                        Insert = Existing.NearestReach(new Vector2(At.X, At.Y));
                    }
                    Draft.Insert(Insert, new RiverPoint(At, Curved));
                }
                RiverCourse Route = new RiverCourse(Guid.Empty, Draft, 0f, Radius);
                Vector3 LastLeft = Vector3.Zero;
                Vector3 LastRight = Vector3.Zero;
                for (int S = 0; S < Route.ListSamples.Count; S++)
                {
                    Vector3 Center = Route.ListSamples[S];
                    Vector3 Along = Route.ListSamples[Math.Min(Route.ListSamples.Count - 1, S + 1)] - Route.ListSamples[Math.Max(0, S - 1)];
                    Vector3 Side = new Vector3(-Along.Y, Along.X, 0);
                    if (Side.LengthSquared() > .0001f)
                    {
                        Side.Normalize();
                    }
                    Vector3 Left = Center + Radius * Side;
                    Vector3 Right = Center - Radius * Side;
                    if (S > 0)
                    {
                        WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, LastLeft, Left, Ink);
                        WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, LastRight, Right, Ink);
                        WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Route.ListSamples[S - 1], Center, Color.LightBlue);
                    }
                    LastLeft = Left;
                    LastRight = Right;
                }
            }
            for (int P = 0; P < ListPoints.Count; P++)
            {
                Color Tint = Ink;
                if (P == Selected)
                {
                    Tint = Color.Gold;
                }
                Mark(Batch, WorldEditorUI.WorldPixel(ListPoints[P].Position, Pane, Camera, Lens), Tint);
            }
            if (Tool == TerrainStroke.River)
            {
                DrawHandles(Batch, Pane, Camera, Lens, Radius, Pointer, true);
            }
            if (Hover)
            {
                Mark(Batch, WorldEditorUI.WorldPixel(At, Pane, Camera, Lens), Color.White);
            }
        }

        static void Curtain(CustomSpriteBatch Batch, Viewport Pane, Matrix Camera, Matrix Lens, Vector3 Start, Vector3 At, Color Ink)
        {
            Vector3 Opposite = new Vector3(At.X, At.Y, Start.Z);
            Vector3 Bottom = new Vector3(Start.X, Start.Y, At.Z);
            WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Start, Opposite, Ink);
            WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Opposite, At, Ink);
            WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, At, Bottom, Ink);
            WorldEditorUI.WorldLine(Batch, Pane, Camera, Lens, Bottom, Start, Ink);
        }

        static void Mark(CustomSpriteBatch Batch, Vector3 Pixel, Color Ink)
        {
            if (Pixel.Z > 0 && Pixel.Z < 1)
            {
                WorldEditorUI.Fill(Batch, new Rectangle(Convert.ToInt32(Pixel.X) - 4, Convert.ToInt32(Pixel.Y) - 4, 9, 9), Ink);
            }
        }
    }
}
