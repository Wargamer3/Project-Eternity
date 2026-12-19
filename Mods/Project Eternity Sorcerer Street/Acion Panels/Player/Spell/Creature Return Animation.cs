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
        private readonly SystemMessage ReturnMessage;
        private CreatureCardAnimation Animation;
        private double MessageSeconds;

        public ActionPanelCreatureReturnAnimation(SorcererStreetMap Map, Player Owner, CreatureCard Card, string AnimationPath)
            : base("Creature Return", Map, false)
        {
            this.Owner = Owner;
            this.Card = Card;
            this.AnimationPath = AnimationPath;
            ReturnMessage = new SystemMessage();
            ReturnMessage.AddLine(Owner.Name + "'s");
            ReturnMessage.AddLine(Card.Name);
            ReturnMessage.AddLine("returned to the hand.");
        }

        public override void OnSelect()
        {
            if (Animation != null)
            {
                return;
            }

            BattleCreatureInfo ReturningCreature = new BattleCreatureInfo(Card, Owner, null);
            CreatureCardAnimation LoadedAnimation = new CreatureCardAnimation(AnimationPath, ReturningCreature, false, false, true, Map.Content);
            LoadedAnimation.SetPresentedCard(Card, null);
            LoadedAnimation.LoadOnBattleCard();
            Animation = LoadedAnimation;
            Animation.Position = new Vector2(Constants.Width / 2f, Constants.Height / 2f);
            Animation.Scale = new Vector2(Math.Min(Constants.Width / Convert.ToSingle(Animation.Animation.ScreenWidth), Constants.Height / Convert.ToSingle(Animation.Animation.ScreenHeight)));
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

            ReturnMessage.Draw(g, Map.fntMenuText);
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
