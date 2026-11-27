using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A territory ability that moves the creature using it. Same move as SorcererStreetCreatureMovementTarget, limited to the ability's own territory.</summary>
    public sealed class SorcererStreetSelfCreatureMovementTarget : SorcererStreetCreatureMovementTarget
    {
        public new static string Name = "Sorcerer Street Self Creature Movement Target";

        public SorcererStreetSelfCreatureMovementTarget()
            : this(null)
        {
        }

        public SorcererStreetSelfCreatureMovementTarget(SorcererStreetBattleParams Params)
            : base(Name, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetSelfCreatureMovementTarget NewTarget = new SorcererStreetSelfCreatureMovementTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            return GetMovableTerritories(Spell, SpellContext, GetAbilityTerritory(SpellContext)).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            ChooseSourceTerritory(Spell, SpellContext, GetMovableTerritories(Spell, SpellContext, GetAbilityTerritory(SpellContext)));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            PreviewMovesForAI(Spell, SpellContext, GetMovableTerritories(Spell, SpellContext, GetAbilityTerritory(SpellContext)));
            return true;
        }

        // The territory of the creature using the ability, when that creature is still on the board.
        private List<TerrainSorcererStreet> GetAbilityTerritory(SpellActivationContext SpellContext)
        {
            List<TerrainSorcererStreet> ListAbilityTerritory = new List<TerrainSorcererStreet>();
            TerrainSorcererStreet AbilityTerritory = SpellContext.TerritoryAbility.Terrain;
            if (Params.Map.ListSummonedCreature.Contains(AbilityTerritory))
            {
                ListAbilityTerritory.Add(AbilityTerritory);
            }

            return ListAbilityTerritory;
        }
    }
}
