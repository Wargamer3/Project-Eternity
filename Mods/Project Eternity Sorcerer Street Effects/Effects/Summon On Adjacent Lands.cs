using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// Summons a creature on each vacant land next to the creature that uses the territory ability.
    /// </summary>
    public sealed class SummonOnAdjacentLandsEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Summon On Adjacent Lands";

        private string _CreaturePath = string.Empty;

        public SummonOnAdjacentLandsEffect()
            : this(null)
        {
        }

        public SummonOnAdjacentLandsEffect(SorcererStreetBattleParams Params)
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
            return GetAdjacentVacantTerritories(Params.GlobalSpellContext).Count > 0;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }

            long LandValue = 0;
            foreach (TerrainSorcererStreet VacantTerritory in GetAdjacentVacantTerritories(SpellContext))
            {
                LandValue += VacantTerritory.CalculateValue(1);
            }

            Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(LandValue);
            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            CreatureCard Template = new CreatureCard(_CreaturePath, Params.Map.Content, Params.DicRequirement, Params.DicEffect, Params.DicAutomaticSkillTarget, Params.DicManualSkillTarget);
            List<TerrainSorcererStreet> ListVacantTerritory = GetAdjacentVacantTerritories(LocalContext.SpellContext);
            foreach (TerrainSorcererStreet VacantTerritory in ListVacantTerritory)
            {
                CreatureCard SummonedCreature = Template.CopyForHand(Params);
                Params.Map.PlaceSpellCreature(VacantTerritory, LocalContext.SpellContext.SpellUser, SummonedCreature, true);
            }

            return "Summon " + ListVacantTerritory.Count + " " + Template.Name;
        }

        private List<TerrainSorcererStreet> GetAdjacentVacantTerritories(SpellActivationContext SpellContext)
        {
            List<TerrainSorcererStreet> ListVacantTerritory = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet AdjacentTerritory in Params.Map.GetTerritoriesWithinCreatureMovementRange(SpellContext.TerritoryAbility.Terrain, 1, 1))
            {
                if (SummonCreatureEffect.IsVacantCreatureLand(Params.Map, AdjacentTerritory))
                {
                    ListVacantTerritory.Add(AdjacentTerritory);
                }
            }

            return ListVacantTerritory;
        }

        protected override BaseEffect DoCopy()
        {
            SummonOnAdjacentLandsEffect NewEffect = new SummonOnAdjacentLandsEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            SummonOnAdjacentLandsEffect Source = (SummonOnAdjacentLandsEffect)Copy;
            _CreaturePath = Source._CreaturePath;
        }

        #region Properties

        [Category("Effects")]
        [Description("The path of the creature card to summon.")]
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
