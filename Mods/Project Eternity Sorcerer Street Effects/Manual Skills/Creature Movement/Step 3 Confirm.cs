using System.Collections.Generic;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelCreatureMovementConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetCreatureMovementTarget MovementTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;
        private readonly List<TerrainSorcererStreet> ListMovableTerritory;

        public ActionPanelCreatureMovementConfirm(SorcererStreetMap Map, SorcererStreetCreatureMovementTarget MovementTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext, List<TerrainSorcererStreet> ListMovableTerritory)
            : base(Map, TargetSpellContext.SpellUser, "Cast on " + TargetSpellContext.Terrain.DefendingCreature.Name + "?", 2)
        {
            this.MovementTarget = MovementTarget;
            this.Spell = Spell;
            this.TargetSpellContext = TargetSpellContext;
            this.ListMovableTerritory = ListMovableTerritory;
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
                MovementTarget.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelCreatureMovementSourceChoice(Map, MovementTarget, Spell, TargetSpellContext, ListMovableTerritory));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Is this correct?", ActionMenuCursor);
        }
    }
}
