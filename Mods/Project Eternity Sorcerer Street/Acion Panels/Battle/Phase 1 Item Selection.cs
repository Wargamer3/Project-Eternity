using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.BattleMapScreen.Online;
using static ProjectEternity.GameScreens.SorcererStreetScreen.ActionPanelBattle;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelBattleItemSelectionPhase : ActionPanelCardSelectionPhase
    {
        private const string PanelName = "BattleItemSelection";
        private const float ItemCardScale = 0.4f;
        private const int CheapLandChainCount = 3;
        private const int CheapLandToll = 300;
        private const int CheapLandLevel = 3;
        private static readonly int[] ArrayOffElementDefensePercent = new int[] { 100, 80, 70, 60, 50, 40, 30, 20, 0 };
        private bool ItemSelected;
        private double ItemAnimationTime;
        private BattleContent BattleAssets;

        public ActionPanelBattleItemSelectionPhase(SorcererStreetMap Map)
            : base(PanelName, Map, null)
        {
            DrawDrawInfo = false;
        }

        public ActionPanelBattleItemSelectionPhase(SorcererStreetMap Map, int ActivePlayerIndex, BattleContent BattleAssets)
            : base(PanelName, Map.ListActionMenuChoice, Map, ActivePlayerIndex, null, "End")
        {
            DrawDrawInfo = false;
            this.BattleAssets = BattleAssets;
        }

        public override void OnSelect()
        {
            base.OnSelect();
            if (ActivePlayerIndex == Map.GlobalSorcererStreetBattleContext.InvaderCreature.PlayerIndex)
            {
                SorcererStreetAudio.PlayPrepareForBattle(Map);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (!ItemSelected)
            {
                base.DoUpdate(gameTime);
            }
            else
            {
                if (ActivePlayerIndex == Map.GlobalSorcererStreetBattleContext.InvaderCreature.PlayerIndex)
                {
                    if (ItemAnimationTime < 0.5f)
                    {
                        ItemAnimationTime += gameTime.ElapsedGameTime.TotalSeconds;
                    }
                    else
                    {
                        RemoveFromPanelList(this);
                        AddToPanelListAndSelect(new ActionPanelBattleItemSelectionPhase(Map, Map.GlobalSorcererStreetBattleContext.DefenderCreature.PlayerIndex, BattleAssets));
                    }
                }
                else
                {
                    if (ItemAnimationTime < 0.5f)
                    {
                        ItemAnimationTime += gameTime.ElapsedGameTime.TotalSeconds;
                    }
                    else if (ItemAnimationTime < 1) //Reveal both cards
                    {
                        ItemAnimationTime += gameTime.ElapsedGameTime.TotalSeconds;
                    }
                    else
                    {
                        RemoveFromPanelList(this);
                        AddToPanelListAndSelect(new ActionPanelBattlePreparationPhase(Map, BattleAssets));
                    }
                }
            }
        }

        public override void UpdatePassive(GameTime gameTime)
        {
            if (!ItemSelected)
            {
                base.UpdatePassive(gameTime);
            }
            else
            {
                if (ActivePlayerIndex == Map.GlobalSorcererStreetBattleContext.InvaderCreature.PlayerIndex)
                {
                    if (ItemAnimationTime < 0.5f)
                    {
                        ItemAnimationTime += gameTime.ElapsedGameTime.TotalSeconds;
                    }
                }
                else
                {
                    if (ItemAnimationTime < 0.5f)
                    {
                        ItemAnimationTime += gameTime.ElapsedGameTime.TotalSeconds;
                    }
                    else if (ItemAnimationTime < 1) //Reveal both cards
                    {
                        ItemAnimationTime += gameTime.ElapsedGameTime.TotalSeconds;
                    }
                }
            }
        }

        private BattleCreatureInfo GetItemUser()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            if (ActivePlayerIndex == Battle.InvaderCreature.PlayerIndex)
            {
                return Battle.InvaderCreature;
            }

            return Battle.DefenderCreature;
        }

        protected override bool CanSelectCard(Card HandCard, out bool InsufficientGold)
        {
            return Map.GlobalSorcererStreetBattleContext.Items.CanEquipBattleItem(GetItemUser(), HandCard, out InsufficientGold);
        }

        protected override void ChooseCardForAI()
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            Card Item = ChooseItemForAI(Battle, GetItemUser());
            PlayerAICardToUseIndex = ActivePlayer.ListCardInHand.Count;
            if (Item != null)
            {
                PlayerAICardToUseIndex = ActivePlayer.ListCardInHand.IndexOf(Item);
            }
        }

        private Card ChooseItemForAI(SorcererStreetBattleContext Battle, BattleCreatureInfo ItemUser)
        {
            List<Card> ListItem = GetItemChoices(ItemUser.Owner, ItemUser.Creature, Battle);
            if (ListItem.Count == 1)
            {
                return null;
            }

            AIBattleForecast Forecast = new AIBattleForecast(Battle, Map.GetAIBattleSimulation());
            bool ChoosingForInvader = ItemUser == Battle.InvaderCreature;
            if (ChoosingForInvader)
            {
                BattleCreatureInfo Defender = Battle.DefenderCreature;
                List<Card> ListDefenderItem = GetItemChoices(Defender.Owner, Defender.Creature, Battle);
                return Forecast.ChooseItem(ListItem, ListDefenderItem, true).Item;
            }

            BattleCreatureInfo Invader = Battle.InvaderCreature;
            List<Card> ListInvaderItem = GetItemChoices(Invader.Owner, Invader.Creature, Battle);
            if (Forecast.IsLandLostWithoutDefenseItemAI(ListInvaderItem) && IsDefenseItemSkippedAI(Battle, ItemUser))
            {
                return null;
            }

            return Forecast.ChooseItem(ListInvaderItem, ListItem, false).Item;
        }

        private bool IsDefenseItemSkippedAI(SorcererStreetBattleContext Battle, BattleCreatureInfo Defender)
        {
            TerrainSorcererStreet Territory = Battle.BattleTerritory;
            if (Map.GetTerrainChainLevel(Territory) >= CheapLandChainCount || Territory.CurrentToll >= CheapLandToll || Territory.LandLevel >= CheapLandLevel)
            {
                return false;
            }

            string TerrainType = Map.TerrainHolder.ListTerrainType[Territory.TerrainTypeIndex];
            CardAbilities DefenderAbilities = Defender.Creature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.None);
            if (ActionPanelPayTollPhase.IsSingleElement(TerrainType) && BattleTerrainBonuses.HasMatchingElement(DefenderAbilities, TerrainType))
            {
                return false;
            }

            byte DefendElement = Defender.Owner.Inventory.Character.Character.PlayerCharacterAIParameter.DefenceElement;
            return RandomHelper.Next(100) > ArrayOffElementDefensePercent[Math.Clamp(Convert.ToInt32(DefendElement), 1, 9) - 1];
        }

        public static List<Card> GetItemChoices(Player Owner, CreatureCard Creature, SorcererStreetBattleContext Battle)
        {
            List<Card> ListItem = new List<Card>
            {
                null
            };
            foreach (Card HandCard in Owner.ListCardInHand)
            {
                if (HandCard != Creature && Owner.CanEquipBattleItem(Creature, HandCard, Battle))
                {
                    ListItem.Add(HandCard);
                }
            }

            return ListItem;
        }

        public override void OnCardSelected(Card CardSelected)
        {
            Map.GlobalSorcererStreetBattleContext.Items.ConfirmBattleItem(GetItemUser(), CardSelected);
            ItemSelected = true;
            if (Map.OnlineClient != null)
            {
                Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
            }
        }

        public override void OnEndCardSelected()
        {
            Map.GlobalSorcererStreetBattleContext.Items.ConfirmBattleItem(GetItemUser(), null);
            ItemSelected = true;
            if (Map.OnlineClient != null)
            {
                Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
            }
        }

        public override void DoRead(ByteReader BR)
        {
            base.DoRead(BR);
            ActionPanelBattle.ReadPlayerInfo(BR, Map);
        }

        public override void ExecuteUpdate(byte[] ArrayUpdateData)
        {
            base.ExecuteUpdate(ArrayUpdateData);
            ItemSelected = ArrayUpdateData[2] == 1;
        }

        public override void DoWrite(ByteWriter BW)
        {
            base.DoWrite(BW);
            ActionPanelBattle.WritePlayerInfo(BW, Map);
        }

        public override byte[] DoWriteUpdate()
        {
            return new byte[]
            {
                Convert.ToByte(AnimationPhase),
                Convert.ToByte(ActionMenuCursor),
                Convert.ToByte(ItemSelected)
            };
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelBattleItemSelectionPhase(Map);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            SorcererStreetBattleContext Battle = Map.GlobalSorcererStreetBattleContext;
            g.GraphicsDevice.Clear(ClearOptions.DepthBuffer, Color.Black, 1, 0);
            ActionPanelBattle.DrawBattleBackground(g, Battle);
            Battle.InvaderCreature.Animation.Draw(g);
            Battle.DefenderCreature.Animation.Draw(g);
            if (!ItemSelected)
            {
                float Ratio = Constants.Height / 720f;
                base.Draw(g);
                if (ActivePlayerIndex != Battle.InvaderCreature.PlayerIndex)
                {
                    Card.DrawCardMiniature(g, null, MenuHelper.sprCardBack, Color.White, Constants.Width / 8, Constants.Height / 16, ItemCardScale, ItemCardScale, true);
                }

                MenuHelper.DrawBorderlessBox(g, new Vector2(Constants.Width / 2 - Convert.ToInt32(Math.Truncate((200 * Ratio))), Constants.Height / 12), Convert.ToInt32(Math.Truncate((400 * Ratio))), Convert.ToInt32(Math.Truncate((40 * Ratio))));
                g.DrawStringMiddleAligned(Map.fntMenuText, Map.ListPlayer[ActivePlayerIndex].Name + "'s item selection", new Vector2(Constants.Width - Constants.Width / 2, Constants.Height / 12 + Convert.ToInt32(Math.Truncate((5 * Ratio)))), SorcererStreetMap.TextColor);
                int Y = Convert.ToInt32(Math.Truncate((165 * Ratio)));
                int BoxX = Constants.Width / 16;
                int BoxWidth = Constants.Width - Constants.Width / 8;
                g.Draw(BattleAssets.sprBattle, new Vector2(Constants.Width / 2, Y + 16 * Ratio), null, Color.White, 0f, new Vector2(Convert.ToInt32(Math.Truncate((BattleAssets.sprBattle.Width / 2f))), BattleAssets.sprBattle.Height), Ratio, SpriteEffects.None, 0f);
                Y += Convert.ToInt32(Math.Truncate(23 * Ratio));
                MenuHelper.DrawBox(g, new Vector2(BoxX, Y), BoxWidth, Convert.ToInt32(Math.Truncate((185 * Ratio))), 1);
                Y = Convert.ToInt32(Math.Truncate((190 * Ratio)));
                int IconX = BoxX + Convert.ToInt32(Math.Truncate((30 * Ratio)));
                Y = Convert.ToInt32(Math.Truncate((190 * Ratio)));
                foreach (Texture2D ActiveIcon in Battle.InvaderCreature.Creature.GetIcons(CardSymbols.Symbols))
                {
                    g.Draw(ActiveIcon, new Vector2(IconX, Y), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
                    IconX += Convert.ToInt32(Math.Truncate((ActiveIcon.Width + 10) * Ratio));
                }

                IconX = BoxX + BoxWidth - Convert.ToInt32(Math.Truncate((30 * Ratio)));
                foreach (Texture2D ActiveIcon in Battle.DefenderCreature.Creature.GetIcons(CardSymbols.Symbols))
                {
                    IconX -= Convert.ToInt32(Math.Truncate(ActiveIcon.Width * Ratio));
                    g.Draw(ActiveIcon, new Vector2(IconX, Y), null, Color.White, 0f, Vector2.Zero, Ratio, SpriteEffects.None, 0f);
                    IconX -= Convert.ToInt32(Math.Truncate(10 * Ratio));
                }

                g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Battle.InvaderCreature.Owner.Name, new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
                g.DrawStringMiddleAligned(BattleAssets.fntMenuText, Battle.DefenderCreature.Owner.Name, new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
                g.DrawStringMiddleAligned(Map.fntMenuText, "Invasion / Defense", new Vector2(Constants.Width - Constants.Width / 2, Y), SorcererStreetMap.TextColor);
                Y = Convert.ToInt32(Math.Truncate((225 * Ratio)));
                g.DrawLine(GameScreen.sprPixel, new Vector2(Constants.Width / 12, Y), new Vector2(Constants.Width - Constants.Width / 12, Y), Color.White);
                //Invader
                Y = Convert.ToInt32(Math.Truncate((230 * Ratio)));
                g.DrawStringMiddleAligned(Map.fntMenuText, Battle.InvaderCreature.Creature.Name, new Vector2(Constants.Width / 4, Y), SorcererStreetMap.TextColor);
                int X = Constants.Width / 4;
                Y += Convert.ToInt32(Math.Truncate((30 * Ratio)));
                g.Draw(Map.Symbols.sprMenuST, new Rectangle(X - Convert.ToInt32(Math.Truncate((85 * Ratio))), Y + Convert.ToInt32(Math.Truncate((3 * Ratio))), 17, 32), Color.White);
                g.DrawStringRightAligned(Map.fntMenuText, Battle.InvaderCreature.Creature.CurrentST.ToString(), new Vector2(X - Convert.ToInt32(Math.Truncate((25 * Ratio))), Y), SorcererStreetMap.TextColor);
                g.Draw(Map.Symbols.sprMenuHP, new Rectangle(X + Convert.ToInt32(Math.Truncate((25 * Ratio))), Y + Convert.ToInt32(Math.Truncate((3 * Ratio))), 17, 32), Color.White);
                g.DrawStringRightAligned(Map.fntMenuText, Battle.InvaderCreature.Creature.CurrentHP.ToString(), new Vector2(X + Convert.ToInt32(Math.Truncate((85 * Ratio))), Y), SorcererStreetMap.TextColor);
                g.DrawStringMiddleAligned(Map.fntMenuText, "Ability Values", new Vector2(Constants.Width / 2, Y), SorcererStreetMap.TextColor);
                Y += Convert.ToInt32(Math.Truncate((30 * Ratio)));
                g.DrawStringRightAligned(Map.fntMenuText, "+" + Battle.InvaderCreature.BonusST, new Vector2(X - Convert.ToInt32(Math.Truncate((25 * Ratio))), Y), SorcererStreetMap.TextColor);
                g.DrawStringRightAligned(Map.fntMenuText, "+" + Battle.InvaderCreature.LandHP, new Vector2(X + Convert.ToInt32(Math.Truncate((85 * Ratio))), Y), SorcererStreetMap.TextColor);
                g.DrawStringMiddleAligned(Map.fntMenuText, "Support / Land", new Vector2(Constants.Width / 2, Y), SorcererStreetMap.TextColor);
                Y += Convert.ToInt32(Math.Truncate((40 * Ratio)));
                g.Draw(Map.Symbols.sprMenuST, new Rectangle(X - Convert.ToInt32(Math.Truncate((85 * Ratio))), Y + Convert.ToInt32(Math.Truncate((3 * Ratio))), 17, 32), Color.White);
                g.DrawStringRightAligned(Map.fntMenuText, Battle.InvaderCreature.FinalST.ToString(), new Vector2(X - Convert.ToInt32(Math.Truncate((25 * Ratio))), Y), SorcererStreetMap.TextColor);
                g.Draw(Map.Symbols.sprMenuHP, new Rectangle(X + Convert.ToInt32(Math.Truncate((25 * Ratio))), Y + Convert.ToInt32(Math.Truncate((3 * Ratio))), 17, 32), Color.White);
                g.DrawStringRightAligned(Map.fntMenuText, Battle.InvaderCreature.FinalHP.ToString(), new Vector2(X + Convert.ToInt32(Math.Truncate((85 * Ratio))), Y), SorcererStreetMap.TextColor);
                g.DrawStringMiddleAligned(Map.fntMenuText, "Total", new Vector2(Constants.Width / 2, Y), SorcererStreetMap.TextColor);
                Y = Convert.ToInt32(Math.Truncate((325 * Ratio)));
                g.DrawLine(GameScreen.sprPixel, new Vector2(Constants.Width / 12, Y), new Vector2(Constants.Width - Constants.Width / 12, Y), Color.White);
                //Defender
                X = Constants.Width - Constants.Width / 4;
                Y = Convert.ToInt32(Math.Truncate((230 * Ratio)));
                g.DrawStringMiddleAligned(Map.fntMenuText, Battle.DefenderCreature.Creature.Name, new Vector2(Constants.Width - Constants.Width / 4, Y), SorcererStreetMap.TextColor);
                Y += Convert.ToInt32(Math.Truncate((30 * Ratio)));
                g.Draw(Map.Symbols.sprMenuST, new Rectangle(X - Convert.ToInt32(Math.Truncate((85 * Ratio))), Y, 17, 32), Color.White);
                g.DrawStringRightAligned(Map.fntMenuText, Battle.DefenderCreature.Creature.CurrentST.ToString(), new Vector2(X - Convert.ToInt32(Math.Truncate((25 * Ratio))), Y), SorcererStreetMap.TextColor);
                g.Draw(Map.Symbols.sprMenuHP, new Rectangle(X + Convert.ToInt32(Math.Truncate((25 * Ratio))), Y, 17, 32), Color.White);
                g.DrawStringRightAligned(Map.fntMenuText, Battle.DefenderCreature.Creature.CurrentHP.ToString(), new Vector2(X + Convert.ToInt32(Math.Truncate((85 * Ratio))), Y), SorcererStreetMap.TextColor);
                Y += Convert.ToInt32(Math.Truncate((30 * Ratio)));
                g.DrawStringRightAligned(Map.fntMenuText, "+" + Battle.DefenderCreature.BonusST, new Vector2(X - Convert.ToInt32(Math.Truncate((25 * Ratio))), Y), SorcererStreetMap.TextColor);
                g.DrawStringRightAligned(Map.fntMenuText, "+" + Battle.DefenderCreature.LandHP, new Vector2(X + Convert.ToInt32(Math.Truncate((85 * Ratio))), Y), SorcererStreetMap.TextColor);
                Y += Convert.ToInt32(Math.Truncate((40 * Ratio)));
                g.Draw(Map.Symbols.sprMenuST, new Rectangle(X - Convert.ToInt32(Math.Truncate((85 * Ratio))), Y + Convert.ToInt32(Math.Truncate((3 * Ratio))), 17, 32), Color.White);
                g.DrawStringRightAligned(Map.fntMenuText, Battle.DefenderCreature.FinalST.ToString(), new Vector2(X - Convert.ToInt32(Math.Truncate((25 * Ratio))), Y), SorcererStreetMap.TextColor);
                g.Draw(Map.Symbols.sprMenuHP, new Rectangle(X + Convert.ToInt32(Math.Truncate((25 * Ratio))), Y + Convert.ToInt32(Math.Truncate((3 * Ratio))), 17, 32), Color.White);
                g.DrawStringRightAligned(Map.fntMenuText, Battle.DefenderCreature.FinalHP.ToString(), new Vector2(X + Convert.ToInt32(Math.Truncate((85 * Ratio))), Y), SorcererStreetMap.TextColor);
            }
            else
            {
                DrawOutro(g);
                if (ActivePlayerIndex == Battle.InvaderCreature.PlayerIndex)
                {
                    IntroduceInvaderItem(g);
                }
                else
                {
                    if (ItemAnimationTime < 0.5f)
                    {
                        Card.DrawCardMiniature(g, null, MenuHelper.sprCardBack, Color.White, Constants.Width / 8, Constants.Height / 16, ItemCardScale, ItemCardScale, true);
                        IntroduceDefenderItem(g);
                    }
                    else
                    {
                        if (Battle.InvaderCreature.Item == null)
                        {
                            DiscardInvaderItem(g);
                        }
                        else
                        {
                            RevealInvaderItem(g);
                        }

                        if (Battle.DefenderCreature.Item == null)
                        {
                            DiscardDefenderItem(g);
                        }
                        else
                        {
                            RevealDefenderItem(g);
                        }
                    }
                }
            }
        }

        private void IntroduceInvaderItem(CustomSpriteBatch g)
        {
            float AnimationProgress = Convert.ToSingle(ItemAnimationTime) * 2;
            float FinalX = Constants.Width / 8;
            float StartX = -50;
            float FinalY = Constants.Height / 16 + (MenuHelper.sprCardBack.Height / 2) * ItemCardScale;
            float StartY = Constants.Height / 2;
            float TransitionX = Constants.Width / 4;
            float TransitionY = Constants.Height / 4;
            const int CurveDegree = 2;
            double CardX = Math.Pow(1 - AnimationProgress, CurveDegree) * StartX;
            double CardY = Math.Pow(1 - AnimationProgress, CurveDegree) * StartY;
            CardX += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionX;
            CardY += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionY;
            CardX += Math.Pow(AnimationProgress, CurveDegree) * FinalX;
            CardY += Math.Pow(AnimationProgress, CurveDegree) * FinalY;
            float StartScale = ItemCardScale * 1.5f;
            float FinalScale = ItemCardScale;
            float ScaleDifference = FinalScale - StartScale;
            float ScaleX = StartScale + ScaleDifference * AnimationProgress;
            float ScaleY = StartScale + ScaleDifference * AnimationProgress;
            if (AnimationProgress < 0.5f)
            {
                ScaleX -= (0.5f - AnimationProgress) / 4;
            }

            Card.DrawCardMiniatureCentered(g, null, MenuHelper.sprCardBack, Color.White, Convert.ToSingle(CardX), Convert.ToSingle(CardY), ScaleX, ScaleY, true);
        }

        private void IntroduceDefenderItem(CustomSpriteBatch g)
        {
            float AnimationProgress = Convert.ToSingle(ItemAnimationTime) * 2;
            float FinalX = Constants.Width - Constants.Width / 8;
            float StartX = Constants.Width + 50;
            float FinalY = Constants.Height / 16 + (MenuHelper.sprCardBack.Height / 2) * ItemCardScale;
            float StartY = Constants.Height / 2;
            float TransitionX = Constants.Width - Constants.Width / 4;
            float TransitionY = Constants.Height / 4;
            const int CurveDegree = 2;
            double CardX = Math.Pow(1 - AnimationProgress, CurveDegree) * StartX;
            double CardY = Math.Pow(1 - AnimationProgress, CurveDegree) * StartY;
            CardX += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionX;
            CardY += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionY;
            CardX += Math.Pow(AnimationProgress, CurveDegree) * FinalX;
            CardY += Math.Pow(AnimationProgress, CurveDegree) * FinalY;
            float StartScale = ItemCardScale * 1.5f;
            float FinalScale = ItemCardScale;
            float ScaleDifference = FinalScale - StartScale;
            float ScaleX = StartScale + ScaleDifference * AnimationProgress;
            float ScaleY = StartScale + ScaleDifference * AnimationProgress;
            if (AnimationProgress < 0.5f)
            {
                ScaleX -= (0.5f - AnimationProgress) / 4;
            }

            Card.DrawCardMiniatureCentered(g, null, MenuHelper.sprCardBack, Color.White, Convert.ToSingle(CardX), Convert.ToSingle(CardY), ScaleX, ScaleY, true);
        }

        private void RevealInvaderItem(CustomSpriteBatch g)
        {
            float AnimationProgress = Convert.ToSingle((ItemAnimationTime - 0.5f)) * 2;
            float FinalX = Constants.Width / 8;
            float StartX = Constants.Width / 8;
            float FinalY = Constants.Height / 16 + (MenuHelper.sprCardBack.Height / 2) * ItemCardScale;
            float StartY = Constants.Height / 16 + (MenuHelper.sprCardBack.Height / 2) * ItemCardScale;
            float TransitionX = Constants.Width / 3;
            float TransitionY = -Constants.Height / 24;
            float StartScaleY = ItemCardScale;
            float TransitionScaleY = ItemCardScale * 1.5f;
            float FinalScaleY = ItemCardScale;
            const int CurveDegree = 2;
            double CardX = Math.Pow(1 - AnimationProgress, CurveDegree) * StartX;
            double CardY = Math.Pow(1 - AnimationProgress, CurveDegree) * StartY;
            double CardScaleY = Math.Pow(1 - AnimationProgress, CurveDegree) * StartScaleY;
            CardX += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionX;
            CardY += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionY;
            CardScaleY += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionScaleY;
            CardX += Math.Pow(AnimationProgress, CurveDegree) * FinalX;
            CardY += Math.Pow(AnimationProgress, CurveDegree) * FinalY;
            CardScaleY += Math.Pow(AnimationProgress, CurveDegree) * FinalScaleY;
            float StartScale = ItemCardScale;
            float FinalScale = -ItemCardScale;
            float ScaleDifference = FinalScale - StartScale;
            float ScaleX = StartScale + ScaleDifference * AnimationProgress;
            float ScaleY = Convert.ToSingle(CardScaleY);
            if (ScaleX > 0)
            {
                Card.DrawCardMiniatureCentered(g, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Item.sprCard, MenuHelper.sprCardBack, Color.White, Convert.ToSingle(CardX), Convert.ToSingle(CardY), ScaleX, ScaleY, true);
            }
            else
            {
                Card.DrawCardMiniatureCentered(g, Map.GlobalSorcererStreetBattleContext.InvaderCreature.Item.sprCard, MenuHelper.sprCardBack, Color.White, Convert.ToSingle(CardX), Convert.ToSingle(CardY), ScaleX, ScaleY, false);
            }
        }

        private void DiscardInvaderItem(CustomSpriteBatch g)
        {
            float AnimationProgress = Convert.ToSingle((ItemAnimationTime - 0.5f)) * 2;
            float StartX = Constants.Width / 8;
            float FinalX = -10;
            float StartY = Constants.Height / 16 + (MenuHelper.sprCardBack.Height / 2) * ItemCardScale;
            float FinalY = Constants.Height / 2;
            float TransitionX = Constants.Width / 4;
            float TransitionY = Constants.Height / 4;
            const int CurveDegree = 2;
            double CardX = Math.Pow(1 - AnimationProgress, CurveDegree) * StartX;
            double CardY = Math.Pow(1 - AnimationProgress, CurveDegree) * StartY;
            CardX += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionX;
            CardY += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionY;
            CardX += Math.Pow(AnimationProgress, CurveDegree) * FinalX;
            CardY += Math.Pow(AnimationProgress, CurveDegree) * FinalY;
            float StartScale = ItemCardScale;
            float FinalScale = ItemCardScale * 2f;
            float ScaleDifference = FinalScale - StartScale;
            float ScaleX = StartScale + ScaleDifference * AnimationProgress;
            float ScaleY = StartScale + ScaleDifference * AnimationProgress;
            if (AnimationProgress > 0.5f)
            {
                ScaleX -= ((AnimationProgress - 0.5f)) * 0.5f;
            }

            Card.DrawCardMiniatureCentered(g, null, MenuHelper.sprCardBack, Color.White, Convert.ToSingle(CardX), Convert.ToSingle(CardY), ScaleX, ScaleY, true);
        }

        private void RevealDefenderItem(CustomSpriteBatch g)
        {
            float AnimationProgress = Convert.ToSingle((ItemAnimationTime - 0.5f)) * 2;
            float FinalX = Constants.Width - Constants.Width / 8;
            float StartX = Constants.Width - Constants.Width / 8;
            float FinalY = Constants.Height / 16 + (MenuHelper.sprCardBack.Height / 2) * ItemCardScale;
            float StartY = Constants.Height / 16 + (MenuHelper.sprCardBack.Height / 2) * ItemCardScale;
            float TransitionX = Constants.Width - Constants.Width / 3;
            float TransitionY = -Constants.Height / 24;
            float StartScaleY = ItemCardScale;
            float TransitionScaleY = ItemCardScale * 1.5f;
            float FinalScaleY = ItemCardScale;
            const int CurveDegree = 2;
            double CardX = Math.Pow(1 - AnimationProgress, CurveDegree) * StartX;
            double CardY = Math.Pow(1 - AnimationProgress, CurveDegree) * StartY;
            double CardScaleY = Math.Pow(1 - AnimationProgress, CurveDegree) * StartScaleY;
            CardX += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionX;
            CardY += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionY;
            CardScaleY += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionScaleY;
            CardX += Math.Pow(AnimationProgress, CurveDegree) * FinalX;
            CardY += Math.Pow(AnimationProgress, CurveDegree) * FinalY;
            CardScaleY += Math.Pow(AnimationProgress, CurveDegree) * FinalScaleY;
            float StartScale = ItemCardScale;
            float FinalScale = -ItemCardScale;
            float ScaleDifference = FinalScale - StartScale;
            float ScaleX = StartScale + ScaleDifference * AnimationProgress;
            float ScaleY = Convert.ToSingle(CardScaleY);
            if (ScaleX > 0)
            {
                Card.DrawCardMiniatureCentered(g, Map.GlobalSorcererStreetBattleContext.DefenderCreature.Item.sprCard, MenuHelper.sprCardBack, Color.White, Convert.ToSingle(CardX), Convert.ToSingle(CardY), ScaleX, ScaleY, true);
            }
            else
            {
                Card.DrawCardMiniatureCentered(g, Map.GlobalSorcererStreetBattleContext.DefenderCreature.Item.sprCard, MenuHelper.sprCardBack, Color.White, Convert.ToSingle(CardX), Convert.ToSingle(CardY), ScaleX, ScaleY, false);
            }
        }

        private void DiscardDefenderItem(CustomSpriteBatch g)
        {
            float AnimationProgress = Convert.ToSingle((ItemAnimationTime - 0.5f)) * 2;
            float StartX = Constants.Width - Constants.Width / 8;
            float FinalX = Constants.Width + 290;
            float StartY = Constants.Height / 16 + (MenuHelper.sprCardBack.Height / 2) * ItemCardScale;
            float FinalY = Constants.Height / 2;
            float TransitionX = Constants.Width - Constants.Width / 4;
            float TransitionY = Constants.Height / 4;
            const int CurveDegree = 2;
            double CardX = Math.Pow(1 - AnimationProgress, CurveDegree) * StartX;
            double CardY = Math.Pow(1 - AnimationProgress, CurveDegree) * StartY;
            CardX += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionX;
            CardY += CurveDegree * (1 - AnimationProgress) * AnimationProgress * TransitionY;
            CardX += Math.Pow(AnimationProgress, CurveDegree) * FinalX;
            CardY += Math.Pow(AnimationProgress, CurveDegree) * FinalY;
            float StartScale = ItemCardScale;
            float FinalScale = ItemCardScale * 2f;
            float ScaleDifference = FinalScale - StartScale;
            float ScaleX = StartScale + ScaleDifference * AnimationProgress;
            float ScaleY = StartScale + ScaleDifference * AnimationProgress;
            if (AnimationProgress > 0.5f)
            {
                ScaleX -= ((AnimationProgress - 0.5f)) * 0.5f;
            }

            Card.DrawCardMiniatureCentered(g, null, MenuHelper.sprCardBack, Color.White, Convert.ToSingle(CardX), Convert.ToSingle(CardY), ScaleX, ScaleY, true);
        }
    }
}
