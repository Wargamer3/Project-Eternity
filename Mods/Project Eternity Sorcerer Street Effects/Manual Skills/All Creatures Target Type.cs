using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using ProjectEternity.Core.Skill;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>A spell cast on every creature of the board at once, or only on the spell user's or the defensive ones.</summary>
    public sealed class SorcererStreetAllCreaturesTargetType : ManualSkillActivationSorcererStreet
    {
        public enum CreatureTypes { All, Defensive, Own }

        public static string Name = "Sorcerer Street All Creatures";

        private CreatureTypes _CreatureType;

        public SorcererStreetAllCreaturesTargetType()
            : this(null)
        {
        }

        public SorcererStreetAllCreaturesTargetType(SorcererStreetBattleParams Params)
            : base(Name, true, Params)
        {
        }

        protected override void DoSave(BinaryWriter BW)
        {
            BW.Write((byte)_CreatureType);
        }

        protected override void Load(BinaryReader BR)
        {
            _CreatureType = (CreatureTypes)BR.ReadByte();
        }

        public override ManualSkillTarget Copy()
        {
            SorcererStreetAllCreaturesTargetType NewTarget = new SorcererStreetAllCreaturesTargetType(Params);
            NewTarget._CreatureType = _CreatureType;
            return NewTarget;
        }

        public override void CopyMembers(ManualSkillTarget Copy)
        {
            SorcererStreetAllCreaturesTargetType SourceTarget = (SorcererStreetAllCreaturesTargetType)Copy;
            _CreatureType = SourceTarget._CreatureType;
        }

        public override bool CanActivateOnTarget(ManualSkill Spell)
        {
            return GetAffectedTerritories(Spell, Params.GlobalSpellContext).Count > 0;
        }

        public override void ActivateSkillFromMenu(ManualSkill Spell)
        {
            SorcererStreetMap Map = Params.Map;
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            List<TerrainSorcererStreet> ListAffectedTerritory = GetAffectedTerritories(Spell, SpellContext);
            Map.ListActionMenuChoice.AddToPanelListAndSelect(new ActionPanelAllCreatureSpellConfirm(Map, SpellContext, Spell, ListAffectedTerritory, Map.ListPlayer.IndexOf(SpellContext.SpellUser)));
        }

        public override bool PreviewForAI(ManualSkill Spell)
        {
            SpellActivationContext SpellContext = Params.GlobalSpellContext;
            AISpellPreview Preview = Params.AISpellPreview;
            Preview.ListTargetSpellContext = new List<SpellActivationContext>();
            foreach (TerrainSorcererStreet AffectedTerritory in GetAffectedTerritories(Spell, SpellContext))
            {
                Preview.ListTargetSpellContext.Add(new SpellActivationContext(SpellContext, AffectedTerritory));
            }

            Preview.TargetScoring = new AIAllTargetsScoring();
            return true;
        }

        // Every territory whose creature the spell affects.
        public List<TerrainSorcererStreet> GetAffectedTerritories(ManualSkill Spell, SpellActivationContext SpellContext)
        {
            List<TerrainSorcererStreet> ListAffectedTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet SummonedTerritory in Params.Map.ListSummonedCreature)
            {
                if (CanCastOnTerritory(Spell, new SpellActivationContext(SpellContext, SummonedTerritory)))
                {
                    ListAffectedTerritory.Add(SummonedTerritory);
                }
            }

            return ListAffectedTerritory;
        }

        public bool CanCastOnTerritory(ManualSkill Spell, SpellActivationContext TargetSpellContext)
        {
            SorcererStreetMap Map = Params.Map;
            TerrainSorcererStreet TargetTerritory = TargetSpellContext.Terrain;
            if (TargetTerritory.DefendingCreature == null || TargetTerritory.TerrainTypeIndex == 0)
            {
                return false;
            }

            if (_CreatureType == CreatureTypes.Own && TargetTerritory.PlayerOwner != TargetSpellContext.SpellUser)
            {
                return false;
            }

            if (_CreatureType == CreatureTypes.Defensive && !TargetTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).IsDefensive)
            {
                return false;
            }

            return MapSpellCast.AllowsTerrainSpell(Spell, TargetTerritory, TargetSpellContext.SpellType, false) && MapSpellCast.CanActivateSpellEffects(Map, Spell, TargetSpellContext)
                && MapSpellCast.MeetsSpellRequirements(Map, Spell, TargetSpellContext);
        }

        #region Properties

        [Category("Target")]
        [Description("Which creatures of the board the spell is cast on.")]
        [DefaultValue(CreatureTypes.All)]
        public CreatureTypes CreatureType
        {
            get
            {
                return _CreatureType;
            }
            set
            {
                _CreatureType = value;
            }
        }

        #endregion
    }
}
