using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Draws the ability being activated in battle: the pulsing creature card that activates it, then the text of each effect it applied. An item is announced by its own animation instead of a card.</summary>
    public sealed class BattleAbilityActivationDisplay
    {
        private const float CreatureCardScale = 1f;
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
                Message = "Ability Values Changed";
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
            Texture2D CreatureSprite = Battle.InvaderCreature.Creature.sprCard;
            float CreatureX = Constants.Width / 9 + CreatureSprite.Width / 2;
            if (!Sequence.IsInvaderTurn)
            {
                CreatureSprite = Battle.DefenderCreature.Creature.sprCard;
                CreatureX = Constants.Width - Constants.Width / 9 - CreatureSprite.Width / 2;
            }

            float CreatureY = Constants.Height / 12 * CreatureCardScale;
            float CreatureScale = CreatureCardScale + Pulse;
            Card.DrawCardMiniature(g, CreatureSprite, MenuHelper.sprCardBack, Color.White, CreatureX, CreatureY, -CreatureScale, CreatureScale, false);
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
