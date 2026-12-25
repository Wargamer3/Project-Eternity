using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    public sealed class SorcererStreetTerritoryTargetType : ManualSkillActivationSorcererStreet
    {
        public static string Name = "Sorcerer Street Territory";

        private bool _IncludeSpecialLands;

        public SorcererStreetTerritoryTargetType()
            : this(null)
        {
        }

        public SorcererStreetTerritoryTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _IncludeSpecialLands = BR.ReadBoolean();
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write(_IncludeSpecialLands);
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetTerritoryTargetType NewTarget = new SorcererStreetTerritoryTargetType(Params);
            NewTarget._IncludeSpecialLands = _IncludeSpecialLands;
            return NewTarget;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetTerritoryTargetType SourceTarget = (SorcererStreetTerritoryTargetType)Copy;
            _IncludeSpecialLands = SourceTarget._IncludeSpecialLands;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetTargetTerritories(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            List<TerrainSorcererStreet> ListTargetTerritory = GetTargetTerritories(Spell, SpellContext);
            if (ListTargetTerritory.Count == 0)
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSpellChoiceMessage(Map, SpellContext.SpellUser, SpellContext.CastingCard, "No eligible targets for this spell."));
            }
            else
            {
                Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelSelectCreatureSpell(Map, SpellContext, Spell, ListTargetTerritory));
            }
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

        public List<TerrainSorcererStreet> GetTargetTerritories(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<TerrainSorcererStreet> ListTargetTerritory = new List<TerrainSorcererStreet>();
            foreach (MapLayer ActiveLayer in Params.Map.LayerManager.ListLayer)
            {
                foreach (TerrainSorcererStreet LayerTerritory in ActiveLayer.ArrayTerrain)
                {
                    if (LayerTerritory != null && CanCastOnTerritory(Spell, new SpellActivationContext(SpellContext, LayerTerritory)))
                    {
                        ListTargetTerritory.Add(LayerTerritory);
                    }
                }
            }

            return ListTargetTerritory;
        }

        public bool CanCastOnTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            string TerrainType = Map.TerrainHolder.ListTerrainType[TargetTerritory.TerrainTypeIndex];
            bool IsSpecialLand = _IncludeSpecialLands && TargetTerritory.TerrainTypeIndex != 0;
            if (!TerrainSorcererStreet.IsCreatureLand(TerrainType) && !IsSpecialLand)
            {
                return false;
            }

            return MapSpellCast.AllowsTerrainSpell(Map, Spell, TargetTerritory, TargetSpellContext.SpellType, true) && MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        #region Properties

        [Category("Target")]
        [Description("When enabled, the spell also targets lands without territory, such as castles, towers and shrines.")]
        [DefaultValue(false)]
        public bool IncludeSpecialLands
        {
            get
            {
                return _IncludeSpecialLands;
            }
            set
            {
                _IncludeSpecialLands = value;
            }
        }

        #endregion
    }
}
