using System.Collections.Generic;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetAllCreaturesAreaTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street All Creatures Area";

        public SorcererStreetAllCreaturesAreaTargetType()
            : this(null)
        {
        }

        public SorcererStreetAllCreaturesAreaTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        public override ManualSkillTarget Copy()
        {
            return new SorcererStreetAllCreaturesAreaTargetType(Params);
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetAffectedTerritoriesByArea(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            Dictionary<Area, List<TerrainSorcererStreet>> DicAffectedTerritoryByArea = GetAffectedTerritoriesByArea(Spell, SpellContext);
            if (DicAffectedTerritoryByArea.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible areas for this spell."));
                return;
            }

            Map.ListActionMenuChoice.AddToPanelListAndSelect(new CreatureAreaChoice(Map, SpellContext, Spell, DicAffectedTerritoryByArea));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AIEffectPreview Preview = Params.AIEffectPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (KeyValuePair<Area, List<TerrainSorcererStreet>> AffectedArea in GetAffectedTerritoriesByArea(Spell, SpellContext))
            {
                SpellActivationContext AreaSpellContext = new SpellActivationContext(SpellContext);
                AreaSpellContext.TargetArea = AffectedArea.Key;
                foreach (TerrainSorcererStreet AffectedTerritory in AffectedArea.Value)
                {
                    Preview.ListTargetSpellContext.Add(new SpellActivationContext(AreaSpellContext, AffectedTerritory));
                }
            }

            Preview.TargetScoring = new AIBestAreaScoring();
            return true;
        }

        public Dictionary<Area, List<TerrainSorcererStreet>> GetAffectedTerritoriesByArea(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            Dictionary<Area, List<TerrainSorcererStreet>> DicAffectedTerritoryByArea = new Dictionary<Area, List<TerrainSorcererStreet>>();
            foreach (Area TargetArea in Params.Map.ListArea)
            {
                if (SpellContext.TargetArea != null && SpellContext.TargetArea != TargetArea)
                {
                    continue;
                }

                SpellActivationContext AreaSpellContext = new SpellActivationContext(SpellContext);
                AreaSpellContext.TargetArea = TargetArea;
                List<TerrainSorcererStreet> ListAffectedTerritory = new List<TerrainSorcererStreet>();
                foreach (TerrainSorcererStreet AreaTerritory in TargetArea.ListTerrainInArea)
                {
                    if (CanCastOnTerritory(Spell, new SpellActivationContext(AreaSpellContext, AreaTerritory)))
                    {
                        ListAffectedTerritory.Add(AreaTerritory);
                    }
                }

                if (ListAffectedTerritory.Count > 0)
                {
                    DicAffectedTerritoryByArea.Add(TargetArea, ListAffectedTerritory);
                }
            }

            return DicAffectedTerritoryByArea;
        }

        public bool CanCastOnTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            if (TargetTerritory.DefendingCreature == null || TargetTerritory.TerrainTypeIndex == 0)
            {
                return false;
            }

            return MapSpellCast.AllowsTerrainSpell(Map, Spell, TargetTerritory, TargetSpellContext.SpellType, false) && MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        private sealed class CreatureAreaChoice : ActionPanelSpellAreaChoice
        {
            private readonly ManualSkill Spell;
            private readonly Dictionary<Area, List<TerrainSorcererStreet>> DicAffectedTerritoryByArea;

            public CreatureAreaChoice(SorcererStreetMap Map, SpellActivationContext SpellContext, ManualSkill Spell, Dictionary<Area, List<TerrainSorcererStreet>> DicAffectedTerritoryByArea)
                : base(Map, SpellContext, new List<Area>(DicAffectedTerritoryByArea.Keys))
            {
                this.Spell = Spell;
                this.DicAffectedTerritoryByArea = DicAffectedTerritoryByArea;
            }

            protected override void Choose(int ChoiceIndex)
            {
                RestoreBoardView();
                SpellActivationContext AreaSpellContext = CreateAreaSpellContext(ChoiceIndex);
                List<TerrainSorcererStreet> ListAffectedTerritory = DicAffectedTerritoryByArea[AreaSpellContext.TargetArea];
                int SpellUserIndex = Map.ListPlayer.IndexOf(AreaSpellContext.SpellUser);
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelAllCreatureInAreaSpellConfirm(Map, AreaSpellContext, Spell, ListAffectedTerritory, SpellUserIndex));
            }
        }
    }
}
