using System.Collections.Generic;
using System.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public enum TerrainStroke { Raise, Lower, Smooth, Flatten, Grass, Dirt, Rock, Snow, Mix, Crater, Tunnel, Cavern, Pool, River, Waterfall, Drain, Road, EditRoad, Bridge, Ford }

    public class ActionPanelTerrain : ActionPanelLifeSimPlayer
    {
        public ActionPanelTerrain(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("Terrain", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
            AddChoiceToCurrentPanel(new ActionPanelTerrainStroke(Owner, MapManager, ListActionMenuChoice, TerrainStroke.Raise));
            AddChoiceToCurrentPanel(new ActionPanelTerrainStroke(Owner, MapManager, ListActionMenuChoice, TerrainStroke.Lower));
            AddChoiceToCurrentPanel(new ActionPanelTerrainStroke(Owner, MapManager, ListActionMenuChoice, TerrainStroke.Smooth));
            AddChoiceToCurrentPanel(new ActionPanelTerrainStroke(Owner, MapManager, ListActionMenuChoice, TerrainStroke.Flatten));
            AddChoiceToCurrentPanel(new ActionPanelTerrainStroke(Owner, MapManager, ListActionMenuChoice, TerrainStroke.Grass));
            AddChoiceToCurrentPanel(new ActionPanelTerrainStroke(Owner, MapManager, ListActionMenuChoice, TerrainStroke.Dirt));
            AddChoiceToCurrentPanel(new ActionPanelTerrainStroke(Owner, MapManager, ListActionMenuChoice, TerrainStroke.Rock));
            AddChoiceToCurrentPanel(new ActionPanelTerrainStroke(Owner, MapManager, ListActionMenuChoice, TerrainStroke.Snow));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelTerrain(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Terrain";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            DrawNextChoice(g);
        }
    }

    public class ActionPanelTerrainStroke : ActionPanelLifeSimPlayer
    {
        readonly TerrainStroke Stroke;
        bool Ready;
        public ActionPanelTerrainStroke(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, TerrainStroke Stroke)
            : base("TerrainStroke", Owner, MapManager, ListActionMenuChoice, false)
        {
            this.Stroke = Stroke;
        }

        public override void OnSelect()
        {
            Ready = false;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!Ready)
            {
                Ready = true;
                Owner.EndKeys();
                return;
            }

            MoveCursor(gameTime);
            if (ActiveInputManager.InputCancelPressed())
            {
                MapManager.sndCancel.Play();
                RemoveFromPanelList(this);
                Owner.EndKeys();
                return;
            }

            bool Held = (PointerAiming && Mouse.GetState().LeftButton == ButtonState.Pressed) || Keyboard.GetState().IsKeyDown(Keys.Enter) || ActiveInputManager.InputConfirmPressed();
            if (Held && !PointerMiss)
            {
                Apply();
            }

            Owner.EndKeys();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelTerrainStroke(Owner, MapManager, ListActionMenuChoice, Stroke);
        }

        public override string ToString()
        {
            return Stroke.ToString();
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string SelectedText;

            if (PointerMiss)
            {
                SelectedText = "No surface under pointer";
            }
            else
            {
                SelectedText = Stroke.ToString() + " the ground: mouse hover aims, hold left mouse paints";
            }

            TextHelper.DrawText(g, SelectedText, new Vector2(40, 88), Color.White);
        }

        void Apply()
        {
            MapInfo Here = CurrentInfo();
            if (Here == null)
            {
                return;
            }

            if (Here.Heights == null && WorldStream.Slot != null)
            {
                Here.Heights = HeightField.Create(WorldStream.Slot.ChunkSize, WorldStream.Slot.Spacing, 0f);
                Here.Kind = GroundKind.Heightmap;
            }

            if (Here.Heights == null)
            {
                return;
            }

            Vector3 Ground = CursorGround.From(Owner.Cursor.LocalPosition);
            const float Radius = 28f;
            const float Amount = 0.35f;
            if (Stroke == TerrainStroke.Raise)
            {
                Here.Heights.Raise(Ground.X, Ground.Y, Radius, Amount);
            }
            else if (Stroke == TerrainStroke.Lower)
            {
                Here.Heights.Raise(Ground.X, Ground.Y, Radius, -Amount);
            }
            else if (Stroke == TerrainStroke.Smooth)
            {
                Here.Heights.Smooth(Ground.X, Ground.Y, Radius);
            }
            else if (Stroke == TerrainStroke.Flatten)
            {
                Here.Heights.Flatten(Ground.X, Ground.Y, Radius);
            }
            else
            {
                Vector4 Channel = new Vector4(1f, 0f, 0f, 0f);
                if (Stroke == TerrainStroke.Dirt)
                {
                    Channel = new Vector4(0f, 1f, 0f, 0f);
                }
                else if (Stroke == TerrainStroke.Rock)
                {
                    Channel = new Vector4(0f, 0f, 1f, 0f);
                }
                else if (Stroke == TerrainStroke.Snow)
                {
                    Channel = new Vector4(0f, 0f, 0f, 1f);
                }

                Here.Heights.Paint(Ground.X, Ground.Y, Radius, Channel);
            }

            Here.Heights.Rebuild();
            SyncEdge(Here, Ground, Radius);
            WorldStream.Submit(Here);
            WorldStream.Save(Here);
        }

        void SyncEdge(MapInfo Here, Vector3 Ground, float Radius)
        {
            bool East;
            bool West;
            bool North;
            bool South;
            if (Here.Heights == null || !Here.Heights.TouchesEdge(Ground.X, Ground.Y, Radius, out East, out West, out North, out South))
            {
                return;
            }

            if (East)
            {
                Copy(Here, 1, 0, 0);
            }

            if (West)
            {
                Copy(Here, -1, 0, 1);
            }

            if (North)
            {
                Copy(Here, 0, 1, 2);
            }

            if (South)
            {
                Copy(Here, 0, -1, 3);
            }
        }

        void Copy(MapInfo Here, int DX, int DZ, int Side)
        {
            MapInfo Neighbor = WorldStream.ChunkAt(Here.ChunkX + DX, Here.ChunkZ + DZ, true);
            Neighbor.Physics = MapManager.Physics;
            if (Neighbor.Heights == null && WorldStream.Slot != null)
            {
                Neighbor.Heights = HeightField.Create(WorldStream.Slot.ChunkSize, WorldStream.Slot.Spacing, 0f);
            }

            if (Neighbor.Heights == null)
            {
                return;
            }

            Neighbor.Kind = GroundKind.Heightmap;
            Here.Heights.CopyEdge(Neighbor.Heights, Side);
            Neighbor.Heights.Rebuild();
            WorldStream.OpenView(Neighbor);
            WorldStream.Submit(Neighbor);
            WorldStream.Save(Neighbor);
        }

        void MoveCursor(GameTime gameTime)
        {
            float Delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
            Vector3 Cursor = MapCursor.Slide(Owner.Cursor.LocalPosition, Delta, ActiveInputManager.InputUpHold(), ActiveInputManager.InputDownHold(), ActiveInputManager.InputLeftHold(), ActiveInputManager.InputRightHold());
            Vector3 Ground = CursorGround.From(Cursor);
            WorldCursor Marker = Owner.Cursor;
            LifeSimMap Map = CurrentMap();
            float Tile = MapCursor.TileOf(Map);
            if (!Marker.TryCross(Ground.X, Ground.Y, Ground.Z))
            {
                Ground = MapCursor.ClampToChunk(Ground, CurrentInfo(), Tile);
                Marker.SetLocalPosition(new Vector3(Ground.X, Ground.Z, Ground.Y));
            }

            PointCursor();
            Map = CurrentMap();
            Tile = MapCursor.TileOf(Map);
            Ground = new Vector3(Marker.LocalPosition.X, Marker.LocalPosition.Z, Marker.LocalPosition.Y);
            MapCursor.ShowTile(Map, Ground, Tile);
            if (Owner.Camera == null && GameScreen.GraphicsDevice != null)
            {
                Owner.Camera = new LifeSimFreeCamera(GameScreen.GraphicsDevice, Owner);
            }

            if (!PointerAiming)
            {
                LifeSimFreeCamera.Frame(Owner.Camera, ChunkOrigin.Camera(CurrentInfo(), Marker.LocalPosition));
            }
        }

        MapInfo CurrentInfo()
        {
            if (Owner.Cursor == null || Owner.Cursor.CurrentMapInfo == null)
            {
                return null;
            }

            return Owner.Cursor.CurrentMapInfo;
        }

        LifeSimMap CurrentMap()
        {
            MapInfo Here = CurrentInfo();
            if (Here == null || Here.MapMapContainer == null)
            {
                return null;
            }

            return Here.MapMapContainer.ActiveMap;
        }
    }

    public class ActionPanelPickMapSize : ActionPanelLifeSimPlayer
    {
        public ActionPanelPickMapSize(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("PickMapSize", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
            for (int S = 0; S < WorldGenerator.Sizes.Length; S++)
            {
                WorldGenerator.WorldSize Size = WorldGenerator.Sizes[S];
                AddChoiceToCurrentPanel(new ActionPanelGenerateMap(Owner, MapManager, ListActionMenuChoice, 0, Size, new GenerationSettings()));
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }

            if (ActiveInputManager.InputCancelPressed())
            {
                RemoveFromPanelList(this);
            }

            Owner.EndKeys();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPickMapSize(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Generate New Map";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            TextHelper.DrawText(g, "Map size", new Vector2(40, 88), Color.White);
            DrawNextChoice(g);
        }
    }

    public class ActionPanelGenerateMap : ActionPanelLifeSimPlayer
    {
        WorldGenerator Job;
        bool Finished;
        bool MouseDown;
        int Replay;
        readonly WorldGenerator.WorldSize Size;
        readonly GenerationSettings Settings;

        // Replay 0 picks a new seed.
        public ActionPanelGenerateMap(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, int Replay, WorldGenerator.WorldSize Size, GenerationSettings Settings)
            : base("GenerateMap", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Replay = Replay;
            this.Size = Size;
            this.Settings = Settings.Copy();
        }

        public override void OnSelect()
        {
            if (Replay == 0)
            {
                Job = WorldGenerator.Begin(Size, Settings);
            }
            else
            {
                Job = WorldGenerator.Begin(Replay, Size, Settings);
            }
            Finished = false;
            MouseDown = Mouse.GetState().LeftButton == ButtonState.Pressed;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            MouseState MouseStateNow = Mouse.GetState();
            bool Pressed = MouseStateNow.LeftButton == ButtonState.Pressed;
            Point Pointer = new Point(MouseStateNow.X - Owner.Pane.X, MouseStateNow.Y - Owner.Pane.Y);
            bool ClickedCancel = Owner.OwnsKeyboard && Pressed && !MouseDown && CancelButton(Owner.Pane.Width, Owner.Pane.Height).Contains(Pointer);
            MouseDown = Pressed;
            if (ClickedCancel || ActiveInputManager.InputCancelPressed())
            {
                CancelPanel();
                Owner.EndKeys();
                return;
            }

            Stopwatch Clock = Stopwatch.StartNew();
            while (!Finished && Clock.ElapsedMilliseconds < 12)
            {
                WorldGenerator.Phase Before = Job.StepPhase;
                Finished = Job.Step();
                if (Before == WorldGenerator.Phase.City)
                {
                    // Settlement generation uses the road renderer to build its ribbons.
                    RoadRibbon.Load(WorldStream.Slot);
                }
            }
            if (Finished)
            {
                Job.ReleasePreview();
                Owner.Session.CloseAdmin();
                MapManager.ReloadWorld(Job.Slot);
                RemoveFromPanelList(this);
                if (ListActionMenuChoice.HasSubPanels && ListActionMenuChoice.Last() is ActionPanelWorldEditor)
                {
                    RemoveFromPanelList(ListActionMenuChoice.Last());
                }
                else
                {
                    RemoveAllSubActionPanels();
                }
            }
            Owner.EndKeys();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override void OnCancelPanel()
        {
            Job.Cancel();
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelGenerateMap(Owner, MapManager, ListActionMenuChoice, Replay, Size, Settings);
        }

        public override string ToString()
        {
            if (Replay != 0)
            {
                return "Regenerate " + Replay.ToString();
            }

            return Size.Label;
        }

        static Rectangle CancelButton(int Width, int Height)
        {
            return new Rectangle((Width - 88) / 2, Height - 34, 88, 26);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Viewport Pane = g.GraphicsDevice.Viewport;
            Rectangle Bounds = new Rectangle(0, 0, Pane.Width, Pane.Height);
            WorldEditorUI.Fill(g, Bounds, new Color(26, 34, 39));
            int Side = System.Math.Max(1, System.Math.Min(Pane.Width - 32, Pane.Height - 112));
            int X = (Pane.Width - Side) / 2;
            WorldEditorUI.Label(g, "World generation", X, 12, Pane.Width - X, Color.White);
            WorldEditorUI.Label(g, Job.Status, X, 42, Pane.Width - X, Color.Aquamarine);
            Texture2D Picture = Job.Preview(g.GraphicsDevice);
            if (Picture != null)
            {
                g.Draw(Picture, new Rectangle(X, 72, Side, Side), Color.White);
            }
            Rectangle Cancel = CancelButton(Pane.Width, Pane.Height);
            WorldEditorUI.Fill(g, Cancel, new Color(44, 56, 62));
            WorldEditorUI.Label(g, "Cancel", Cancel.X + 12, Cancel.Y + 3, Cancel.Width - 16, Color.White);
        }
    }
}
