namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class EncounterStep
    {
        public readonly bool RequiresClearTerrain;

        protected EncounterStep(bool RequiresClearTerrain)
        {
            this.RequiresClearTerrain = RequiresClearTerrain;
        }

        public abstract int GetDistance(PlayerCharacter Character);
    }
}
