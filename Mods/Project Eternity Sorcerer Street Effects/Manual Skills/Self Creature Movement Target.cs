using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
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

        public override IEnumerable<TerrainSorcererStreet> EligibleTerrains(Player Target)
        {
            SorcererStreetMap Map = Params.Map;
            TerritoryAbilityCast TerritoryAbility = Params.GlobalSpellContext.TerritoryAbility;
            TerrainSorcererStreet SourceTerritory = TerritoryAbility.Terrain;
            if (Map.ListSummonedCreature.Contains(SourceTerritory) && CanChooseSourceTerritory(SourceTerritory, Target))
            {
                yield return SourceTerritory;
            }
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetSelfCreatureMovementTarget NewTarget = new SorcererStreetSelfCreatureMovementTarget(Params);
            NewTarget.CopyMembers(this);
            return NewTarget;
        }
    }
}
