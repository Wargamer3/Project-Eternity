using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Plays the spell's effect animation and its sound, and starts the target's hit reaction on the hit frame.</summary>
    public sealed class ActionPanelSpellCastingPhase : ActionPanelSpellAnimation
    {
        public ActionPanelSpellCastingPhase(SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation)
            : base("Spell Casting", Map, ActiveSpellAnimation)
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            UpdateSpellVisual(gameTime);
            if (!ActiveSpellAnimation.ActiveSpellVisualPlayback.IsComplete)
            {
                return;
            }

            if (ActiveSpellAnimation.IsCreatureReactionPlaying)
            {
                StartNextPhase(new ActionPanelSpellHitReactionPhase(Map, ActiveSpellAnimation));
                return;
            }

            StartNextPhase(GetPhaseAfterCasting());
        }

        private void UpdateSpellVisual(GameTime gameTime)
        {
            SpellAnimationSettings ActiveSpellAnimationSettings = ActiveSpellAnimation.ActiveSpellAnimationSettings;
            SpellVisualPlayback ActiveSpellVisualPlayback = ActiveSpellAnimation.ActiveSpellVisualPlayback;
            ActiveSpellVisualPlayback.Update(gameTime.ElapsedGameTime.TotalSeconds, ActiveSpellAnimation.IsAnnouncementPlaying());

            if (!ActiveSpellVisualPlayback.VisualStarted)
            {
                return;
            }

            if (ActiveSpellVisualPlayback.PlaySound)
            {
                ActiveSpellAnimation.PlaySpellSound();
            }

            ActiveSpellAnimation.SetVisualSeconds(ActiveSpellVisualPlayback.Seconds);
            double HitTime = ActiveSpellAnimationSettings.HitFrame / ActiveSpellAnimationSettings.FramesPerSecond;

            if (ActiveSpellAnimationSettings.HitFrame >= 0 && ActiveSpellVisualPlayback.Seconds >= HitTime)
            {
                double SecondsSinceImpact = ActiveSpellVisualPlayback.Seconds - HitTime;
                ActiveSpellAnimation.StartPlayerReaction(SecondsSinceImpact);
                if (ActiveSpellAnimation.GroupControllerRumble != null)
                {
                    ActiveSpellAnimation.GroupControllerRumble.SetStep(BoardRumble.GetStep(SecondsSinceImpact));
                }

                if (ActiveSpellAnimation.TargetCreature != null)
                {
                    ActiveSpellAnimation.UpdateCreatureReaction(SecondsSinceImpact);
                }
            }

            if (ActiveSpellVisualPlayback.IsComplete && ActiveSpellAnimation.GroupControllerRumble != null)
            {
                ActiveSpellAnimation.GroupControllerRumble.Stop();
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellCastingPhase(Map, ActiveSpellAnimation);
        }
    }
}
