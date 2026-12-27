using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class ActionPanelAutoMove : ActionPanelDeathmatch
    {
        private class SquadAutoMovement
        {
            public readonly Squad Owner;
            public readonly int PlayerIndex;
            public readonly int SquadIndex;
            public readonly Vector3 StartPosition;
            public Vector3 LastPosition;
            public Terrain LastTerrain;

            public SquadAutoMovement(int PlayerIndex, int SquadIndex, Squad Owner, Terrain LastTerrain)
            {
                this.PlayerIndex = PlayerIndex;
                this.SquadIndex = SquadIndex;
                this.Owner = Owner;
                this.LastTerrain = LastTerrain;
                StartPosition = Owner.Position;

                LastPosition = StartPosition;
            }
        }

        private const string PanelName = "AutoMove";

        private const double AnimationLengthInSeconds = 2;
        private const float Friction = 2;
        private const float Gravity = 1;

        private double TimeElapsed;
        private int LastSquadIndex;

        private List<SquadAutoMovement> ListSquadAutoMovement;

        public ActionPanelAutoMove(DeathmatchMap Map)
            : base(PanelName, Map, false)
        {
            ListSquadAutoMovement = new List<SquadAutoMovement>();
        }

        public ActionPanelAutoMove(DeathmatchMap Map, int PlayerIndex, int SquadIndex, Squad SquadToMove)
            : base(PanelName, Map, false)
        {
            ListSquadAutoMovement = new List<SquadAutoMovement>();
            ListSquadAutoMovement.Add(new SquadAutoMovement(PlayerIndex, SquadIndex, SquadToMove, Map.GetTerrain(SquadToMove.Position)));
        }

        public override void OnSelect()
        {
            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                Player ActivePlayer = Map.ListPlayer[P];
                for (int S = 0; S < ActivePlayer.ListSquad.Count; S++)
                {
                    Squad ActiveSquad = ActivePlayer.ListSquad[S];
                    if (ActiveSquad.Speed != Vector3.Zero && !ActiveSquad.IsDead)
                    {
                        ListSquadAutoMovement.Add(new SquadAutoMovement(P, S, ActiveSquad, Map.GetTerrain(ActiveSquad.Position)));
                    }
                }
            }

            LastSquadIndex = ListSquadAutoMovement.Count;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ListSquadAutoMovement.Count > 0)
            {
                if (ListSquadAutoMovement.Count == 1)
                {
                    Map.CursorPosition = Map.GetCenterWorldPosition(ListSquadAutoMovement[0].LastTerrain);
                    Map.CursorPositionVisible = ListSquadAutoMovement[0].Owner.Position;
                }
                else
                {
                    Map.CursorPosition = ListSquadAutoMovement[0].StartPosition;
                    Map.CursorPositionVisible = Map.CursorPosition;
                }

                float FrameProgress = (float)(gameTime.ElapsedGameTime.TotalSeconds / AnimationLengthInSeconds);

                for (int S = LastSquadIndex - 1; S >= 0; --S)
                {
                    LastSquadIndex = S;

                    if (ListSquadAutoMovement[S].Owner.CurrentLeader == null || ListSquadAutoMovement[S].Owner.IsDead)
                    {
                        Map.LayerManager.UnitKilled(ListSquadAutoMovement[S].PlayerIndex);
                        ListSquadAutoMovement.RemoveAt(S);
                        return;
                    }

                    Vector3 NextPosition = ListSquadAutoMovement[S].LastPosition + Map.ConvertToWorldDistance(ListSquadAutoMovement[S].Owner.Speed) * FrameProgress;
                    if (ListSquadAutoMovement[S].Owner.IsOnGround)
                    {
                        NextPosition.Z = ListSquadAutoMovement[S].LastPosition.Z;
                    }

                    ListSquadAutoMovement[S].Owner.SetPosition(NextPosition);
                    Terrain NextTerrain = Map.GetTerrain(ListSquadAutoMovement[S].Owner.Position);

                    if (NextTerrain != ListSquadAutoMovement[S].LastTerrain)
                    {
                        Map.LayerManager.UnitMoved(ListSquadAutoMovement[S].PlayerIndex);
                    }

                    if (NextTerrain != null && ListSquadAutoMovement[S].Owner.Speed.Z <= 0
                        && IsOnGround(ListSquadAutoMovement[S]))
                    {
                        float NewSpeedX = ListSquadAutoMovement[S].Owner.Speed.X;
                        float NewSpeedY = ListSquadAutoMovement[S].Owner.Speed.Y;
                        float NewSpeedZ = ListSquadAutoMovement[S].Owner.Speed.Z;

                        if (ListSquadAutoMovement[S].Owner.IsStunned)
                        {
                            if (NewSpeedX > FrameProgress * Friction)
                                NewSpeedX -= FrameProgress * Friction;
                            else if (NewSpeedX < FrameProgress * -Friction)
                                NewSpeedX += FrameProgress * Friction;
                            else
                                NewSpeedX = 0;

                            if (NewSpeedY > FrameProgress * Friction)
                                NewSpeedY -= FrameProgress * Friction;
                            else if (NewSpeedY < FrameProgress * -Friction)
                                NewSpeedY += FrameProgress * Friction;
                            else
                                NewSpeedY = 0;
                        }
                        else
                        {
                            if (NewSpeedX > FrameProgress * Friction * 10)
                                NewSpeedX -= FrameProgress * Friction * 10;
                            else if (NewSpeedX < FrameProgress * -Friction * 10)
                                NewSpeedX += FrameProgress * Friction * 10;
                            else
                                NewSpeedX = 0;

                            if (NewSpeedY > FrameProgress * Friction * 10)
                                NewSpeedY -= FrameProgress * Friction * 10;
                            else if (NewSpeedY < FrameProgress * -Friction * 10)
                                NewSpeedY += FrameProgress * Friction * 10;
                            else
                                NewSpeedY = 0;
                        }

                        if (NewSpeedX == 0 && NewSpeedY == 0)
                        {
                            NewSpeedZ = 0;
                        }

                        ListSquadAutoMovement[S].Owner.Speed = new Vector3(NewSpeedX, NewSpeedY, NewSpeedZ);

                        ListSquadAutoMovement[S].Owner.IsOnGround = true;
                        if (NewSpeedX == 0 && NewSpeedY == 0 && NewSpeedZ == 0)
                        {
                            ListSquadAutoMovement[S].Owner.SetPosition(Map.GetCenterWorldPosition(ListSquadAutoMovement[S].LastTerrain));
                            Map.LayerManager.UnitMoved(ListSquadAutoMovement[S].PlayerIndex);
                            ListSquadAutoMovement.RemoveAt(S);
                            return;
                        }
                    }
                    else
                    {
                        ListSquadAutoMovement[S].Owner.Speed = new Vector3(ListSquadAutoMovement[S].Owner.Speed.X, ListSquadAutoMovement[S].Owner.Speed.Y, ListSquadAutoMovement[S].Owner.Speed.Z - FrameProgress * Gravity * 32);

                        if (ListSquadAutoMovement[S].Owner.Speed.Z < 0)
                        {
                            Terrain LandedTerrain = GetLandingTerrain(ListSquadAutoMovement[S], FrameProgress);

                            if (LandedTerrain != null)
                            {
                                if (ListSquadAutoMovement[S].Owner.IsStunned)
                                {
                                    ListSquadAutoMovement[S].Owner.Speed = new Vector3(ListSquadAutoMovement[S].Owner.Speed.X, ListSquadAutoMovement[S].Owner.Speed.Y, 0);
                                }
                                else
                                {
                                    ListSquadAutoMovement[S].Owner.Speed = Vector3.Zero;
                                }
                                ListSquadAutoMovement[S].Owner.CurrentTerrainIndex = LandedTerrain.TerrainTypeIndex;
                                ListSquadAutoMovement[S].Owner.SetPosition(new Vector3(ListSquadAutoMovement[S].Owner.Position.X, ListSquadAutoMovement[S].Owner.Position.Y, LandedTerrain.WorldPosition.Z));
                                ListSquadAutoMovement[S].Owner.IsOnGround = true;
                                Map.LayerManager.UnitMoved(ListSquadAutoMovement[S].PlayerIndex);
                            }
                        }

                        if (TimeElapsed > AnimationLengthInSeconds)
                        {
                            ListSquadAutoMovement.RemoveAt(S);
                            return;
                        }
                    }

                    if (CheckForCollisions(ListSquadAutoMovement[S], FrameProgress))
                    {
                        ListSquadAutoMovement[S].Owner.SetPosition(Map.GetCenterWorldPosition(ListSquadAutoMovement[S].LastTerrain));
                        Map.LayerManager.UnitMoved(ListSquadAutoMovement[S].PlayerIndex);
                        //TODO: bounche against walls
                        ListSquadAutoMovement.RemoveAt(S);
                        return;
                    }

                    ListSquadAutoMovement[S].LastPosition = ListSquadAutoMovement[S].Owner.Position;
                    Terrain ReachedTerrain = Map.GetTerrain(ListSquadAutoMovement[S].Owner.Position);
                    if (ReachedTerrain != null)
                    {
                        ListSquadAutoMovement[S].LastTerrain = ReachedTerrain;
                    }
                }

                LastSquadIndex = ListSquadAutoMovement.Count;
                TimeElapsed += gameTime.ElapsedGameTime.TotalSeconds;
            }
            else
            {
                RemoveFromPanelList(this);
            }
        }

        private bool CheckForCollisions(SquadAutoMovement ActiveSquad, float FrameProgress)
        {
            Vector3 NextPosition = ActiveSquad.Owner.Position;

            if (!Map.IsInsideMap(NextPosition) || NextPosition.Z < 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelFallToDeath(Map, ActiveSquad.PlayerIndex, ActiveSquad.SquadIndex));
                return true;
            }

            Terrain NextTerrain = Map.GetTerrain(NextPosition);

            //A robot can jump above the highest layer.
            if (NextTerrain == null || NextTerrain == ActiveSquad.LastTerrain)
            {
                return false;
            }

            if (NextTerrain.TerrainTypeIndex == UnitStats.TerrainWallIndex)
            {
                NonDemoScreen NonDemoScreen = new NonDemoScreen(Map);
                Map.PushScreen(NonDemoScreen);
                NonDemoScreen.InitNonDemo(ActiveSquad.PlayerIndex, ActiveSquad.SquadIndex, 500);
                ActiveSquad.Owner.Speed = Vector3.Zero;
                return true;
            }

            for (int P = 0; P < Map.ListPlayer.Count; P++)
            {
                int SquadIndex = Map.CheckForSquadAtPosition(P, NextPosition, Vector3.Zero);
                if (SquadIndex >= 0 && (P != ActiveSquad.PlayerIndex || SquadIndex != ActiveSquad.SquadIndex))
                {
                    NonDemoScreen NonDemoScreen = new NonDemoScreen(Map);
                    Map.PushScreen(NonDemoScreen);
                    NonDemoScreen.InitNonDemo(ActiveSquad.PlayerIndex, ActiveSquad.SquadIndex, 500);
                    ActiveSquad.Owner.Speed = Vector3.Zero;
                    return true;
                }
            }

            return false;
        }

        private Terrain GetLandingTerrain(SquadAutoMovement ActiveSquad, float FrameProgress)
        {
            Vector3 NextPosition = ActiveSquad.Owner.Position;
            float LastZ = ActiveSquad.LastPosition.Z;
            DeathmatchMap OwnerMap = Map.GetMapAtPosition(ActiveSquad.Owner.Position);
            Vector3 SquadGridPosition = OwnerMap.ConvertToGridPosition(ActiveSquad.Owner.Position);

            for (int L = 0; L < OwnerMap.LayerManager.ListLayer.Count; ++L)
            {
                Terrain NextTerrain = OwnerMap.GetTerrainAtGridPosition((int)SquadGridPosition.X, (int)SquadGridPosition.Y, L);

                if (NextTerrain != null && NextTerrain.TerrainTypeIndex == UnitStats.TerrainLandIndex)
                {
                    float GroundZValue = NextTerrain.WorldPosition.Z;

                    //Not touching yet but will touch next frame
                    if (LastZ > GroundZValue && NextPosition.Z < GroundZValue)
                    {
                        return NextTerrain;
                    }
                }
            }

            return null;
        }

        private bool IsOnGround(SquadAutoMovement ActiveSquad)
        {
            return ActiveSquad.Owner.CurrentTerrainIndex == UnitStats.TerrainLandIndex
                && Map.GetTerrain(ActiveSquad.Owner.Position).TerrainTypeIndex != UnitStats.TerrainVoidIndex;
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
            return new ActionPanelAutoMove(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
