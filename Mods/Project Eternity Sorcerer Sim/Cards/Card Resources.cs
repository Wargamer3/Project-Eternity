using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen;
using ProjectEternity.GameScreens.SorcererStreetScreen;

namespace ProjectEternity.GameScreens.SorcererSimScreen
{
    /// <summary>
    /// What cards and boards share: the effects cards are made of, their icons and the text of their descriptions.
    /// </summary>
    public static class CardResources
    {
        // The other screens that show cards release these resources when they close, so each match prepares them again.
        // The content of the game itself is never unloaded: preparing them twice reads nothing from the disk.
        public static void Prepare()
        {
            SorcererStreetBattleParams Params = SorcererStreetBattleParams.DicParams[string.Empty];
            PlayerManager.DicRequirement = Params.DicRequirement;
            PlayerManager.DicEffect = Params.DicEffect;
            PlayerManager.DicAutomaticSkillTarget = Params.DicAutomaticSkillTarget;
            PlayerManager.DicManualSkillTarget = Params.DicManualSkillTarget;

            Card.Init();
            MenuHelper.Init(GameScreen.ContentFallback);
            CardSymbols.Load(GameScreen.ContentFallback);
            IconHolder.Load(GameScreen.ContentFallback);
            Card.InitTextParser(GameScreen.ContentFallback, CardSymbols.Symbols, GameScreen.ContentFallback.Load<SpriteFont>("Fonts/Arial30"), SorcererStreetMap.TextColor);
        }
    }
}
