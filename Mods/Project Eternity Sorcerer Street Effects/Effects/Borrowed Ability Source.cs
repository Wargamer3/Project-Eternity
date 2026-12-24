using Microsoft.Xna.Framework;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The territory ability of any creature, used for free by a spell.
    /// </summary>
    public sealed class BorrowedAbilitySource : SpellSource
    {
        private readonly TerritoryAbilitySource Ability;

        public override Vector3 Origin
        {
            get
            {
                return Ability.Origin;
            }
        }

        public override SpellAnimationSettings AnimationSettings
        {
            get
            {
                return Ability.AnimationSettings;
            }
        }

        public override bool AllowsAnotherCast
        {
            get
            {
                return false;
            }
        }

        public BorrowedAbilitySource(TerritoryAbilitySource Ability)
        {
            this.Ability = Ability;
        }

        public override int GetCastingCost(SorcererStreetMap Map)
        {
            return 0;
        }

        public override bool CanPayCosts(SorcererStreetMap Map, Card[] ArrayCardToDiscard)
        {
            return Ability.Terrain.DefendingCreature == Ability.AbilityCreature;
        }

        public override void PayCosts(SorcererStreetMap Map, int CastingCost, Card[] ArrayCardToDiscard)
        {
        }

        public override void FinishCast(SorcererStreetMap Map)
        {
            Ability.FinishCast(Map);
        }

        public override void EndTurnAction(SorcererStreetMap Map)
        {
        }

        public override void CancelConfirmation(ActionPanel ConfirmationPanel)
        {
            ConfirmationPanel.CancelPanel();
        }

        public override void ReturnToSpellChoice(SorcererStreetMap Map)
        {
            BorrowedSpellSource.ReturnToSpellEnd(Map);
        }
    }
}
