using System.Collections.Generic;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class FortuneTellerTerrain : TerrainSorcererStreet
    {
        public FortuneTellerTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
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
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelFortuneTeller(Map, ActivePlayerIndex));
                }
            }
        }

        private sealed class ActionPanelFortuneTeller : ActionPanelSpecialTerrainBookDrawChoice
        {
            public ActionPanelFortuneTeller(SorcererStreetMap Map, int ActivePlayerIndex)
                : base(Map, ActivePlayerIndex, "Draw a card of which type?", "Fortune Teller.mp3")
            {
                AddCardType(CreatureCard.CreatureCardType);
                AddCardType(ItemCard.ItemCardType);
                AddCardType(SpellCard.SpellCardType);
            }

            private static int GetBookCardIndex(Player ActivePlayer, string CardType)
            {
                for (int C = 0; C < ActivePlayer.ListRemainingCardInDeck.Count; C++)
                {
                    if (ActivePlayer.ListRemainingCardInDeck[C].CardType == CardType)
                    {
                        return C;
                    }
                }
                return -1;
            }

            private static string GetCardTypeForAI(Player ActivePlayer, List<string> ListCardType)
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

                PlayerCharacterAIParameters Preferences = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
                int CreatureWeight = CreatureCount * (10 - Preferences.CreatureCardsImportance);
                int ItemWeight = ItemCount * (10 - Preferences.ItemCardsImportance);
                int SpellWeight = SpellCount * (10 - Preferences.SpellCardsImportance);
                if (CreatureWeight <= ItemWeight && CreatureWeight <= SpellWeight && ListCardType.Contains(CreatureCard.CreatureCardType))
                {
                    return CreatureCard.CreatureCardType;
                }
                if (ItemWeight <= CreatureWeight && ItemWeight <= SpellWeight && ListCardType.Contains(ItemCard.ItemCardType))
                {
                    return ItemCard.ItemCardType;
                }
                if (ListCardType.Contains(SpellCard.SpellCardType))
                {
                    return SpellCard.SpellCardType;
                }
                return null;
            }

            private void AddCardType(string CardType)
            {
                if (GetBookCardIndex(ActivePlayer, CardType) >= 0)
                {
                    ListDrawChoice.Add(CardType);
                }
            }

            protected override int GetDrawChoiceIndexForAI()
            {
                string ChosenCardType = GetCardTypeForAI(ActivePlayer, ListDrawChoice);
                if (ChosenCardType == null)
                {
                    return ListDrawChoice.Count;
                }
                return ListDrawChoice.IndexOf(ChosenCardType);
            }

            protected override string ApplyDrawChoice(int ChoiceIndex)
            {
                int CardIndex = GetBookCardIndex(ActivePlayer, ListDrawChoice[ChoiceIndex]);
                Card DrawnCard = ActivePlayer.ListRemainingCardInDeck[CardIndex];
                ActivePlayer.ListRemainingCardInDeck.RemoveAt(CardIndex);
                ActivePlayer.ListCardInHand.Add(DrawnCard);
                RevealDrawnCard(DrawnCard, "Fortune Teller Draw");
                return "Drew " + DrawnCard.Name + ".";
            }

            protected override ActionPanel Copy()
            {
                return new ActionPanelFortuneTeller(Map, ActivePlayerIndex);
            }
        }
    }
}
