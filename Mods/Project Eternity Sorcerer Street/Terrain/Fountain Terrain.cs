using System;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class FountainTerrain : TerrainSorcererStreet
    {
        public FountainTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (MovementRemaining <= 0)
            {
                SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, false);
                if (!Map.IsOnlineClient && Map.OnlineServer == null)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelFountain(Map, ActivePlayerIndex));
                }
            }
        }

        private sealed class ActionPanelFountain : ActionPanelSpecialTerrainBookDrawChoice
        {
            public ActionPanelFountain(SorcererStreetMap Map, int ActivePlayerIndex)
                : base(Map, ActivePlayerIndex, "Discard your hand and draw that many cards?", "Fountain.mp3")
            {
                if (ActivePlayer.ListCardInHand.Count > 0 && ActivePlayer.ListRemainingCardInDeck.Count > 0)
                {
                    ListDrawChoice.Add("Redraw hand");
                }
            }

            private static bool ShouldRedrawHandForAI(Player ActivePlayer)
            {
                int CreatureCount = 0;
                int ItemCount = 0;
                int SpellCount = 0;
                foreach (Card HandCard in ActivePlayer.ListCardInHand)
                {
                    switch (HandCard.CardType)
                    {
                        case CreatureCard.CreatureCardType:
                            CreatureCount++;
                            break;

                        case ItemCard.ItemCardType:
                            ItemCount++;
                            break;

                        case SpellCard.SpellCardType:
                            SpellCount++;
                            break;
                    }
                }
                return CreatureCount == 0 || ItemCount == 0 || SpellCount == 0 || CreatureCount > 3 || ItemCount > 3 || SpellCount > 3;
            }

            protected override int GetDrawChoiceIndexForAI()
            {
                if (ListDrawChoice.Count > 0 && ShouldRedrawHandForAI(ActivePlayer))
                {
                    return 0;
                }
                return ListDrawChoice.Count;
            }

            protected override string ApplyDrawChoice(int ChoiceIndex)
            {
                int CardsToDraw = Math.Min(ActivePlayer.ListCardInHand.Count, ActivePlayer.ListRemainingCardInDeck.Count);
                ActivePlayer.ListCardInHand.Clear();
                ActivePlayer.DrawCards(Map.SorcererStreetParams, CardsToDraw);
                if (ActivePlayer.ListRemainingCardInDeck.Count == 0)
                {
                    PlayHandChangeSequence("Fountain Discard", "Fountain Book Exhausted");
                }
                else
                {
                    PlayHandChangeSequence("Fountain Discard", null);
                }
                return "Drew " + CardsToDraw + " card(s).";
            }

            protected override ActionPanel Copy()
            {
                return new ActionPanelFountain(Map, ActivePlayerIndex);
            }
        }
    }
}
