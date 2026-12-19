namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class CreaturePlacementAnimation
    {
        public static void Start(SorcererStreetMap Map, TerrainSorcererStreet PlacementTerritory, CreatureCard PlacedCreature)
        {
            Map.LandEffects.StartEffect(PlacementTerritory, LandEffectHelper.CreatureRelocationAsset);
            Map.CreatureActions.StartAction(PlacedCreature, new CreatureAction(CreatureAction.Animations.RiseFromLand));
            SorcererStreetAudio.PlayCreaturePlacement(Map);
        }

        public static bool IsPlaying(SorcererStreetMap Map, TerrainSorcererStreet PlacementTerritory)
        {
            if (Map.LandEffects.HasEffect(PlacementTerritory) || Map.RelocationLandChanges.HasLandChange(PlacementTerritory))
            {
                return true;
            }

            return PlacementTerritory.DefendingCreature != null && Map.CreatureActions.IsPlayingAction(PlacementTerritory.DefendingCreature);
        }
    }
}
