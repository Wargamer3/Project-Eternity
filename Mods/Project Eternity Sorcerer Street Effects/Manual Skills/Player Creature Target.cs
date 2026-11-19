using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetPlayerCreatureTarget : SorcererStreetTerrainSpellTarget
    {
        public static string Name = "Sorcerer Street Player Creature";

        public SorcererStreetPlayerCreatureTarget()
            : this(null)
        {
        }

        public SorcererStreetPlayerCreatureTarget(SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }

        public override IEnumerable<TerrainSorcererStreet> EligibleTerrains(Player TargetPlayer)
        {
            return TargetPlayer.ListSummonedCreature;
        }

        protected override bool CanTargetPlayer(ManualSkill Spell)
        {
            return AllowsPlayerSpell(Spell) && base.CanTargetPlayer(Spell);
        }

        public override List<SpellActivationContext> GetSpellTargets(ManualSkill Spell, out bool RandomPlayer)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            RandomPlayer = false;
            List<SpellActivationContext> ListSpellTargets = new List<SpellActivationContext>();
            foreach (Player TargetPlayer in GetEligiblePlayers(Spell, SpellContext))
            {
                foreach (TerrainSorcererStreet TargetTerritory in AllowedTerritories(Spell, SpellContext.SpellUser, SpellContext.SpellType, EligibleTerrains(TargetPlayer)))
                {
                    ListSpellTargets.Add(new SpellActivationContext(SpellContext, TargetPlayer, null, SpellContext.Location, TargetTerritory));
                }
            }
            return ListSpellTargets;
        }

        public override void ChooseTarget(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            if (SpellContext.Terrain == null)
            {
                ActionPanelSpellTargetChoice.ChooseTerritory(Params.Map, this, Spell, SpellContext, AllowedTerritories(Spell, SpellContext.SpellUser, SpellContext.SpellType, EligibleTerrains(SpellContext.Target)));
            }
            else
            {
                ConfirmPlayerTarget(Spell, SpellContext);
            }
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetPlayerCreatureTarget NewTarget = new SorcererStreetPlayerCreatureTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }
    }
}
