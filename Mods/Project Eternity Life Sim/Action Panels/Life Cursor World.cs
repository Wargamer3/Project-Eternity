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
        void SeedWorld()
        {
            WorldX = Owner.Cursor.WorldPosition.X;
            WorldY = Owner.Cursor.WorldPosition.Z;
            HasWorld = true;
        }

        void SettleWorld()
        {
            EnsureCamera();
            TrackFollow();
            WorldCursor Cursor = Owner.Cursor;
            MapInfo Next = ChunkCross.At(WorldX, WorldY);
            if (Next != null)
            {
                MapManager.AwakeMap(Next);
            }
            else
            {
                HoldInChunk(Cursor.CurrentMapInfo);
            }

            bool Placed = Cursor.MoveTo(WorldX, WorldY, BuildFloor.Surface(Floor));
            LifeSimMap Map = CurrentMap();
            float Tile = MapCursor.TileOf(Map);
            Vector3 Ground;
            if (Placed)
            {
                Ground = new Vector3(Cursor.LocalPosition.X, Cursor.LocalPosition.Z, Cursor.LocalPosition.Y);
            }
            else
            {
                MapInfo Here = Cursor.CurrentMapInfo;
                float OriginX;
                if (Here == null || Here.MapMapContainer == null)
                {
                    OriginX = 0f;
                }
                else
                {
                    OriginX = Here.MapMapContainer.OffsetX;
                }
                float OriginY;
                if (Here == null || Here.MapMapContainer == null)
                {
                    OriginY = 0f;
                }
                else
                {
                    OriginY = Here.MapMapContainer.OffsetY;
                }
                Ground = MapCursor.ClampToChunk(new Vector3(WorldX - OriginX, WorldY - OriginY, 0f), Here, Tile);
            }

            MapInfo Landed = Cursor.CurrentMapInfo;
            float Height;
            if (FollowHeight >= 0f)
            {
                Height = FollowHeight;
            }
            else
 if (PickedHeight != null)
                {
                    Height = PickedHeight.Value;
                }
                else
                {
                    Height = HeightField.View(Landed, Ground.X, Ground.Y, Floor);
                }
            Ground.Z = Height;
            Aim = Ground;
            Vector3 Render = new Vector3(Ground.X, Height, Ground.Y);
            Cursor.SetLocalPosition(Render);
            MapCursor.ShowTile(Map, Ground, Tile);
            if (Map != null)
            {
                Map.HideFloorsAbove = true;
                Map.ShownFloor = Floor;
                Map.ShowCursor = true;
            }

            // The overseer's fight camera turns and aims the view during a turn-based fight.
            bool WatchingFight = Owner.Session != null && Owner.Session.Fighting;
            if (!WatchingFight)
            {
                TurnCamera();
            }
            Vector3 Target = new Vector3(WorldX, Height, WorldY);
            LifeSimFreeCamera Life = Owner.Camera as LifeSimFreeCamera;
            if (!WatchingFight && (!PointerAiming || Mouse.GetState().RightButton == ButtonState.Pressed))
            {
                if (Life != null)
                {
                    Vector3 SelectedTarget;

                    if (PointerAiming)
                    {
                        SelectedTarget = Life.LookAtTarget;
                    }
                    else
                    {
                        SelectedTarget = Target;
                    }

                    Life.Aim(SelectedTarget);
                }
                else
                {
                    LifeSimFreeCamera.Frame(Owner.Camera, Target);
                }
            }
            if (PointerMiss)
            {
                AimedPerson = null;
            }
            else
 if (PointerPerson != null)
                {
                    AimedPerson = PointerPerson;
                }
                else
                {
                    AimedPerson = PersonAt(Map, Ground, Tile);
                }
            MapInfo PieceInfo = CurrentInfo();
            MapInfo.PieceSelection Selection;
            if (PieceInfo == null)
            {
                Selection = null;
            }
            else
            {
                Selection = PieceInfo.SelectPieces(Ground);
            }
            if (PointerFurniture != null)
            {
                Aimed = PointerFurniture;
            }
            else
 if (Selection == null)
                {
                    Aimed = null;
                }
                else
                {
                    Aimed = BoxPlace.Under(Selection.Furniture, Selection.Point);
                }
            if (Aimed != null && Aimed.Floor != Floor)
            {
                Aimed = null;
            }

            RefreshReach();
            if (PointerMiss)
            {
                Hint = "No surface under pointer";
            }
            else
            {
                Hint = Describe();
            }
        }

        void TrackFollow()
        {
            FollowHeight = -1f;
            if (!Follow || Owner.Session == null)
            {
                return;
            }

            PickedHeight = null;
            PointerPerson = null;
            PointerFurniture = null;
            ClearPointerAim();
            PlayerCharacter Who;

            if (Owner.Session.LifeSelection != null)
            {
                Who = Owner.Session.LifeSelection;
            }
            else
            {
                Who = AimedPerson;
            }
            if (Who == null || Who.SharedMapContex == null)
            {
                Follow = false;
                return;
            }

            MapInfo Home = Who.SharedMapContex.CurrentMapInfo;
            Vector3 Shift = ChunkOrigin.Shift(Home);
            WorldX = Who.Position.X + Shift.X;
            WorldY = Who.Position.Y + Shift.Z;
            FollowHeight = Who.Position.Z + 18f;
            HasWorld = true;
        }

        void TurnCamera()
        {
            EnsureCamera();
            LifeSimFreeCamera Life = Owner.Camera as LifeSimFreeCamera;
            MouseState Now = Mouse.GetState();
            if (Life != null && HasMouse && Now.RightButton == ButtonState.Pressed)
            {
                Life.Orbit(Now.X - PreviousMouse.X, Now.Y - PreviousMouse.Y);
            }

            PreviousMouse = Now;
            HasMouse = true;
        }

        void HoldInChunk(MapInfo Here)
        {
            if (Here == null || Here.MapMapContainer == null)
            {
                return;
            }

            float X = Here.MapMapContainer.OffsetX;
            float Y = Here.MapMapContainer.OffsetY;
            float SpanX = Here.MapMapContainer.SpanX;
            float SpanY = Here.MapMapContainer.SpanY;
            if (SpanX <= 0f || SpanY <= 0f)
            {
                return;
            }

            float Limit = 0.01f;
            if (WorldX < X)
            {
                WorldX = X;
            }
            else if (WorldX > X + SpanX - Limit)
            {
                WorldX = X + SpanX - Limit;
            }

            if (WorldY < Y)
            {
                WorldY = Y;
            }
            else if (WorldY > Y + SpanY - Limit)
            {
                WorldY = Y + SpanY - Limit;
            }
        }

    }
}
