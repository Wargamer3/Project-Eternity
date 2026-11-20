using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public class ActionPanelPlaceBox : ActionPanelLifeSimPlayer
    {
        readonly BoxKind Kind;
        readonly string Interaction;
        readonly bool Upright;
        readonly string Label;

        public ActionPanelPlaceBox(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, BoxKind Kind, string Interaction, bool Upright, string Label)
            : base("PlaceBox", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Kind = Kind;
            this.Interaction = Interaction;
            this.Upright = Upright;
            this.Label = Label;
        }

        public override void OnSelect()
        {
            MapInfo Here = Owner.Cursor.CurrentMapInfo;
            float Tile = 32f;
            LifeSimMap Map = null;
            if (Here != null && Here.MapMapContainer != null)
            {
                Map = Here.MapMapContainer.ActiveMap as LifeSimMap;
            }

            if (Map != null && Map.TileSize.X > 0)
            {
                Tile = Map.TileSize.X;
            }

            if (Here != null)
            {
                Vector3 Ground = CursorGround.From(Owner.Cursor.LocalPosition);
                if (!BuildingZones.Allows(Here, Ground.X, Ground.Y))
                {
                    RemoveFromPanelList(this);
                    return;
                }

                MapInfo.PieceSelection Selection = Here.SelectPieces(Ground);
                FurnitureItem Box = BoxPlace.Place(Selection.Furniture, Selection.Point, Tile, Kind, Interaction, Upright);
                BoxPlace.Keep(Selection, Box);
                Vector3 LocalPosition = ChunkOrigin.PieceToChunk(Here, Box, Box.Position);
                BuildingZone Zone = BuildingZones.At(Here, LocalPosition.X, LocalPosition.Y);
                if (Zone != null)
                {
                    LifeKnowledge.SharePlacedFurniture(Zone, Here, Box, Owner.Session);
                }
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
            return new ActionPanelPlaceBox(Owner, MapManager, ListActionMenuChoice, Kind, Interaction, Upright, Label);
        }

        public override string ToString()
        {
            return Label;
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelPlaceWall : ActionPanelLifeSimPlayer
    {
        public ActionPanelPlaceWall(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("PlaceWall", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
            MapInfo Here = Owner.Cursor.CurrentMapInfo;
            LifeSimMap Map;
            if (Here == null || Here.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Here.MapMapContainer.ActiveMap as LifeSimMap;
            }
            if (Map != null && Map.TileSize.X > 0 && Here != null)
            {
                Vector3 Ground = CursorGround.From(Owner.Cursor.LocalPosition);
                if (!BuildingZones.Allows(Here, Ground.X, Ground.Y))
                {
                    RemoveFromPanelList(this);
                    return;
                }

                int X;
                int Y;
                BoxPlace.Cell(CursorGround.From(Owner.Cursor.LocalPosition), Map.TileSize.X, out X, out Y);
                BoxPlace.PlaceWall(Map, X, Y);
                BoxPlace.Keep(Here, BoxPlace.Wall(Map.TileSize.X, X, Y));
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
            return new ActionPanelPlaceWall(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Wall";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelAssignCharacter : ActionPanelLifeSimPlayer
    {
        public ActionPanelAssignCharacter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("AssignCharacter", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
            PlayerCharacter Found = CharacterUnderCursor();
            Owner.Session.ToggleAssigned(Found);
            RemoveFromPanelList(this);
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        PlayerCharacter CharacterUnderCursor()
        {
            MapInfo Here = Owner.Cursor.CurrentMapInfo;
            LifeSimMap Map;
            if (Here == null || Here.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Here.MapMapContainer.ActiveMap as LifeSimMap;
            }
            if (Map == null)
            {
                return null;
            }

            return Map.MoveCursorAndGetCharacterUnderMouse();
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
            return new ActionPanelAssignCharacter(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Assign To Player";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelDeleteSelection : ActionPanelLifeSimPlayer
    {
        public ActionPanelDeleteSelection(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice)
            : base("DeleteSelection", Owner, MapManager, ListActionMenuChoice, true)
        {
        }

        public override void OnSelect()
        {
            MapInfo Here = Owner.Cursor.CurrentMapInfo;
            LifeSimMap Map;
            if (Here == null || Here.MapMapContainer == null)
            {
                Map = null;
            }
            else
            {
                Map = Here.MapMapContainer.ActiveMap as LifeSimMap;
            }
            Vector3 Ground = CursorGround.From(Owner.Cursor.LocalPosition);
            bool Removed = false;
            if (Here != null && WaterPlace.RemoveAt(Here.Water, Ground))
            {
                Removed = true;
            }

            MapInfo.PieceSelection Selection;
            if (Here == null)
            {
                Selection = null;
            }
            else
            {
                Selection = Here.SelectPieces(Ground);
            }
            FurnitureItem Furniture;
            if (Selection == null || Removed)
            {
                Furniture = null;
            }
            else
            {
                Furniture = BoxPlace.Under(Selection.Furniture, Selection.Point);
            }
            if (Furniture != null && Here != null)
            {
                Vector3 LocalPosition = ChunkOrigin.PieceToChunk(Here, Furniture, Furniture.Position);
                BuildingZone Zone = BuildingZones.At(Here, LocalPosition.X, LocalPosition.Y);
                PlayerCharacter SelectedActor;

                if (Owner.Session == null)
                {
                    SelectedActor = null;
                }
                else
                {
                    SelectedActor = Owner.Session.Controlled;
                }

                LifeKnowledge.ShareRemovedFurniture(Zone, Here, Furniture, LocalPosition, Owner.Session, SelectedActor);
                BoxPlace.Drop(Here, Furniture);
                Removed = true;
            }
            else if (!Removed && Selection != null && Selection.Buildings != null)
            {
                BuildingItem Building = null;
                for (int B = 0; B < Selection.Buildings.Count; B++)
                {
                    BuildingItem Box = Selection.Buildings[B];
                    if (Box != null && Box.FootprintContains(Selection.Point.X, Selection.Point.Y))
                    {
                        Building = Box;
                    }
                }

                if (Building != null)
                {
                    if (Building.Kind == BuildingKind.Wall && Map != null && Map.TileSize.X > 0)
                    {
                        Vector3 Local = Selection.ToChunk(Building.Position);
                        BoxPlace.ClearWall(Map, (int)(Local.X / Map.TileSize.X), (int)(Local.Y / Map.TileSize.Y));
                    }

                    BoxPlace.Drop(Here, Building);
                    Removed = true;
                }
            }

            if (!Removed && Map != null)
            {
                PlayerCharacter Found = Map.MoveCursorAndGetCharacterUnderMouse();
                if (Found != null)
                {
                    Here.Drop(Found);
                    Owner.Session.Assigned.Remove(Found);
                    if (Owner.Session.Controlled == Found)
                    {
                        Owner.Session.ReleaseCharacter();
                    }
                }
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
            return new ActionPanelDeleteSelection(Owner, MapManager, ListActionMenuChoice);
        }

        public override string ToString()
        {
            return "Delete";
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }

    public class ActionPanelTakeCharacter : ActionPanelLifeSimPlayer
    {
        readonly PlayerCharacter Character;

        public ActionPanelTakeCharacter(PlayerOverseer Owner, NavMapGameManager MapManager, ActionPanelHolder ListActionMenuChoice, PlayerCharacter Character)
            : base("TakeCharacter", Owner, MapManager, ListActionMenuChoice, true)
        {
            this.Character = Character;
        }

        public override void OnSelect()
        {
            Owner.Session.TakeCharacter(Character);
            Owner.ActiveControlledCharacter = Character;
            RemoveAllSubActionPanels();
            AddToPanelListAndSelect(new ActionPanelThirdPersonControlCharacter(Owner, Character, MapManager, ListActionMenuChoice));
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
            return new ActionPanelTakeCharacter(Owner, MapManager, ListActionMenuChoice, Character);
        }

        public override string ToString()
        {
            if (Character == null)
            {
                return "Take";
            }
            else
            {
                return Character.Name;
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
