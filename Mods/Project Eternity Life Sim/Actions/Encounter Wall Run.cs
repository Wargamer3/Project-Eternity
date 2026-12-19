namespace ProjectEternity.GameScreens.LifeSimScreen
{
    public abstract class EncounterWallRun
    {
        public abstract bool HoldsEndpoint(int ActionsAtEndpoint, int ActionsLeft, bool UsedFreeAction, bool TurnEnded);
    }
}
