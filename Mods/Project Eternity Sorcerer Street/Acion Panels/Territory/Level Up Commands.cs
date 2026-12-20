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
        private const int MaximumLandLevel = 5;
        private const int OffElementMinimumHP = 30;
        private const int SingleElementScoreDivisor = 8;
        private const int MultiElementScoreDivisor = 16;
        private const int LevelChoicePercent = 50;
        private static readonly int[] ArrayOffElementLevelUpPercent = new int[] { 100, 80, 70, 60, 50, 40, 30, 20, 0 };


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
                Map.PayTollAndEndPlayerPhase();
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
                Map.PayTollAndEndPlayerPhase();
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

        public static bool CanUpgradeForAI(AITerritoryCommands Decision)
        {
            foreach (TerrainSorcererStreet OwnedTerritory in Decision.ListOwnedTerritory)
            {
                if (CanUpgrade(Decision.ActivePlayer, OwnedTerritory) && GetFinalUpgradePrice(OwnedTerritory, OwnedTerritory.LandLevel + 1) <= Decision.SpendableGold
                    && !AITerritoryCommands.IsVulnerableAI(OwnedTerritory.DefendingCreature))
                {
                    return true;
                }
            }

            return false;
        }

        public static TerrainSorcererStreet GetUpgradeForAI(AITerritoryCommands Decision, out int UpgradeLevel)
        {
            UpgradeLevel = 0;
            List<AIScoredTerritory> ListScoredTerritory = new List<AIScoredTerritory>();
            foreach (TerrainSorcererStreet OwnedTerritory in Decision.ListOwnedTerritory)
            {
                if (CanUpgrade(Decision.ActivePlayer, OwnedTerritory) && GetFinalUpgradePrice(OwnedTerritory, OwnedTerritory.LandLevel + 1) <= Decision.SpendableGold
                    && IsLandElementKeptForUpgradeAI(Decision, OwnedTerritory))
                {
                    AIScoredTerritory.InsertByScore(ListScoredTerritory, new AIScoredTerritory(OwnedTerritory, GetUpgradeScoreAI(Decision, OwnedTerritory)));
                }
            }

            for (int S = 0; S < ListScoredTerritory.Count; S++)
            {
                TerrainSorcererStreet ScoredTerritory = ListScoredTerritory[S].Territory;
                int ChosenLevel = GetUpgradeLevelAI(Decision, ScoredTerritory);
                if (ChosenLevel > 0 && !AITerritoryCommands.IsScoredTerritorySkippedAI(S, ListScoredTerritory.Count))
                {
                    UpgradeLevel = ChosenLevel;
                    return ScoredTerritory;
                }
            }

            return null;
        }

        private static bool IsLandElementKeptForUpgradeAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory)
        {
            string TerrainType = Decision.GetTerrainType(Territory);
            CreatureCard LandCreature = Territory.DefendingCreature;
            CardAbilities CreatureAbilities = LandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            if (AITerritoryCommands.IsSingleElementLand(TerrainType))
            {
                if (AITerritoryCommands.HasLandElementAI(CreatureAbilities, TerrainType))
                {
                    return true;
                }

                return IsOffElementUpgradeKeptAI(Decision) && LandCreature.CurrentHP >= OffElementMinimumHP;
            }

            if (!IsOffElementUpgradeKeptAI(Decision))
            {
                return false;
            }

            if (TerrainType == TerrainSorcererStreet.NeutralElement || !AITerritoryCommands.HasElementAI(CreatureAbilities))
            {
                return LandCreature.CurrentHP >= OffElementMinimumHP;
            }

            return true;
        }

        private static bool IsOffElementUpgradeKeptAI(AITerritoryCommands Decision)
        {
            return RandomHelper.Next(100) <= ArrayOffElementLevelUpPercent[Decision.Preferences.DefenceElement - 1];
        }

        private static long GetUpgradeScoreAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory)
        {
            string TerrainType = Decision.GetTerrainType(Territory);
            CreatureCard LandCreature = Territory.DefendingCreature;
            CardAbilities CreatureAbilities = LandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
            bool IsSingleElement = AITerritoryCommands.IsSingleElementLand(TerrainType);
            long LandChain = 1;
            if (IsSingleElement)
            {
                LandChain = Math.Max(1, Decision.GetTeamLandCountAI(Territory, TerrainType));
            }

            long Score = Convert.ToInt64(MaximumLandLevel - Territory.LandLevel) * AITerritoryCommands.GetLandValueAI(Territory) * LandCreature.CurrentHP * LandChain;
            int ElementPreference = Decision.Preferences.DefenceElement - 1;
            if (IsSingleElement && AITerritoryCommands.HasLandElementAI(CreatureAbilities, TerrainType))
            {
                Score += Score * ElementPreference / SingleElementScoreDivisor;
            }
            else if (!IsSingleElement && TerrainType != TerrainSorcererStreet.NeutralElement && AITerritoryCommands.HasElementAI(CreatureAbilities))
            {
                Score += Score * ElementPreference / MultiElementScoreDivisor;
            }

            return Score;
        }

        private static int GetUpgradeLevelAI(AITerritoryCommands Decision, TerrainSorcererStreet Territory)
        {
            int CurrentLevel = Territory.LandLevel;
            int HighestLevel = 0;
            for (int L = MaximumLandLevel; L > CurrentLevel && HighestLevel == 0; L--)
            {
                if (GetFinalUpgradePrice(Territory, L) <= Decision.SpendableGold)
                {
                    HighestLevel = L;
                }
            }

            if (HighestLevel == 0)
            {
                return 0;
            }

            int GoldAboveDoubleReserve = Decision.ActivePlayer.Gold - Decision.GoldReserve * 2;
            byte LevelingUpLand = Decision.Preferences.LevelingUpLand;
            switch (LevelingUpLand)
            {
                case 1:
                    return CurrentLevel + 1;

                case 2:
                    if (CurrentLevel + 1 < HighestLevel)
                    {
                        if (GetFinalUpgradePrice(Territory, CurrentLevel + 2) <= GoldAboveDoubleReserve)
                        {
                            return CurrentLevel + 2;
                        }

                        return CurrentLevel + 1;
                    }

                    return HighestLevel;

                case 3:
                case 4:
                case 5:
                    if (CurrentLevel + 2 < HighestLevel)
                    {
                        if (LevelingUpLand == 5 && GetFinalUpgradePrice(Territory, CurrentLevel + 3) <= GoldAboveDoubleReserve)
                        {
                            return CurrentLevel + 3;
                        }

                        return CurrentLevel + 2;
                    }

                    if (HighestLevel == CurrentLevel + 1)
                    {
                        if (LevelingUpLand == 3 && RandomHelper.Next(100) < LevelChoicePercent)
                        {
                            return CurrentLevel + 1;
                        }

                        return 0;
                    }

                    return HighestLevel;

                case 6:
                case 7:
                case 8:
                    if (CurrentLevel + 3 < HighestLevel)
                    {
                        if (LevelingUpLand == 8 && GetFinalUpgradePrice(Territory, MaximumLandLevel) <= GoldAboveDoubleReserve)
                        {
                            return MaximumLandLevel;
                        }

                        return CurrentLevel + 3;
                    }

                    if (HighestLevel <= CurrentLevel + 2)
                    {
                        if (HighestLevel == CurrentLevel + 2 && LevelingUpLand == 6 && RandomHelper.Next(100) < LevelChoicePercent)
                        {
                            return CurrentLevel + 2;
                        }

                        return 0;
                    }

                    return HighestLevel;

                case 9:
                    if (HighestLevel == MaximumLandLevel)
                    {
                        return MaximumLandLevel;
                    }

                    if (CurrentLevel + 3 <= HighestLevel && RandomHelper.Next(100) < LevelChoicePercent)
                    {
                        return CurrentLevel + 3;
                    }

                    return 0;

                default:
                    return HighestLevel;
            }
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
