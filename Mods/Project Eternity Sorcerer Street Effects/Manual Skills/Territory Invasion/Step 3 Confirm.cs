using System.Collections.Generic;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelTerritoryInvasionConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetTerritoryInvasionTarget InvasionTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelTerritoryInvasionConfirm(SorcererStreetMap Map, SorcererStreetTerritoryInvasionTarget InvasionTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext)
            : base(Map, TargetSpellContext.SpellUser, "Cast on " + TargetSpellContext.SelectedCard.Name + "?", 2)
        {
            this.InvasionTarget = InvasionTarget;
            this.Spell = Spell;
            this.TargetSpellContext = TargetSpellContext;
            HoldsForConfirm = true;
        }

        protected override string GetChoiceLabel(int ChoiceIndex)
        {
            if (ChoiceIndex == 0)
            {
                return "Yes";
            }

            return "No";
        }

        protected override void Choose(int ChoiceIndex)
        {
            if (ChoiceIndex == 0)
            {
                InvasionTarget.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
            else
            {
                List<TerrainSorcererStreet> ListTargetTerritory = InvasionTarget.GetTargetTerritories(Spell, TargetSpellContext);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelTerritoryInvasionTerritoryChoice(Map, InvasionTarget, Spell, TargetSpellContext, ListTargetTerritory));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Is this correct?", ActionMenuCursor);
        }
    }
}
