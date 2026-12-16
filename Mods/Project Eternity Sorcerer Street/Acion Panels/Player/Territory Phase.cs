using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelTerritoryMenuPhase : ActionPanelSorcererStreet
    {
        private const string PanelName = "TerritoryPhase";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        protected PlayerCharacterAIParameters PlayerAIParameter;
        private int AICursorIndex;
        private double AItimer;
        private TerrainSorcererStreet ActiveTerrain;
        private bool AllTerritory;
        private readonly TerrainSorcererStreet ImmediateTerritory;

        private double AnimationTime;

        public ActionPanelTerritoryMenuPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelTerritoryMenuPhase(SorcererStreetMap Map, int ActivePlayerIndex, bool AllTerritory, TerrainSorcererStreet ImmediateTerritory = null)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.AllTerritory = AllTerritory;
            this.ImmediateTerritory = ImmediateTerritory;

            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            PlayerAIParameter = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
            ActiveTerrain = Map.GetTerrain(ActivePlayer.GamePiece.Position);
        }

        public override void OnSelect()
        {
            ActionPanelChooseTerritory.HighlightAccessibleTerritories(Map, ActivePlayer, AllTerritory);
            if (ImmediateTerritory != null)
            {
                Map.ListHighlightedTerrain.Clear();
                Map.ListHighlightedTerrain.Add(ImmediateTerritory);
            }

            ActionPanelChooseTerritory Choose = null;
            ActionPanelTerritoryActions ImmediateActions = null;
            if (ImmediateTerritory == null)
            {
                Choose = new ActionPanelChooseTerritory(Map, ActivePlayerIndex, AllTerritory);
                AddChoiceToCurrentPanel(Choose);
            }
            else
            {
                ImmediateActions = new ActionPanelTerritoryActions(Map, ActivePlayerIndex, ImmediateTerritory, false);
                AddChoiceToCurrentPanel(ImmediateActions);
            }
            AddChoiceToCurrentPanel(new ActionPanelViewMap(Map));
            AddChoiceToCurrentPanel(new ActionPanelInfo(Map, ActivePlayerIndex));
            AddChoiceToCurrentPanel(new ActionPanelOptions(Map));
            AddChoiceToCurrentPanel(new ActionPanelHelp(Map));
            AddChoiceToCurrentPanel(new ActionPanelEndPlayerPhase(Map));

            if (!ActivePlayer.IsPlayerControlled)
            {
                AICursorIndex = ListNextChoice.Count - 1;
                if (ChooseTerritoryCommandForAI(Choose, ImmediateActions))
                {
                    AICursorIndex = 0;
                }
            }
        }

        private bool ChooseTerritoryCommandForAI(ActionPanelChooseTerritory Choose, ActionPanelTerritoryActions ImmediateActions)
        {
            List<TerrainSorcererStreet> ListAccessibleTerritory = ActionPanelChooseTerritory.GetAllAccessibleTerritories(Map, ActivePlayer, AllTerritory);
            if (ImmediateTerritory != null)
            {
                ListAccessibleTerritory = new List<TerrainSorcererStreet> { ImmediateTerritory };
            }

            TerrainSorcererStreet BestTerritory = null;
            int BestUpgradeLevel = 0;
            int BestUpgradePrice = 0;
            long BestUpgradeGain = 0;

            foreach (TerrainSorcererStreet UpgradeTerritory in ListAccessibleTerritory)
            {
                if (!ActionPanelTerrainLevelUpCommands.CanUpgrade(ActivePlayer, UpgradeTerritory))
                {
                    continue;
                }

                for (int L = UpgradeTerritory.LandLevel + 1; L <= 5; L++)
                {
                    int UpgradePrice = ActionPanelTerrainLevelUpCommands.GetFinalUpgradePrice(UpgradeTerritory, L);
                    if (!PlayerAIParameter.IsWillingToPurchase(ActivePlayer.Gold, UpgradePrice))
                    {
                        continue;
                    }

                    long UpgradeGain = GetUpgradeGain(Map, UpgradeTerritory, L, UpgradePrice);
                    if (UpgradeGain > BestUpgradeGain || (UpgradeGain > 0 && UpgradeGain == BestUpgradeGain && UpgradePrice < BestUpgradePrice))
                    {
                        BestTerritory = UpgradeTerritory;
                        BestUpgradeLevel = L;
                        BestUpgradePrice = UpgradePrice;
                        BestUpgradeGain = UpgradeGain;
                    }
                }
            }

            TerrainSorcererStreet TerrainToChange = null;
            string BestElement = "";
            long BestChangeGain = BestUpgradeGain;
            foreach (TerrainSorcererStreet ElementChangeTerritory in ListAccessibleTerritory)
            {
                string Element = ActionPanelTerrainChange.GetBestElementForAI(Map, ActivePlayer, ElementChangeTerritory, out long Gain);
                if (Gain > BestChangeGain)
                {
                    BestChangeGain = Gain;
                    BestElement = Element;
                    TerrainToChange = ElementChangeTerritory;
                }
            }

            if (TerrainToChange != null)
            {
                if (Choose != null)
                {
                    Choose.SetAITerrainChange(TerrainToChange, BestElement);
                }
                else if (ImmediateActions != null)
                {
                    ImmediateActions.SetAITerrainChange(BestElement);
                }
                return true;
            }

            if (BestTerritory != null)
            {
                if (Choose != null)
                {
                    Choose.SetAITerritoryLevelUp(BestTerritory, BestUpgradeLevel);
                }
                else if (ImmediateActions != null)
                {
                    ImmediateActions.SetAITerritoryLevelUp(BestUpgradeLevel);
                }
                return true;
            }

            TerrainSorcererStreet MoveSource = null;
            TerrainSorcererStreet MoveDestination = null;
            double BestMoveValue = 0;
            foreach (TerrainSorcererStreet SourceTerritory in ListAccessibleTerritory)
            {
                foreach (TerrainSorcererStreet DestinationTerritory in ActionPanelCreatureMovement.GetTerritoryCreatureDestinations(Map, ActivePlayer, SourceTerritory))
                {
                    double MoveValue = ActionPanelCreatureMovement.GetMoveValue(Map, ActivePlayerIndex, SourceTerritory, DestinationTerritory);
                    if (MoveValue > BestMoveValue)
                    {
                        BestMoveValue = MoveValue;
                        MoveSource = SourceTerritory;
                        MoveDestination = DestinationTerritory;
                    }
                }
            }

            if (MoveSource != null)
            {
                if (Choose != null)
                {
                    Choose.SetAICreatureMovement(MoveSource, MoveDestination);
                }
                else if (ImmediateActions != null)
                {
                    ImmediateActions.SetAICreatureMovement(MoveDestination);
                }
                return true;
            }

            if (ImmediateTerritory == null && ChooseExchangeForAI(ListAccessibleTerritory, Choose))
            {
                return true;
            }

            TerrainSorcererStreet BestAbilitySource = null;
            TerrainSorcererStreet BestAbilityTarget = null;
            long BestAbilityValue = 0;
            AISpellForecast Forecast = new AISpellForecast(Map, ActivePlayer, ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter.GetGoldReserve());
            foreach (TerrainSorcererStreet AbilitySourceTerritory in ListAccessibleTerritory)
            {
                TerrainSorcererStreet AbilityTargetTerritory = Forecast.GetTerritoryAbilityTargetForAI(AbilitySourceTerritory, out long AbilityValue);
                if (AbilityValue > BestAbilityValue)
                {
                    BestAbilityValue = AbilityValue;
                    BestAbilitySource = AbilitySourceTerritory;
                    BestAbilityTarget = AbilityTargetTerritory;
                }
            }

            if (BestAbilitySource != null)
            {
                if (Choose != null)
                {
                    Choose.SetAITerritoryAbility(BestAbilitySource, BestAbilityTarget);
                }
                else if (ImmediateActions != null)
                {
                    ImmediateActions.SetAITerritoryAbility(BestAbilityTarget);
                }
                return true;
            }
            return false;
        }

        private bool ChooseExchangeForAI(List<TerrainSorcererStreet> ListAccessibleTerritory, ActionPanelChooseTerritory Choose)
        {
            TerrainSorcererStreet ExchangeTerritory = null;
            CreatureCard BestReplacement = null;
            double BestExchangeValue = 0;
            foreach (TerrainSorcererStreet ExchangeSourceTerritory in ListAccessibleTerritory)
            {
                foreach (CreatureCard ReplacementCreature in ActionPanelCreatureExchange.GetReplacements(Map, ActivePlayer, ExchangeSourceTerritory))
                {
                    int Price = ActivePlayer.GetFinalCardCost(ReplacementCreature, Map);
                    if (!PlayerAIParameter.IsWillingToPurchase(ActivePlayer.Gold, Price))
                    {
                        continue;
                    }

                    double ExchangeValue = ActionPanelCreatureExchange.GetExchangeValue(Map, ActivePlayer, ExchangeSourceTerritory, ReplacementCreature);
                    if (ExchangeValue > BestExchangeValue)
                    {
                        ExchangeTerritory = ExchangeSourceTerritory;
                        BestReplacement = ReplacementCreature;
                        BestExchangeValue = ExchangeValue;
                    }
                }
            }

            if (ExchangeTerritory == null || Choose == null)
            {
                return false;
            }
            Choose.SetAICreatureExchange(ExchangeTerritory, BestReplacement);
            return true;
        }

        public static long GetUpgradeGain(SorcererStreetMap Map, TerrainSorcererStreet Territory, int UpgradeLevel, int UpgradePrice)
        {
            int ChainLevel = Map.GetTerrainChainLevel(Territory);
            int CurrentLandValue = Territory.CalculateValue(ChainLevel);
            int LandValue = Territory.CalculateValue(ChainLevel, UpgradeLevel);
            int CurrentToll = GetUpgradeToll(Territory, ChainLevel, Territory.LandLevel);
            int Toll = GetUpgradeToll(Territory, ChainLevel, UpgradeLevel);
            return Convert.ToInt64(LandValue) - CurrentLandValue + Toll - CurrentToll - UpgradePrice;
        }

        private static int GetUpgradeToll(TerrainSorcererStreet Territory, int ChainLevel, int LandLevel)
        {
            if (Territory.PlayerOwner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).TollLimit)
            {
                return 0;
            }

            int Toll = Territory.CalculateToll(ChainLevel, LandLevel, Territory.DefendingCreature);
            return ActionPanelPayTollPhase.ApplyTollModifiers(Territory, Toll);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            AnimationTime += gameTime.ElapsedGameTime.TotalSeconds;

            if (AnimationTime > Math.PI)
            {
                AnimationTime -= Math.PI;
            }

            if (!ActivePlayer.IsPlayerControlled)
            {
                DoUpdateAI(gameTime);
                return;
            }

            if (InputHelper.InputLeftPressed())
            {
                ActionMenuCursor--;
                if (ActionMenuCursor < 0)
                {
                    ActionMenuCursor = 5;
                }
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputRightPressed())
            {
                ActionMenuCursor++;
                if (ActionMenuCursor > 5)
                {
                    ActionMenuCursor = 0;
                }
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (ImmediateTerritory == null && InputHelper.InputUpPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                RemoveFromPanelList(this);

                switch (Map.TerrainHolder.ListTerrainType[ActiveTerrain.TerrainTypeIndex])
                {
                    case TerrainSorcererStreet.Temple:
                    case TerrainSorcererStreet.Castle:
                    case TerrainSorcererStreet.NorthTower:
                    case TerrainSorcererStreet.SouthTower:
                    case TerrainSorcererStreet.EastTower:
                    case TerrainSorcererStreet.WestTower:
                        AddToPanelListAndSelect(new ActionPanelLandInfoPhase(Map, ActivePlayerIndex));
                        break;

                    default:
                        AddToPanelListAndSelect(new ActionPanelCreatureCardSelectionPhase(Map, ActivePlayerIndex));
                        break;
                }
            }
            else if (InputHelper.InputConfirmPressed())
            {
                if (ActionMenuCursor > 0 || Map.ListPassedTerrain.Count > 0 || AllTerritory || ImmediateTerritory != null)
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    AddToPanelListAndSelect(ListNextChoice[ActionMenuCursor]);
                }
            }
        }

        private void DoUpdateAI(GameTime gameTime)
        {
            AItimer += gameTime.ElapsedGameTime.TotalSeconds;

            if (AItimer >= 0.6)
            {
                AItimer -= 0.6;

                if (ActionMenuCursor < AICursorIndex)
                {
                    ++ActionMenuCursor;
                }
                else if (ActionMenuCursor > AICursorIndex)
                {
                    --ActionMenuCursor;
                }
                else
                {
                    int SelectedIndex = ActionMenuCursor;
                    AICursorIndex = ListNextChoice.Count - 1;
                    AddToPanelListAndSelect(ListNextChoice[SelectedIndex]);
                }
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
        }

        public override void DoWrite(ByteWriter BW)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelTerritoryMenuPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelPlayerDefault.DrawPlayerInformation(g, Map, Map.ListAllPlayer[ActivePlayerIndex]);
            ActionPanelPlayerDefault.DrawPhase(g, Map, "Command Selection");

            float Scale = 0.52f;
            int DistanceBetweenCard = Constants.Width / 8;
            float CardsHeight = Constants.Height - 100;

            if (ImmediateTerritory == null)
            {
                MenuHelper.DrawUpArrow(g);
            }

            float X = DistanceBetweenCard;
            Color CardColor = Color.FromNonPremultiplied(255, 255, 255, 200);
            Color UnavailableColor = Color.FromNonPremultiplied(127, 127, 127, 200);
            if (Map.ListPassedTerrain.Count == 0 && !AllTerritory && ImmediateTerritory == null)
            {
                DrawCardMiniature(g, Map.sprTerritory, UnavailableColor, ActionMenuCursor == 0, X, Scale, (float)AnimationTime, 0.05f);
            }
            else
            {
                DrawCardMiniature(g, Map.sprTerritory, CardColor, ActionMenuCursor == 0, X, Scale, (float)AnimationTime, 0.05f);
            }
            DrawCardMiniature(g, Map.sprMap, CardColor, ActionMenuCursor == 1, X += DistanceBetweenCard, Scale, (float)AnimationTime, 0.05f);
            DrawCardMiniature(g, Map.sprInfo, CardColor, ActionMenuCursor == 2, X += DistanceBetweenCard, Scale, (float)AnimationTime, 0.05f);
            DrawCardMiniature(g, Map.sprOptions, CardColor, ActionMenuCursor == 3, X += DistanceBetweenCard, Scale, (float)AnimationTime, 0.05f);
            DrawCardMiniature(g, Map.sprHelp, CardColor, ActionMenuCursor == 4, X += DistanceBetweenCard, Scale, (float)AnimationTime, 0.05f);
            DrawCardMiniature(g, Map.sprEndTurn, CardColor, ActionMenuCursor == 5, X += DistanceBetweenCard, Scale, (float)AnimationTime, 0.05f);

            MenuHelper.DrawFingerIcon(g, new Vector2(DistanceBetweenCard / 2 + DistanceBetweenCard * ActionMenuCursor, Constants.Height - Constants.Height / 6));

            int BoxWidth = (int)(Constants.Width / 2.8);
            int BoxHeight = (int)(Constants.Height / 2);
            float InfoBoxX = Constants.Width - Constants.Width / 12 - BoxWidth;
            float InfoBoxY = Constants.Height / 10;
            int TextWidth = BoxWidth - 60;

            MenuHelper.DrawNamedBox(g, "Command", new Vector2(InfoBoxX, InfoBoxY), BoxWidth, BoxHeight);
            TextHelper.DrawTextMultiline(g, Map.fntMenuText, TextHelper.FitToWidth(Map.fntMenuText, ListNextChoice[ActionMenuCursor].ToString(), TextWidth), TextHelper.TextAligns.Left, InfoBoxX + BoxWidth / 2, InfoBoxY + 5, TextWidth, SorcererStreetMap.TextColor);
        }

        private static void DrawCardMiniature(CustomSpriteBatch g, Texture2D sprCard, Color CardFrontColor, bool Selected, float X, float MaxScale, float AnimationTime, float ExtraAnimationScale)
        {
            float Y = Constants.Height - Constants.Height / 6;

            float Scale = ExtraAnimationScale;
            if (Selected)
            {
                if (AnimationTime < MathHelper.PiOver2)
                {
                    Scale = AnimationTime / MathHelper.PiOver2 * ExtraAnimationScale;
                }
                else
                {
                    Scale = (MathHelper.Pi - AnimationTime) / MathHelper.PiOver2 * ExtraAnimationScale;
                }
            }

            float FinalScale = MaxScale + Scale;
            Card.DrawCardMiniatureCentered(g, sprCard, GameScreen.sprPixel, CardFrontColor, X, Y, -FinalScale, FinalScale, false);
        }
    }
}
