using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelTerrainLevelUpCommands : ActionPanelSorcererStreet
    {
        private const string PanelName = "Terrain Commands";


        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private TerrainSorcererStreet ActiveTerrain;
        private double AITimer;
        private bool WaitingForLevelUpDialogue;
        private readonly int AIUpgradeLevel;
        private int SelectedUpgradeLevel => ActiveTerrain.LandLevel + ActionMenuCursor + 1;

        public ActionPanelTerrainLevelUpCommands(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelTerrainLevelUpCommands(SorcererStreetMap Map, int ActivePlayerIndex, TerrainSorcererStreet ActiveTerrain, int AIUpgradeLevel = 0)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            this.ActiveTerrain = ActiveTerrain;
            this.AIUpgradeLevel = AIUpgradeLevel;
        }

        public static bool CanUpgrade(Player Owner, TerrainSorcererStreet Territory)
        {
            return Territory.PlayerOwner == Owner && Territory.DefendingCreature != null && Territory.TerrainTypeIndex != 0 && Territory.LandLevel < 5
                && !Territory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LandLevelLock
                && !Owner.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).LandLevelLock;
        }

        public override void OnSelect()
        {
            ActionMenuCursor = 0;
            AITimer = 0;
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (WaitingForLevelUpDialogue)
            {
                WaitingForLevelUpDialogue = false;
                Map.EndPlayerPhase();
                return;
            }

            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;
                if (AITimer > 0.6f)
                {
                    AITimer = 0;
                    if (!CanUpgrade(ActivePlayer, ActiveTerrain) || AIUpgradeLevel <= ActiveTerrain.LandLevel)
                    {
                        RemoveFromPanelList(this);
                    }
                    else if (SelectedUpgradeLevel < AIUpgradeLevel)
                    {
                        ++ActionMenuCursor;
                        SorcererStreetAudio.PlayMenuCursor(Map);
                    }
                    else if (SelectedUpgradeLevel > AIUpgradeLevel)
                    {
                        --ActionMenuCursor;
                        SorcererStreetAudio.PlayMenuCursor(Map);
                    }
                    else if (BuyUpgrade(SelectedUpgradeLevel))
                    {
                        SorcererStreetAudio.PlayMenuConfirm(Map);
                    }
                    else
                    {
                        RemoveFromPanelList(this);
                    }
                }
                return;
            }

            if (InputHelper.InputUpPressed())
            {
                if (--ActionMenuCursor < 0)
                {
                    ActionMenuCursor = 5 - ActiveTerrain.LandLevel;
                }
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputDownPressed())
            {
                if (++ActionMenuCursor > 5 - ActiveTerrain.LandLevel)
                {
                    ActionMenuCursor = 0;
                }
                SorcererStreetAudio.PlayMenuCursor(Map);
            }
            else if (InputHelper.InputConfirmPressed())
            {
                if (ActionMenuCursor < 5 - ActiveTerrain.LandLevel)
                {
                    if (BuyUpgrade(SelectedUpgradeLevel))
                    {
                        SorcererStreetAudio.PlayMenuConfirm(Map);
                    }
                    else if (GetFinalUpgradePrice(ActiveTerrain, SelectedUpgradeLevel) > ActivePlayer.Gold)
                    {
                        SorcererStreetAudio.PlayInsufficientMagic(Map);
                    }
                }
                else
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    RemoveFromPanelList(this);
                }
            }
            else if (InputHelper.InputCancelPressed())
            {
                SorcererStreetAudio.PlayMenuCancel(Map);
                RemoveFromPanelList(this);
            }
        }

        private bool BuyUpgrade(int UpgradeLevel)
        {
            if (!CanUpgrade(ActivePlayer, ActiveTerrain) || UpgradeLevel <= ActiveTerrain.LandLevel || UpgradeLevel > 5)
            {
                return false;
            }

            int UpgradePrice = GetFinalUpgradePrice(ActiveTerrain, UpgradeLevel);
            if (UpgradePrice > ActivePlayer.Gold)
            {
                return false;
            }

            ActivePlayer.Gold -= UpgradePrice;
            ActiveTerrain.LandLevel = UpgradeLevel;
            Map.RefreshLandBorders();
            Map.UpdateTotalMagic();
            // A map script's dialogue takes the place of the character's level up quote.
            WaitingForLevelUpDialogue = UpdateActionDoneEvent();
            if (!WaitingForLevelUpDialogue && ActionPanelDialogPhase.CanShowQuotes(Map) && ActionPanelDialogPhase.CanSpeak(ActivePlayer) && RandomHelper.Next(100) < 40)
            {
                PlayerCharacter Character = ActivePlayer.Inventory.Character.Character;
                QuoteSet LevelUpQuotes = Character.TerritoryLevelUp;
                if (UpgradeLevel >= 4)
                {
                    LevelUpQuotes = Character.TerritoryLevelUpBig;
                }

                WaitingForLevelUpDialogue = ActionPanelDialogPhase.ShowQuote(Map, ActivePlayer, LevelUpQuotes);
            }

            if (!WaitingForLevelUpDialogue)
            {
                Map.EndPlayerPhase();
            }

            return true;
        }

        private bool UpdateActionDoneEvent()
        {
            List<int> ListActionOutput = new List<int>();
            ListActionOutput.Add(SorcererStreetMap.ActionLandLevelRaisedOutput);
            if (Map.HasTeamReachedMagicGoal(ActivePlayer))
            {
                ListActionOutput.Add(SorcererStreetMap.ActionMagicGoalOutput);
            }

            return Map.UpdateMapEventUntilPanelOpens(SorcererStreetMap.EventTypePlayerActionDone, ListActionOutput);
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            ActivePlayerIndex = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
            ActiveTerrain = Map.ReadTerritory(BR);
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            Map.WriteTerritory(BW, ActiveTerrain);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelTerrainLevelUpCommands(Map);
        }

        public static int GetFinalUpgradePrice(TerrainSorcererStreet Territory, int UpgradeLevel)
        {
            return (int)(Territory.BaseValue * (Math.Pow(2, UpgradeLevel - 1) - Math.Pow(2, Territory.LandLevel - 1)));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            ActionPanelPlayerDefault.DrawLandInformationTop(g, Map, ActiveTerrain);

            float Ratio = Constants.Height / 720f;
            int BoxWidth = (int)(456 * Ratio);
            int BoxHeight = (int)(200 * Ratio);
            float InfoBoxX = Constants.Width - Constants.Width / 12 - BoxWidth;
            float InfoBoxY = Constants.Height / 10;

            MenuHelper.DrawNamedBox(g, "Menu", new Vector2(InfoBoxX, InfoBoxY), BoxWidth, BoxHeight);

            float CurrentX = InfoBoxX + 40 * Ratio;
            float CurrentY = InfoBoxY - 20 * Ratio;

            CurrentY += Map.fntMenuText.LineSpacing;
            g.DrawString(Map.fntMenuText, "Raise to how much?", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);

            CurrentY += Map.fntMenuText.LineSpacing;
            for (int L = ActiveTerrain.LandLevel + 1; L <= 5; L++)
            {
                int UpgradePrice = GetFinalUpgradePrice(ActiveTerrain, L);
                Color TextColor = SorcererStreetMap.TextColor;
                if (ActivePlayer.Gold < UpgradePrice)
                {
                    TextColor = Color.Gray;
                    g.Draw(IconHolder.Icons.sprMenuLimitG, new Rectangle((int)(CurrentX + 390 * Ratio), (int)CurrentY, (int)(32 * Ratio), (int)(32 * Ratio)), Color.White);
                }

                g.DrawString(Map.fntMenuText, "Level " + L, new Vector2((int)(CurrentX + 10 * Ratio), CurrentY), TextColor);
                g.Draw(Map.Symbols.sprMenuG, new Rectangle((int)(CurrentX + 280 * Ratio), (int)CurrentY, (int)(14 * Ratio), (int)(23 * Ratio)), Color.White);
                g.DrawStringRightAligned(Map.fntMenuText, UpgradePrice.ToString(), new Vector2((int)(CurrentX + 380 * Ratio), CurrentY), TextColor);
                CurrentY += Map.fntMenuText.LineSpacing;
            }

            g.DrawString(Map.fntMenuText, "Return", new Vector2(CurrentX + 10, CurrentY), SorcererStreetMap.TextColor);

            MenuHelper.DrawFingerIcon(g, new Vector2(InfoBoxX - 20, (int)(InfoBoxY + 44 * Ratio + Map.fntMenuText.LineSpacing * ActionMenuCursor)));
        }
    }
}
