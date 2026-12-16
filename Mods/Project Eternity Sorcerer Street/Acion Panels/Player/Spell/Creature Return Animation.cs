using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Item;
using ProjectEternity.Core.Online;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.ControlHelper;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreatureReturnAnimation : ActionPanelSorcererStreet, IDisposable
    {
        private readonly Player Owner;
        private readonly CreatureCard Card;
        private readonly string AnimationPath;
        private BattleCardAnimation Animation;
        private double MessageSeconds;

        public ActionPanelCreatureReturnAnimation(SorcererStreetMap Map, Player Owner, CreatureCard Card, string AnimationPath)
            : base("Creature Return", Map, false)
        {
            this.Owner = Owner;
            this.Card = Card;
            this.AnimationPath = AnimationPath;
        }

        public override void OnSelect()
        {
            if (Animation != null)
            {
                return;
            }

            BattleCreatureInfo ReturningCreature = new BattleCreatureInfo(Card, Owner, null);
            BattleCardAnimation LoadedAnimation = new BattleCardAnimation(AnimationPath, ReturningCreature, false, false, true, Map.Content);
            LoadedAnimation.SetDisplayedItem(Card, null);
            LoadedAnimation.LoadOnBattleCard();
            Animation = LoadedAnimation;
            // The returning creature has no battle card on screen, so the animation fills the screen.
            Animation.Position = new Vector2(Constants.Width / 2f, Constants.Height / 2f);
            Animation.Scale = new Vector2(Math.Min(Constants.Width / Convert.ToSingle(Animation.Screen.ScreenWidth), Constants.Height / Convert.ToSingle(Animation.Screen.ScreenHeight)));
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (Animation == null)
            {
                OnSelect();
                return;
            }

            if (!Animation.HasEnded)
            {
                Animation.Update(gameTime);
                return;
            }

            MessageSeconds += gameTime.ElapsedGameTime.TotalSeconds;
            Player ActivePlayer = Map.ListPlayer[Map.ActivePlayerIndex];
            if (ActivePlayer.IsPlayerControlled && InputHelper.InputConfirmPressed())
            {
                SorcererStreetAudio.PlayMenuConfirm(Map);
            }

            bool MessageAccepted = MessageSeconds >= 1.5;
            if (ActivePlayer.IsPlayerControlled)
            {
                MessageAccepted = InputHelper.InputConfirmPressed();
            }
            if (MessageAccepted)
            {
                RemoveFromPanelList(this);
            }
            else
            {
                return;
            }

            Dispose();
        }

        public override void BeginDraw(CustomSpriteBatch g)
        {
            if (Animation != null && !Animation.HasEnded)
            {
                g.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend);
                Animation.BeginDraw(g);
                g.End();
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            if (Animation == null)
            {
                return;
            }

            if (!Animation.HasEnded)
            {
                Animation.Draw(g);
                return;
            }

            float Scale = Constants.Height / 720f;
            Vector2 Center = new Vector2(Constants.Width * 639f / 1280, 549 * Scale);
            float Line = Map.fntMenuText.LineSpacing;
            string OwnerText = Owner.Name + "'s";
            const string ReturnText = "returned to the hand.";
            float Width = Math.Max(Map.fntMenuText.MeasureString(ReturnText).X, Math.Max(Map.fntMenuText.MeasureString(Card.Name).X, Map.fntMenuText.MeasureString(OwnerText).X)) + 40 * Scale;
            float Height = Line * 3 + 20 * Scale;
            MenuHelper.DrawBorderlessBox(g, Center - new Vector2(Width, Height) / 2, (int)Width, (int)Height);
            Vector2 Position = Center - new Vector2(0, Line * 1.5f);
            g.DrawStringMiddleAligned(Map.fntMenuText, OwnerText, Position, Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, Card.Name, Position + new Vector2(0, Line), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, ReturnText, Position + new Vector2(0, 2 * Line), Color.White);
        }

        public void Dispose()
        {
            if (Animation != null && Animation.ActiveAnimation != null)
            {
                Animation.ActiveAnimation.Unload();
            }
            Animation = null;
        }

        protected override void OnCancelPanel()
        {
            Dispose();
        }

        public override void DoRead(ByteReader BR)
        {
            throw new NotSupportedException("Creature return presentation is local-only.");
        }

        public override void DoWrite(ByteWriter BW)
        {
            throw new NotSupportedException("Creature return presentation is local-only.");
        }

        protected override ActionPanel Copy()
        {
            throw new NotSupportedException("Creature return presentation is local-only.");
        }
    }
}
