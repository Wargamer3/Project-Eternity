using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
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

        public abstract bool AllowsAnotherCast { get; }

        public abstract int GetCastingCost(SorcererStreetMap Map);

        public abstract bool CanPayCosts(SorcererStreetMap Map, Card[] ArrayCardToDiscard);

        public abstract void PayCosts(SorcererStreetMap Map, int CastingCost, Card[] ArrayCardToDiscard);

        public abstract void FinishCast(SorcererStreetMap Map);

        public abstract void EndTurnAction(SorcererStreetMap Map);

        public abstract void CancelConfirmation(ActionPanel ConfirmationPanel);

        public abstract void ReturnToSpellChoice(SorcererStreetMap Map);
    }
}
