using System.Collections.Generic;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class CardShopTerrain : TerrainSorcererStreet
    {
        private readonly CardShopStock Stock;
        public readonly List<Card> ListSoldCard;

        public CardShopTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex, CardShopStock Stock)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
            this.Stock = Stock;
            ListSoldCard = new List<Card>();
        }

        public override void PreloadContent(SorcererStreetMap Map, List<string> ListAnimationPath)
        {
            SorcererStreetBattleParams Params = Map.SorcererStreetParams;
            ListSoldCard.Clear();
            foreach (string CardPath in Stock.ListCardPath)
            {
                ListSoldCard.Add(Card.LoadCard(CardPath, Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget));
            }

            Map.SpellVisuals.PreloadCards(ListSoldCard);
            for (int C = 0; C < ListSoldCard.Count; C++)
            {
                CreatureCard SoldCreature = GetSoldCreature(C);
                if (SoldCreature != null)
                {
                    Map.LayerManager.PreloadCreatureModel(SoldCreature.GamePiece);
                }
            }
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (MovementRemaining > 0)
            {
                return;
            }

            if (HasSpecialTerrainLimit(Map.ListPlayer[ActivePlayerIndex]))
            {
                ShowSpecialTerrainLimit(Map, ActivePlayerIndex, MovementRemaining);
            }
            else if (ListSoldCard.Count > 0 && !Map.IsOnlineClient && Map.OnlineServer == null)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCardShop(Map, ActivePlayerIndex, this));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false));
            }
        }

        public int GetPrice(Card SoldCard)
        {
            if (Stock.CardPrice > 0)
            {
                return Stock.CardPrice;
            }

            return SoldCard.MagicCost;
        }

        public CreatureCard GetSoldCreature(int SoldCardIndex)
        {
            if (ListSoldCard[SoldCardIndex] is CreatureCard SoldCreature)
            {
                return SoldCreature;
            }

            return null;
        }
    }
}
