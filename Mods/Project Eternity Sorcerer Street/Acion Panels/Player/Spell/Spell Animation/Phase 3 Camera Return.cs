using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Restores the viewing distance before applying the spell.</summary>
    public sealed class ActionPanelSpellCameraReturnPhase : ActionPanelSpellAnimation
    {
        private const double CameraReturnSeconds = 30.0 / 60;

        private double PhaseSeconds;

        public ActionPanelSpellCameraReturnPhase(SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation)
            : base("Spell Camera Return", Map, ActiveSpellAnimation)
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SpellCamera SpellCamera = ActiveSpellAnimation.SpellCamera;
            PhaseSeconds += gameTime.ElapsedGameTime.TotalSeconds;

            float ZoomProgress = 1 - MathHelper.Clamp((float)(PhaseSeconds / CameraReturnSeconds), 0, 1);
            SpellCamera.LookAt(SpellCamera.SpellTarget, ZoomProgress);

            if (PhaseSeconds >= CameraReturnSeconds)
            {
                StartNextPhase(new ActionPanelSpellEffectsPhase(Map, ActiveSpellAnimation));
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellCameraReturnPhase(Map, ActiveSpellAnimation);
        }
    }
}
