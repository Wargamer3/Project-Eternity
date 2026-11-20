using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public partial class ActionPanelLifeCursor
    {
        void Confirm(Vector3 Ground)
        {
            if (PointerMiss)
            {
                return;
            }

            LifeSimMap Map = CurrentMap();
            float Tile = MapCursor.TileOf(Map);
            Ground = MapCursor.ClampToChunk(Ground, CurrentInfo(), Tile);
            PlayerCharacter Person;

            if (PointerPerson != null)
            {
                Person = PointerPerson;
            }
            else
            {
                Person = PersonAt(Map, Ground, Tile);
            }
            if (Owner.Session.LifeSelection == null)
            {
                if (Person != null)
                {
                    Owner.Session.LifeSelection = Person;
                }

                return;
            }

            Owner.Session.PracticeNote = "";
            RefreshReach();
            if (Reachable.Count == 1)
            {
                AddToPanelListAndSelect(new ActionPanelInteract(Owner, MapManager, ListActionMenuChoice, Reachable[0]));
                return;
            }

            if (Reachable.Count > 1)
            {
                AddToPanelListAndSelect(new ActionPanelInteract(Owner, MapManager, ListActionMenuChoice, new List<InteractTarget>(Reachable)));
                return;
            }

            Vector3 Spot = WalkTarget();
            CharacterJourney.QueueWalk(Owner.Session.LifeSelection, Spot, CurrentInfo());
        }

        public Vector3 WalkTarget()
        {
            Vector3 Spot;
            if (PickedHeight.HasValue && Floor == 0)
            {
                Spot = Aim;
            }
            else
            {
                Spot = BuildFloor.SnapCenter(Aim, MapCursor.TileOf(CurrentMap()), Grid);
            }
            if (PickedHeight != null)
            {
                Spot.Z = PickedHeight.Value;
            }
            else
            {
                Spot.Z = HeightField.View(CurrentInfo(), Spot.X, Spot.Y, Floor);
            }
            return Spot;
        }

        void RefreshReach()
        {
            Reachable.Clear();
            Marked.Clear();
            PlayerCharacter Actor;
            if (Owner.Session == null)
            {
                Actor = null;
            }
            else
            {
                Actor = Owner.Session.LifeSelection;
            }
            InteractionContext Shared = new InteractionContext();
            Shared.Area = CurrentInfo();
            Shared.Home = MapManager.Home;
            Shared.Session = Owner.Session;
            Shared.EnterDungeon = EnterDungeon;
            MapInfo Stood = CurrentInfo();
            IList<PlayerCharacter> ListNearPeople;

            if (Stood != null)
            {
                ListNearPeople = Stood.People;
            }
            else
            {
                ListNearPeople = null;
            }
            List<InteractTarget> ListFound = LifeOrder.Nearby(Actor, Aim, Floor, CurrentBoxes(), ListNearPeople, Shared);
            for (int F = 0; F < ListFound.Count; F++)
            {
                Reachable.Add(ListFound[F]);
                FurnitureItem Box = ListFound[F].Target as FurnitureItem;
                if (Box != null)
                {
                    Marked.Add(Box);
                }
            }
        }

        PlayerCharacter PersonAt(LifeSimMap Map, Vector3 Ground, float Tile)
        {
            if (Map == null || Map.ListCharacter == null || Tile <= 0f)
            {
                return null;
            }

            int X = (int)System.Math.Floor(Ground.X / Tile);
            int Y = (int)System.Math.Floor(Ground.Y / Tile);
            PlayerCharacter Best = null;
            float BestDistance = float.MaxValue;
            for (int C = 0; C < Map.ListCharacter.Count; C++)
            {
                PlayerCharacter Who = Map.ListCharacter[C];
                if (Who == null || BuildFloor.Index(Who.Position.Z) != Floor)
                {
                    continue;
                }

                if ((int)System.Math.Floor(Who.Position.X / Tile) != X || (int)System.Math.Floor(Who.Position.Y / Tile) != Y)
                {
                    continue;
                }

                float DX = Who.Position.X - Ground.X;
                float DY = Who.Position.Y - Ground.Y;
                float Distance = DX * DX + DY * DY;
                if (Distance < BestDistance)
                {
                    Best = Who;
                    BestDistance = Distance;
                }
            }

            return Best;
        }

        string Describe()
        {
            PlayerCharacter Chosen;
            if (Owner.Session == null)
            {
                Chosen = null;
            }
            else
            {
                Chosen = Owner.Session.LifeSelection;
            }
            if (Chosen == null)
            {
                if (AimedPerson != null)
                {
                    return "Enter selects " + AimedPerson.Name;
                }

                return "Aim at a character";
            }

            if (Owner.Session != null && !string.IsNullOrEmpty(Owner.Session.PracticeNote))
            {
                return Owner.Session.PracticeNote;
            }

            if (Reachable.Count > 1)
            {
                return "Enter chooses what " + Chosen.Name + " uses";
            }

            if (Reachable.Count == 1)
            {
                return "Enter opens " + Reachable[0].Label;
            }

            return "Enter sends " + Chosen.Name + " here";
        }

        IList<FurnitureItem> CurrentBoxes()
        {
            MapInfo Here = CurrentInfo();
            if (Here == null)
            {
                return null;
            }

            return Here.SelectPieces(CursorGround.From(Owner.Cursor.LocalPosition)).Furniture;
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
}
