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
        int DungeonCursorFloor = -1;
        Vector2 DungeonCursor;

        void DungeonMove(GameTime gameTime)
        {
            if (OpenDungeonSpells())
            {
                return;
            }

            DungeonRun Run = MapManager.Home.Run();
            int FloorIndex;
            if (!Run.FloorOf.TryGetValue(Owner.Session.PartyId, out FloorIndex))
            {
                Owner.Session.InDungeon = false;
                return;
            }

            DungeonFloor Dungeon = Run.Visit(FloorIndex);
            if (DungeonCursorFloor != FloorIndex)
            {
                DungeonCursorFloor = FloorIndex;
                DungeonCursor = new Vector2(Run.CellX[Owner.Session.PartyId] + 0.5f, Run.CellY[Owner.Session.PartyId] + 0.5f);
            }
            KeyboardState Held = Keyboard.GetState();
            float WishX = 0f;
            float WishY = 0f;
            if (ActiveInputManager.InputLeftHold() || Held.IsKeyDown(Keys.Left) || Held.IsKeyDown(Keys.A))
            {
                WishX -= 1f;
            }
            else if (ActiveInputManager.InputRightHold() || Held.IsKeyDown(Keys.Right) || Held.IsKeyDown(Keys.D))
            {
                WishX += 1f;
            }

            if (ActiveInputManager.InputUpHold() || Held.IsKeyDown(Keys.Up) || Held.IsKeyDown(Keys.W))
            {
                WishY -= 1f;
            }
            else if (ActiveInputManager.InputDownHold() || Held.IsKeyDown(Keys.Down) || Held.IsKeyDown(Keys.S))
            {
                WishY += 1f;
            }

            EnsureCamera();
            TurnCamera();
            LifeSimFreeCamera Life = Owner.Camera as LifeSimFreeCamera;
            LifeSimFreeCamera Life2 = Life;

            float? Yaw2 = null;

            if (Life2 != null)
            {
                Yaw2 = Life2.Yaw;
            }

            float? Yaw3 = Yaw2;

            float YawOrDefault;

            if (Yaw3 != null)
            {
                YawOrDefault = Yaw3.Value;
            }
            else
            {
                YawOrDefault = 0f;
            }

            DungeonCursor = DungeonView.MoveCursor(Dungeon, DungeonCursor, new Vector2(WishX, WishY), (float)gameTime.ElapsedGameTime.TotalSeconds, YawOrDefault);
            if (WishX != 0f || WishY != 0f)
            {
                ClearPointerAim();
            }
            else if (ReadPointerTarget(null, false, out ChunkSurfaceHit Hit))
            {
                DungeonCursor = new Vector2(Hit.LocalPosition.X / DungeonView.Cell, Hit.LocalPosition.Z / DungeonView.Cell);
            }
            int X = (int)DungeonCursor.X;
            int Y = (int)DungeonCursor.Y;

            Owner.Session.DungeonAimX = X;
            Owner.Session.DungeonAimY = Y;
            Vector3 Target = new Vector3(DungeonCursor.X * DungeonView.Cell, 0f, DungeonCursor.Y * DungeonView.Cell);
            Target.Y = DungeonRun.GroundAt(Dungeon, Target.X, Target.Z);
            Owner.Session.DungeonCursorPosition = Target;
            if (Owner.KeyPressed(Keys.F))
            {
                DungeonOrders.AttackNearest(Run, Owner.Session.PartyId);
            }
            if (!PointerMiss && (Owner.KeyPressed(Keys.Enter) || ActiveInputManager.InputConfirmPressed()))
            {
                DungeonOrders.Confirm(MapManager, Owner.Session, X, Y, new Vector2(Target.X, Target.Z));
            }

            if (!PointerAiming || Mouse.GetState().RightButton == ButtonState.Pressed)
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
            }
        }

        bool PickDungeonPointer(Ray Ray, float Distance, out ChunkSurfaceHit Hit)
        {
            Hit = new ChunkSurfaceHit();
            DungeonRun Run = MapManager.Home.Run();
            if (!Run.FloorOf.TryGetValue(Owner.Session.PartyId, out int Floor))
            {
                return false;
            }
            DungeonFloor Dungeon = Run.Visit(Floor);
            if (!DungeonView.PickPosition(Dungeon, Ray, Distance, out Vector3 Position))
            {
                return false;
            }
            Hit = new ChunkSurfaceHit(null, Position, Vector3.Up, Vector3.Distance(Ray.Position, Position));
            return true;
        }

        void InviteHome(PlayerCharacter Who)
        {
            PartyMember Asker = MapManager.Home.Party.Find(Owner.Session.PartyId);
            if (Asker == null || Asker.Body == null || Who == null || Who == Asker.Body)
            {
                return;
            }

            int Residents = 0;
            for (int R = 0; R < MapManager.Home.Party.Roster.Count; R++)
            {
                PartyMember Member = MapManager.Home.Party.Roster[R];
                if (Member.Resident || Member.InParty)
                {
                    Residents++;
                }
            }

            CharacterRelationship Bond = Asker.Body.RelationshipWith(Who);
            if (!Social.CanInvite(Bond.Status, MapManager.Home.Stations.Beds, Residents))
            {
                return;
            }

            string SelectedId;

            if (Who.PartyId.Length > 0)
            {
                SelectedId = Who.PartyId;
            }
            else
            {
                SelectedId = Who.Name;
            }

            MapManager.Home.Party.InviteHome(SelectedId, Who.Name);
        }

        void EnterDungeon()
        {
            DungeonOrders.Enter(MapManager.Home, Owner.Session, Owner.Session.LifeSelection, CurrentInfo());
        }

    }
}
