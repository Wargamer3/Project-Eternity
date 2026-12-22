using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ShrineTerrain : TerrainSorcererStreet
    {
        public ShrineTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
        }

        public override void AddAnimationPaths(SorcererStreetMap Map, List<string> ListAnimationPath)
        {
            Map.ShrineEventDraw.PreloadEvents(Map, Map.TerrainHolder.ListTerrainType[TerrainTypeIndex], ListAnimationPath);
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (MovementRemaining <= 0)
            {
                SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, false);
                if (!Map.IsOnlineClient && Map.OnlineServer == null)
                {
                    ShrineEvent DrawnEvent = Map.ShrineEventDraw.DrawEvent(Map, ActivePlayerIndex, Map.TerrainHolder.ListTerrainType[TerrainTypeIndex]);
                    ShrineEventMenu EventMenu = new ShrineEventMenu(Map, ActivePlayerIndex, DrawnEvent, true);
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSystemMessage(Map, ActivePlayerIndex, "Stopped at a shrine", EventMenu));
                }
                else
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, true));
                }
            }
        }
    }
}
