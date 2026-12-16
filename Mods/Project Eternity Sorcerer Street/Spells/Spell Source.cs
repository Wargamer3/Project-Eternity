using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    // Where a spell comes from: a card in hand or the territory ability of a creature. It owns what the spell costs and what becomes of its source.
    public abstract class SpellSource
    {
        public ActionPanelViewMap CreatureTargetSelection;

        public void RestoreTargetCamera()
        {
            if (CreatureTargetSelection != null)
            {
                CreatureTargetSelection.RestoreCamera();
                CreatureTargetSelection = null;
            }
        }

        public abstract Vector3 Origin { get; }

        public abstract SpellAnimationSettings AnimationSettings { get; }

        // Whether the player picks another spell once this one is done.
        public abstract bool AllowsAnotherCast { get; }

        public abstract int GetCastingCost(SorcererStreetMap Map);

        public abstract bool CanPayCosts(SorcererStreetMap Map, Card[] ArrayCardToDiscard);

        public abstract void PayCosts(SorcererStreetMap Map, int CastingCost, Card[] ArrayCardToDiscard);

        // Called once the spell's effects were applied.
        public abstract void FinishCast(SorcererStreetMap Map);

        // Called when the turn goes on after the spell, once its follow-up menus are queued.
        public abstract void EndTurnAction(SorcererStreetMap Map);

        // The player answered No on the confirmation menu.
        public abstract void CancelConfirmation(ActionPanel ConfirmationPanel);

        // Closes the spell's menus back to the one where it was chosen, after it could not be cast.
        public abstract void ReturnToSpellChoice(SorcererStreetMap Map);
    }
}
