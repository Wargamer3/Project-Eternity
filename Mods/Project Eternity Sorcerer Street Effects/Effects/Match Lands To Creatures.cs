using System.IO;
using System.Collections.Generic;
using System.ComponentModel;
using ProjectEternity.Core.Item;

namespace ProjectEternity.GameScreens.SorcererStreetScreen
{
    /// <summary>
    /// The lands of the spell user take the element of their creature, or the card goes back to the book when too few of them have another element.
    /// </summary>
    public sealed class MatchLandsToCreaturesEffect : SorcererStreetEffect
    {
        public static string Name = "Sorcerer Street Match Lands To Creatures";

        private int _MinimumCount = 4;

        public MatchLandsToCreaturesEffect()
            : this(null)
        {
        }

        public MatchLandsToCreaturesEffect(SorcererStreetBattleParams Params)
            : base(Name, false, Params)
        {
        }

        protected override void Load(BinaryReader BR)
        {
            _MinimumCount = BR.ReadInt32();
        }

        protected override void Save(BinaryWriter BW)
        {
            BW.Write(_MinimumCount);
        }

        public override bool CanActivate()
        {
            return true;
        }

        public override bool PreviewForAI()
        {
            SpellActivationContext SpellContext = Params.AIEffectPreview.SpellContext;
            if (SpellContext == null)
            {
                return false;
            }


            List<TerrainSorcererStreet> ListMismatchedLand = GetMismatchedLands(SpellContext.SpellUser);
            if (ListMismatchedLand.Count >= _MinimumCount)
            {
                long LandValueChange = 0;
                foreach (TerrainSorcererStreet MismatchedLand in ListMismatchedLand)
                {
                    LandValueChange += ActionPanelTerrainChange.GetElementChangeValue(Params.Map, MismatchedLand, GetCreatureElement(MismatchedLand.DefendingCreature), MismatchedLand.LandLevel);
                }

                Params.AIEffectPreview.ResourceEstimates.AddBoardGoldEstimate(LandValueChange);
            }

            return true;
        }

        protected override string DoExecuteSorcererStreetEffect()
        {
            List<TerrainSorcererStreet> ListMismatchedLand = GetMismatchedLands(LocalContext.SpellContext.SpellUser);
            if (ListMismatchedLand.Count < _MinimumCount)
            {
                RecycleToBookEffect.ReturnSpellToBook(Params, LocalContext.SpellContext);
                return "Recycle to Book";
            }

            foreach (TerrainSorcererStreet MismatchedLand in ListMismatchedLand)
            {
                if (!MismatchedLand.IsElementProtected(Params.Map.GetGlobalCreatureAbilities()))
                {
                    ActionPanelTerrainChange.ChangeTerrainElement(Params.Map, MismatchedLand, GetCreatureElement(MismatchedLand.DefendingCreature));
                }
            }

            return "Lands match their creatures";
        }

        private List<TerrainSorcererStreet> GetMismatchedLands(Player SpellUser)
        {
            List<TerrainSorcererStreet> ListMismatchedLand = new List<TerrainSorcererStreet>();
            foreach (TerrainSorcererStreet OwnedTerritory in SpellUser.ListSummonedCreature)
            {
                CardAbilities CreatureAbilities = OwnedTerritory.DefendingCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant);
                if (GetCreatureElement(OwnedTerritory.DefendingCreature).Length > 0
                    && !BattleTerrainBonuses.HasMatchingElement(CreatureAbilities, Params.Map.TerrainHolder.ListTerrainType[OwnedTerritory.TerrainTypeIndex]))
                {
                    ListMismatchedLand.Add(OwnedTerritory);
                }
            }

            return ListMismatchedLand;
        }

        private string GetCreatureElement(CreatureCard LandCreature)
        {
            foreach (CreatureCard.ElementalAffinity CreatureElement in LandCreature.GetCurrentAbilities(SorcererStreetBattleContext.EffectActivationPhases.Enchant).ArrayElementAffinity)
            {
                string TerrainType = CreatureElement.ToString();
                if (CreatureElement != CreatureCard.ElementalAffinity.Neutral && Params.Map.TerrainHolder.ListTerrainType.Contains(TerrainType))
                {
                    return TerrainType;
                }
            }

            return string.Empty;
        }

        protected override BaseEffect DoCopy()
        {
            MatchLandsToCreaturesEffect NewEffect = new MatchLandsToCreaturesEffect(Params);
            NewEffect.DoCopyMembers(this);

            return NewEffect;
        }

        protected override void DoCopyMembers(BaseEffect Copy)
        {
            MatchLandsToCreaturesEffect Source = (MatchLandsToCreaturesEffect)Copy;
            _MinimumCount = Source._MinimumCount;
        }

        #region Properties

        [Category("Effects")]
        [Description("The number of creatures the spell user must have on lands of another element.")]
        [DefaultValue(4)]
        public int MinimumCount
        {
            get
            {
                return _MinimumCount;
            }
            set
            {
                _MinimumCount = value;
            }
        }

        #endregion
    }
}
