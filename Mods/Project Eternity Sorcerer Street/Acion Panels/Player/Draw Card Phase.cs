using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;
using ProjectEternity.GameScreens.BattleMapScreen.Online;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public class ActionPanelDrawCardPhase : ActionPanelSorcererStreet
    {
        private enum AnimationPhases { IntroAnimation, CardSummary, Outro }

        private const string PanelName = "DrawCard";

        private int ActivePlayerIndex;
        private Player ActivePlayer;
        private Card DrawnCard;
        private bool IsDrawnCardDiscarded;
        private int RemainingDraws;
        private AnimationPhases AnimationPhase;
        private float RotationTimer;
        private const float AnimationTime = 2 * MathHelper.TwoPi - MathHelper.PiOver2;


        public ActionPanelDrawCardPhase(SorcererStreetMap Map)
            : base(PanelName, Map, false)
        {
        }

        public ActionPanelDrawCardPhase(SorcererStreetMap Map, int ActivePlayerIndex, int RemainingDraws = 0)
            : base(PanelName, Map, false)
        {
            this.ActivePlayerIndex = ActivePlayerIndex;
            this.RemainingDraws = RemainingDraws;
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];
        }

        public override void OnSelect()
        {
            AnimationPhase = AnimationPhases.IntroAnimation;
            if (RemainingDraws == 0)
            {
                RemainingDraws = Map.GetGlobalCreatureAbilities().TurnDrawCount;
            }

            bool DeckNeedsRefill = ActivePlayer.ListRemainingCardInDeck.Count == 0;
            if (DeckNeedsRefill)
            {
                AddToPanelListAndSelect(new ActionPanelRefillDeckPhase(Map, ActivePlayerIndex));
            }

            DrawnCard = ActivePlayer.DrawCard(Map.SorcererStreetParams);
            IsDrawnCardDiscarded = ActivePlayer.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).DrawnCardDiscard;
            if (IsDrawnCardDiscarded)
            {
                ActivePlayer.ListCardInHand.Remove(DrawnCard);
            }

            SorcererStreetAudio.PlayDraw(Map, DeckNeedsRefill, DrawnCard != null);
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (AnimationPhase == AnimationPhases.IntroAnimation)
            {
                RotationTimer += 0.1f;

                if (InputHelper.InputConfirmPressed())
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                }

                if (RotationTimer > AnimationTime || InputHelper.InputConfirmPressed())
                {
                    AnimationPhase = AnimationPhases.CardSummary;

                    if (Map.OnlineClient != null)
                    {
                        Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                    }
                }
            }
            else if (AnimationPhase == AnimationPhases.CardSummary)
            {
                if (ActivePlayer.IsAIControlled())
                {
                    RotationTimer += 0.1f;
                }

                if (InputHelper.InputConfirmPressed())
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                }

                if (InputHelper.InputConfirmPressed() || RotationTimer >= AnimationTime + 1)
                {
                    RotationTimer = 0f;
                    AnimationPhase = AnimationPhases.Outro;

                    if (Map.OnlineClient != null)
                    {
                        Map.OnlineClient.Host.Send(new UpdateMenuScriptClient(this));
                    }
                }
            }
            else if (AnimationPhase == AnimationPhases.Outro)
            {
                RotationTimer += 0.1f;

                if (InputHelper.InputConfirmPressed())
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                }

                if (RotationTimer > AnimationTime || InputHelper.InputConfirmPressed())
                {
                    if (ActivePlayer.ListCardInHand.Count > 6)
                    {
                        RotationTimer = AnimationTime;
                        AddToPanelListAndSelect(new ActionPanelDiscardCardPhase(Map, ActivePlayerIndex, 6));
                    }
                    else
                    {
                        FinishPhase();
                    }
                }
            }
        }

        public override void UpdatePassive(GameTime gameTime)
        {
            if (AnimationPhase == AnimationPhases.IntroAnimation)
            {
                RotationTimer += 0.1f;

                if (RotationTimer > AnimationTime)
                {
                    AnimationPhase = AnimationPhases.CardSummary;
                }
            }
            else if (AnimationPhase == AnimationPhases.Outro && RotationTimer < AnimationTime)
            {
                RotationTimer += 0.1f;
            }
        }

        public void FinishPhase()
        {
            RemoveFromPanelList(this);
            if (RemainingDraws > 1)
            {
                AddToPanelListAndSelect(new ActionPanelDrawCardPhase(Map, ActivePlayerIndex, RemainingDraws - 1));
            }
            else
            {
                AddToPanelListAndSelect(new ActionPanelSpellCardSelectionPhase(Map, ActivePlayerIndex));
            }
        }

        protected override void OnCancelPanel()
        {
        }

        public override void DoRead(ByteReader BR)
        {
            AnimationPhase = AnimationPhases.IntroAnimation;

            ActivePlayerIndex = BR.ReadInt32();
            RemainingDraws = BR.ReadInt32();
            ActivePlayer = Map.ListPlayer[ActivePlayerIndex];

            string DrawnCardType = BR.ReadString();
            string DrawnCardPath = BR.ReadString();
            IsDrawnCardDiscarded = BR.ReadBoolean();

            ActivePlayer.ListCardInHand.Clear();

            byte CardInHand = BR.ReadByte();
            for (int C = 0; C < CardInHand; ++C)
            {
                string CardType = BR.ReadString();
                string CardPath = BR.ReadString();

                foreach (Card ActiveCard in ActivePlayer.ListCardInDeck)
                {
                    if (ActiveCard.CardType == DrawnCardType && ActiveCard.Path == DrawnCardPath)
                    {
                        DrawnCard = ActiveCard;
                    }
                    if (ActiveCard.CardType == CardType && ActiveCard.Path == CardPath)
                    {
                        ActivePlayer.ListCardInHand.Add(ActiveCard);
                        break;
                    }
                }
            }
        }

        public override void ExecuteUpdate(byte[] ArrayUpdateData)
        {
            AnimationPhase = (AnimationPhases)ArrayUpdateData[0];
            RotationTimer = 0f;
        }

        public override void DoWrite(ByteWriter BW)
        {
            BW.AppendInt32(ActivePlayerIndex);
            BW.AppendInt32(RemainingDraws);

            BW.AppendString(DrawnCard.CardType);
            BW.AppendString(DrawnCard.Path);
            BW.AppendBoolean(IsDrawnCardDiscarded);

            BW.AppendByte((byte)ActivePlayer.ListCardInHand.Count);
            foreach (Card HandCard in ActivePlayer.ListCardInHand)
            {
                BW.AppendString(HandCard.CardType);
                BW.AppendString(HandCard.Path);
            }
        }

        public override byte[] DoWriteUpdate()
        {
            return new byte[] { (byte)AnimationPhase };
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelDrawCardPhase(Map);
        }

        private void DrawIntro(CustomSpriteBatch g)
        {
            //Spin card from the left
            float MaxScale = 1f;
            float RealRotationTimer = RotationTimer % MathHelper.TwoPi;
            float FinalX = Constants.Width / 4;
            float StartX = -10;
            float DistanceX = FinalX - StartX;
            float X = StartX + (RotationTimer / AnimationTime) * DistanceX;
            float Y = Constants.Height / 10;
            float FinalScale = (float)Math.Sin(RealRotationTimer) * MaxScale;

            Texture2D sprDrawnCard = HandCardDisplay.GetImage(Map, DrawnCard, ActivePlayer, ActivePlayer);
            Card.DrawCardMiniature(g, sprDrawnCard, MenuHelper.sprCardBack, Color.White, X, Y, FinalScale, MaxScale, RealRotationTimer < MathHelper.Pi);
        }

        private void DrawOutro(CustomSpriteBatch g)
        {
            int CardIndex = ActivePlayer.ListCardInHand.IndexOf(DrawnCard);
            if (CardIndex < 0)
            {
                return;
            }

            float Progress = MathHelper.Clamp(RotationTimer / AnimationTime, 0f, 1f);
            float ComputedScale = MathHelper.Lerp(1f, ActionPanelCardSelectionPhase.HandCardScale, Progress);
            Vector2 Start = new Vector2(Constants.Width / 4f, Constants.Height / 10f + (int)(Constants.Height / 2.11764717f) / 2f);
            Vector2 Destination = ActionPanelCardSelectionPhase.GetHandCardCenter(CardIndex);
            Vector2 Position = Vector2.Lerp(Start, Destination, Progress);
            float RealRotationTimer = MathHelper.Min(RotationTimer, AnimationTime) % MathHelper.TwoPi;
            float FinalScale = (float)Math.Sin(RealRotationTimer) * ComputedScale;

            Texture2D sprDrawnCard = HandCardDisplay.GetImage(Map, DrawnCard, ActivePlayer, ActivePlayer);
            Card.DrawCardMiniatureCentered(g, sprDrawnCard, MenuHelper.sprCardBack, Color.White, Position.X, Position.Y, FinalScale, ComputedScale, RealRotationTimer < MathHelper.Pi);
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (AnimationPhase == AnimationPhases.IntroAnimation)
            {
                DrawIntro(g);
            }
            else if (AnimationPhase == AnimationPhases.Outro)
            {
                DrawOutro(g);
            }
            else
            {
                Card.DrawPresentedCard(g, HandCardDisplay.GetImage(Map, DrawnCard, ActivePlayer, ActivePlayer));
                HandCardDisplay.DrawInfo(g, Map, DrawnCard, ActivePlayer, ActivePlayer);

                string DrawText = "Drew 1 card";
                if (IsDrawnCardDiscarded)
                {
                    DrawText = "Drew 1 card\nIt was discarded";
                }

                SystemMessage DrawMessage = new SystemMessage(DrawText, Map.Symbols);
                DrawMessage.Draw(g, Map.fntMenuText);
            }
        }
    }
}
