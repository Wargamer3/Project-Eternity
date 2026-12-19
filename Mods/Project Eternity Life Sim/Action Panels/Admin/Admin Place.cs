using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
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
                PlayerCharacter SelectedCharacter;

                if (Owner.Session == null)
                {
                    SelectedCharacter = null;
                }
                else
                {
                    SelectedCharacter = Owner.Session.Controlled;
                }

                LifeKnowledge.ShareRemovedFurniture(Zone, Here, Furniture, LocalPosition, Owner.Session, SelectedCharacter);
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
