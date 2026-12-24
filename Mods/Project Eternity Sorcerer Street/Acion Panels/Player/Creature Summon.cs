using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelCreatureSummon : ActionPanelSorcererStreet
    {
        private const string PanelName = "CreatureSummon";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private CreatureCard SelectedCard;
        private TerrainSorcererStreet SummonedTerritory;
        private bool CreaturePlaced;
        private bool SummonDialogueChecked;
        private List<Card> ListCardToSacrifice;

        public ActionPanelCreatureSummon(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            ListCardToSacrifice = new List<Card>();
        }

        public ActionPanelCreatureSummon(SorcererStreetMap Map, int ActivePlayerIndex, CreatureCard SelectedCard, List<Card> ListCardToSacrifice)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.SelectedCard = SelectedCard;
            this.ListCardToSacrifice = ListCardToSacrifice;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public static int GetSummonDiscardCount(SorcererStreetMap Map, CreatureCard SummonedCreature)
        {
            if (Map.GetGlobalCreatureAbilities().IgnoreSummoningRequirements)
            {
                return 0;
            }

            return SummonedCreature.DiscardCardRequired;
        }

        public static bool CanSummonCreature(SorcererStreetMap Map, Player SummoningPlayer, CreatureCard SummonedCreature, TerrainSorcererStreet DestinationTerritory)
        {
            return CanSummonCreature(Map, SummoningPlayer, SummonedCreature, DestinationTerritory, out _);
        }

        public static bool CanSummonCreature(SorcererStreetMap Map, Player SummoningPlayer, CreatureCard SummonedCreature, TerrainSorcererStreet DestinationTerritory, out bool InsufficientGold)
        {
            InsufficientGold = false;
            if (SummoningPlayer == null || SummonedCreature == null || DestinationTerritory == null || !SummoningPlayer.ListCardInHand.Contains(SummonedCreature))
            {
                return false;
            }

            bool IsInvading = DestinationTerritory.DefendingCreature != null && DestinationTerritory.PlayerOwner != SummoningPlayer;
            if (IsInvading && SummonedCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None).IsDefensive)
            {
                return false;
            }

            GlobalCreatureAbilities GlobalAbilities = Map.GetGlobalCreatureAbilities();
            if (GlobalAbilities.PreventDuplicateSummoning)
            {
                foreach (TerrainSorcererStreet OccupiedTerritory in Map.ListSummonedCreature)
                {
                    if (OccupiedTerritory.DefendingCreature != null && string.Equals(OccupiedTerritory.DefendingCreature.Path, SummonedCreature.Path, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }
            }

            string TerrainType = Map.TerrainHolder.ListTerrainType[DestinationTerritory.TerrainTypeIndex];
            if (!SummoningPlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).IgnoresLandRestrictions)
            {
                foreach (CreatureCard.ElementalAffinity ForbiddenElement in SummonedCreature.ArrayLandLimit)
                {
                    if (string.Equals(ForbiddenElement.ToString(), TerrainType, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }
                }
            }

            if (!GlobalAbilities.IgnoreSummoningRequirements)
            {
                if (SummoningPlayer.ListCardInHand.Count - 1 < SummonedCreature.DiscardCardRequired)
                {
                    return false;
                }

                foreach (KeyValuePair<CreatureCard.ElementalAffinity, int> TerrainRequirement in SummonedCreature.DicTerrainRequiement)
                {
                    int OwnedElementCount = 0;
                    foreach (TerrainSorcererStreet OwnedTerritory in SummoningPlayer.ListSummonedCreature)
                    {
                        if (string.Equals(Map.TerrainHolder.ListTerrainType[OwnedTerritory.TerrainTypeIndex], TerrainRequirement.Key.ToString(), StringComparison.OrdinalIgnoreCase))
                        {
                            OwnedElementCount++;
                        }
                    }

                    if (OwnedElementCount < TerrainRequirement.Value)
                    {
                        return false;
                    }
                }
            }

            return SummoningPlayer.CanUseCard(SummonedCreature, Map, null, out InsufficientGold);
        }

        public static void PayCreatureSummon(SorcererStreetMap Map, Player SummoningPlayer, CreatureCard SummonedCreature, TerrainSorcererStreet DestinationTerritory, IReadOnlyList<Card> ListSacrifice)
        {
            if (ListSacrifice == null)
            {
                ListSacrifice = Array.Empty<Card>();
            }

            int Cost = SummoningPlayer.GetFinalCardCost(SummonedCreature, Map);
            SummoningPlayer.Gold -= Cost;
            SummoningPlayer.ListCardInHand.Remove(SummonedCreature);
            foreach (Card CardToSacrifice in ListSacrifice)
            {
                SummoningPlayer.ListCardInHand.Remove(CardToSacrifice);
            }
        }

        public override void OnSelect()
        {
            SorcererStreetAudio.PlayCardName(Map, SelectedCard);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!CreaturePlaced)
            {
                CreaturePlaced = true;
                PlaceCreature();
                return;
            }

            if (CreaturePlacementAnimation.IsPlaying(Map, SummonedTerritory))
            {
                return;
            }

            if (SummonedTerritory.DefendingCreature == null)
            {
                Map.EndPlayerPhase();
                return;
            }

            if (!SummonDialogueChecked)
            {
                SummonDialogueChecked = true;
                if (UpdateActionDoneEvent() || ShowChainQuote())
                {
                    return;
                }
            }

            if (SelectedCard.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).Immediate)
            {
                RemoveFromPanelList(this);
                AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, false, Map.GetTerrain(ActivePlayer.GamePiece.Position)));
            }
            else
            {
                Map.EndPlayerPhase();
            }
        }

        private bool UpdateActionDoneEvent()
        {
            List<int> ListActionOutput = new List<int>();
            if (Map.DicTeam[ActivePlayer.TeamIndex].DicCreatureCountByElementType[SummonedTerritory.TerrainTypeIndex] >= 2)
            {
                ListActionOutput.Add(SorcererStreetMap.ActionChainFormedOutput);
            }

            if (Map.HasTeamReachedMagicGoal(ActivePlayer))
            {
                ListActionOutput.Add(SorcererStreetMap.ActionMagicGoalOutput);
            }

            return Map.UpdateMapEventUntilPanelOpens(SorcererStreetMap.EventTypePlayerActionDone, ListActionOutput);
        }

        private bool ShowChainQuote()
        {
            if (!ActionPanelDialogPhase.CanShowQuotes(Map) || !ActionPanelDialogPhase.CanSpeak(ActivePlayer))
            {
                return false;
            }

            TerrainSorcererStreet SummonedTerritory = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            int ChainLength = Map.DicTeam[ActivePlayer.TeamIndex].DicCreatureCountByElementType[SummonedTerritory.TerrainTypeIndex];
            if (ChainLength < 2 || RandomHelper.Next(100) >= 40)
            {
                return false;
            }

            PlayerCharacter Character = ActivePlayer.Inventory.Character.Character;
            if (ChainLength >= 4)
            {
                return ActionPanelDialogPhase.ShowQuote(Map, ActivePlayer, Character.ChainBig);
            }

            return ActionPanelDialogPhase.ShowQuote(Map, ActivePlayer, Character.ChainSmall);
        }

        private void PlaceCreature()
        {
            TerrainSorcererStreet ActiveTerrain = Map.GetTerrain(ActivePlayer.GamePiece.Position);
            SummonedTerritory = ActiveTerrain;

            PayCreatureSummon(Map, ActivePlayer, SelectedCard, ActiveTerrain, ListCardToSacrifice);
            ActiveTerrain.DefendingCreature = SelectedCard;
            ActiveTerrain.PlayerOwner = ActivePlayer;


            Map.DicTeam[ActivePlayer.TeamIndex].IncreaseChainLevels(ActiveTerrain.TerrainTypeIndex);

            Map.ListSummonedCreature.Add(ActiveTerrain);
            ActivePlayer.ListSummonedCreature.Add(ActiveTerrain);

            Map.OnCreatureSummon(SelectedCard, ActiveTerrain);
            Map.RefreshLandBorders();

            Map.UpdateTotalMagic();
            CreaturePlacementAnimation.Start(Map, ActiveTerrain, SelectedCard);
            ActionPanelTerrainChange.ChangeMorphLandElement(Map, ActiveTerrain, SelectedCard);
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            string CardType = BR.ReadString();
            string CardPath = BR.ReadString();
            foreach (Card HandCard in ActivePlayer.ListCardInHand)
            {
                if (HandCard.CardType == CardType && HandCard.Path == CardPath)
                {
                    SelectedCard = (CreatureCard)HandCard;
                    break;
                }
            }

            PlaceCreature();
            CreaturePlaced = true;
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendString(SelectedCard.CardType);
            BW.AppendString(SelectedCard.Path);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelCreatureSummon(Map);
        }

        //Do creature spawn animation
        public override void Draw(CustomSpriteBatch g)
        {
        }
    }
}
