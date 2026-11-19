using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetTerritoryTargetType : SorcererStreetCreatureSpellTarget
    {
        public static string Name = "Sorcerer Street Territory";

        public SorcererStreetTerritoryTargetType()
            : this(null)
        {
        }

        public SorcererStreetTerritoryTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        protected override List<TerrainSorcererStreet> GetSpellTerritories()
        {
            List<TerrainSorcererStreet> ListTerritory = new List<TerrainSorcererStreet>();
            foreach (MapLayer ActiveLayer in Params.Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet ActiveTerritory in ActiveLayer.ArrayTerrain)
                {
                    if (ActiveTerritory != null)
                    {
                        ListTerritory.Add(ActiveTerritory);
                    }
                }
            }
            return ListTerritory;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            if (SpellContext.Terrain == null)
            {
                return base.CanActivateOnTarget(Spell);
            }
            TerrainSorcererStreet TargetTerritory = SpellContext.Terrain;
            string TerrainType = Params.Map.TerrainHolder.ListTerrainType[TargetTerritory.TerrainTypeIndex];
            return SorcererStreetMap.IsCreatureLand(TerrainType) && Params.Map.AllowsTerrainSpell(Spell, TargetTerritory, SpellContext.SpellType, IsSingleTarget) && CanActivateSpellEffects(Spell);
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetTerritoryTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }
    }
}
