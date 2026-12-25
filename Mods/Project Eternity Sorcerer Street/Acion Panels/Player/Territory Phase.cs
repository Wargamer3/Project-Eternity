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
        private readonly TextWrapCache ChoiceHelpWrap;

        public ActionPanelTerritoryMenuPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            ChoiceHelpWrap = new TextWrapCache();
        }

        public ActionPanelTerritoryMenuPhase(SorcererStreetMap Map, int ActivePlayerIndex, bool AllTerritory, TerrainSorcererStreet ImmediateTerritory = null)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.ImmediateTerritory = ImmediateTerritory;
            ChoiceHelpWrap = new TextWrapCache();

            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.AllTerritory = AllTerritory || Map.HasFatigueRule || ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).AllowTerrainCommands;
            PlayerAIParameter = ActivePlayer.Inventory.Character.Character.PlayerCharacterAIParameter;
            ActiveTerrain = Map.GetTerrain(ActivePlayer.GamePiece.Position);
        }

        /// <summary>
        /// The player stops on a fort or a castle.
        /// </summary>
        public static void EndFatigueAndOpenAllTerritories(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            Map.EndCreaturesFatigue(Map.ListPlayer[ActivePlayerIndex]);
            string StopMessage = "All lands may be selected for territory commands.";
            if (Map.HasFatigueRule)
            {
                StopMessage = "Your creatures are no longer fatigued.";
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryMenuPhase(Map, ActivePlayerIndex, true));
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSystemMessage(Map, ActivePlayerIndex, StopMessage, null));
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

            if (ActivePlayer.IsAIControlled())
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

            AITerritoryCommands Decision = new AITerritoryCommands(Map, ActivePlayerIndex, ListAccessibleTerritory);
            int LevelUpWeight = PlayerAIParameter.GetTerritoryCommandWeight(PlayerAIParameter.LandLevelUpCommand);
            if (LevelUpWeight > 0 && !ActionPanelTerrainLevelUpCommands.CanUpgradeForAI(Decision))
            {
                LevelUpWeight = 0;
            }

            int TerrainChangeWeight = PlayerAIParameter.GetTerritoryCommandWeight(PlayerAIParameter.TerrainChangeCommand);
            if (TerrainChangeWeight > 0 && !ActionPanelTerrainChange.CanChangeTerrainForAI(Decision))
            {
                TerrainChangeWeight = 0;
            }

            int MovementWeight = PlayerAIParameter.GetTerritoryCommandWeight(PlayerAIParameter.CreatureMovement);
            if (MovementWeight > 0 && !ActionPanelCreatureMovement.CanMoveCreatureForAI(Decision))
            {
                MovementWeight = 0;
            }

            int ExchangeWeight = PlayerAIParameter.GetTerritoryCommandWeight(PlayerAIParameter.CreatureExchangeCommand);
            if (ExchangeWeight > 0 && (Choose == null || !ActionPanelCreatureExchange.CanExchangeCreatureForAI(Decision)))
            {
                ExchangeWeight = 0;
            }

            int AbilityWeight = PlayerAIParameter.GetTerritoryCommandWeight(PlayerAIParameter.CreatureAbility);
            if (AbilityWeight > 0 && !ActionPanelUseTerritoryAbility.CanUseTerritoryAbilityForAI(Decision))
            {
                AbilityWeight = 0;
            }

            int TotalWeight = LevelUpWeight + TerrainChangeWeight + MovementWeight + ExchangeWeight + AbilityWeight;
            if (TotalWeight == 0)
            {
                return false;
            }

            int CommandRoll = RandomHelper.Next(TotalWeight);
            if (CommandRoll < LevelUpWeight)
            {
                return ChooseUpgradeForAI(Decision, Choose, ImmediateActions);
            }

            CommandRoll -= LevelUpWeight;
            if (CommandRoll < TerrainChangeWeight)
            {
                return ChooseTerrainChangeForAI(Decision, Choose, ImmediateActions);
            }

            CommandRoll -= TerrainChangeWeight;
            if (CommandRoll < MovementWeight)
            {
                return ChooseCreatureMovementForAI(Decision, Choose, ImmediateActions);
            }

            CommandRoll -= MovementWeight;
            if (CommandRoll < ExchangeWeight)
            {
                return ChooseCreatureExchangeForAI(Decision, Choose);
            }

            return ChooseTerritoryAbilityForAI(Decision, Choose, ImmediateActions);
        }

        private bool ChooseUpgradeForAI(AITerritoryCommands Decision, ActionPanelChooseTerritory Choose, ActionPanelTerritoryActions ImmediateActions)
        {
            if (!PlayerAIParameter.IsWillingToUseTerritoryCommand(PlayerAIParameter.LandLevelUpCommand))
            {
                return false;
            }

            TerrainSorcererStreet UpgradeTerritory = ActionPanelTerrainLevelUpCommands.GetUpgradeForAI(Decision, out int UpgradeLevel);
            if (UpgradeTerritory == null)
            {
                return false;
            }

            if (Choose != null)
            {
                Choose.SetAITerritoryLevelUp(UpgradeTerritory, UpgradeLevel);
            }
            else
            {
                ImmediateActions.SetAITerritoryLevelUp(UpgradeLevel);
            }

            return true;
        }

        private bool ChooseTerrainChangeForAI(AITerritoryCommands Decision, ActionPanelChooseTerritory Choose, ActionPanelTerritoryActions ImmediateActions)
        {
            if (!PlayerAIParameter.IsWillingToUseTerritoryCommand(PlayerAIParameter.TerrainChangeCommand))
            {
                return false;
            }

            TerrainSorcererStreet ChangedTerritory = ActionPanelTerrainChange.GetTerrainChangeForAI(Decision, out string NewElement);
            if (ChangedTerritory == null)
            {
                return false;
            }

            if (Choose != null)
            {
                Choose.SetAITerrainChange(ChangedTerritory, NewElement);
            }
            else
            {
                ImmediateActions.SetAITerrainChange(NewElement);
            }

            return true;
        }

        private bool ChooseCreatureMovementForAI(AITerritoryCommands Decision, ActionPanelChooseTerritory Choose, ActionPanelTerritoryActions ImmediateActions)
        {
            if (!PlayerAIParameter.IsWillingToUseTerritoryCommand(PlayerAIParameter.CreatureMovement))
            {
                return false;
            }

            TerrainSorcererStreet MoveSource = ActionPanelCreatureMovement.GetMovementForAI(Decision, out TerrainSorcererStreet MoveDestination);
            if (MoveSource == null)
            {
                return false;
            }

            if (Choose != null)
            {
                Choose.SetAICreatureMovement(MoveSource, MoveDestination);
            }
            else
            {
                ImmediateActions.SetAICreatureMovement(MoveDestination);
            }

            return true;
        }

        private bool ChooseCreatureExchangeForAI(AITerritoryCommands Decision, ActionPanelChooseTerritory Choose)
        {
            if (!PlayerAIParameter.IsWillingToUseTerritoryCommand(PlayerAIParameter.CreatureExchangeCommand))
            {
                return false;
            }

            TerrainSorcererStreet ExchangeTerritory = ActionPanelCreatureExchange.GetExchangeForAI(Decision, out CreatureCard Replacement);
            if (ExchangeTerritory == null)
            {
                return false;
            }

            Choose.SetAICreatureExchange(ExchangeTerritory, Replacement);
            return true;
        }

        private bool ChooseTerritoryAbilityForAI(AITerritoryCommands Decision, ActionPanelChooseTerritory Choose, ActionPanelTerritoryActions ImmediateActions)
        {
            if (!PlayerAIParameter.IsWillingToUseTerritoryCommand(PlayerAIParameter.CreatureAbility))
            {
                return false;
            }

            TerrainSorcererStreet AbilitySource = ActionPanelUseTerritoryAbility.GetTerritoryAbilityForAI(Decision, out SpellActivationContext AISelectedSpellContext);
            if (AbilitySource == null)
            {
                return false;
            }

            if (Choose != null)
            {
                Choose.SetAITerritoryAbility(AbilitySource, AISelectedSpellContext);
            }
            else
            {
                ImmediateActions.SetAITerritoryAbility(AISelectedSpellContext);
            }

            return true;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            AnimationTime += gameTime.ElapsedGameTime.TotalSeconds;

            if (AnimationTime > Math.PI)
            {
                AnimationTime -= Math.PI;
            }

            if (ActivePlayer.IsAIControlled())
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

                if (ActionPanelEndPlayerPhase.OwesToll(ActivePlayer, ActiveTerrain))
                {
                    AddToPanelListAndSelect(new ActionPanelPayTollPhase(Map, ActivePlayerIndex, ActiveTerrain));
                }
                else if (ActionPanelCreatureCardSelectionPhase.AllowsSummoning(Map, ActiveTerrain))
                {
                    AddToPanelListAndSelect(new ActionPanelCreatureCardSelectionPhase(Map, ActivePlayerIndex));
                }
                else
                {
                    AddToPanelListAndSelect(new ActionPanelLandInfoPhase(Map, ActivePlayerIndex, AllTerritory));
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

            Vector2 CursorOffset = new Vector2(168 * Constants.Width / 1920f, 24 * Constants.Height / 1080f);
            Vector2 SelectedCardPosition = new Vector2(DistanceBetweenCard * (ActionMenuCursor + 1), Constants.Height - Constants.Height / 6);
            MenuHelper.DrawFingerIcon(g, SelectedCardPosition - CursorOffset, Constants.Height / 720f);
            ActionPanelPlayerDefault.DrawCommandDescription(g, Map, ChoiceHelpWrap, ListNextChoice[ActionMenuCursor].ToString());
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
