using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class ActionPanelChangeTerrain : ActionPanelDeathmatch
    {
        private readonly Squad ActiveSquad;
        private readonly ActionPanel Owner;
        private readonly TerrainType StartingTerrain;
        private readonly TerrainType TerrainToChangeTo;
        private readonly Terrain NeighbourTerrain;

        public ActionPanelChangeTerrain(DeathmatchMap Map)
            : base("Change Terrain", Map)
        {
        }

        public ActionPanelChangeTerrain(DeathmatchMap Map, ActionPanel Owner, Squad ActiveSquad, TerrainType StartingTerrain, TerrainType TerrainToChangeTo, Terrain NeighbourTerrain)
            : base(!string.IsNullOrEmpty(TerrainToChangeTo.ActivationName) ? TerrainToChangeTo.ActivationName : StartingTerrain.AnnulatioName, Map)
        {
            this.ActiveSquad = ActiveSquad;
            this.Owner = Owner;
            this.StartingTerrain = StartingTerrain;
            this.TerrainToChangeTo = TerrainToChangeTo;
            this.NeighbourTerrain = NeighbourTerrain;
        }

        public override void OnSelect()
        {
            ActiveSquad.SetPosition(Map.GetCenterWorldPosition(NeighbourTerrain));
            ActiveSquad.CurrentTerrainIndex = NeighbourTerrain.TerrainTypeIndex;
            Map.CursorPosition = ActiveSquad.Position;
            Map.LayerManager.CursorMoved();

            Map.ActiveSquadIndex = -1;
            RemoveAllSubActionPanels();
        }

        public static void AddIfUsable(DeathmatchMap Map, ActionPanel Owner, Squad ActiveSquad)
        {
            TerrainType CurrentTerrain = Map.TerrainRestrictions.ListTerrainType[Map.GetTerrain(ActiveSquad.Position).TerrainTypeIndex];

            AddNeighbourIfUsable(Map, Owner, ActiveSquad, CurrentTerrain, Map.GetNeighbourTerrain(ActiveSquad.Position, -1, 0, 0));
            AddNeighbourIfUsable(Map, Owner, ActiveSquad, CurrentTerrain, Map.GetNeighbourTerrain(ActiveSquad.Position, 1, 0, 0));
            AddNeighbourIfUsable(Map, Owner, ActiveSquad, CurrentTerrain, Map.GetNeighbourTerrain(ActiveSquad.Position, 0, -1, 0));
            AddNeighbourIfUsable(Map, Owner, ActiveSquad, CurrentTerrain, Map.GetNeighbourTerrain(ActiveSquad.Position, 0, 1, 0));
            AddNeighbourIfUsable(Map, Owner, ActiveSquad, CurrentTerrain, Map.GetNeighbourTerrain(ActiveSquad.Position, 0, 0, -1));
            AddNeighbourIfUsable(Map, Owner, ActiveSquad, CurrentTerrain, Map.GetNeighbourTerrain(ActiveSquad.Position, 0, 0, 1));
        }

        private static void AddNeighbourIfUsable(DeathmatchMap Map, ActionPanel Owner, Squad ActiveSquad, TerrainType CurrentTerrain, Terrain NeighbourTerrain)
        {
            if (NeighbourTerrain == null)
            {
                return;
            }

            TerrainType NeighbourTerrainType = Map.TerrainRestrictions.ListTerrainType[NeighbourTerrain.TerrainTypeIndex];

            if (CurrentTerrain != NeighbourTerrainType && CurrentTerrain.ActivationName != NeighbourTerrainType.ActivationName && NeighbourTerrainType.CanMove(ActiveSquad, ActiveSquad.CurrentLeader.UnitStat))
            {
                Owner.AddChoiceToCurrentPanel(new ActionPanelChangeTerrain(Map, Owner, ActiveSquad, CurrentTerrain, NeighbourTerrainType, NeighbourTerrain));
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveInputManager.InputConfirmPressed())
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
            return new ActionPanelChangeTerrain(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
