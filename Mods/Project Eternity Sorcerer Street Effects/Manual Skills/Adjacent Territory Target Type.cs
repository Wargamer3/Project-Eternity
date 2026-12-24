using System.Collections.Generic;
using System.IO;
using ProjectEternity.Core.Skill;
using ProjectEternity.Core.Units;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAdjacentTerritoryTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street Adjacent Territory";

        private readonly SorcererStreetTerritoryTargetType TerritoryTarget;

        public SorcererStreetAdjacentTerritoryTargetType()
            : this(null)
        {
        }

        public SorcererStreetAdjacentTerritoryTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
            TerritoryTarget = new SorcererStreetTerritoryTargetType(Params);
        }

        protected override void Load(BinaryReader BR)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetAdjacentTerritoryTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetTargetTerritories(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSelectCreatureSpell(Map, SpellContext, Spell, GetTargetTerritories(Spell, SpellContext)));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AIEffectPreview Preview = Params.AIEffectPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet TargetTerritory in GetTargetTerritories(Spell, SpellContext))
            {
                Preview.ListTargetSpellContext.Add(new SpellActivationContext(SpellContext, TargetTerritory));
            }

            Preview.TargetScoring = new AIBestTargetScoring();
            return true;
        }

        private List<TerrainSorcererStreet> GetTargetTerritories(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            TerrainSorcererStreet SourceTerritory = SpellContext.TerritoryAbility.Terrain;
            List<TerrainSorcererStreet> ListTargetTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet AdjacentTerritory in Params.Map.GetTerritoriesWithinCreatureMovementRange(SourceTerritory, 1, 1))
            {
                if (TerritoryTarget.CanCastOnTerritory(Spell, new SpellActivationContext(SpellContext, AdjacentTerritory)))
                {
                    ListTargetTerritory.Add(AdjacentTerritory);
                }
            }

            return ListTargetTerritory;
        }
    }
}
