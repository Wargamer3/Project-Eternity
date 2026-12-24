using System.Collections.Generic;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class FortuneTellerTerrain : TerrainSorcererStreet
    {
        private const string DrawAnimationName = "Sorcerer Street/Fortune Teller Draw";

        public FortuneTellerTerrain(int X, int Y, int TileSizeX, int TileSizeY, int LayerIndex, int LayerHeight, float LayerDepth, byte TerrainTypeIndex)
            : base(X, Y, TileSizeX, TileSizeY, LayerIndex, LayerHeight, LayerDepth, TerrainTypeIndex)
        {
        }

        public override void PreloadContent(SorcererStreetMap Map, List<string> ListAnimationPath)
        {
            ListAnimationPath.Add(Map.WorldAnimations.GetAnimationPath(DrawAnimationName));
        }

        public override void OnReached(SorcererStreetMap Map, int ActivePlayerIndex, int MovementRemaining)
        {
            if (MovementRemaining <= 0)
            {
                SorcererStreetAudio.PlayLandStop(Map, Map.ListPlayer[ActivePlayerIndex], this, MovementRemaining, false);
                if (HasSpecialTerrainLimit(Map.ListPlayer[ActivePlayerIndex]))
                {
                    ShowSpecialTerrainLimit(Map, ActivePlayerIndex, MovementRemaining);
                }
                else if (!Map.IsOnlineClient && Map.OnlineServer == null)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelFortuneTeller(Map, ActivePlayerIndex, DrawAnimationName));
                }
            }
        }

        private sealed class ActionPanelFortuneTeller : ActionPanelSpecialTerrainBookDrawChoice
        {
            private readonly string RevealAnimationName;
            private readonly List<string> ListCardType;

            public ActionPanelFortuneTeller(SorcererStreetMap Map, int ActivePlayerIndex, string RevealAnimationName)
                : base(Map, ActivePlayerIndex, GetPrompt(Map.ListPlayer[ActivePlayerIndex]), "Don't Get a Fortune Told", 530, "Fortune Teller.mp3")
            {
                this.RevealAnimationName = RevealAnimationName;
                ListCardType = new List<string>();
                AddCardType(CreatureCard.CreatureCardType);
                AddCardType(ItemCard.ItemCardType);
                AddCardType(SpellCard.SpellCardType);
            }

            private static string GetPrompt(Player BookOwner)
            {
                return "Stopped at a fortune-teller.\nYour book currently has " + BookOwner.ListRemainingCardInDeck.Count + " cards left.";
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
                    ListCardType.Add(CardType);
                    ListDrawChoice.Add(CardType + " Fortune");
                }
            }

            protected override int GetDrawChoiceIndexForAI()
            {
                string ChosenCardType = GetCardTypeForAI(ActivePlayer, ListCardType);
                if (ChosenCardType == null)
                {
                    return ListDrawChoice.Count;
                }
                return ListCardType.IndexOf(ChosenCardType);
            }

            protected override string ApplyDrawChoice(int ChoiceIndex)
            {
                int CardIndex = GetBookCardIndex(ActivePlayer, ListCardType[ChoiceIndex]);
                Card DrawnCard = ActivePlayer.ListRemainingCardInDeck[CardIndex];
                ActivePlayer.ListRemainingCardInDeck.RemoveAt(CardIndex);
                ActivePlayer.ListCardInHand.Add(DrawnCard);
                RevealDrawnCard(DrawnCard, RevealAnimationName);
                return "Drew 1 card";
            }

            public override void Draw(CustomSpriteBatch g)
            {
                ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, ActivePlayer);
                base.Draw(g);
            }

            protected override ActionPanel Copy()
            {
                return new ActionPanelFortuneTeller(Map, ActivePlayerIndex, RevealAnimationName);
            }
        }
    }
}
