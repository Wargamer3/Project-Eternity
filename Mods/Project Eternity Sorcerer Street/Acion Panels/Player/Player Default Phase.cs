using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Units;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Effects;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelPlayerDefault : ActionPanelSorcererStreet
    {
        private const string PanelName = "PlayerDefault";
        public const string TurnStartRequirementName = "Sorcerer Street On Turn Start";

        private int OriginalPlayerIndex;
        protected Player ActivePlayer;
        private double AITimer;
        private bool WaitingForGoalQuote;
        private bool WaitingForTurnDialogue;
        private readonly TextWrapCache TurnBannerWrap;

        public ActionPanelPlayerDefault(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
            OriginalPlayerIndex = Map.ActivePlayerIndex;
            ActivePlayer = Map.ListPlayer[OriginalPlayerIndex];
            TurnBannerWrap = new TextWrapCache();
        }

        public override void OnSelect()
        {
            WaitingForGoalQuote = ShowGoalQuote();
            if (!WaitingForGoalQuote)
            {
                StartNextTurn();
            }
        }

        private bool ShowGoalQuote()
        {
            if (!ActionPanelDialogPhase.CanShowQuotes(Map) || !ActionPanelDialogPhase.CanSpeak(ActivePlayer) || ActivePlayer.TeamIndex < 0 || Map.MagicGoal <= 0)
            {
                return false;
            }

            PlayerCharacter Character = ActivePlayer.Inventory.Character.Character;
            if (Map.HasTeamReachedMagicGoal(ActivePlayer))
            {
                return RandomHelper.Next(100) < 60 && ActionPanelDialogPhase.ShowQuote(Map, ActivePlayer, Character.AchieveObjective);
            }

            foreach (Player Opponent in Map.ListPlayer)
            {
                if (Opponent.TeamIndex != ActivePlayer.TeamIndex && Map.HasTeamReachedMagicGoal(Opponent))
                {
                    return RandomHelper.Next(100) < 40 && ActionPanelDialogPhase.ShowQuote(Map, ActivePlayer, Character.OpponentAchieveObjective, Opponent);
                }
            }

            return false;
        }

        private void StartNextTurn()
        {
            //Reset the cursor.
            SorcererStreetAudio.PlayBoardMusic(Map);

            Map.Camera3DOverride = null;
            Map.GameRule.OnTurnEnd(Map.ActivePlayerIndex);
            if (Map.IsMatchOver())
            {
                return;
            }

            do
            {
                EnchantHelper.CountDownTurnLifetimes(Map, Map.ActivePlayerIndex);
                Map.ActivePlayerIndex++;

                if (Map.ActivePlayerIndex >= Map.ListPlayer.Count)
                {
                    OnNewTurn(Map);
                }

                if (Map.ListPlayer[Map.ActivePlayerIndex].OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }

                Map.GlobalPlayerContext.SetPlayer(Map.ActivePlayerIndex, Map.ListPlayer[Map.ActivePlayerIndex]);
                Map.GameRule.OnNewTurn(Map.ActivePlayerIndex);

                UpdateProps(Map, Map.ActivePlayerIndex);
                UpdateDelayedAttacks(Map, Map.ActivePlayerIndex);
                UpdatePERAttacks(Map, Map.ActivePlayerIndex);
                UpdateSquadMovement(Map, Map.ActivePlayerIndex);

                UpdateTurnEnchants(Map);
            }
            while (Map.ListPlayer[Map.ActivePlayerIndex].TeamIndex < 0 || ShrinePlayerEnchantment.IsImprisoned(Map.ListPlayer[Map.ActivePlayerIndex]));

            ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
            Map.ListPassedTerrain.Clear();
            Map.ListHighlightedTerrain.Clear();
            DeleteBattleInformation();
            foreach (BoardMutator ActiveMutator in Map.ListActiveMutator)
            {
                ActiveMutator.StartPlayerTurn(Map.ActivePlayerIndex);
            }
            SorcererStreetAudio.PlayTurnStart(Map);
        }

        public static void UpdateTurnEnchants(SorcererStreetMap Map)
        {
            SorcererStreetBattleContext Context = Map.GlobalSorcererStreetBattleContext;
            string TurnLifetime = SkillEffect.LifetimeTypeTurns + Map.ActivePlayerIndex;
            EnchantHelper.StartNextMoveLifetimes(Map.ListPlayer[Map.ActivePlayerIndex], Map.ActivePlayerIndex);
            EnchantHelper.EndExpiredCreatureEnchants(Map.ListSummonedCreature, TurnLifetime);
            foreach (Player EnchantOwner in Map.ListPlayer)
            {
                if (EnchantOwner.OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }

                EnchantHelper.EndExpiredPlayerEnchant(EnchantOwner, TurnLifetime);
                EnchantOwner.ClearAbilities();
                EnchantHelper.ReapplyPlayerEnchant(Map, EnchantOwner);
            }

            EnchantHelper.ActivateOnCreatures(Map, Context, Map.ListSummonedCreature);
            Player ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
            if (ActivePlayer.Enchant != null)
            {
                Context.InitializeForMapEffects(Map, null, Map.ActivePlayerIndex, null, null, Map.ActivePlayerIndex);
                Map.GlobalPlayerContext.SetPlayer(Map.ActivePlayerIndex, ActivePlayer);
                foreach (BaseSkillActivation Activation in ActivePlayer.Enchant.Skill.GetAvailableActivation(TurnStartRequirementName))
                {
                    Activation.Activate(ActivePlayer.Enchant.Skill.Name);
                }
            }
        }

        public static void OnNewTurn(SorcererStreetMap Map)
        {
            Map.OnNewTurn();

            foreach (Player BoardPlayer in Map.ListPlayer)
            {
                if (BoardPlayer.OnlinePlayerType == OnlinePlayerBase.PlayerTypeNA)
                {
                    continue;
                }

                BoardPlayer.GamePiece.StartTurn();
                BoardPlayer.GamePiece.EndTurn();
            }
        }

        public static void UpdateDelayedAttacks(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            for (int A = Map.ListDelayedAttack.Count - 1; A >= 0; --A)
            {
                DelayedAttack ActiveDelayedAttack = Map.ListDelayedAttack[A];

                if (ActiveDelayedAttack.PlayerIndex == ActivePlayerIndex)
                {
                    if (--ActiveDelayedAttack.TurnsRemaining == 0)
                    {
                        Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelInitDelayedAttackMAP(Map, ActivePlayerIndex, ActiveDelayedAttack));

                        Map.ListDelayedAttack.RemoveAt(A);
                    }
                }
            }
        }

        public static void UpdatePERAttacks(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            for (int A = Map.ListPERAttack.Count - 1; A >= 0; --A)
            {
                PERAttack ActivePERAttack = Map.ListPERAttack[A];

                if (ActivePERAttack.PlayerIndex == ActivePlayerIndex)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelUpdatePERAttacks(Map));
                    return;
                }
            }
        }

        public static void UpdateSquadMovement(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            if (Map.ListPlayer[ActivePlayerIndex].GamePiece.Speed != Vector3.Zero)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelAutoMove(Map));
                return;
            }

            for (int S = Map.ListPlayer[ActivePlayerIndex].ListSummonedCreature.Count - 1; S >= 0; --S)
            {
                if (Map.ListPlayer[ActivePlayerIndex].ListSummonedCreature[S].DefendingCreature.GamePiece.Speed != Vector3.Zero)
                {
                    Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelAutoMove(Map));
                    return;
                }
            }
        }

        public static void UpdateProps(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (InteractiveProp ActiveProp in ActiveLayer.ListProp)
                {
                    ActiveProp.OnTurnEnd(ActivePlayerIndex);
                }
            }
        }

        public static void UpdateHoldableItems(SorcererStreetMap Map, int ActivePlayerIndex)
        {
            foreach (MapLayer ActiveLayer in Map.LayerManager.ListLayer)
            {
                foreach (HoldableItem ActiveHoldableItem in ActiveLayer.ListHoldableItem)
                {
                    ActiveHoldableItem.OnTurnEnd(null, ActivePlayerIndex);
                }
            }
        }

        private void DeleteBattleInformation()
        {
            Map.GlobalSorcererStreetBattleContext.Reset();
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (WaitingForGoalQuote)
            {
                WaitingForGoalQuote = false;
                StartNextTurn();
                return;
            }

            if (WaitingForTurnDialogue)
            {
                DrawTurnCard();
                return;
            }

            if (!ActivePlayer.IsPlayerControlled)
            {
                AITimer += gameTime.ElapsedGameTime.TotalSeconds;

                if (AITimer >= 1)
                {
                    ConfirmStartOfTurn();
                }
                return;
            }

            if (InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
                ConfirmStartOfTurn();
            }
        }

        public void ConfirmStartOfTurn()
        {
            WaitingForTurnDialogue = UpdateTurnStartEvent();
            if (!WaitingForTurnDialogue)
            {
                WaitingForTurnDialogue = ShowTurnQuote();
            }

            if (!WaitingForTurnDialogue)
            {
                DrawTurnCard();
            }
        }

        private bool UpdateTurnStartEvent()
        {
            List<int> ListTurnStartOutput = new List<int>();
            ListTurnStartOutput.Add(SorcererStreetMap.TurnStartOutput);
            if (Map.HasTeamReachedMagicGoal(ActivePlayer))
            {
                ListTurnStartOutput.Add(SorcererStreetMap.TurnStartMagicGoalOutput);
            }

            return Map.UpdateMapEventUntilPanelOpens(SorcererStreetMap.EventTypePlayerTurnStart, ListTurnStartOutput);
        }

        private void DrawTurnCard()
        {
            WaitingForTurnDialogue = false;
            RemoveFromPanelList(this);
            AddToPanelListAndSelect(new ActionPanelDrawCardPhase(Map, Map.ActivePlayerIndex));
        }

        private bool ShowTurnQuote()
        {
            if (!ActionPanelDialogPhase.CanShowQuotes(Map) || !ActionPanelDialogPhase.CanSpeak(ActivePlayer))
            {
                return false;
            }

            PlayerCharacter Character = ActivePlayer.Inventory.Character.Character;
            if (Map.GameTurn <= 1)
            {
                return ActionPanelDialogPhase.ShowQuote(Map, ActivePlayer, Character.Introduction);
            }

            return RandomHelper.Next(100) < 40 && ActionPanelDialogPhase.ShowQuote(Map, ActivePlayer, GetBanter(Character, ActivePlayer));
        }

        private QuoteSet GetBanter(PlayerCharacter Character, Player ActivePlayer)
        {
            int ActiveTeamGold = Map.DicTeam[ActivePlayer.TeamIndex].TotalMagic;
            int HighestOpponentGold = 0;
            foreach (Player Opponent in Map.ListPlayer)
            {
                if (Opponent.TeamIndex >= 0 && Opponent.TeamIndex != ActivePlayer.TeamIndex)
                {
                    HighestOpponentGold = System.Math.Max(HighestOpponentGold, Map.DicTeam[Opponent.TeamIndex].TotalMagic);
                }
            }

            bool FirstPlace = Map.DicTeam[ActivePlayer.TeamIndex].Rank == 1;
            if (FirstPlace)
            {
                if (RandomHelper.Next(100) < 50)
                {
                    return Character.Introduction;
                }

                if (ActiveTeamGold - HighestOpponentGold >= 1000)
                {
                    return Character.WinningBanter;
                }

                return Character.Banter;
            }

            if (RandomHelper.Next(100) < 50)
            {
                return Character.Banter;
            }

            if (HighestOpponentGold - ActiveTeamGold >= 1000)
            {
                return Character.MajorLosingBanter;
            }

            return Character.LosingBanter;
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            OriginalPlayerIndex = BR.ReadInt32();
            int NextPlayerIndex = BR.ReadInt32();
            Map.ActivePlayerIndex = OriginalPlayerIndex;

            OnSelect();

            Map.ActivePlayerIndex = NextPlayerIndex;
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(OriginalPlayerIndex);
            BW.AppendInt32(Map.ActivePlayerIndex);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelPlayerDefault(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            float PlayerWindowY = 52 * Ratio;
            foreach (Player SeatedPlayer in Map.ListPlayer)
            {
                if (SeatedPlayer.Inventory == null)
                {
                    continue;
                }

                DrawPlayerInformation(g, Map, SeatedPlayer, 96 * Ratio, PlayerWindowY);
                PlayerWindowY += 148 * Ratio;
            }

            int BoxWidth = Convert.ToInt32(268 * Ratio);
            //Draw Player Name's turn
            List<string> ListLine = TurnBannerWrap.WrapToWidth(Map.fntMenuText, Map.ListPlayer[Map.ActivePlayerIndex].Name + "'s turn", BoxWidth);
            int BoxHeight = Convert.ToInt32(42 * Ratio) + Map.fntMenuText.LineSpacing * (ListLine.Count + 1);
            float X = (Constants.Width - BoxWidth) / 2;
            float Y = 553 * Ratio - BoxHeight / 2;
            MenuHelper.DrawBorderlessBox(g, new Vector2(X, Y), BoxWidth, BoxHeight);
            MenuHelper.DrawConfirmIcon(g, new Vector2(X + BoxWidth - 47 * Ratio, Y + BoxHeight - 53 * Ratio));
            X += 47 * Ratio;
            Y += 17 * Ratio;
            //Draw Round + round number
            g.DrawString(Map.fntMenuText, "Round " + Map.GameTurn, new Vector2(X, Y), SorcererStreetMap.TextColor);
            Y += Map.fntMenuText.LineSpacing;
            TextHelper.DrawTextMultiline(g, Map.fntMenuText, ListLine, TextHelper.TextAligns.Left, X + BoxWidth / 2, Y, BoxWidth, SorcererStreetMap.TextColor);
        }

        public static void DrawPhase(CustomSpriteBatch g, SorcererStreetMap Map, string PhaseName)
        {
            float Ratio = Constants.Height / 720f;
            MenuHelper.DrawBorderlessBox(g, new Vector2(95, 297) * Ratio, Convert.ToInt32(430 * Ratio), Convert.ToInt32(60 * Ratio));
            g.DrawStringCentered(Map.fntMenuText, PhaseName, new Vector2(310, 331) * Ratio, SorcererStreetMap.TextColor);
        }

        public static void DrawCommandDescription(CustomSpriteBatch g, SorcererStreetMap Map, TextWrapCache DescriptionWrap, string Description)
        {
            float Ratio = Constants.Height / 720f;
            int TextWidth = Convert.ToInt32(390 * Ratio);
            MenuHelper.DrawNamedBox(g, "Command", new Vector2(698, 52) * Ratio, Convert.ToInt32(470 * Ratio), Convert.ToInt32(437 * Ratio));
            List<string> ListLine = DescriptionWrap.WrapToWidth(Map.fntMenuText, Description, TextWidth);
            TextHelper.DrawTextMultiline(g, Map.fntMenuText, ListLine, TextHelper.TextAligns.Left, 738 * Ratio + TextWidth / 2, 76 * Ratio, TextWidth, SorcererStreetMap.TextColor);
        }

        public static void DrawPlayerInformation(CustomSpriteBatch g, SorcererStreetMap Map, Player ActivePlayer)
        {
            float Ratio = Constants.Height / 720f;
            DrawPlayerInformation(g, Map, ActivePlayer, 96 * Ratio, 52 * Ratio);
        }

        public static void DrawPlayerInformation(CustomSpriteBatch g, SorcererStreetMap Map, Player ActivePlayer, float X, float Y)
        {
            float Ratio = Constants.Height / 720f;
            int IconWidth = (int)(17 * Ratio);
            int IconHeight = (int)(32 * Ratio);

            MenuHelper.DrawBox(g, new Vector2(X, Y), (int)(350 * Ratio), (int)(149 * Ratio));

            //Draw Player name
            g.DrawString(Map.fntMenuText, ActivePlayer.Name, new Vector2(X + 40 * Ratio, Y + 24 * Ratio), SorcererStreetMap.TextColor);

            //Draw Player Magic
            float MagicY = Y + 59 * Ratio;
            g.Draw(Map.Symbols.sprMenuG, new Rectangle((int)(X + 39 * Ratio), (int)MagicY, IconWidth, IconHeight), Color.White);
            g.DrawString(Map.fntMenuText, ActivePlayer.Gold.ToString(), new Vector2(X + 60 * Ratio, MagicY), SorcererStreetMap.TextColor);

            //Draw Player Total Magic
            g.Draw(Map.Symbols.sprMenuTG, new Rectangle((int)(X + 178 * Ratio), (int)MagicY, IconWidth, IconHeight), Color.White);
            g.DrawString(Map.fntMenuText, Map.DicTeam[ActivePlayer.TeamIndex].TotalMagic.ToString(), new Vector2(X + 199 * Ratio, MagicY), SorcererStreetMap.TextColor);

            X += 39 * Ratio;
            Y += 95 * Ratio;
            //Draw Player color and it's position
            //Position if based on the number of checkpoints and then player order
            if (ActivePlayer.Color == Color.Red)
            {
                if (Map.DicTeam[ActivePlayer.TeamIndex].Rank == 1)
                {
                    g.Draw(Map.sprPlayerRed1, new Rectangle((int)X, (int)Y, IconHeight, IconHeight), Color.White);
                }
                else
                {
                    g.Draw(Map.sprPlayerRed2, new Rectangle((int)X, (int)Y, IconHeight, IconHeight), Color.White);
                }
            }
            else if (ActivePlayer.Color == Color.Blue)
            {
                if (Map.DicTeam[ActivePlayer.TeamIndex].Rank == 1)
                {
                    g.Draw(Map.sprPlayerBlue1, new Rectangle((int)X, (int)Y, IconHeight, IconHeight), Color.White);
                }
                else
                {
                    g.Draw(Map.sprPlayerBlue2, new Rectangle((int)X, (int)Y, IconHeight, IconHeight), Color.White);
                }
            }
            else
            {
                g.Draw(Map.sprPlayerBackground, new Rectangle((int)X, (int)Y, IconHeight, IconHeight), ActivePlayer.Color);
                g.DrawStringCentered(Map.fntMenuText, Map.DicTeam[ActivePlayer.TeamIndex].Rank.ToString(), new Vector2(X + IconHeight / 2 - 2, Y + IconHeight / 2 + 4), SorcererStreetMap.TextColor);
            }

            for (int C = 0; C < Map.ListCheckpoint.Count; C++)
            {
                SorcererStreetMap.Checkpoints ActiveCheckpoint = Map.ListCheckpoint[C];
                if (ActivePlayer.ListPassedCheckpoint.Contains(ActiveCheckpoint))
                {
                    switch (ActiveCheckpoint)
                    {
                        case SorcererStreetMap.Checkpoints.North:
                            g.Draw(Map.sprDirectionNorthFilled, new Rectangle((int)(X + 35 * Ratio * (C + 1)), (int)Y, IconHeight, IconHeight), Color.White);
                            break;

                        case SorcererStreetMap.Checkpoints.South:
                            g.Draw(Map.sprDirectionSouthFilled, new Rectangle((int)(X + 35 * Ratio * (C + 1)), (int)Y, IconHeight, IconHeight), Color.White);
                            break;

                        case SorcererStreetMap.Checkpoints.East:
                            g.Draw(Map.sprDirectionEastFilled, new Rectangle((int)(X + 35 * Ratio * (C + 1)), (int)Y, IconHeight, IconHeight), Color.White);
                            break;

                        case SorcererStreetMap.Checkpoints.West:
                            g.Draw(Map.sprDirectionWestFilled, new Rectangle((int)(X + 35 * Ratio * (C + 1)), (int)Y, IconHeight, IconHeight), Color.White);
                            break;
                    }
                }
                else
                {
                    switch (ActiveCheckpoint)
                    {
                        case SorcererStreetMap.Checkpoints.North:
                            g.Draw(Map.sprDirectionNorth, new Rectangle((int)(X + 35 * Ratio * (C + 1)), (int)Y, IconHeight, IconHeight), Color.White);
                            break;

                        case SorcererStreetMap.Checkpoints.South:
                            g.Draw(Map.sprDirectionSouth, new Rectangle((int)(X + 35 * Ratio * (C + 1)), (int)Y, IconHeight, IconHeight), Color.White);
                            break;

                        case SorcererStreetMap.Checkpoints.East:
                            g.Draw(Map.sprDirectionEast, new Rectangle((int)(X + 35 * Ratio * (C + 1)), (int)Y, IconHeight, IconHeight), Color.White);
                            break;

                        case SorcererStreetMap.Checkpoints.West:
                            g.Draw(Map.sprDirectionWest, new Rectangle((int)(X + 35 * Ratio * (C + 1)), (int)Y, IconHeight, IconHeight), Color.White);
                            break;
                    }
                }
            }
        }

        public static void DrawLandInformationBottom(CustomSpriteBatch g, SorcererStreetMap Map, TerrainSorcererStreet HoverTerrain)
        {
            float Ratio = Constants.Height / 720f;
            DrawLandInformation(g, Map, HoverTerrain, 96 * Ratio, 469 * Ratio);
        }

        public static void DrawLandInformation(CustomSpriteBatch g, SorcererStreetMap Map, TerrainSorcererStreet HoverTerrain, float X, float Y)
        {
            float Ratio = Constants.Height / 720f;
            int IconWidth = (int)(32 * Ratio);
            int IconHeight = (int)(32 * Ratio);
            string SpecialTerrainDescription = GetSpecialTerrainDescription(Map.TerrainHolder.ListTerrainType[HoverTerrain.TerrainTypeIndex]);

            if (SpecialTerrainDescription.Length > 0)
            {
                MenuHelper.DrawBox(g, new Vector2(X, Y), (int)(470 * Ratio), (int)(185 * Ratio));
                float LineY = Y + 24 * Ratio;
                foreach (string DescriptionLine in SpecialTerrainDescription.Split('\n'))
                {
                    g.DrawString(Map.fntMenuText, DescriptionLine, new Vector2(X + 40 * Ratio, LineY), SorcererStreetMap.TextColor);
                    LineY += 36 * Ratio;
                }
                return;
            }

            MenuHelper.DrawNamedBox(g, "Land Information", new Vector2(X, Y), (int)(470 * Ratio), (int)(221 * Ratio));

            float CurrentX = X + 40 * Ratio;
            float CurrentY = Y + 24 * Ratio;
            float LineHeight = 36 * Ratio;

            string OwnerName = "None";
            if (HoverTerrain.PlayerOwner != null)
            {
                OwnerName = HoverTerrain.PlayerOwner.Name;
            }

            g.DrawString(Map.fntMenuText, "Owner:", new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
            g.DrawString(Map.fntMenuText, OwnerName, new Vector2(X + 142 * Ratio, CurrentY), SorcererStreetMap.TextColor);
            CurrentY += LineHeight;
            g.DrawString(Map.fntMenuText, "Value: " + HoverTerrain.CurrentValue, new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
            CurrentY += LineHeight;
            g.DrawString(Map.fntMenuText, "Toll: " + HoverTerrain.CurrentToll, new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);
            CurrentY += LineHeight;
            g.DrawString(Map.fntMenuText, "Level: " + HoverTerrain.LandLevel, new Vector2(CurrentX, CurrentY), SorcererStreetMap.TextColor);

            CurrentX = X + 400 * Ratio;
            CurrentY = Y + 130 * Ratio;
            switch (Map.TerrainHolder.ListTerrainType[HoverTerrain.TerrainTypeIndex])
            {
                case TerrainSorcererStreet.FireElement:
                    g.Draw(Map.Symbols.sprElementFire, new Rectangle((int)CurrentX, (int)CurrentY - 2, IconWidth, IconHeight), Color.White);
                    break;

                case TerrainSorcererStreet.WaterElement:
                    g.Draw(Map.Symbols.sprElementWater, new Rectangle((int)CurrentX, (int)CurrentY - 2, IconWidth, IconHeight), Color.White);
                    break;

                case TerrainSorcererStreet.EarthElement:
                    g.Draw(Map.Symbols.sprElementEarth, new Rectangle((int)CurrentX, (int)CurrentY - 2, IconWidth, IconHeight), Color.White);
                    break;

                case TerrainSorcererStreet.AirElement:
                    g.Draw(Map.Symbols.sprElementAir, new Rectangle((int)CurrentX, (int)CurrentY - 2, IconWidth, IconHeight), Color.White);
                    break;
            }
        }

        private static string GetSpecialTerrainDescription(string TerrainType)
        {
            switch (TerrainType)
            {
                case TerrainSorcererStreet.Castle:
                    return "Castle\nWhen you pass all forts\nand return here, you\nreceive a lap bonus.";

                case TerrainSorcererStreet.EastTower:
                case TerrainSorcererStreet.WestTower:
                case TerrainSorcererStreet.SouthTower:
                case TerrainSorcererStreet.NorthTower:
                    return "Fort\nWhen you stop at or pass by\na fort, you obtain a fort\nbonus.";

                case TerrainSorcererStreet.Shrine:
                    return "Shrine\nWhen you stop here,\nvarious effects occur.";

                case TerrainSorcererStreet.LightShrine:
                    return "Light Shrine\nWhen you stop here,\nvarious effects occur.\nGood effects are common.";

                case TerrainSorcererStreet.DarkShrine:
                    return "Dark Shrine\nWhen you stop here,\nvarious effects occur.\nBad effects are common.";

                case TerrainSorcererStreet.Temple:
                    return "Temple\nWhen you stop or pass\nthrough here, you can buy and\nsell Symbols.";

                case TerrainSorcererStreet.Fountain:
                    return "Fountain\nWhen you stop here, you can\ndiscard your entire hand and\ndraw an equal number of cards.";

                case TerrainSorcererStreet.FortuneTeller:
                    return "Fortune-teller\nWhen you stop here, you can\ndraw a card from your book.";

                case TerrainSorcererStreet.Bridge:
                    return "Bridge\nWhen you stop at or pass by\na fort, you are moved to a\ndifferent bridge.";

                case TerrainSorcererStreet.Warp:
                    return "Warp Circle\nWhen you stop here, you are\nmoved to another warp circle.";

                case TerrainSorcererStreet.ForcedWarpCircle:
                    return "Forced Warp Circle\nWhen you step here, you are\nmoved to another warp circle.";

                case TerrainSorcererStreet.MapChangeSwitch:
                    return "Map Change Switch\nWhen you stop or try to pass\nthrough here, the shape of\nthe map changes.";

                default:
                    return string.Empty;
            }
        }

        public static void DrawCreatureInformation(CustomSpriteBatch g, SorcererStreetMap Map, TerrainSorcererStreet HoverTerrain, float X, float Y)
        {
            float Ratio = Constants.Height / 720f;
            int IconSize = (int)(20 * Ratio);
            CreatureCard HoverCreature = HoverTerrain.DefendingCreature;

            MenuHelper.DrawNamedBox(g, "Creature", new Vector2(X, Y), (int)(470 * Ratio), (int)(437 * Ratio));

            g.DrawString(Map.fntMenuText, HoverCreature.Name, new Vector2(X + 40 * Ratio, Y + 24 * Ratio), SorcererStreetMap.TextColor);
            if (HoverTerrain.PlayerOwner != null)
            {
                g.DrawString(Map.fntMenuText, HoverTerrain.PlayerOwner.Name, new Vector2(X + 40 * Ratio, Y + 60 * Ratio), SorcererStreetMap.TextColor);
            }

            float StatY = Y + 95 * Ratio;
            g.Draw(Map.Symbols.sprMenuST, new Rectangle((int)(X + 39 * Ratio), (int)StatY, IconSize, IconSize), Color.White);
            g.DrawString(Map.fntMenuText, HoverCreature.CurrentST.ToString(), new Vector2(X + 60 * Ratio, StatY), SorcererStreetMap.TextColor);
            g.Draw(Map.Symbols.sprMenuHP, new Rectangle((int)(X + 129 * Ratio), (int)StatY, IconSize, IconSize), Color.White);
            g.DrawString(Map.fntMenuText, HoverCreature.CurrentHP.ToString(), new Vector2(X + 150 * Ratio, StatY), SorcererStreetMap.TextColor);
            g.Draw(Map.Symbols.sprMenuMHP, new Rectangle((int)(X + 219 * Ratio), (int)StatY, IconSize, IconSize), Color.White);
            g.DrawString(Map.fntMenuText, HoverCreature.MaxHP.ToString(), new Vector2(X + 240 * Ratio, StatY), SorcererStreetMap.TextColor);

            float CostY = Y + 131 * Ratio;
            g.Draw(Map.Symbols.sprMenuG, new Rectangle((int)(X + 39 * Ratio), (int)CostY, IconSize, IconSize), Color.White);
            g.DrawString(Map.fntMenuText, HoverCreature.MagicCost.ToString(), new Vector2(X + 60 * Ratio, CostY), SorcererStreetMap.TextColor);

            if (!HoverCreature.DescriptionText.IsInit)
            {
                HoverCreature.DescriptionText.ParseText(HoverCreature.Description);
            }

            HoverCreature.DescriptionText.Draw(g, new Vector2(X + 40 * Ratio, Y + 168 * Ratio));
        }
    }
}
