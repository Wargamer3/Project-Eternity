namespace ProjectEternity.GameScreens.RacingScreen
{
    /// <summary>
    /// The material of a player of this screen's line and name in the result scenes, as Fatal_UI_RaceStandingsSingle chooses it with
    /// FISeqAct_IsLocalPlayer: the first player's PLAYER1 HIGHLIGHT MAT, Text_Glow_Blue, and the second player's PLAYER2 HIGHLIGHT MAT, Text_Glow_Red.
    /// </summary>
    public static class RacingLocalPlayerHighlight
    {
        public static RacingMenuTextMaterial GetMaterial(int LocalPlayerIndex)
        {
            if (LocalPlayerIndex == 0)
            {
                return RacingMenuTextMaterial.GlowBlue;
            }

            return RacingMenuTextMaterial.GlowRed;
        }
    }
}
