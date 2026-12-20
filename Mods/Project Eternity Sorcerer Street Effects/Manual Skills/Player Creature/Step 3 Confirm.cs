using System.Collections.Generic;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Graphics;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class ActionPanelPlayerCreatureConfirm : ActionPanelSpellChoice
    {
        private readonly SorcererStreetPlayerCreatureTarget PlayerCreatureTarget;
        private readonly ManualSkill Spell;
        private readonly SpellActivationContext TargetSpellContext;

        public ActionPanelPlayerCreatureConfirm(SorcererStreetMap Map, SorcererStreetPlayerCreatureTarget PlayerCreatureTarget, ManualSkill Spell, SpellActivationContext TargetSpellContext)
            : base(Map, TargetSpellContext.SpellUser, "Cast on " + TargetSpellContext.Terrain.DefendingCreature.Name + "?", 2)
        {
            this.PlayerCreatureTarget = PlayerCreatureTarget;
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
                PlayerCreatureTarget.PayDiscardsAndCastSpell(Spell, TargetSpellContext);
            }
            else
            {
                Player TargetPlayer = TargetSpellContext.Target;
                List<TerrainSorcererStreet> ListTargetTerritory = PlayerCreatureTarget.GetTargetTerritories(Spell, TargetSpellContext, TargetPlayer);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelPlayerCreatureTerritoryChoice(Map, PlayerCreatureTarget, Spell, TargetSpellContext, TargetPlayer, ListTargetTerritory));
            }
        }

        public override void Draw(CustomSpriteBatch g)
        {
            MenuHelper.DrawConfirmationWindow(g, Map.fntMenuText, "Is this correct?", ActionMenuCursor);
        }
    }
}
