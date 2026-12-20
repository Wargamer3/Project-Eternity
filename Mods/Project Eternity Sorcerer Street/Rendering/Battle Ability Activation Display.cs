using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.GameScreens.AnimationScreen;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class BattleAbilityActivationDisplay
    {
        private readonly SorcererStreetBattleContext Battle;
        private readonly BattleAbilitySequence Sequence;

        public BattleAbilityActivationDisplay(SorcererStreetBattleContext Battle, BattleAbilitySequence Sequence)
        {
            this.Battle = Battle;
            this.Sequence = Sequence;
        }

        public void Draw(CustomSpriteBatch g, SpriteFont Font)
        {
            if (!Sequence.HasPendingAbility)
            {
                return;
            }

            if (!Sequence.CurrentAbility.ActivatedByItem)
            {
                if (Sequence.CurrentAbilitySeconds < 0.9)
                {
                    DrawActivatingCreature(g, GetCardPulse());
                    return;
                }

                if (Sequence.CurrentAbilitySeconds < 1.5)
                {
                    return;
                }
            }

            string Message = Sequence.CurrentAbilityDescription;
            if (Message.Length == 0)
            {
                Message = GetActivatedEffectsLabel();
            }

            if (Sequence.CurrentAbilitySeconds > BattleAbilitySequence.AbilityIntroSeconds)
            {
                int EffectIndex = (int)Math.Ceiling(Sequence.CurrentAbilitySeconds - (BattleAbilitySequence.AbilityIntroSeconds + 1));
                if (EffectIndex >= Battle.ListActivatedEffect.Count)
                {
                    return;
                }
                Message = Battle.ListActivatedEffect[EffectIndex].ActivationInfo;
            }

            DrawAbilityText(g, Font, Message);
        }

        private string GetActivatedEffectsLabel()
        {
            List<string> ListLabel = new List<string>();
            foreach (SorcererStreetEffect ActivatedEffect in Battle.ListActivatedEffect)
            {
                ListLabel.Add(ActivatedEffect.ActivationInfo);
            }

            if (ListLabel.Count == 0)
            {
                return "Ability Values Changed";
            }

            return string.Join(" ", ListLabel);
        }

        private float GetCardPulse()
        {
            if (Sequence.CurrentAbilitySeconds < 0.3)
            {
                return (float)Math.Sin((Sequence.CurrentAbilitySeconds / 0.6) * MathHelper.Pi) * 0.07f;
            }
            if (Sequence.CurrentAbilitySeconds < 0.6)
            {
                return 0.07f;
            }
            return (float)Math.Sin(((Sequence.CurrentAbilitySeconds - 0.3) / 0.6) * MathHelper.Pi) * 0.07f;
        }

        private void DrawActivatingCreature(CustomSpriteBatch g, float Pulse)
        {
            BattleCreatureInfo ActivatingCreature = Battle.InvaderCreature;
            if (!Sequence.IsInvaderTurn)
            {
                ActivatingCreature = Battle.DefenderCreature;
            }

            SimpleAnimation CardAnimation = ActivatingCreature.Animation;
            Texture2D CardSprite = CardAnimation.StaticSprite;
            Vector2 CardScale = CardAnimation.Scale;
            Vector2 CardSize = new Vector2(CardSprite.Width * CardScale.X, CardSprite.Height * CardScale.Y);
            Vector2 CardCenter = CardAnimation.Position - CardAnimation.Origin * CardScale + CardSize / 2;
            Vector2 SpriteCenter = new Vector2(CardSprite.Width / 2f, CardSprite.Height / 2f);
            g.Draw(CardSprite, CardCenter, new Rectangle(0, 0, CardSprite.Width, CardSprite.Height), Color.White, 0, SpriteCenter, CardScale * (1 + Pulse), SpriteEffects.None, 0);
        }

        private void DrawAbilityText(CustomSpriteBatch g, SpriteFont Font, string Message)
        {
            int TextX = Constants.Width / 12;
            if (!Sequence.IsInvaderTurn)
            {
                TextX = Constants.Width - Constants.Width / 3 - Constants.Width / 12;
            }

            float TextY = Constants.Height / 1.8f;
            int BoxWidth = Constants.Width / 3;
            MenuHelper.DrawBorderlessBox(g, new Vector2(TextX, (int)TextY), BoxWidth, Constants.Height / 14);

            Vector2 TextCenter = new Vector2(TextX + Constants.Width / 6, TextY + Constants.Height / 28);
            Vector2 TextSize = Font.MeasureString(Message);
            int AvailableTextWidth = BoxWidth - 12;
            if (TextSize.X <= AvailableTextWidth)
            {
                g.DrawStringCentered(Font, Message, TextCenter, Color.White);
                return;
            }

            g.DrawString(Font, Message, TextCenter, Color.White, 0, TextSize / 2, AvailableTextWidth / TextSize.X, SpriteEffects.None, 0);
        }
    }
}
