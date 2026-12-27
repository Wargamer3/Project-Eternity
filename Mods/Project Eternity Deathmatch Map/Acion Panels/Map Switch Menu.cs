using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.DeathmatchMapScreen
{
    public class ActionPanelMapSwitch : ActionPanelDeathmatch
    {
        private const string PanelName = "Map Switch";

        private Squad ActiveSquad;
        private MapSwitchPoint ActiveSwitchPoint;

        public ActionPanelMapSwitch(DeathmatchMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelMapSwitch(DeathmatchMap Map, Squad ActiveSquad, MapSwitchPoint ActiveSwitchPoint)
            : base(PanelName, Map, false)
        {
            this.ActiveSquad = ActiveSquad;
            this.ActiveSwitchPoint = ActiveSwitchPoint;
        }

        public override void OnSelect()
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ChangeSquadBetweenMaps(Map, ActiveSquad, ActiveSwitchPoint);
            RemoveAllSubActionPanels();
        }

        public static void ChangeSquadBetweenMaps(DeathmatchMap Map, Squad ActiveSquad, MapSwitchPoint ActiveSwitchPoint)
        {
            Map.ListPlayer[Map.ActivePlayerIndex].ListSquad.Remove(ActiveSquad);
            Map.ListPlayer[Map.ActivePlayerIndex].UpdateAliveStatus();
            DeathmatchMap SwitchMap = (DeathmatchMap)Map.ListSubMap.Find(x => x.GetMapType() + "/" + x.BattleMapPath == ActiveSwitchPoint.SwitchMapPath);

            if (!SwitchMap.IsInit)
            {
                foreach (Player ActivePlayer in Map.ListAllPlayer)
                {
                    SwitchMap.SharePlayer(ActivePlayer, Map.ListLocalPlayer.Contains(ActivePlayer));
                }

                SwitchMap.Init();
                SwitchMap.TogglePreview(true);
            }

            for (int U = 0; U < ActiveSquad.UnitsInSquad; ++U)
            {
                ActiveSquad.At(U).ReinitializeMembers(Map.Params.DicUnitType[ActiveSquad.At(U).UnitTypeName]);
            }

            ActiveSquad.ReloadSkills(SwitchMap.Params.DicUnitType, SwitchMap.Params.DicRequirement, SwitchMap.Params.DicEffect, SwitchMap.Params.DicAutomaticSkillTarget, SwitchMap.Params.DicManualSkillTarget);

            Vector3 EntryWorldPosition = SwitchMap.GetCenterWorldPosition(SwitchMap.GetTerrainAtGridPosition(ActiveSwitchPoint.OtherMapEntryPoint.X, ActiveSwitchPoint.OtherMapEntryPoint.Y, ActiveSwitchPoint.LayerIndex));
            Vector3 EmptyWorldPosition;
            SwitchMap.GetEmptyPosition(EntryWorldPosition, out EmptyWorldPosition);
            ActiveSquad.SetPosition(EmptyWorldPosition);

            SwitchMap.ListPlayer[Map.ActivePlayerIndex].ListSquad.Add(ActiveSquad);
            SwitchMap.ListPlayer[Map.ActivePlayerIndex].UpdateAliveStatus();

            Map.ListGameScreen.Remove(Map);
            Map.ListGameScreen.Insert(0, SwitchMap);
        }

        public static List<BattleMap> GetActiveSubMaps(DeathmatchMap Map)
        {
            List<BattleMap> ListActiveSubMaps = new List<BattleMap>();

            for (int i = 0; i < Map.ListSubMap.Count; i++)
            {
                DeathmatchMap ActiveMap = (DeathmatchMap)Map.ListSubMap[i];

                // Only update map with an active player on it
                if (ActiveMap.ListPlayer.Count > 0 && ActiveMap.ListPlayer[0].IsAlive)
                {
                    ListActiveSubMaps.Add(ActiveMap);
                }
            }

            return ListActiveSubMaps;
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelMapSwitch(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
