namespace ProjectEternity.GameScreens.LifeSimScreen
{
    /// <summary>
    /// Uses one action of the owner's turn. The turn ends when the encounter refuses the action.
    /// </summary>
    public abstract class CombatTurnStep : LifeSimStep
    {
        protected readonly OverworldEncounter Encounter;

        protected CombatTurnStep(string ActionName, PlayerCharacter Owner, OverworldEncounter Encounter)
            : base(ActionName, Owner, 0d)
        {
            this.Encounter = Encounter;
        }

        protected override void OnFinished()
        {
            bool Succeeded = false;
            if (Owner.Combat.CombatEncounter == Encounter)
            {
                Succeeded = UseTurnAction();
            }

            if (!Succeeded)
            {
                Owner.Logs.AddLog("Could not execute combat " + ActionName + ": " + Encounter.Fight.LastResult);
                Encounter.EndTurn(Owner);
            }
        }

        protected abstract bool UseTurnAction();
    }
}
