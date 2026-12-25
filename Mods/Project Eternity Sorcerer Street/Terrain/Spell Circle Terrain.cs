using System.Collections.Generic;
using ProjectEternity.Core;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SpellCircleTerrain : TerrainSorcererStreet
    {
        private const string ArrivalSoundPath = "SFX/Sorcerer Street/Terrain/Spell Circle.wav";

        private readonly SpellCircleStock Stock;

        public SpellCircleTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex, SpellCircleStock Stock)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
            this.Stock = Stock;
        }

        public override void PreloadContent(SorcererStreetMap Map, List<string> ListAnimationPath)
        {
            List<Card> ListSpell = new List<Card>();
            foreach (string SpellPath in Stock.GetAllSpellPaths())
            {
                ListSpell.Add(LoadSpell(Map, SpellPath));
            }

            Map.SpellVisuals.PreloadCards(ListSpell);
        }

        private static SpellCard LoadSpell(SorcererStreetMap Map, string SpellPath)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            return new SpellCard(SpellPath, Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
        }

        private List<SpellCard> DrawSpells(SorcererStreetMap Map)
        {
            List<SpellCard> ListOfferedSpell = new List<SpellCard>();
            foreach (string[] ArraySpellPath in new string[][] { Stock.FirstSpells, Stock.SecondSpells })
            {
                if (ArraySpellPath.Length > 0)
                {
                    ListOfferedSpell.Add(LoadSpell(Map, ArraySpellPath[RandomHelper.Next(ArraySpellPath.Length)]));
                }
            }

            return ListOfferedSpell;
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (MovementRemaining > 0)
            {
                return;
            }

            SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, false);
            if (HasSpecialTerrainLimit(Map.ListPlayer[ActivePlayerIndex]))
            {
                ShowSpecialTerrainLimit(Map, ActivePlayerIndex, MovementRemaining);
            }
            else if (!Map.IsOnlineClient && Map.OnlineServer == null)
            {
                SorcererStreetAudio.PlayBoardSound(Map, ArrivalSoundPath);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellCircle(Map, ActivePlayerIndex, DrawSpells(Map)));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }
    }
}
