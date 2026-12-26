namespace ProjectEternity.GameScreens.LifeSimScreen
{
    // A jumper that ended its jump beside a wall holds there until it does something else than jumping again, or its turn ends.
    public sealed class EncounterWallHold : EncounterWallRun
    {
        public override bool HoldsEndpoint(int ActionsAtEndpoint, int ActionsLeft, bool UsedFreeAction, bool TurnEnded)
        {
            return !TurnEnded && !UsedFreeAction && ActionsLeft > 0 && ActionsLeft == ActionsAtEndpoint;
        }
    }
}
