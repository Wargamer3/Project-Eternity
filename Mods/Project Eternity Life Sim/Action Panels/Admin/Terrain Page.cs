using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // The world editor's Terrain tab: one brush at a time, either a stroke held over the ground, a dig, or a road or water draft
    // built point by point and applied as one edit.
    internal sealed class TerrainPage
    {
        internal TerrainStroke Brush;
        internal float Radius;
        internal readonly ExcavationBrush DigBrush;
        internal readonly WaterBrush Water;
        internal readonly RoadBrush Roads;
        // The falloff, strength, masks, level and paint mix of the held brushes.
        internal readonly TerrainBrushSettings BrushSettings;
        // Alt is held, so a click samples the level instead of brushing.
        bool AltHeld;
        // The held stroke, until the button is released.
        WorldTerrainStroke Stroke;
        // The held stroke of the ground brush, which paints cells of its own instead of the samples of the terrain.
        private GroundPaintStroke PaintStroke;
        // The stroke changed the ground at least once, so releasing it adds an undo step.
        bool Painted;
        // Time since the stroke last stamped, so it stamps at a steady rate.
        float BrushTime;

        // How close together the Detail tool puts the ground samples, in units.
        internal float DetailSpacing;
        // The closest samples it gives: a chunk then holds 16 times as many as with the usual 8 metres.
        const float FinestDetail = 64f;
        private const float WidestPaint = 20f * PracticeMath.UnitsPerMeter;
        // How much of the ground a held brush paints in a second.
        private const float PaintRate = 8f;

        internal TerrainPage()
        {
            DetailSpacing = FinestDetail;
            Radius = 28f;
            DigBrush = new ExcavationBrush();
            Water = new WaterBrush();
            Roads = new RoadBrush();
            BrushSettings = new TerrainBrushSettings();
        }

        internal static string GetName(TerrainStroke Tool)
        {
            if (Tool == TerrainStroke.EditRoad)
            {
                return "Edit road";
            }
            if (Tool == TerrainStroke.Road)
            {
                return "Draw road";
            }
            if (Tool == TerrainStroke.Mix)
            {
                return "Paint mix";
            }
            if (Tool == TerrainStroke.Detail)
            {
                return "Ground detail";
            }
            if (Tool == TerrainStroke.Paint)
            {
                return "Paint ground";
            }
            return Tool.ToString();
        }

        internal static void AddRows(List<string> ListRows, string Search)
        {
            foreach (TerrainStroke Tool in Enum.GetValues<TerrainStroke>())
            {
                string ToolName = GetName(Tool);
                if (ToolName.IndexOf(Search, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    ListRows.Add(ToolName);
                }
            }
        }

        internal string GetSelectedRow()
        {
            return GetName(Brush);
        }

        // Takes the brush named by the row, drops any draft of the previous one, and says how to use it.
        internal string Choose(string Row)
        {
            if (Row == GetName(TerrainStroke.EditRoad))
            {
                Brush = TerrainStroke.EditRoad;
            }
            else if (Row == GetName(TerrainStroke.Road))
            {
                Brush = TerrainStroke.Road;
            }
            else if (Row == GetName(TerrainStroke.Mix))
            {
                Brush = TerrainStroke.Mix;
            }
            else if (Row == GetName(TerrainStroke.Detail))
            {
                Brush = TerrainStroke.Detail;
            }
            else if (Row == GetName(TerrainStroke.Paint))
            {
                Brush = TerrainStroke.Paint;
            }
            else
            {
                Brush = Enum.Parse<TerrainStroke>(Row);
            }

            Roads.Cancel();
            Roads.Editing = Brush == TerrainStroke.EditRoad;
            Roads.SetCrossing(RoadCrossing.CrossingKinds.Automatic);
            if (Brush == TerrainStroke.Bridge)
            {
                Roads.SetCrossing(RoadCrossing.CrossingKinds.Bridge);
            }
            else if (Brush == TerrainStroke.Ford)
            {
                Roads.SetCrossing(RoadCrossing.CrossingKinds.Ford);
            }
            DigBrush.Cancel();
            Water.Cancel();
            AdjustRadius(0f);
            return GetHint();
        }

        internal string GetHint()
        {
            if (RoadBrush.Uses(Brush))
            {
                if (Roads.Crossing != RoadCrossing.CrossingKinds.Automatic)
                {
                    return RoadBrush.BankHint;
                }
                if (Brush == TerrainStroke.EditRoad)
                {
                    if (Roads.Selection == null)
                    {
                        return RoadBrush.PickHint;
                    }
                    return RoadBrush.EditHint;
                }
                return RoadBrush.Hint;
            }
            if (WaterBrush.Uses(Brush))
            {
                return Water.Hint(Brush);
            }
            if (Brush == TerrainStroke.Crater)
            {
                return "Click the terrain to carve a crater.  [ ] radius";
            }
            if (Brush == TerrainStroke.Tunnel)
            {
                return "Click the ground at the entrance, then aim into the hill.  [ ] radius";
            }
            if (Brush == TerrainStroke.Cavern)
            {
                return "Click a hillside or the ground to dig an entrance, a passage and a chamber; click the end of a tunnel to dig only the chamber.  [ ] radius";
            }
            if (Brush == TerrainStroke.Detail)
            {
                return "Click a chunk to give its ground a point every " + GetDetailMeters() + " m. Shift+click takes the 9 around.  [ ] distance";
            }
            if (Brush == TerrainStroke.Paint)
            {
                return "Hold left mouse to paint " + BrushSettings.Ground.GetPaintLabel().ToLowerInvariant() + ". The regions of the Environment tab show under what is erased.  [ ] radius";
            }
            return "Hold left mouse to brush the terrain. Alt+click samples the level.  [ ] radius";
        }

        // The brushes held over the ground, which use the falloff, strength, masks and level.
        internal static bool UsesBrushSettings(TerrainStroke Tool)
        {
            return Tool != TerrainStroke.Detail && Tool != TerrainStroke.Crater && Tool != TerrainStroke.Tunnel && Tool != TerrainStroke.Cavern && !RoadBrush.Uses(Tool) && !WaterBrush.Uses(Tool);
        }

        // Digging is limited by what TerrainDigging can carve, and a tunnel must stay wide enough to walk through.
        internal void AdjustRadius(float Change)
        {
            if (Brush == TerrainStroke.Detail)
            {
                AdjustDetail(Change);
                return;
            }
            float Minimum = 4f;
            float Maximum = 124f;
            if (Brush == TerrainStroke.Paint)
            {
                Maximum = WidestPaint;
            }
            if (Brush == TerrainStroke.Cavern)
            {
                Minimum = ExcavationBrush.MinCavernRadius;
                Maximum = TerrainDigging.MaxRadius;
            }
            else if (IsDigging())
            {
                Maximum = ExcavationBrush.MaxTunnelRadius;
                if (Brush == TerrainStroke.Tunnel)
                {
                    Minimum = ExcavationBrush.WalkingRadius();
                }
            }
            Radius = Math.Clamp(Radius + Change, Minimum, Maximum);
        }

        void AdjustDetail(float Change)
        {
            float Widest = FinestDetail;
            if (WorldStream.Slot != null)
            {
                Widest = WorldStream.Slot.Spacing;
            }

            if (Change < 0f)
            {
                DetailSpacing *= .5f;
            }
            else if (Change > 0f)
            {
                DetailSpacing *= 2f;
            }

            DetailSpacing = Math.Clamp(DetailSpacing, FinestDetail, Widest);
        }

        internal float GetDetailMeters()
        {
            return DetailSpacing / PracticeMath.UnitsPerMeter;
        }

        // The chunk under the pointer, and the ones around it with Shift.
        static List<Point> GetChunkCells(ChunkSurfaceHit Hit, bool Shift)
        {
            int Reach = 0;
            if (Shift)
            {
                Reach = 1;
            }

            List<Point> ListCell = new List<Point>();
            for (int Z = -Reach; Z <= Reach; Z++)
            {
                for (int X = -Reach; X <= Reach; X++)
                {
                    ListCell.Add(new Point(Hit.Chunk.ChunkX + X, Hit.Chunk.ChunkZ + Z));
                }
            }

            return ListCell;
        }

        string ChangeDetail(ChunkSurfaceHit Hit, bool Shift, WorldEditHistory History)
        {
            if (Hit.Chunk == null || Hit.Chunk.Heights == null)
            {
                return "Click terrain ground.";
            }

            GroundDetailEdit Edit = new GroundDetailEdit(WorldStream.Slot, GetChunkCells(Hit, Shift), DetailSpacing, false);
            if (!Edit.Switch() || Edit.GetChangedCount() == 0)
            {
                return "This ground already has a point every " + GetDetailMeters() + " m.";
            }

            History.Add(Edit);
            return Edit.GetChangedCount() + " chunk(s) now have a point every " + GetDetailMeters() + " m.";
        }

        bool IsDigging()
        {
            return Brush == TerrainStroke.Crater || Brush == TerrainStroke.Tunnel || Brush == TerrainStroke.Cavern;
        }

        // A stroke, a dig waiting for its direction, or a road or water draft is in progress.
        internal bool HasDraft()
        {
            return Stroke != null || PaintStroke != null || DigBrush.EntranceChunk != null || Water.HasDraft || Roads.HasDraft;
        }

        internal void CancelDrafts()
        {
            DigBrush.Cancel();
            Water.Cancel();
            Roads.Cancel();
        }

        // Page Up and Page Down change the water level instead of the floor.
        internal bool UsesWaterLevel()
        {
            return WaterBrush.Uses(Brush);
        }

        // Shift over a river while no draft is open picks the river to edit it.
        internal bool EditsRiver(bool ShiftDown)
        {
            return Brush == TerrainStroke.River && !Water.HasDraft && ShiftDown;
        }

        // [ and ] size the brush; C, Backspace and Enter curve, remove a point from and apply a road or river draft, and L changes the
        // water's look. Returns what an applied draft did, or nothing.
        internal string ReadKeys(KeyboardState KeysDown, WorldEditorInput Input, WorldEditHistory History)
        {
            string Result = "";
            AltHeld = KeysDown.IsKeyDown(Keys.LeftAlt) || KeysDown.IsKeyDown(Keys.RightAlt);
            if (Input.Pressed(KeysDown, Keys.OemOpenBrackets))
            {
                AdjustRadius(-8f);
            }
            else if (Input.Pressed(KeysDown, Keys.OemCloseBrackets))
            {
                AdjustRadius(8f);
            }

            if (RoadBrush.Uses(Brush))
            {
                if (Roads.Crossing == RoadCrossing.CrossingKinds.Automatic && Input.Pressed(KeysDown, Keys.C))
                {
                    Roads.ToggleCurve();
                }
                if ((!Roads.Editing || Roads.Crossing == RoadCrossing.CrossingKinds.Automatic) && Input.Pressed(KeysDown, Keys.Back))
                {
                    Roads.RemovePoint();
                }
                if (Input.Pressed(KeysDown, Keys.Enter))
                {
                    Result = Roads.Finish(History);
                }
            }

            if (WaterBrush.Uses(Brush))
            {
                if (Input.Pressed(KeysDown, Keys.L))
                {
                    Water.NextLook();
                }
                if (Brush == TerrainStroke.River)
                {
                    if (Input.Pressed(KeysDown, Keys.C))
                    {
                        Water.ToggleCurve();
                    }
                    if (Input.Pressed(KeysDown, Keys.Back))
                    {
                        Water.RemovePoint();
                    }
                    if (Input.Pressed(KeysDown, Keys.Enter))
                    {
                        Result = Water.Finish(Radius, History);
                    }
                }
            }
            return Result;
        }

        // The tab's buttons. Returns what a deleted or applied draft did, or nothing.
        internal string Activate(EditorButton Button, WorldEditHistory History)
        {
            switch (Button.Control)
            {
                case EditorControls.Radius:
                    AdjustRadius(Button.Value * 8f);
                    return "";

                case EditorControls.WaterLook:
                    Water.NextLook();
                    return "";

                case EditorControls.WaterLevel:
                    Water.AdjustLevel(Button.Value);
                    return "";

                case EditorControls.LeftGravel:
                    return Water.AdjustLeftGravel(Button.Value);

                case EditorControls.RightGravel:
                    return Water.AdjustRightGravel(Button.Value);

                case EditorControls.RoadMaterial:
                    Roads.SetSurface(Button.Value == 1, Button.Value == 2);
                    return "";

                case EditorControls.RoadSnap:
                    Roads.Snap = !Roads.Snap;
                    return "";

                case EditorControls.RoadCurve:
                    Roads.ToggleCurve();
                    return "";

                case EditorControls.RoadPoint:
                    Roads.RemovePoint();
                    return "";

                case EditorControls.DeleteRoad:
                    return Roads.Delete(History);

                case EditorControls.CrossingKind:
                    if (Button.Value == 0)
                    {
                        Roads.SetCrossing(RoadCrossing.CrossingKinds.Bridge);
                    }
                    else
                    {
                        Roads.SetCrossing(RoadCrossing.CrossingKinds.Ford);
                    }
                    return "";

                case EditorControls.ApplyRoad:
                    return Roads.Finish(History);

                case EditorControls.RiverMode:
                    Water.ToggleCurve();
                    return "";

                case EditorControls.RemovePoint:
                    Water.RemovePoint();
                    return "";

                case EditorControls.ApplyRiver:
                    return Water.Finish(Radius, History);

                case EditorControls.RoadPreset:
                    Roads.NextProfile();
                    return Roads.GetProfileLabel() + ".";

                case EditorControls.WaterPreset:
                    WaterProfile Profile = Water.TakeNextProfile();
                    Radius = Profile.Radius;
                    AdjustRadius(0f);
                    return Water.GetProfileLabel(Radius) + ".";

                case EditorControls.TerrainFalloff:
                    BrushSettings.CycleFalloff();
                    return "";

                case EditorControls.TerrainStrength:
                    BrushSettings.ChangeStrength(Button.Value);
                    return "";

                case EditorControls.TerrainLotMask:
                    BrushSettings.CycleLotMask();
                    return BrushSettings.GetLotMaskLabel() + ".";

                case EditorControls.TerrainDoorways:
                    BrushSettings.KeepDoorways = !BrushSettings.KeepDoorways;
                    if (BrushSettings.KeepDoorways)
                    {
                        return "Ground near lot doors is kept.";
                    }
                    return "Ground near lot doors can change.";

                case EditorControls.TerrainHeightMask:
                    BrushSettings.CycleHeightMask();
                    return BrushSettings.GetHeightMaskLabel() + ".";

                case EditorControls.TerrainLevel:
                    if (Button.Value == 0)
                    {
                        BrushSettings.Sampling = !BrushSettings.Sampling;
                        return "Click the ground to sample the level.";
                    }
                    BrushSettings.ClearSampledLevel();
                    return "Flatten uses the height where the stroke starts.";

                case EditorControls.TerrainMix:
                    int Step = -1;
                    if (Button.Value % 2 == 1)
                    {
                        Step = 1;
                    }
                    BrushSettings.ChangeMixWeight(Button.Value / 2, Step);
                    return "";

                case EditorControls.PaintGround:
                    BrushSettings.Ground.Choose(Button.Value);
                    return GetHint();

                case EditorControls.PaintSetting:
                    int Direction = -1;
                    if (Button.Value % 2 == 1)
                    {
                        Direction = 1;
                    }

                    BrushSettings.Ground.ChangeSetting((GroundBrushSettings.Settings)(Button.Value / 2), Direction);
                    return "";
            }

            return "";
        }

        // A press on the ground digs, adds a road or water point, or starts a stroke. Returns what it did, or nothing.
        internal string Press(ChunkSurfaceHit Hit, bool Shift, Point Pointer, Viewport Pane, Matrix View, Matrix Projection, WorldEditHistory History)
        {
            if (IsDigging())
            {
                return DigBrush.Click(Brush, Hit, Radius, View, History);
            }
            if (Brush == TerrainStroke.Detail)
            {
                return ChangeDetail(Hit, Shift, History);
            }
            if (RoadBrush.Uses(Brush))
            {
                return Roads.Click(Hit, Shift, Pointer, Pane, View, Projection);
            }
            if (WaterBrush.Uses(Brush))
            {
                string Result = Water.Click(Brush, Hit, Radius, History, Shift, Pointer, Pane, View, Projection);
                // Picking a river takes its width.
                if (Water.LoadedRadius > 0f)
                {
                    Radius = Water.LoadedRadius;
                    Water.LoadedRadius = 0f;
                }
                return Result;
            }

            if (BrushSettings.Sampling || AltHeld)
            {
                return SampleLevel(Hit);
            }

            BrushTime = 0f;
            Painted = false;
            if (Brush == TerrainStroke.Paint)
            {
                PaintStroke = new GroundPaintStroke(BrushSettings.Ground, new TerrainBrushStamp(BrushSettings));
                return "";
            }

            Stroke = new WorldTerrainStroke(Brush, new TerrainBrushStamp(BrushSettings));
            return "";
        }

        // Takes the ground height under the cursor as the level for Flatten and the height masks.
        string SampleLevel(ChunkSurfaceHit Hit)
        {
            float Height;
            float Slope;
            if (!GetGroundReading(Hit, out Height, out Slope))
            {
                BrushSettings.Sampling = false;
                return "Sample the level on terrain ground.";
            }
            BrushSettings.SetSampledLevel(Height);
            return "Level set to " + Height.ToString("0.#") + ".";
        }

        // The ground height and slope in degrees under the hit, read from its chunk's height field.
        static bool GetGroundReading(ChunkSurfaceHit Hit, out float Height, out float Slope)
        {
            Height = 0f;
            Slope = 0f;
            if (Hit.Chunk == null || Hit.Chunk.Heights == null)
            {
                return false;
            }
            Vector3 Ground = CursorGround.From(Hit.LocalPosition);
            float SlopeX;
            float SlopeY;
            if (!Hit.Chunk.Heights.Sample(Ground.X, Ground.Y, out Height, out SlopeX, out SlopeY))
            {
                return false;
            }
            Slope = MathHelper.ToDegrees(MathF.Atan(MathF.Sqrt(SlopeX * SlopeX + SlopeY * SlopeY)));
            return true;
        }

        // The readout lines of the held brushes: the ground under the cursor, the level, and the chunks a stamp here would change.
        internal void AddReadout(List<string> ListLines, bool HasHit, ChunkSurfaceHit Hit)
        {
            if (RoadBrush.Uses(Brush))
            {
                Roads.AddReadout(ListLines);
                return;
            }
            if (Brush == TerrainStroke.River || Brush == TerrainStroke.Pool)
            {
                Water.AddReadout(ListLines, Brush, Radius);
                return;
            }
            if (!UsesBrushSettings(Brush))
            {
                return;
            }
            float Height;
            float Slope;
            if (HasHit && GetGroundReading(Hit, out Height, out Slope))
            {
                ListLines.Add("Height " + Height.ToString("0.#") + "   Slope " + Slope.ToString("0") + " deg");
            }
            else
            {
                ListLines.Add("Point at terrain ground");
            }
            ListLines.Add(BrushSettings.GetLevelLabel());

            List<Point> ListCells = new List<Point>();
            if (Stroke != null)
            {
                Stroke.AddTouchedCells(ListCells);
                ListLines.Add("Stroke changed " + ListCells.Count + " chunk(s)");
                return;
            }
            if (PaintStroke != null)
            {
                PaintStroke.AddTouchedCells(ListCells);
                ListLines.Add("Stroke changed " + ListCells.Count + " chunk(s)");
                return;
            }
            if (HasHit)
            {
                AddAffectedCells(Hit, ListCells);
                ListLines.Add("A stamp here changes " + ListCells.Count + " chunk(s)");
            }
        }

        // The loaded terrain chunks a stamp at the hit reaches, found as WorldTerrainStroke.Stamp finds them, without loading any.
        void AddAffectedCells(ChunkSurfaceHit Hit, List<Point> ListCells)
        {
            WorldSlot Slot = WorldStream.Slot;
            if (Slot == null || Hit.Chunk == null || Hit.Chunk.Heights == null)
            {
                return;
            }
            Vector3 Ground = CursorGround.From(Hit.LocalPosition);
            float Size = Slot.ChunkSize;
            int MinX = Convert.ToInt32(MathF.Ceiling((Ground.X - Radius) / Size)) - 1;
            int MaxX = Convert.ToInt32(MathF.Floor((Ground.X + Radius) / Size));
            int MinZ = Convert.ToInt32(MathF.Ceiling((Ground.Y - Radius) / Size)) - 1;
            int MaxZ = Convert.ToInt32(MathF.Floor((Ground.Y + Radius) / Size));
            for (int Z = MinZ; Z <= MaxZ; Z++)
            {
                for (int X = MinX; X <= MaxX; X++)
                {
                    Point Cell = new Point(Hit.Chunk.ChunkX + X, Hit.Chunk.ChunkZ + Z);
                    MapInfo Chunk;
                    if (Slot.Holds(Cell.X, Cell.Y) && WorldStream.ByCoord.TryGetValue(WorldStream.Key(Cell.X, Cell.Y), out Chunk) && Chunk.Heights != null
                        && Chunk.Kind == GroundKind.Heightmap)
                    {
                        ListCells.Add(Cell);
                    }
                }
            }
        }

        // Outlines each loaded chunk in the list along its ground.
        static void DrawChunkBorders(CustomSpriteBatch Batch, EditorRing Ring, List<Point> ListCells, Color Tint)
        {
            foreach (Point Cell in ListCells)
            {
                MapInfo Chunk;
                if (!WorldStream.ByCoord.TryGetValue(WorldStream.Key(Cell.X, Cell.Y), out Chunk) || Chunk.Heights == null || Chunk.MapMapContainer == null)
                {
                    continue;
                }
                HeightField Field = Chunk.Heights;
                for (int C = 0; C + 1 < Field.SamplesX; C++)
                {
                    Ring.DrawSegment(Batch, GetBorderPoint(Chunk, C, 0), GetBorderPoint(Chunk, C + 1, 0), Tint);
                    Ring.DrawSegment(Batch, GetBorderPoint(Chunk, C, Field.SamplesZ - 1), GetBorderPoint(Chunk, C + 1, Field.SamplesZ - 1), Tint);
                }
                for (int R = 0; R + 1 < Field.SamplesZ; R++)
                {
                    Ring.DrawSegment(Batch, GetBorderPoint(Chunk, 0, R), GetBorderPoint(Chunk, 0, R + 1), Tint);
                    Ring.DrawSegment(Batch, GetBorderPoint(Chunk, Field.SamplesX - 1, R), GetBorderPoint(Chunk, Field.SamplesX - 1, R + 1), Tint);
                }
            }
        }

        // A height sample of the chunk in absolute render space, lifted a little above the ground.
        static Vector3 GetBorderPoint(MapInfo Chunk, int Column, int Row)
        {
            HeightField Field = Chunk.Heights;
            float X = Convert.ToSingle(Chunk.MapMapContainer.OffsetX) + Column * Field.Spacing;
            float Z = Convert.ToSingle(Chunk.MapMapContainer.OffsetY) + Row * Field.Spacing;
            return new Vector3(X, Field.At(Column, Row) + 1f, Z);
        }

        // While the button is held: moves a dragged road or water point, and stamps the stroke 24 times a second.
        internal void Drag(bool Down, bool HasHit, ChunkSurfaceHit Hit, Point Pointer, float Seconds)
        {
            if (!Down || !HasHit)
            {
                return;
            }

            if (Roads.Dragging)
            {
                Roads.Drag(Hit, Pointer);
            }
            if (Water.Dragging)
            {
                Water.Drag(Hit, Pointer);
            }
            if (Stroke != null)
            {
                BrushTime += Seconds;
                if (BrushTime >= 1f / 24f || !Painted)
                {
                    if (Stroke.Stamp(Hit.Chunk, CursorGround.From(Hit.LocalPosition), Radius, Math.Clamp(BrushTime, 1f / 60f, .12f) * 26f))
                    {
                        Painted = true;
                    }
                    BrushTime = 0f;
                }
            }
            if (PaintStroke != null)
            {
                BrushTime += Seconds;
                if (BrushTime >= 1f / 24f || !Painted)
                {
                    Vector3 Ground = CursorGround.From(Hit.LocalPosition);
                    Vector2 Center = StructureWorld.OriginOf(Hit.Chunk) + new Vector2(Ground.X, Ground.Y);
                    if (PaintStroke.Stamp(Center, Ground.Z, Radius, Math.Clamp(BrushTime, 1f / 60f, .12f) * PaintRate))
                    {
                        Painted = true;
                    }
                    BrushTime = 0f;
                }
            }
        }

        internal void Release()
        {
            Water.Dragging = false;
            Roads.Dragging = false;
        }

        // Adds a stroke that changed the ground as one undo step. Returns what it did, or nothing.
        internal string FinishStroke(WorldEditHistory History)
        {
            string Result = "";
            if (Stroke != null && Painted)
            {
                Stroke.SettleSurfaces();
                AddStroke(History);
                Result = Brush + " stroke applied.";
            }
            if (PaintStroke != null && Painted)
            {
                PaintStroke.Settle();
                History.Add(PaintStroke);
                Result = BrushSettings.Ground.GetPaintLabel() + " painted.";
            }
            Stroke = null;
            PaintStroke = null;
            Painted = false;
            return Result;
        }

        // The rock walls and the banks of the rivers and the lakes follow the ground the stroke changed. Undo takes it all back at once.
        void AddStroke(WorldEditHistory History)
        {
            List<Point> ListCell = new List<Point>();
            Stroke.AddTouchedCells(ListCell);
            List<WorldEdit> ListFollowing = CliffFollow.Follow(WorldStream.Slot, ListCell);
            ListFollowing.AddRange(WaterBankEdit.Follow(WorldStream.Slot, ListCell));
            if (ListFollowing.Count == 0)
            {
                History.Add(Stroke);
                return;
            }

            ListFollowing.Insert(0, Stroke);
            History.Add(new WorldEditGroup(Brush.ToString(), ListFollowing));
        }

        // Undo and redo step through an open road or river draft before the history.
        internal bool HasDraftSteps()
        {
            return (RoadBrush.Uses(Brush) && Roads.HasDraft) || (Brush == TerrainStroke.River && Water.HasDraft);
        }

        internal string StepDraft(bool Forward)
        {
            if (RoadBrush.Uses(Brush) && Roads.HasDraft)
            {
                return Roads.Step(Forward);
            }

            return Water.Step(Forward);
        }

        internal void Draw(CustomSpriteBatch Batch, EditorRing Ring, bool HasHit, ChunkSurfaceHit Hit, bool ShiftDown, bool InsertPoint, Point Pointer)
        {
            if (RoadBrush.Uses(Brush))
            {
                Roads.Draw(Batch, Ring.Pane, Ring.View, Ring.Projection, HasHit, ShiftDown, Pointer, Hit);
            }
            else if (WaterBrush.Uses(Brush))
            {
                Water.Draw(Batch, Ring.Pane, Ring.View, Ring.Projection, Brush, HasHit, InsertPoint, Pointer, Hit, Radius);
            }
            else if (HasHit && Brush == TerrainStroke.Detail && Hit.Chunk != null)
            {
                DrawChunkBorders(Batch, Ring, GetChunkCells(Hit, ShiftDown), new Color(125, 250, 186));
            }
            else if (HasHit && IsDigging())
            {
                DigBrush.Draw(Batch, Ring.Pane, Ring.Clip, Ring.Projection, Ring.View, Brush, Hit, Radius);
            }
            else if (HasHit)
            {
                List<Point> ListCells = new List<Point>();
                if (Stroke != null)
                {
                    Stroke.AddTouchedCells(ListCells);
                    DrawChunkBorders(Batch, Ring, ListCells, new Color(255, 196, 92));
                }
                else if (PaintStroke != null)
                {
                    PaintStroke.AddTouchedCells(ListCells);
                    DrawChunkBorders(Batch, Ring, ListCells, new Color(255, 196, 92));
                }
                else
                {
                    AddAffectedCells(Hit, ListCells);
                    Color BorderTint = new Color(125, 250, 186, 140);
                    if (ListCells.Count > 1)
                    {
                        BorderTint = new Color(255, 196, 92);
                    }
                    DrawChunkBorders(Batch, Ring, ListCells, BorderTint);
                }
                Ring.Draw(Batch, Hit.WorldPosition, Radius, new Color(125, 250, 186));
            }
        }
    }
}
