using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Every copy of the most numerous creature of the board becomes another creature.
    /// </summary>
    public sealed class TransformMostNumerousCreatureEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Transform Most Numerous Creature";

        private string _CreaturePath = string.Empty;

        public TransformMostNumerousCreatureEffect()
            : this(null)
        {
        }

        public TransformMostNumerousCreatureEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _CreaturePath = BR.ReadString();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_CreaturePath);
        }

        public override bool CanActivate()
        {
            return Params.Map.ListSummonedCreature.Count > 0;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            CreatureCard Template = new CreatureCard(_CreaturePath, null, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            long EstimatedValue = 0;
            foreach (TerrainSorcererStreet TransformedTerritory in GetMostNumerousTerritories())
            {
                SpellActivationContext TerritoryContext = new SpellActivationContext(SpellContext, TransformedTerritory);
                EstimatedValue += SpellBoardValue.GetTargetGoldEstimateForSpellUser(TerritoryContext, AIExpectedCreatureState.GetDefenderChangeValue(Params.Map, TransformedTerritory, Template));
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(EstimatedValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            List<TerrainSorcererStreet> ListTransformedTerritory = GetMostNumerousTerritories();
            CreatureCard Template = new CreatureCard(_CreaturePath, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            foreach (TerrainSorcererStreet TransformedTerritory in ListTransformedTerritory)
            {
                TransformCreatureEffect.TransformSummonedCreature(Params.Map, TransformedTerritory, Template.CopyForHand(Params));
            }

            Params.Map.UpdateTotalMagic();
            return "Transformed into " + Template.Name;
        }

        private List<TerrainSorcererStreet> GetMostNumerousTerritories()
        {
            List<TerrainSorcererStreet> ListMostNumerousTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet CreatureTerritory in Params.Map.ListSummonedCreature)
            {
                List<TerrainSorcererStreet> ListCopyTerritory = GetCopyTerritories(CreatureTerritory.DefendingCreature.Path);
                if (ListCopyTerritory.Count > ListMostNumerousTerritory.Count)
                {
                    ListMostNumerousTerritory = ListCopyTerritory;
                }
            }

            return ListMostNumerousTerritory;
        }

        private List<TerrainSorcererStreet> GetCopyTerritories(string CopiedCreaturePath)
        {
            List<TerrainSorcererStreet> ListCopyTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet CreatureTerritory in Params.Map.ListSummonedCreature)
            {
                if (CreatureTerritory.DefendingCreature.Path == CopiedCreaturePath)
                {
                    ListCopyTerritory.Add(CreatureTerritory);
                }
            }

            return ListCopyTerritory;
        }

        protected override BaseEffect DoCopy()
        {
            TransformMostNumerousCreatureEffect NewEffect = new TransformMostNumerousCreatureEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            TransformMostNumerousCreatureEffect Source = (TransformMostNumerousCreatureEffect)Copy;
            _CreaturePath = Source._CreaturePath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The path of the creature card that replaces the others.")]
        [DefaultValue("")]
        public string CreaturePath
        {
            get
            {
                return _CreaturePath;
            }
            set
            {
                _CreaturePath = value;
            }
        }

        #endregion
    }
}
