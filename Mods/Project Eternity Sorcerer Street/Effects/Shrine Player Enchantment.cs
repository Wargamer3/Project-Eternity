using static ProjectEternity.GameScreens.SorcererStreetScreen.SorcererStreetBattleContext;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public static class ShrinePlayerEnchantment
    {
        public static bool IsImprisoned(Player Player)
        {
            return Player.GetCurrentAbilities(EffectActivationPhases.Enchant).Imprisoned;
        }

        public static Player ReleaseImprisonedPlayers(SorcererStreetMap Map, int Roll)
        {
            if ((Roll & 1) != 0)
            {
                return null;
            }

            foreach (Player Prisoner in Map.ListPlayer)
            {
                if (IsImprisoned(Prisoner))
                {
                    Prisoner.Enchant = null;
                    Prisoner.ClearAbilities();
                    return Prisoner;
                }
            }
            return null;
        }
    }
}
