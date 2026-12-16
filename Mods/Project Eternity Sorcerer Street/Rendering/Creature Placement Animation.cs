namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Played when a creature is summoned on a land or takes it after a battle: EM_323 on the land,
    /// the placement sound and the rise from land action together. On a morph land, ActionPanelTerrainChange.ChangeMorphLandElement
    /// adds EM_322 and its sound after 60 frames.</summary>
    public static class CreaturePlacementAnimation
    {
        public static void Start(SorcererStreetMap Map, TerrainSorcererStreet PlacementTerritory, CreatureCard PlacedCreature)
        {
            Map.LandEffects.StartEffect(PlacementTerritory, LandEffectHelper.CreatureRelocationAsset);
            Map.CreatureActions.StartAction(PlacedCreature, new CreatureAction(CreatureAction.Animations.RiseFromLand));
            SorcererStreetAudio.PlayCreaturePlacement(Map);
        }

        /// <summary>The turn waits until the animation is over.</summary>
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
