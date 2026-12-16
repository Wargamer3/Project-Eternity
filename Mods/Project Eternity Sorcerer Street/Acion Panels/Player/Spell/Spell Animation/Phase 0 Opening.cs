using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Loads the spell's animation and plays its announcement. The camera pans to the spell target and adjusts its viewing distance before casting.</summary>
    public sealed class ActionPanelSpellOpeningPhase : ActionPanelSpellAnimation
    {
        private const double CameraPanSeconds = 20.0 / 60;
        private const double CameraZoomSeconds = 20.0 / 60;

        private double PhaseSeconds;

        public ActionPanelSpellOpeningPhase(SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation)
            : base("Spell Opening", Map, ActiveSpellAnimation)
        {
        }

        public override void OnSelect()
        {
            ActiveSpellAnimation.Load();

            if (ActiveSpellAnimation.SpellCamera == null)
            {
                StartNextPhase(new ActionPanelSpellCastingPhase(Map, ActiveSpellAnimation));
            }
        }

        public override void DoUpdate(GameTime gameTime)
        {
            SpellCamera SpellCamera = ActiveSpellAnimation.SpellCamera;

            PhaseSeconds += gameTime.ElapsedGameTime.TotalSeconds;

            float PanProgress = MathHelper.Clamp((float)(PhaseSeconds / CameraPanSeconds), 0, 1);
            float ZoomProgress = MathHelper.Clamp((float)((PhaseSeconds - CameraPanSeconds) / CameraZoomSeconds), 0, 1);

            SpellCamera.LookAt(Vector3.Lerp(SpellCamera.StartTarget, SpellCamera.SpellTarget, PanProgress), ZoomProgress);

            if (PhaseSeconds >= CameraPanSeconds + CameraZoomSeconds)
            {
                StartNextPhase(new ActionPanelSpellCastingPhase(Map, ActiveSpellAnimation));
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellOpeningPhase(Map, ActiveSpellAnimation);
        }
    }
}
