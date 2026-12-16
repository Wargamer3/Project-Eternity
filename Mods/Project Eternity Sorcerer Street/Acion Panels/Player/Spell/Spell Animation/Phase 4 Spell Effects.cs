using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>Pays for the spell and applies its effects, once its animation was shown.</summary>
    public sealed class ActionPanelSpellEffectsPhase : ActionPanelSpellAnimation
    {
        public ActionPanelSpellEffectsPhase(SorcererStreetMap Map, SpellAnimationContent ActiveSpellAnimation)
            : base("Spell Effects", Map, ActiveSpellAnimation)
        {
        }

        public override void OnSelect()
        {
            ActiveSpellAnimation.ApplySpell();

            if (!ActiveSpellAnimation.SpellApplied)
            {
                ActiveSpellAnimation.Cancel();
                ActiveSpellAnimation.SpellCast.ShowCastFailure();
                return;
            }

            int CreatureResultIndex = ActiveSpellAnimation.GetNextCreatureHPChangeIndex(0);
            if (CreatureResultIndex < ActiveSpellAnimation.ListCreatureResult.Count)
            {
                StartNextPhase(new ActionPanelSpellCreatureHPChangePhase(Map, ActiveSpellAnimation, CreatureResultIndex));
                return;
            }

            StartNextPhase(new ActionPanelSpellAnimationEndPhase(Map, ActiveSpellAnimation));
        }

        public override void DoUpdate(GameTime gameTime)
        {
        }

        protected override ActionPanel Copy()
        {
            return new ActionPanelSpellEffectsPhase(Map, ActiveSpellAnimation);
        }
    }
}
