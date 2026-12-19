using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelBuildCursor : ActionPanelLifeSimPlayer
    {
        readonly string Item;
        readonly bool Grabbing;
        readonly bool Deleting;

        bool Grid = true;
        bool OverheadBeam;
        int Floor;
        float? PickedHeight;
        bool HasAnchor;
        Vector3 Anchor;
        MapInfo AnchorChunk;
        bool Armed;
        FurnitureItem Held;
        Vector3 HeldHome;
        float HeldAngle;
        int HeldFloor;
        float Angle;
        MapInfo HeldChunk;
        BuildResult Ghost;
        Vector3 GhostShift;

        public ActionPanelBuildCursor(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Item)
            : this(Owner, MapManager, ListActionMenuChoice, Item, false)
        {
        }

        public ActionPanelBuildCursor(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Item, bool Grabbing)
            : this(Owner, MapManager, ListActionMenuChoice, Item, Grabbing, false)
        {
        }

        public ActionPanelBuildCursor(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, string Item, bool Grabbing, bool Deleting)
            : base("BuildCursor", Owner, MapManager, ListActionMenuChoice, false)
        {
            Ghost = new BuildResult();
            this.Item = Item;
            this.Grabbing = Grabbing;
            this.Deleting = Deleting;
        }

        public override void OnSelect()
        {
            LifeSimMap Map = CurrentMap();
            if (Map != null)
            {
                Map.BuildPlacing = true;
                Map.HideFloorsAbove = true;
                Map.ShownFloor = Floor;
            }

            Frame();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            float Delta = (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (ActiveInputManager.InputUpHold() || ActiveInputManager.InputDownHold() || ActiveInputManager.InputLeftHold() || ActiveInputManager.InputRightHold())
            {
                PickedHeight = null;
            }

            Vector3 Cursor = MapCursor.Slide(Owner.Cursor.LocalPosition, Delta, ActiveInputManager.InputUpHold(), ActiveInputManager.InputDownHold(), ActiveInputManager.InputLeftHold(), ActiveInputManager.InputRightHold());
            Vector3 Ground = CursorGround.From(Cursor);
            WorldCursor Marker = Owner.Cursor;
            LifeSimMap Map = CurrentMap();
            float Tile = MapCursor.TileOf(Map);
            if (!Marker.TryCross(Ground.X, Ground.Y, Ground.Z))
            {
                Ground = MapCursor.ClampToChunk(Ground, CurrentInfo(), Tile);
            }
            else
            {
                Ground = new Vector3(Marker.LocalPosition.X, Marker.LocalPosition.Z, Marker.LocalPosition.Y);
                Map = CurrentMap();
                Tile = MapCursor.TileOf(Map);
            }

            int? SelectedConstructionFloor;

            if (Floor > 0)
            {
                SelectedConstructionFloor = Floor;
            }
            else
            {
                SelectedConstructionFloor = (int? )null;
            }

            if (PointCursor(SelectedConstructionFloor, true))
            {
                Ground = CursorGround.From(Marker.LocalPosition);
                PickedHeight = Ground.Z;
                Map = CurrentMap();
                Tile = MapCursor.TileOf(Map);
            }

            int Wheel = MouseHelper.InputMouseWheelValue();
            bool CanAdjustPieceWithWheel = !Deleting && (!Grabbing || Held != null) && (!WallPlan.Handles(Item) || WallPlan.Rotates(Item));

            if (CanAdjustPieceWithWheel)
            {
                bool HeldCondition = Held != null;
                if (!HeldCondition)
                {
                    CatalogItem SelectedCatalogItem = BuildCatalog.Find(Item);
                    PlaceRule? Rule2 = null;
                    if (SelectedCatalogItem != null)
                    {
                        Rule2 = SelectedCatalogItem.Rule;
                    }
            
                    HeldCondition = Rule2 != PlaceRule.Wall;
                }
            
                CanAdjustPieceWithWheel = (HeldCondition);
            }

            if (CanAdjustPieceWithWheel && (Wheel != 0 || Owner.KeyPressed(Keys.R)))
            {
                float AngleAdjustment;
                if (Wheel != 0)
                {
                    AngleAdjustment = Wheel / 120f;
                }
                else
                {
                    AngleAdjustment = 1f;
                }
            
                Angle = MathHelper.WrapAngle(Angle + AngleAdjustment * WallPlan.RotationStep(Item, Grid));
            }

            if (WallPlan.CanPlaceOverhead(Item) && Owner.KeyPressed(Keys.T))
            {
                OverheadBeam = !OverheadBeam;
            }

            if (Owner.KeyPressed(Keys.G))
            {
                Grid = !Grid;
                HasAnchor = false;
            }
            else if (Owner.PreviousPressed())
            {
                Floor = BuildFloor.Shift(Floor, -1);
                HasAnchor = false;
                PickedHeight = null;
                ClearPointerAim();
            }
            else if (Owner.NextPressed())
            {
                Floor = BuildFloor.Shift(Floor, 1);
                HasAnchor = false;
                PickedHeight = null;
                ClearPointerAim();
            }
            else if (Owner.BuildPressed())
            {
                PutBack();
                StopPlacing(Map);
                Owner.Session.CloseBuild();
                RemoveAllSubActionPanels();
                Owner.EndKeys();
                return;
            }
            else if (Armed && !PointerMiss && (ActiveInputManager.InputConfirmPressed() || Owner.KeyPressed(Keys.Enter)))
            {
                RefreshGhost(Ground, Tile);
                Place(Ground, Tile);
            }
            else if (Armed && ActiveInputManager.InputCancelPressed())
            {
                if (Held != null)
                {
                    PutBack();
                }
                else if (HasAnchor)
                {
                    HasAnchor = false;
                }
                else
                {
                    StopPlacing(Map);
                    RemoveFromPanelList(this);
                    Owner.EndKeys();
                    return;
                }
            }

            Armed = true;
            MapInfo Here = Marker.CurrentMapInfo;
            float XBeforeSelection = Ground.X;

            float? PickedHeight2 = PickedHeight;

            float PickedHeightOrDefault;

            if (PickedHeight2 != null)
            {
                PickedHeightOrDefault = PickedHeight2.Value;
            }
            else
            {
                PickedHeightOrDefault = HeightField.View(Here, Ground.X, Ground.Y, Floor);
            }

            Cursor = new Vector3(XBeforeSelection, PickedHeightOrDefault, Ground.Y);
            Owner.Cursor.SetLocalPosition(Cursor);
            RefreshGhost(Ground, Tile);
            if (Map != null)
            {
                Map.BuildPlacing = true;
                Map.HideFloorsAbove = true;
                Map.ShownFloor = Floor;
            }

            MapCursor.ShowTile(Map, Ground, Tile);
            if (!PointerAiming)
            {
                LifeSimFreeCamera.Frame(Owner.Camera, ChunkOrigin.Camera(Owner.Cursor.CurrentMapInfo, Cursor));
            }
            Owner.EndKeys();
        }

        void RefreshGhost(Vector3 Ground, float Tile)
        {
            MapInfo Here = CurrentInfo();
            MapInfo.PieceSelection Selection;
            if (Here == null)
            {
                Selection = null;
            }
            else
            {
                Selection = Here.SelectPieces(Ground);
            }
            if (Selection == null)
            {
                GhostShift = ChunkOrigin.Near(Here);
            }
            else
            {
                GhostShift = Selection.RenderShift;
            }
            IList<FurnitureItem> ListFurniture;
            if (Selection == null)
            {
                ListFurniture = null;
            }
            else
            {
                ListFurniture = Selection.Furniture;
            }
            IList<BuildingItem> ListBuildings;
            if (Selection == null)
            {
                ListBuildings = null;
            }
            else
            {
                ListBuildings = Selection.Buildings;
            }
            Vector3 Point;
            if (Selection == null)
            {
                Point = Ground;
            }
            else
            {
                Point = Selection.Point;
            }
            if (Deleting)
            {
                BuildingItem Target = WallPlan.Under(ListBuildings, Point, Floor);
                Ghost = new BuildResult();
                Ghost.BuildingGhost = Target;
                Ghost.Valid = false;
                FurnitureItem Note = NoticeboardNotes.At(ListFurniture, Point, Floor);
                if (Note != null)
                {
                    Ghost.BuildingGhost = null;
                    Ghost.FurnitureGhost = Note;
                    Ghost.Reason = "Enter deletes it";
                    return;
                }
                if (Target == null)
                {
                    Ghost.Reason = "Aim at a wall or floor";
                }
                else
                {
                    Ghost.Reason = "Enter deletes it";
                }
                return;
            }

            if (Grabbing && Held == null)
            {
                FurnitureItem Under = BuildPlan.FurnitureAt(ListFurniture, Point, Floor);
                Ghost = new BuildResult();
                Ghost.FurnitureGhost = Under;
                Ghost.Valid = Under != null;
                if (Under == null)
                {
                    Ghost.Reason = "Aim at furniture";
                }
                else if (NoticeboardNotes.Attached(Under, ListFurniture) != null)
                {
                    Ghost.Valid = false;
                    Ghost.Reason = "Move the pinned notes first";
                }
                else if (HangingChains.UnsupportedAfterRemoving(Under, ListFurniture) != null)
                {
                    Ghost.Valid = false;
                    Ghost.Reason = "Move the hanging pieces below it first";
                }
                else
                {
                    Ghost.Reason = "Enter picks it up";
                }
                return;
            }

            if (Held != null)
            {
                Vector3 At = BuildFloor.SnapCenter(Point, Tile, Grid);
                Held.Position = new Vector3(At.X, At.Y, BuildFloor.Surface(Floor));
                Held.Floor = Floor;
                Held.Angle = Angle;
                Ghost = new BuildResult();
                Ghost.FurnitureGhost = Held;
                BuildResult Outside = BuildResult.Outside(Selection, Point);
                if (Outside != null)
                {
                    Ghost.Reason = Outside.Reason;
                    return;
                }

                string Reason = BuildPlan.Refuse(Held, ListFurniture, ListBuildings, Point, Tile, Selection);
                BuildPlan.AlignGroundDressing(Held, Selection);
                Ghost.Valid = Reason == null;
                Ghost.Reason = Reason;
                return;
            }

            if (WallPlan.Handles(Item))
            {
                Ghost = WallPlan.Preview(Item, Point, AnchorHere(Selection), HasAnchor, Floor, Grid, Tile, ListBuildings, ListFurniture, Angle, OverheadBeam);
            }
            else
            {
                Ghost = BuildPlan.Preview(Item, Point, AnchorHere(Selection), HasAnchor, Floor, Grid, Tile, ListFurniture, ListBuildings, Angle, Selection);
                BuildPlan.AlignGroundDressing(Ghost.FurnitureGhost, Selection);
            }
            BuildResult OutsidePlacement = BuildResult.Outside(Selection, Point);
            if (OutsidePlacement != null && Ghost != null)
            {
                Ghost.Valid = false;
                Ghost.Reason = OutsidePlacement.Reason;
            }

            if (Ghost.Valid && !CanPay())
            {
                Ghost.Valid = false;
                Ghost.Reason = "Not enough money";
            }
        }

        protected override bool PickPointerTarget(Ray Ray, float Distance, int? ConstructionFloor, bool Solids, out ChunkSurfaceHit Hit)
        {
            string Name = Item;
            if (Held != null)
            {
                Name = Held.Interaction;
            }
            CatalogItem Card = BuildCatalog.Find(Name);
            bool NoticePlacement = !Deleting && Card != null && Card.Rule == PlaceRule.Noticeboard;
            if (Held == null && (Grabbing || Deleting) && MapCursor.TryPick(MapManager.UpdatedMaps, Ray, Distance, ConstructionFloor, true, true, out Hit)
                && Hit.Furniture != null && Hit.Furniture.Interaction == NoticeboardNotes.BoardName)
            {
                return true;
            }

            bool SurfacePlacement = NoticePlacement || (!Deleting && Card != null && Card.Rule == PlaceRule.Surface);
            return MapCursor.TryPick(MapManager.UpdatedMaps, Ray, Distance, ConstructionFloor, Solids || NoticePlacement, SurfacePlacement, out Hit);
        }

        void Place(Vector3 Ground, float Tile)
        {
            MapInfo Here = CurrentInfo();
            MapInfo.PieceSelection Selection;
            if (Here == null)
            {
                Selection = null;
            }
            else
            {
                Selection = Here.SelectPieces(Ground);
            }
            IList<FurnitureItem> ListFurniture;
            if (Selection == null)
            {
                ListFurniture = null;
            }
            else
            {
                ListFurniture = Selection.Furniture;
            }
            IList<BuildingItem> ListBuildings;
            if (Selection == null)
            {
                ListBuildings = null;
            }
            else
            {
                ListBuildings = Selection.Buildings;
            }
            Vector3 Point;
            if (Selection == null)
            {
                Point = Ground;
            }
            else
            {
                Point = Selection.Point;
            }
            if (Deleting)
            {
                FurnitureItem Note = NoticeboardNotes.At(ListFurniture, Point, Floor);
                if (Note != null)
                {
                    BoxPlace.Drop(Here, Note);
                    return;
                }
                BuildingItem Target = WallPlan.Under(ListBuildings, Point, Floor);
                if (Target != null)
                {
                    BoxPlace.Drop(Here, Target);
                }

                return;
            }

            if (Grabbing && Held == null)
            {
                Held = BuildPlan.FurnitureAt(ListFurniture, Point, Floor);
                if (Held != null && (HangingChains.UnsupportedAfterRemoving(Held, ListFurniture) != null || NoticeboardNotes.Attached(Held, ListFurniture) != null))
                {
                    Held = null;
                    return;
                }
                if (Held != null)
                {
                    HeldChunk = Here;
                    BoxPlace.Drop(Here, Held);
                    HeldHome = Held.Position;
                    HeldAngle = Held.Angle;
                    HeldFloor = Held.Floor;
                    Angle = Held.Angle;
                    Floor = Held.Floor;
                }

                return;
            }

            if (Held != null)
            {
                BuildResult Outside = BuildResult.Outside(Selection, Point);
                if (Outside != null)
                {
                    Outside.FurnitureGhost = Held;
                    Ghost = Outside;
                    return;
                }

                if (Ghost != null && Ghost.Valid)
                {
                    BoxPlace.Keep(Selection, Held);
                    PlayerCharacter SelectedCharacter;

                    if (Owner.Session == null)
                    {
                        SelectedCharacter = null;
                    }
                    else
                    {
                        SelectedCharacter = Owner.Session.Controlled;
                    }

                    LifeKnowledge.ShareMovedFurniture(SelectedCharacter, HeldChunk, HeldHome, Selection.Chunk, Held, Owner.Session);
                    Held = null;
                }

                return;
            }

            if (WallPlan.IsSpan(Item) && !HasAnchor)
            {
                Anchor = BuildFloor.SnapCorner(Ground, Tile, Grid);
                AnchorChunk = Here;
                HasAnchor = true;
                return;
            }

            if (Ghost == null || !Ghost.Valid || !CanPay())
            {
                return;
            }

            BuildResult OutsidePlacement = BuildResult.Outside(Selection, Point);
            if (OutsidePlacement != null)
            {
                Ghost = OutsidePlacement;
                return;
            }

            bool Anywhere = PlotSale.StandsAnywhere(Item);
            BuildResult Result;
            if (WallPlan.Handles(Item))
            {
                Result = WallPlan.Commit(Item, Point, AnchorHere(Selection), HasAnchor, Floor, Grid, Tile, ListBuildings, ListFurniture, Angle, OverheadBeam);
            }
            else
            {
                Result = BuildPlan.Commit(Item, Point, AnchorHere(Selection), HasAnchor, Floor, Grid, Tile, ListFurniture, ListBuildings, Angle, Selection);
            }
            if (!Result.Valid)
            {
                Ghost = Result;
                return;
            }

            BuildingZone Zone = BuildingZones.At(Here, Ground.X, Ground.Y);
            string Buyer;
            if (Owner.Session == null)
            {
                Buyer = null;
            }
            else
            {
                Buyer = Owner.Session.HouseholdId;
            }
            bool Admin = Owner.Session != null && Owner.Session.AdminOpen;
            if (!Anywhere && !PlotSale.MayBuild(Zone, Buyer, Admin))
            {
                Ghost = new BuildResult();
                Ghost.Reason = "This plot is not yours.";
                return;
            }

            Result.Apply(Selection);
            if (Zone != null)
            {
                foreach (FurnitureItem ActiveFurniture in Result.AddFurniture)
                {
                    LifeKnowledge.SharePlacedFurniture(Zone, Here, ActiveFurniture, Owner.Session);
                }
            }

            if (MapManager.Home != null)
            {
                if (Item == "Garden Plot")
                {
                    MapManager.Home.Stations.Garden = true;
                }
                else if (Item == "Fishing Spot")
                {
                    MapManager.Home.Stations.Fishing = true;
                }
                else if (Item == "Forge")
                {
                    MapManager.Home.Stations.Forge = true;
                }
                else if (Item == "Alchemy Bench")
                {
                    MapManager.Home.Stations.Lab = true;
                }
                else if (Item == "Bed" || Item == "Tent")
                {
                    MapManager.Home.Stations.Beds++;
                }
            }

            int Cost = Price();
            if (Cost > 0 && Owner.Session != null)
            {
                Owner.Session.Funds -= Cost;
            }

            HasAnchor = false;
        }

        int Price()
        {
            CatalogItem Card = BuildCatalog.Find(Item);
            if (Card != null)
            {
                return Card.Price;
            }

            SurfaceItem Surface = WallCatalog.Find(Item);
            if (Surface != null)
            {
                return Surface.Price;
            }

            return 0;
        }

        bool CanPay()
        {
            if (Grabbing || Deleting || Held != null || Owner.Session == null)
            {
                return true;
            }

            return Owner.Session.Funds >= Price();
        }

        void PutBack()
        {
            if (Held == null)
            {
                return;
            }

            Held.Position = HeldHome;
            Held.Angle = HeldAngle;
            Held.Floor = HeldFloor;
            MapInfo HeldChunk2 = HeldChunk;

            MapInfo HeldChunkOrDefault;

            if (HeldChunk2 != null)
            {
                HeldChunkOrDefault = HeldChunk2;
            }
            else
            {
                HeldChunkOrDefault = CurrentInfo();
            }

            BoxPlace.Keep(HeldChunkOrDefault, Held);
            Held = null;
        }

        // The anchor stays where it was set in the world even after the cursor crosses into another chunk.
        Vector3 AnchorHere(MapInfo.PieceSelection Selection)
        {
            if (Selection == null)
            {
                return Anchor;
            }

            Vector3 InCurrentChunk = ChunkOrigin.Rebase(Anchor, AnchorChunk, Selection.Chunk);
            if (Selection.Structure == null || Selection.Chunk.MapMapContainer == null)
            {
                return InCurrentChunk;
            }

            double WorldX = Selection.Chunk.MapMapContainer.OffsetX + InCurrentChunk.X;
            double WorldY = Selection.Chunk.MapMapContainer.OffsetY + InCurrentChunk.Y;
            return new Vector3((float)(WorldX - Selection.Structure.OriginX), (float)(WorldY - Selection.Structure.OriginY), InCurrentChunk.Z);
        }

        void Frame()
        {
            Vector3 Cursor = Owner.Cursor.LocalPosition;
            Vector3 Ground = CursorGround.From(Cursor);
            MapCursor.ShowTile(CurrentMap(), Ground, MapCursor.TileOf(CurrentMap()));
            LifeSimFreeCamera.Frame(Owner.Camera, Owner.Cursor.WorldPosition);
        }

        void StopPlacing(LifeSimMap Map)
        {
            if (Map == null)
            {
                return;
            }

            Map.BuildPlacing = false;
            Map.HideFloorsAbove = false;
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

        protected override void OnCancelPanel()
        {
            PutBack();
            StopPlacing(CurrentMap());
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBuildCursor(Owner, MapManager, ListActionMenuChoice, Item, Grabbing, Deleting);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Owner.Camera != null && Ghost != null && (Ghost.FurnitureGhost != null || Ghost.BuildingGhost != null))
            {
                g.End();
                Viewport Pane = g.GraphicsDevice.Viewport;
                float Aspect;
                if (Pane.Height > 0)
                {
                    Aspect = Pane.Width / (float)Pane.Height;
                }
                else
                {
                    Aspect = 1f;
                }
                Matrix Projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.PiOver4, Aspect, 1f, 10000f);
                PlacedPiece Piece;

                PlacedPiece SelectedPlacedPiece = (PlacedPiece)Ghost.FurnitureGhost;

                if (SelectedPlacedPiece != null)
                {
                    Piece = SelectedPlacedPiece;
                }
                else
                {
                    Piece = Ghost.BuildingGhost;
                }
                Vector3 Shift = ChunkOrigin.Shift(Piece, GhostShift);
                if (Ghost.FurnitureGhost != null)
                {
                    PlacedBoxDraw.Ghost(g.GraphicsDevice, Ghost.FurnitureGhost, Ghost.Valid, Owner.Camera.View, Projection, Shift);
                    float Tile = MapCursor.TileOf(CurrentMap());
                    PlacedBoxDraw.UseMarks(g.GraphicsDevice, FurnitureUse.Tiles(Ghost.FurnitureGhost, Tile), Tile, Owner.Camera.View, Projection, Shift);
                }
                else
                {
                    PlacedBoxDraw.Ghost(g.GraphicsDevice, Ghost.BuildingGhost, Ghost.Valid, Owner.Camera.View, Projection, Shift);
                }

                g.Begin();
            }

            MapManager.BeginOverlay(g);
            string GridLabel;
            if (Grid)
            {
                GridLabel = "Grid On";
            }
            else
            {
                GridLabel = "Grid Off";
            }
            string Aim;
            if (Deleting)
            {
                Aim = "Delete";
            }
            else
 if (Grabbing)
                {
                    Aim = "Grab";
                }
                else
 if (HasAnchor)
                    {
                        Aim = "Set the other end";
                    }
                    else
                    {
                        Aim = Item;
                    }
            Color SelectedTextColor;

            if (Ghost != null && Ghost.Valid)
            {
                SelectedTextColor = Color.White;
            }
            else
            {
                SelectedTextColor = Color.Red;
            }

            TextHelper.DrawText(g, Aim + "   Floor " + (Floor + 1) + "   " + GridLabel, new Vector2(40, 20), SelectedTextColor);
            string Hint;
            if (PointerMiss)
            {
                Hint = "No surface under pointer";
            }
            else
 if (Deleting)
                {
                    Hint = "Arrows / mouse hover aim    Enter delete    Cancel back";
                }
                else
 if (Grabbing)
                    {
                        Hint = "Arrows / mouse hover aim    Enter pick or drop    Cancel back";
                    }
                    else
                    {
                        Hint = "Arrows / mouse hover aim    G grid    Q/E floor    Enter place    Cancel back";
                    }
            bool CanRotatePiece = !Deleting && (!Grabbing || Held != null) && (!WallPlan.Handles(Item) || WallPlan.Rotates(Item));

            if (CanRotatePiece)
            {
                bool HeldCondition2 = Held != null;
                if (!HeldCondition2)
                {
                    CatalogItem SelectedCatalogItem2 = BuildCatalog.Find(Item);
                    PlaceRule? Rule3 = null;
                    if (SelectedCatalogItem2 != null)
                    {
                        Rule3 = SelectedCatalogItem2.Rule;
                    }
            
                    HeldCondition2 = Rule3 != PlaceRule.Wall;
                }
            
                CanRotatePiece = (HeldCondition2);
            }

            if (CanRotatePiece)
            {
                Hint += "    Wheel / R rotate";
            }
            if (WallPlan.CanPlaceOverhead(Item))
            {
                Hint += "    T upright / overhead";
            }
            bool OutsideZone = Ghost != null && !Ghost.Valid && Ghost.Reason == "This spot is outside a building zone.";
            if (!OutsideZone && Ghost != null && !string.IsNullOrEmpty(Ghost.Reason) && !Ghost.Valid)
            {
                Hint = Ghost.Reason;
            }

            TextHelper.DrawText(g, Hint, new Vector2(40, 48), Color.LightGray);
            if (OutsideZone)
            {
                TextHelper.DrawText(g, Ghost.Reason, new Vector2(40, 104), Color.OrangeRed);
            }
            if (Owner.Session != null)
            {
                TextHelper.DrawText(g, "Funds  " + Owner.Session.Funds, new Vector2(40, 76), Color.Gold);
            }
        }
    }
}
