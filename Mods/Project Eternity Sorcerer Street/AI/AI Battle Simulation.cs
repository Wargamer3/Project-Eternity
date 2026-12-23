namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class AIBattleSimulation
    {
        public readonly SorcererStreetBattleContext Battle;
        public readonly SorcererStreetBattleParams Params;

        public AIBattleSimulation(SorcererStreetBattleParams CatalogOwner)
        {
            Battle = new SorcererStreetBattleContext();
            Params = new SorcererStreetBattleParams(Battle, CatalogOwner);
            Params.ActiveParser = new BattleTesterFormulaParser(Params);
            Params.IsSimulation = true;
        }
    }
}
