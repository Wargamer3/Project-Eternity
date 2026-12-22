using System;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ElementalTerrain : TerrainSorcererStreet
    {
        public ElementalTerrain(int XPos, int YPos, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(XPos, YPos, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {

        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (MovementRemaining <= 0)
            {
                SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, false);
                if (DefendingCreature == null)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelLandInfoPhase(Map, ActivePlayerIndex, false));
                }
                else if (PlayerOwner.TeamIndex == Map.ListPlayer[ActivePlayerIndex].TeamIndex)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
                    if (PlayerOwner != Map.ListPlayer[ActivePlayerIndex])
                    {
                        Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSystemMessage(Map, ActivePlayerIndex, "This is allied territory", null));
                    }
                }
                else
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelLandInfoPhase(Map, ActivePlayerIndex, false));
                }
            }
        }
    }
}
