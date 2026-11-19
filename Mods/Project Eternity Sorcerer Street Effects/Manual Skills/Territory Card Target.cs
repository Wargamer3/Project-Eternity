using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public abstract class SorcererStreetTerritoryCardTarget : SorcererStreetTerrainSpellTarget
    {
        private readonly string CreatureSelectionPrompt;

        protected SorcererStreetTerritoryCardTarget(string Name, SorcererStreetBattleParams Params, string CreatureSelectionPrompt)
            : base(Name, Params)
        {
            this.CreatureSelectionPrompt = CreatureSelectionPrompt;
        }

        public abstract IEnumerable<Card> EligibleTerrainCards(SpellActivationContext SpellContext);

        public override List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            RandomPlayer = false;
            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();
            foreach (Player TargetPlayer in GetEligiblePlayers(Spell, SpellContext))
            {
                foreach (TerrainSorcererStreet TargetTerritory in AllowedTerritories(Spell, SpellContext.SpellUser, SpellContext.SpellType, EligibleTerrains(TargetPlayer)))
                {
                    SpellActivationContext TerritoryChoice = new SpellActivationContext(SpellContext, TargetPlayer, null, SpellContext.Location, TargetTerritory);
                    foreach (Card SelectedCreatureCard in EligibleTerrainCards(TerritoryChoice))
                    {
                        ListSpellTargets.Add(new SpellActivationContext(TerritoryChoice, TargetPlayer, SelectedCreatureCard, SpellContext.Location, TargetTerritory));
                    }
                }
            }
            return ListSpellTargets;
        }

        public override void ChooseTarget(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            if (SpellTargets.Terrain == null)
            {
                ActionPanelSpellTargetChoice.ChooseTerritory(Params.Map, this, Spell, SpellTargets, AllowedTerritories(Spell, SpellTargets.SpellUser, SpellTargets.SpellType, EligibleTerrains(SpellTargets.Target)));
            }
            else if (SpellTargets.SelectedCard == null)
            {
                ActionPanelSpellTargetChoice.ChooseCreature(Params.Map, this, Spell, SpellTargets, EligibleTerrainCards(SpellTargets), CreatureSelectionPrompt);
            }
            else
            {
                ConfirmTerritoryTarget(Spell, SpellTargets);
            }
        }

        public override SpellActivationContext GetTargetsForCast(ManualSkill Spell, SpellActivationContext SpellTargets)
        {
            if (!CanUsePlayerAndTerritoryTargets(Spell, SpellTargets) || !ContainsCard(SpellTargets.SelectedCard, EligibleTerrainCards(SpellTargets)))
            {
                return null;
            }

            return SpellTargets;
        }

    }
}
