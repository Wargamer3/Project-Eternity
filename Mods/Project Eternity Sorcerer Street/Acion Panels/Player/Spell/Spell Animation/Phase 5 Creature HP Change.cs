using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Shows each target's HP change in order and waits for confirmation.</summary>
    public sealed class ActionPanelSpellCreatureHPChangePhase : ActionPanelSpellAnimation
    {
        private const double AIAcknowledgeSeconds = 1.5;

        private readonly int CreatureResultIndex;
        private readonly SpellCreatureResult ShownResult;
        private double PhaseSeconds;
        public int DisplayedHP => ActiveSpellAnimation.ResultHP;

        public ActionPanelSpellCreatureHPChangePhase(SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation, int CreatureResultIndex)
            : base("Spell Creature Result", Map, ActiveSpellAnimation)
        {
            this.CreatureResultIndex = CreatureResultIndex;
            ShownResult = ActiveSpellAnimation.ListCreatureResult[CreatureResultIndex];
        }

        public override void OnSelect()
        {
            ActiveSpellAnimation.ResultHP = ShownResult.Creature.CurrentHP;
            if (ActiveSpellAnimation.SpellCamera != null)
            {
                Vector3 Position = ShownResult.Territory.WorldPosition;
                ActiveSpellAnimation.SpellCamera.LookAt(new Vector3(Position.X, Position.Z, Position.Y), 0);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            PhaseSeconds += gameTime.ElapsedGameTime.TotalSeconds;

            if (ActiveSpellAnimation.SpellUser.IsPlayerControlled)
            {
                if (ActiveInputManager.InputConfirmPressed())
                {
                    SorcererStreetAudio.PlayMenuConfirm(Map);
                    AcknowledgeResult();
                }
            }
            else if (PhaseSeconds >= AIAcknowledgeSeconds)
            {
                AcknowledgeResult();
            }
        }

        public void AcknowledgeResult()
        {
            if (DisplayedHP <= 0)
            {
                StartNextPhase(new ActionPanelSpellCreatureDeathPhase(Map, ActiveSpellAnimation, ShownResult, CreatureResultIndex));
                return;
            }

            StartNextPhase(GetPhaseAfterCreature(CreatureResultIndex));
        }

        public override void Draw(CustomSpriteBatch g)
        {
            float Ratio = Constants.Height / 720f;
            int X = Constants.Width / 2;
            float LineHeight = Math.Max(Map.fntMenuText.LineSpacing + 4, 36 * Ratio);
            int Y = Constants.Height - (int)(2 * LineHeight + Math.Max(110, 110 * Ratio));
            string HPText = "HP " + ShownResult.PreviousHP + " -> " + DisplayedHP;
            g.DrawStringMiddleAligned(Map.fntMenuText, ShownResult.Owner.Name + "'s", new Vector2(X, Y), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, ShownResult.Creature.Name, new Vector2(X, Y + LineHeight), Color.White);
            g.DrawStringMiddleAligned(Map.fntMenuText, HPText, new Vector2(X, Y + 2 * LineHeight), Color.White);
            if (ActiveSpellAnimation.SpellUser.IsPlayerControlled)
            {
                MenuHelper.DrawFingerIcon(g, new Vector2(X + Map.fntMenuText.MeasureString(HPText).X / 2 + 18 * Ratio, Y + 2 * LineHeight));
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellCreatureHPChangePhase(Map, ActiveSpellAnimation, CreatureResultIndex);
        }
    }
}
