using System;
using Microsoft.Xna.Framework;
using ProjectEternity.Core;
using ProjectEternity.Core.Graphics;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelSpellCreatureHPChangePhase : ActionPanelSpellAnimation
    {
        private const double AIAcknowledgeSeconds = 50d / 60;

        private readonly int CreatureResultIndex;
        private readonly SpellCreatureResult ShownResult;
        private readonly SystemMessage ResultMessage;
        private double PhaseSeconds;
        public int DisplayedHP => ActiveSpellAnimation.ResultHP;

        public ActionPanelSpellCreatureHPChangePhase(SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation, int CreatureResultIndex)
            : base("Spell Creature Result", Map, ActiveSpellAnimation)
        {
            this.CreatureResultIndex = CreatureResultIndex;
            ShownResult = ActiveSpellAnimation.ListCreatureResult[CreatureResultIndex];
            ResultMessage = new SystemMessage();
            ResultMessage.AddLine(ShownResult.Owner.Name + "'s");
            ResultMessage.AddLine(ShownResult.Creature.Name);
            ResultMessage.AddLine("HP " + ShownResult.PreviousHP + " -> " + ShownResult.Creature.CurrentHP);
        }

        public override void OnSelect()
        {
            ActiveSpellAnimation.ResultHP = ShownResult.Creature.CurrentHP;
            if (ActiveSpellAnimation.SpellCamera != null)
            {
                Vector3 Position = Map.GetTerritoryCenter(ShownResult.Territory);
                ActiveSpellAnimation.SpellCamera.LookAt(new Vector3(Position.X, Position.Z, Position.Y), 0);
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            PhaseSeconds += gameTime.ElapsedGameTime.TotalSeconds;

            if (ActiveSpellAnimation.SpellUser.IsPlayerControlled)
            {
                if (ActiveInputManager.InputConfirmPressed() || ActiveInputManager.InputCancelPressed())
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
            ResultMessage.Draw(g, Map.fntMenuText);
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellCreatureHPChangePhase(Map, ActiveSpellAnimation, CreatureResultIndex);
        }
    }
}
