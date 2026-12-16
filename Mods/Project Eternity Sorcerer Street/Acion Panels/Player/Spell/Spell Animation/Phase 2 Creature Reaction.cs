using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Lets the target finish its hit reaction when it outlasts the spell's effect animation.</summary>
    public sealed class ActionPanelSpellHitReactionPhase : ActionPanelSpellAnimation
    {
        public ActionPanelSpellHitReactionPhase(SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation)
            : base("Spell Hit Reaction", Map, ActiveSpellAnimation)
        {
        }

        public override void DoUpdate(GameTime gameTime)
        {
            ActiveSpellAnimation.UpdateCreatureReaction(ActiveSpellAnimation.CreatureReactionSeconds + gameTime.ElapsedGameTime.TotalSeconds);
            if (!ActiveSpellAnimation.IsCreatureReactionPlaying)
            {
                StartNextPhase(GetPhaseAfterCasting());
            }
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellHitReactionPhase(Map, ActiveSpellAnimation);
        }
    }
}
