using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item.ParticleSystem;
using ProjectEternity.GameScreens.BattleMapScreen;
using System.Collections.Generic;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class ActionPanelJump : ActionPanelDeathmatch
    {
        private const string PanelName = "Jump";

        private int PlayerIndex;
        private int SquadIndex;
        private readonly Squad ActiveSquad;
        private List<MovementAlgorithmTile> ListMVChoice;

        private static ArcBeamHelper ArcBeamEffect;
        private int Gravity = 1;
        private float JumpSpeed = 13;

        public ActionPanelJump(DeathmatchMap Map)
            : base(PanelName, Map)
        {
        }

        public ActionPanelJump(DeathmatchMap Map, int PlayerIndex, int SquadIndex, Squad ActiveSquad)
            : base(PanelName, Map)
        {
            this.PlayerIndex = PlayerIndex;
            this.SquadIndex = SquadIndex;
            this.ActiveSquad = ActiveSquad;

            ListMVChoice = new List<MovementAlgorithmTile>();
        }

        public override void OnSelect()
        {
            if (ArcBeamEffect == null)
            {
                ArcBeamEffect = new ArcBeamHelper();
                ArcBeamEffect.InitBillboard(GameScreen.GraphicsDevice, Map.Content);
            }
        }

        public static void AddIfUsable(DeathmatchMap Map, ActionPanel Owner, int PlayerIndex, int SquadIndex, Squad ActiveSquad)
        {
            if (ActiveSquad.CurrentTerrainIndex != UnitStats.TerrainLandIndex)
            {
                return;
            }

            if (IsNextToVoid(Map, ActiveSquad, 1, 0) || IsNextToVoid(Map, ActiveSquad, -1, 0) || IsNextToVoid(Map, ActiveSquad, 0, 1) || IsNextToVoid(Map, ActiveSquad, 0, -1))
            {
                Owner.AddChoiceToCurrentPanel(new ActionPanelJump(Map, PlayerIndex, SquadIndex, ActiveSquad));
            }
        }

        private static bool IsNextToVoid(DeathmatchMap Map, Squad ActiveSquad, int GridOffsetX, int GridOffsetY)
        {
            Terrain NeighbourTerrain = Map.GetNeighbourTerrain(ActiveSquad.Position, GridOffsetX, GridOffsetY, 0);

            return NeighbourTerrain != null && NeighbourTerrain.TerrainTypeIndex == UnitStats.TerrainVoidIndex;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Map.CursorControl(gameTime, ActiveInputManager))
            {
                Vector3 StartPosition = Map.GetFinalPosition(ActiveSquad.Position);
                Vector3 TargetPosition = Map.GetFinalPosition(Map.CursorPosition);
                StartPosition = new Vector3(StartPosition.X, StartPosition.Z, StartPosition.Y);
                TargetPosition = new Vector3(TargetPosition.X, TargetPosition.Z, TargetPosition.Y);

                ArcBeamEffect.UpdateList(StartPosition, TargetPosition, JumpSpeed, Gravity);
                ListMVChoice = GetJumpPositions();
            }

            if (ActiveInputManager.InputConfirmPressed())
            {
                Vector3 StartPosition = Map.GetFinalPosition(ActiveSquad.Position);
                ActiveSquad.SetPosition(StartPosition);
                ActiveSquad.IsOnGround = false;
                ActiveSquad.CurrentTerrainIndex = UnitStats.TerrainAirIndex;
                ActiveSquad.Speed = new Vector3(ArcBeamEffect.HighAngleSpeed.X, ArcBeamEffect.HighAngleSpeed.Z, ArcBeamEffect.HighAngleSpeed.Y);

                RemoveAllSubActionPanels();
                AddToPanelList(new ActionPanelAutoMove(Map, PlayerIndex, SquadIndex, ActiveSquad));
            }

            Map.LayerManager.AddDrawablePoints(ListMVChoice, Color.FromNonPremultiplied(0, 128, 0, 190));
        }

        public override void UpdatePassive(GameTime gameTime)
        {
            Map.LayerManager.AddDrawablePoints(ListMVChoice, Color.FromNonPremultiplied(0, 128, 0, 190));
        }

        private bool CanJumpTo(Vector3 StartPosition, Terrain TargetTerrain)
        {
            Vector3 TargetWorldPosition = Map.GetFinalPosition(Map.GetCenterWorldPosition(TargetTerrain));
            Vector3 TargetPosition = new Vector3(TargetWorldPosition.X, TargetWorldPosition.Z, TargetWorldPosition.Y);

            return ArcBeamHelper.SolveBallisticArc(StartPosition, JumpSpeed, TargetPosition, 1, out _, out _) == 2;
        }

        private List<MovementAlgorithmTile> GetJumpPositions()
        {
            List<MovementAlgorithmTile> ListMVChoice = new List<MovementAlgorithmTile>();

            int MaxDist = 5;

            DeathmatchMap OwnerMap = Map.GetMapAtPosition(ActiveSquad.Position);
            Vector3 StartGridPosition = OwnerMap.ConvertToGridPosition(ActiveSquad.Position);
            int StartX = (int)Math.Max(0, StartGridPosition.X - MaxDist);
            int StartY = (int)Math.Max(0, StartGridPosition.Y - MaxDist);
            int StartZ = (int)StartGridPosition.Z;
            Vector3 StartPosition = new Vector3(ActiveSquad.Position.X, ActiveSquad.Position.Z, ActiveSquad.Position.Y);

            int EndX = (int)Math.Min(OwnerMap.MapSize.X - 1, StartGridPosition.X + MaxDist);
            int EndY = (int)Math.Min(OwnerMap.MapSize.Y - 1, StartGridPosition.Y + MaxDist);
            int EndZ = Math.Min(OwnerMap.LayerManager.ListLayer.Count - 1, StartZ + 2);

            for (int X = EndX; X >= StartX; --X)
            {
                for (int Y = EndY; Y >= StartY; --Y)
                {
                    bool TerrainFound = false;

                    for (int Z = EndZ; Z >= 0; --Z)
                    {
                        Terrain ActiveTerrain = OwnerMap.GetTerrainAtGridPosition(X, Y, Z);
                        TerrainType CurrentTerrainType = Map.TerrainRestrictions.ListTerrainType[ActiveTerrain.TerrainTypeIndex];

                        bool IsOnUsableTerrain = CurrentTerrainType.ListRestriction.Count > 0;

                        if (IsOnUsableTerrain && CanJumpTo(StartPosition, ActiveTerrain))
                        {
                            ListMVChoice.Add(ActiveTerrain);
                            TerrainFound = true;
                            break;
                        }
                    }

                    if (!TerrainFound)
                    {
                        Terrain ActiveTerrain = OwnerMap.GetTerrainAtGridPosition(X, Y, Math.Max(0, StartZ - 1));

                        if (CanJumpTo(StartPosition, ActiveTerrain))
                        {
                            ListMVChoice.Add(ActiveTerrain);
                        }
                    }
                }
            }

            return ListMVChoice;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelJump(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            Vector3 BeamOrigin = new Vector3(ActiveSquad.Position.X, ActiveSquad.Position.Z + Map.LayerHeight / 2, ActiveSquad.Position.Y);

            ArcBeamEffect.DrawLine(g.GraphicsDevice, Map.Camera3D, BeamOrigin);
        }
    }
}
