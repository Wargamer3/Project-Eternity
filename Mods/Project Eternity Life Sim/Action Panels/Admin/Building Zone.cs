using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelBuildingZone : ActionPanelLifeSimPlayer
    {
        enum Stage { First, Second, Width, ShapeChoice, Entry, Name, Price, Access, }

        Stage Step;
        Vector3 FirstCorner;
        Vector3 SecondCorner;
        readonly System.Collections.Generic.List<LotRect> Rectangles;
        bool AddAnotherRectangle;
        MapInfo DoorChunk;
        Vector3 Door;
        string Typed = "";
        string PriceText = "";
        int ZonePrice;

        public ActionPanelBuildingZone(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("BuildingZone", Owner, MapManager, ListActionMenuChoice, true)
        {
            Rectangles = new System.Collections.Generic.List<LotRect>();
        }

        public override void OnSelect()
        {
            Step = Stage.First;
            Typed = "";
            Rectangles.Clear();
            AddAnotherRectangle = false;
            Owner.ZoneDraft = new ZoneDraft();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Step == Stage.Access)
            {
                if (NavigateThroughNextChoices(MapManager.sndSelection))
                {
                }
                else if (ConfirmNextChoices(MapManager.sndConfirm))
                {
                }

                Owner.EndKeys();
                return;
            }

            if (Step == Stage.Price)
            {
                TypePrice();
                if (ConfirmPressed())
                {
                    int Parsed;
                    if (int.TryParse(PriceText, out Parsed))
                    {
                        ZonePrice = Parsed;
                    }
                    else
                    {
                        ZonePrice = 0;
                    }
                    Step = Stage.Access;
                    AddChoiceToCurrentPanel(new ActionPanelZoneAccess(Owner, MapManager, ListActionMenuChoice, this, true));
                    AddChoiceToCurrentPanel(new ActionPanelZoneAccess(Owner, MapManager, ListActionMenuChoice, this, false));
                }

                Owner.EndKeys();
                return;
            }

            if (Step == Stage.Name)
            {
                TypeName();
                if (ConfirmPressed() && Typed.Length > 0)
                {
                    Step = Stage.Price;
                    PriceText = "";
                }

                Owner.EndKeys();
                return;
            }

            if (Step == Stage.ShapeChoice)
            {
                if (ActiveInputManager.InputLeftPressed() || ActiveInputManager.InputRightPressed())
                {
                    AddAnotherRectangle = !AddAnotherRectangle;
                }

                RememberDraft();
                if (ConfirmPressed())
                {
                    if (AddAnotherRectangle)
                    {
                        Step = Stage.First;
                    }
                    else
                    {
                        Step = Stage.Entry;
                    }
                }

                Owner.EndKeys();
                return;
            }

            MoveCursor(gameTime);
            RememberDraft();
            if (!PointerMiss && ConfirmPressed())
            {
                Vector3 World = WorldPoint();
                if (Step == Stage.First)
                {
                    FirstCorner = World;
                    Step = Stage.Second;
                }
                else if (Step == Stage.Second)
                {
                    SecondCorner = World;
                    Step = Stage.Width;
                }
                else if (Step == Stage.Width)
                {
                    Vector2 First = new Vector2(FirstCorner.X, FirstCorner.Y);
                    Vector2 Second = new Vector2(SecondCorner.X, SecondCorner.Y);
                    Vector2 Across = new Vector2(World.X, World.Y);
                    if (!LotRect.TryFromThreePoints(First, Second, Across, out LotRect Rectangle))
                    {
                        Owner.EndKeys();
                        return;
                    }

                    float MinX;
                    float MinY;
                    float MaxX;
                    float MaxY;
                    Rectangle.Bounds(out MinX, out MinY, out MaxX, out MaxY);
                    if (BuildingZones.Cover(MapManager.AllChunks, new Vector3(MinX, MinY, 0f), new Vector3(MaxX, MaxY, 0f)).Count == 0)
                    {
                        Owner.EndKeys();
                        return;
                    }

                    Rectangles.Add(Rectangle);
                    AddAnotherRectangle = false;
                    Step = Stage.ShapeChoice;
                }
                else if (Step == Stage.Entry)
                {
                    DoorChunk = CurrentInfo();
                    WorldCursor Marker = Owner.Cursor;
                    Door = new Vector3(Marker.LocalPosition.X, Marker.LocalPosition.Z, Marker.LocalPosition.Y);
                    Step = Stage.Name;
                }
            }

            Owner.EndKeys();
        }

        public void Finish(bool Public)
        {
            if (Rectangles.Count == 0 || DoorChunk == null || DoorChunk.MapMapContainer == null)
            {
                throw new System.InvalidOperationException("A lot requires at least one rectangle and a door chunk.");
            }

            BuildingZone Zone = new BuildingZone();
            Zone.OriginX = Rectangles[0].Center.X;
            Zone.OriginY = Rectangles[0].Center.Y;
            foreach (LotRect ActiveRectangle in Rectangles)
            {
                Vector2 Center = new Vector2((float)(ActiveRectangle.Center.X - Zone.OriginX), (float)(ActiveRectangle.Center.Y - Zone.OriginY));
                Zone.Rects.Add(new LotRect(Center, ActiveRectangle.Half, ActiveRectangle.Angle));
            }

            Zone.Name = Typed;
            Zone.Public = Public;
            Zone.Price = ZonePrice;
            Zone.SetDoor(DoorChunk.MapMapContainer.OffsetX + (double)Door.X, DoorChunk.MapMapContainer.OffsetY + (double)Door.Y, Door.Z);
            if (TownLife.Book == null)
            {
                Zone.Town = -1;
            }
            else
            {
                Zone.Town = TownLife.Book.At((float)Zone.OriginX, (float)Zone.OriginY);
            }
            BuildingZones.Add(MapManager.Lots, Zone, MapManager.AllChunks);
            Owner.ZoneDraft = null;
            RemoveFromPanelList(this);
        }

        protected override void OnCancelPanel()
        {
            Owner.ZoneDraft = null;
            base.OnCancelPanel();
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBuildingZone(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Building Zone";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Line = "Confirm the first rectangle point";
            if (Step == Stage.Second)
            {
                Line = "Confirm the rectangle edge";
            }
            else if (Step == Stage.Width)
            {
                Line = "Confirm the rectangle width";
            }
            else if (Step == Stage.ShapeChoice)
            {
                if (AddAnotherRectangle)
                {
                    Line = "Add another rectangle? Yes";
                }
                else
                {
                    Line = "Add another rectangle? No";
                }
                Line += " (left/right, confirm)";
            }
            else if (Step == Stage.Entry)
            {
                Line = "Confirm the door";
            }
            else if (Step == Stage.Name)
            {
                Line = "Name: " + Typed;
            }
            else if (Step == Stage.Price)
            {
                Line = "Price: " + PriceText;
            }
            else if (Step == Stage.Access)
            {
                Line = Typed;
            }

            if (Step == Stage.First || Step == Stage.Second || Step == Stage.Width || Step == Stage.Entry)
            {
                if (PointerMiss)
                {
                    Line = "No surface under pointer";
                }
                else
                {
                    Line = Line + " (arrows / mouse hover aim)";
                }
            }

            TextHelper.DrawText(g, Line, new Vector2(40, 88), Color.White);
            if (Step == Stage.Access)
            {
                DrawNextChoice(g);
            }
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

        void RememberDraft()
        {
            if (Owner.ZoneDraft == null)
            {
                Owner.ZoneDraft = new ZoneDraft();
            }

            ZoneDraft Draft = Owner.ZoneDraft;
            Vector3 World = WorldPoint();
            Draft.Rectangles.Clear();
            Draft.Rectangles.AddRange(Rectangles);
            Draft.ShowPreviewRectangle = false;
            Draft.ShowMarker = false;
            Draft.ShowEntry = false;
            if (Step == Stage.First)
            {
                Draft.ShowMarker = true;
                Draft.Marker = World;
                return;
            }

            if (Step == Stage.Second)
            {
                Draft.ShowMarker = true;
                Draft.Marker = FirstCorner;
                return;
            }

            if (Step == Stage.Width)
            {
                Draft.ShowPreviewRectangle = LotRect.TryFromThreePoints(new Vector2(FirstCorner.X, FirstCorner.Y), new Vector2(SecondCorner.X, SecondCorner.Y), new Vector2(World.X, World.Y), out Draft.PreviewRectangle);
                return;
            }

            if (Step == Stage.Entry)
            {
                Draft.ShowEntry = true;
                Draft.Entry = World;
            }
        }

        void TypePrice()
        {
            if (!Owner.OwnsKeyboard)
            {
                return;
            }

            if (Owner.KeyPressed(Keys.Back) && PriceText.Length > 0)
            {
                PriceText = PriceText.Substring(0, PriceText.Length - 1);
            }

            if (PriceText.Length >= 7)
            {
                return;
            }

            for (Keys K = Keys.D0; K <= Keys.D9; K++)
            {
                if (Owner.KeyPressed(K))
                {
                    PriceText += (char)('0' + (K - Keys.D0));
                }
            }
        }

        void TypeName()
        {
            if (!Owner.OwnsKeyboard)
            {
                return;
            }

            if (Owner.KeyPressed(Keys.Back) && Typed.Length > 0)
            {
                Typed = Typed.Substring(0, Typed.Length - 1);
            }

            if (Typed.Length >= 24)
            {
                return;
            }

            for (Keys K = Keys.A; K <= Keys.Z; K++)
            {
                if (Owner.KeyPressed(K))
                {
                    Typed += K.ToString();
                }
            }

            for (Keys K = Keys.D0; K <= Keys.D9; K++)
            {
                if (Owner.KeyPressed(K))
                {
                    Typed += (char)('0' + (K - Keys.D0));
                }
            }

            if (Owner.KeyPressed(Keys.Space) && Typed.Length > 0)
            {
                Typed += " ";
            }
        }

        bool ConfirmPressed()
        {
            return Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed();
        }

        Vector3 WorldPoint()
        {
            Vector3 World = Owner.Cursor.WorldPosition;
            return new Vector3(World.X, World.Z, 0f);
        }

        MapInfo CurrentInfo()
        {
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

    public class ActionPanelZoneAccess : ActionPanelLifeSimPlayer
    {
        readonly ActionPanelBuildingZone Parent;
        readonly bool Public;

        public ActionPanelZoneAccess(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, ActionPanelBuildingZone Parent, bool Public)
            : base("ZoneAccess", Owner, MapManager, ListActionMenuChoice, false)
        {
            this.Parent = Parent;
            this.Public = Public;
        }

        public override void OnSelect()
        {
            if (Parent != null)
            {
                Parent.Finish(Public);
            }

            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelZoneAccess(Owner, MapManager, ListActionMenuChoice, Parent, Public);
        }

        public override string ToString()
        {
            if (Public)
            {
                return "Public";
            }
            else
            {
                return "Private";
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelDeleteBuildingZone : ActionPanelLifeSimPlayer
    {
        public ActionPanelDeleteBuildingZone(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("DeleteBuildingZone", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
            MapInfo Here = Owner.Cursor.CurrentMapInfo;
            WorldCursor Marker = Owner.Cursor;
            BuildingZone Zone = BuildingZones.At(Here, Marker.LocalPosition.X, Marker.LocalPosition.Z);
            RemoveFromPanelList(this);
            if (Zone == null)
            {
                return;
            }

            AddToPanelListAndSelect(new ActionPanelConfirmDeleteZone(Owner, MapManager, ListActionMenuChoice, Zone));
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelDeleteBuildingZone(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Delete Building Zone";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelConfirmDeleteZone : ActionPanelLifeSimPlayer
    {
        readonly BuildingZone Zone;

        public ActionPanelConfirmDeleteZone(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, BuildingZone Zone)
            : base("ConfirmDeleteZone", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Zone = Zone;
        }

        public override void OnSelect()
        {
            AddChoiceToCurrentPanel(new ActionPanelDeleteZoneAnswer(Owner, MapManager, ListActionMenuChoice, Zone, true));
            AddChoiceToCurrentPanel(new ActionPanelDeleteZoneAnswer(Owner, MapManager, ListActionMenuChoice, Zone, false));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (NavigateThroughNextChoices(MapManager.sndSelection))
            {
            }
            else if (ConfirmNextChoices(MapManager.sndConfirm))
            {
            }

            Owner.EndKeys();
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelConfirmDeleteZone(Owner, MapManager, ListActionMenuChoice, Zone);
        }

        public override string ToString()
        {
            return "Delete zone";
        }

        public override void Draw(CustomSpriteBatch g)
        {
            string Name;
            if (Zone == null || string.IsNullOrEmpty(Zone.Name))
            {
                Name = "this zone";
            }
            else
            {
                Name = Zone.Name;
            }
            TextHelper.DrawText(g, "Delete " + Name + " and everything built in it?", new Vector2(40, 88), Color.White);
            DrawNextChoice(g);
        }
    }

    public class ActionPanelDeleteZoneAnswer : ActionPanelLifeSimPlayer
    {
        readonly BuildingZone Zone;
        readonly bool Yes;

        public ActionPanelDeleteZoneAnswer(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, BuildingZone Zone, bool Yes)
            : base("DeleteZoneAnswer", Owner, MapManager, ListActionMenuChoice, false)
        {
            this.Zone = Zone;
            this.Yes = Yes;
        }

        public override void OnSelect()
        {
            if (Yes)
            {
                BuildingZones.Delete(MapManager.Lots, Zone, Owner.Session);
            }

            System.Collections.Generic.List<ActionPanel> ListPanels = GetActionPanelsCopy();
            for (int P = 0; P < ListPanels.Count; P++)
            {
                if (ListPanels[P] is ActionPanelConfirmDeleteZone || ListPanels[P] == this)
                {
                    RemoveFromPanelList(ListPanels[P]);
                }
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelDeleteZoneAnswer(Owner, MapManager, ListActionMenuChoice, Zone, Yes);
        }

        public override string ToString()
        {
            if (Yes)
            {
                return "Yes";
            }
            else
            {
                return "No";
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
