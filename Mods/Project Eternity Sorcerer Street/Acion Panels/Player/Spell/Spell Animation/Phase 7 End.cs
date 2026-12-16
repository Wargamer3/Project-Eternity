using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Waits for the spell's sounds to end, then lets the turn go on.</summary>
    public sealed class ActionPanelSpellAnimationEndPhase : ActionPanelSpellAnimation
    {
        public ActionPanelSpellAnimationEndPhase(SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation)
            : base("Spell Animation End", Map, ActiveSpellAnimation)
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            if (ActiveSpellAnimation.HasSoundPlaying())
            {
                return;
            }

            ActiveSpellAnimation.Unload();
            if (ActiveSpellAnimation.SpellCast == null)
            {
                RemoveFromPanelList(this);
                return;
            }
            ActiveSpellAnimation.SpellCast.ContinueTurnAfterSpell();
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellAnimationEndPhase(Map, ActiveSpellAnimation);
        }
    }
}
