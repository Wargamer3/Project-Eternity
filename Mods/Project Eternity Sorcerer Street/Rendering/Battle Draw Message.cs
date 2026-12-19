using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleDrawMessage : IDisposable
    {
        public const int Duration = 75;
        private const int SuppressionHoldFrames = 60;
        public int RemainingFrames;
        public string Message;
        public bool OnRight;
        public bool OnBothSides;
        private readonly BattleMessageBanner Banner;
        public bool Visible
        {
            get
            {
                return RemainingFrames > 0;
            }
        }
        public bool HoldsBattleEntry
        {
            get
            {
                return OnBothSides && RemainingFrames > Duration - SuppressionHoldFrames;
            }
        }

        public BattleDrawMessage()
        {
            Banner = new BattleMessageBanner();
        }

        public void Show(string Message, bool OnRight)
        {
            this.Message = Message;
            this.OnRight = OnRight;
            OnBothSides = false;
            RemainingFrames = Duration;
        }

        public void ShowSuppression(BattleSuppressionState Suppression, bool EndBattleEffectsAllowed)
        {
            if (!Suppression.BattleEffectsAllowed)
            {
                Show("In-Battle Abilities Nullified", false);
            }
            else if (!EndBattleEffectsAllowed)
            {
                Show("Battle End Abilities Nullified", false);
            }
            else
            {
                return;
            }

            OnBothSides = true;
        }
        public void Update()
        {
            if (RemainingFrames > 0)
            {
                RemainingFrames--;
            }
        }
        public static Vector2 NativeAnchor(bool Right)
        {
            if (Right)
            {
                return new Vector2(931, 410);
            }
            return new Vector2(347, 410);
        }
        public void Draw(CustomSpriteBatch g, SpriteFont Font, ContentManager Content)
        {
            if (!Visible || Font == null)
            {
                return;
            }

            if (!Banner.IsLoaded)
            {
                Banner.Load(Content);
            }

            DrawSide(g, Font, OnRight);
            if (OnBothSides)
            {
                DrawSide(g, Font, true);
            }
        }

        private void DrawSide(CustomSpriteBatch g, SpriteFont Font, bool RightSide)
        {
            Vector2 Scale = new Vector2(Constants.Width / 1280f, Constants.Height / 720f);
            Banner.Draw(g, Font, Message, NativeAnchor(RightSide) * Scale, Scale, false, Color.White, 0);
        }
        public void Dispose()
        {
            RemainingFrames = 0;
        }
    }
}
